using Application.Common;
using Application.Features.Common.CrossCutting.MatchTimer.Services;
using Application.Features.Hockey.Tournaments.Commands;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Repositories.Hockey;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Hockey.Tournaments.Handlers;

/// <summary>
/// Deletes a hockey tournament. A draft that has not been started goes with its matches. Any other
/// tournament has to be empty, unless the command forces the delete.
/// </summary>
public class DeleteHockeyTournamentHandler : IRequestHandler<DeleteHockeyTournamentCommand, Result>
{
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyStatisticsRepository _statisticsRepository;
    private readonly IMatchTimerService _timerService;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly ILogger<DeleteHockeyTournamentHandler> _logger;

    public DeleteHockeyTournamentHandler(
        IHockeyCompetitionRepository competitionRepository,
        IHockeyMatchRepository matchRepository,
        IHockeyStatisticsRepository statisticsRepository,
        IMatchTimerService timerService,
        IHockeyUnitOfWork unitOfWork,
        ILogger<DeleteHockeyTournamentHandler> logger)
    {
        _competitionRepository = competitionRepository;
        _matchRepository = matchRepository;
        _statisticsRepository = statisticsRepository;
        _timerService = timerService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteHockeyTournamentCommand request, CancellationToken cancellationToken)
    {
        try
        {
            HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.Id);
            if (tournament == null)
            {
                _logger.LogWarning("Attempt to delete non-existent hockey tournament with ID: {TournamentId}", request.Id);
                return Result.NotFound("HockeyTournament", request.Id);
            }

            // Starting a stage leaves the status at Draft, so the stage is what tells whether play has begun.
            bool isDraft = tournament.Status == HockeyCompetitionStatus.Draft
                && tournament.CurrentStage == HockeyTournamentStage.Registration;
            IReadOnlyList<HockeyMatch> matches = await _matchRepository.GetByCompetitionIdAsync(request.Id);
            if (!request.Force && !isDraft && matches.Count > 0)
            {
                _logger.LogWarning(
                    "Refusing to delete hockey tournament {TournamentId} because it still has {MatchCount} match(es)",
                    request.Id,
                    matches.Count);
                return Result.Failure("Cannot delete a tournament that has matches. Delete the matches first.");
            }

            int matchCount = matches.Count;
            List<Guid> startedMatchIds = matches
                .Where(match => match.Status is not (HockeyMatchStatus.Scheduled or HockeyMatchStatus.Warmup))
                .Select(match => match.Id)
                .ToList();

            await _unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    await _matchRepository.DeleteAllByCompetitionIdAsync(request.Id, token);
                    // Competition statistics and the statistics cache restrict the competition, and the
                    // statistics restrict the roster rows.
                    await _statisticsRepository.ResetCompetitionStatisticsAsync(request.Id);
                    await _unitOfWork.SaveChangesAsync(token);
                    await _competitionRepository.DeleteCompetitionRostersAsync(request.Id, token);
                    await _competitionRepository.DeleteAsync(request.Id, token);
                    await _unitOfWork.SaveChangesAsync(token);
                },
                cancellationToken);

            foreach (Guid matchId in startedMatchIds)
            {
                await _timerService.DestroyTimerAsync(matchId);
            }

            _logger.LogInformation(
                "Deleted hockey tournament {TournamentId} with {MatchCount} match(es). Forced: {Force}",
                request.Id,
                matchCount,
                request.Force);
            return Result.Success();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule rejected deleting hockey tournament {TournamentId}", request.Id);
            return Result.Failure(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database rejected deleting hockey tournament {TournamentId}", request.Id);
            return Result.Failure("An error occurred while deleting the hockey tournament.");
        }
    }
}
