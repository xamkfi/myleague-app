using System.Linq;
using System.Collections.Generic;
using Application.Features.Common.CrossCutting.MatchTimer.Services;
using Application.Features.Floorball.Tournaments.Commands;
using Application.Common;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Matches.Events;
using Domain.Entities.Floorball.Officials;
using Domain.Entities.Floorball.Statistics;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Floorball;
using Domain.Repositories.Floorball;
using Microsoft.Extensions.Logging;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Floorball.Tournaments.Handlers;

/// <summary>
/// Handler for deleting a floorball tournament.
///
/// Delete semantics depend on the tournament's lifecycle status:
///
///   • <see cref="FloorballTournamentStatus.Draft"/> — the tournament hasn't actually run yet, so
///     deletion is treated as "throw the whole draft away": matches, groups, group/team assignments
///     and the competition-team join rows are all wiped automatically. This makes botched JSON
///     imports easy to clean up without forcing the user to delete every match by hand.
///
///   • <c>Force</c> — an admin confirmed that the tournament is thrown away whatever its status.
///
///   • Any other status (GroupStage, PlayoffStage, Completed, Cancelled) — refuse the delete when
///     matches exist. Those statuses imply real game data (events, statistics, fan-facing history)
///     that an admin should consciously remove before discarding the tournament. The error message
///     directs them to delete the matches first, matching the original safety net.
/// </summary>
public class DeleteFloorballTournamentHandler : IRequestHandler<DeleteFloorballTournamentCommand, Result>
{
    private readonly IFloorballTournamentRepository _tournamentRepository;
    private readonly IFloorballMatchRepository _matchRepository;
    private readonly IFloorballPlayerRepository _playerRepository;
    private readonly IFloorballStatisticsRepository _statisticsRepository;
    private readonly IMatchTimerService _timerService;
    private readonly IFloorballUnitOfWork _unitOfWork;
    private readonly ILogger<DeleteFloorballTournamentHandler> _logger;

    public DeleteFloorballTournamentHandler(
        IFloorballTournamentRepository tournamentRepository,
        IFloorballMatchRepository matchRepository,
        IFloorballPlayerRepository playerRepository,
        IFloorballStatisticsRepository statisticsRepository,
        IMatchTimerService timerService,
        IFloorballUnitOfWork unitOfWork,
        ILogger<DeleteFloorballTournamentHandler> logger)
    {
        _tournamentRepository = tournamentRepository;
        _matchRepository = matchRepository;
        _playerRepository = playerRepository;
        _statisticsRepository = statisticsRepository;
        _timerService = timerService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteFloorballTournamentCommand request, CancellationToken cancellationToken)
    {
        try
        {
            FloorballTournament? tournament = await _tournamentRepository.GetByIdAsync(request.CompetitionId);
            if (tournament == null)
            {
                _logger.LogWarning("Attempt to delete non-existent floorball tournament with ID: {TournamentId}", request.CompetitionId);
                return Result.NotFound("FloorballTournament", request.CompetitionId);
            }

            if (request.Force)
            {
                await ForceDeleteAsync(request.CompetitionId, cancellationToken);
                return Result.Success();
            }

            bool isDraft = tournament.TournamentStatus == FloorballTournamentStatus.Draft;
            if (isDraft)
            {
                // Drafts cascade everything. We must remove matches BEFORE saving the tournament
                // delete because FloorballMatch.TournamentGroupId is a RESTRICT FK — letting the
                // cascade from FloorballCompetition → FloorballTournamentGroup run while matches
                // still reference those groups would error out at the DB. The repository helper
                // also handles the orphan-prone FloorballMatchTeamStatistics rows and the
                // self-referential NextMatchId column.
                int deletedMatches = await _matchRepository.DeleteAllByCompetitionIdAsync(request.CompetitionId, cancellationToken);
                if (deletedMatches > 0)
                {
                    _logger.LogInformation(
                        "Cascaded {DeletedMatches} match(es) for draft tournament {TournamentId}.",
                        deletedMatches,
                        request.CompetitionId);
                }
            }
            else
            {
                // Non-draft tournaments keep the old safety net: refuse to silently destroy
                // game-data-bearing matches.
                int matchCount = await _matchRepository.GetCountAsync(competitionId: request.CompetitionId, cancellationToken: cancellationToken);
                if (matchCount > 0)
                {
                    _logger.LogWarning(
                        "Refusing to delete tournament {TournamentId} in status {Status} because it still has {MatchCount} match(es).",
                        request.CompetitionId,
                        tournament.TournamentStatus,
                        matchCount);
                    return Result.Failure("Cannot delete a tournament that has matches. Delete the matches first.");
                }
            }

            _logger.LogInformation(
                "Deleting floorball tournament with ID: {TournamentId} (status: {Status})",
                request.CompetitionId,
                tournament.TournamentStatus);
            await _tournamentRepository.DeleteAsync(tournament, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Successfully deleted floorball tournament with ID: {TournamentId}", request.CompetitionId);
            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation while deleting tournament: {TournamentId}", request.CompetitionId);
            return Result.Failure(ex.Message, ex.Flatten());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting floorball tournament: {TournamentId}", request.CompetitionId);
            return Result.Failure(
                "An error occurred while deleting the floorball tournament.",
                ex.Flatten());
        }
    }
    /// <summary>
    /// Removes the tournament with everything played in it: matches, competition statistics and
    /// competition rosters. Career goals and assists earned in it are taken back from the players.
    /// </summary>
    private async Task ForceDeleteAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        IReadOnlyList<FloorballMatch> matches =
            await _matchRepository.GetByCompetitionIdReadOnlyAsync(competitionId, cancellationToken);
        List<Guid> runningMatchIds = matches
            .Where(match => match.Status == FloorballMatchStatus.InProgress)
            .Select(match => match.Id)
            .ToList();

        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                (IReadOnlyList<Guid> scorerIds, IReadOnlyList<Guid> assistIds) =
                    await _matchRepository.GetCareerCreditsByCompetitionIdAsync(competitionId, token);
                foreach (Guid scorerId in scorerIds)
                {
                    FloorballPlayer? scorer = await _playerRepository.GetByIdAsync(scorerId);
                    scorer?.RemoveGoal();
                }

                foreach (Guid assistId in assistIds)
                {
                    FloorballPlayer? assistant = await _playerRepository.GetByIdAsync(assistId);
                    assistant?.RemoveAssist();
                }

                await _unitOfWork.SaveChangesAsync(token);
                await _matchRepository.DeleteAllByCompetitionIdAsync(competitionId, token);
                await _statisticsRepository.ResetCompetitionStatisticsAsync(competitionId, token);
                await _tournamentRepository.DeleteCompetitionRostersAsync(competitionId, token);

                FloorballTournament? tournament = await _tournamentRepository.GetByIdAsync(competitionId, token);
                if (tournament != null)
                {
                    await _tournamentRepository.DeleteAsync(tournament, token);
                    await _unitOfWork.SaveChangesAsync(token);
                }
            },
            cancellationToken);

        foreach (Guid matchId in runningMatchIds)
        {
            await _timerService.DestroyTimerAsync(matchId);
        }

        _logger.LogInformation(
            "Force deleted floorball tournament {TournamentId} with {MatchCount} match(es).",
            competitionId,
            matches.Count);
    }
}
