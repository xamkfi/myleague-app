using Application.Common;
using Application.Features.Floorball.Matches.DTOs;
using Application.Features.Floorball.Matches.Mappings;
using Application.Features.Floorball.Tournaments.Commands;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Floorball;
using Domain.Repositories.Floorball;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Floorball.Tournaments.Handlers;

/// <summary>
/// Creates and updates playoff and placement matches that an admin enters by hand, for formats
/// the bracket generator does not cover.
/// </summary>
public class SaveTournamentPlayoffMatchHandler :
    IRequestHandler<CreateFloorballTournamentPlayoffMatchCommand, Result<FloorballMatchDto>>,
    IRequestHandler<UpdateFloorballTournamentPlayoffMatchCommand, Result<FloorballMatchDto>>,
    IRequestHandler<ConvertFloorballMatchToPlayoffMatchCommand, Result<FloorballMatchDto>>
{
    private readonly IFloorballTournamentRepository _tournamentRepository;
    private readonly IFloorballMatchRepository _matchRepository;
    private readonly IFloorballTeamRepository _teamRepository;
    private readonly IFloorballUnitOfWork _unitOfWork;
    private readonly ILogger<SaveTournamentPlayoffMatchHandler> _logger;

    public SaveTournamentPlayoffMatchHandler(
        IFloorballTournamentRepository tournamentRepository,
        IFloorballMatchRepository matchRepository,
        IFloorballTeamRepository teamRepository,
        IFloorballUnitOfWork unitOfWork,
        ILogger<SaveTournamentPlayoffMatchHandler> logger)
    {
        _tournamentRepository = tournamentRepository;
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<FloorballMatchDto>> Handle(CreateFloorballTournamentPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        FloorballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
        if (tournament == null)
        {
            return Result<FloorballMatchDto>.NotFound("FloorballTournament", request.CompetitionId);
        }

        List<FloorballMatch> matches = (await _matchRepository.GetByCompetitionIdAsync(tournament.Id)).ToList();
        FloorballPlayoffMatchInput input = request.Match;
        try
        {
            tournament.EnsureCanAddPlayoffMatch();

            ResolvedTeams teams = await ResolveTeamsAsync(tournament, input);
            string? error = teams.Error ?? ValidateBracketPosition(input, matches, currentMatchId: null);
            if (error != null)
            {
                return Result<FloorballMatchDto>.Failure(error);
            }

            FloorballMatch match = FloorballMatch.CreatePlayoffMatch(
                Guid.NewGuid(),
                tournament,
                teams.Home,
                teams.Away,
                input.ScheduledDateTime,
                string.IsNullOrWhiteSpace(input.Venue) ? tournament.Venue : input.Venue.Trim(),
                tournament.TournamentRules.PlayoffMatchRules);
            match.SetPlayoffInfo(input.Round, input.Order, input.NextMatchId, input.NextMatchSlot, input.PlacementPosition, input.Label);

            await _matchRepository.AddAsync(match);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Added playoff match {MatchId} ({Round} #{Order}) to tournament {TournamentId}",
                match.Id, input.Round, input.Order, tournament.Id);
            return Result<FloorballMatchDto>.Success(FloorballMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
    }

    public async Task<Result<FloorballMatchDto>> Handle(UpdateFloorballTournamentPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        FloorballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
        if (tournament == null)
        {
            return Result<FloorballMatchDto>.NotFound("FloorballTournament", request.CompetitionId);
        }

        FloorballMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
        if (match == null || match.CompetitionId != tournament.Id || match.PlayoffRound == null)
        {
            return Result<FloorballMatchDto>.NotFound("FloorballMatch", request.MatchId);
        }

        if (match.Status is not (FloorballMatchStatus.Scheduled or FloorballMatchStatus.Postponed))
        {
            return Result<FloorballMatchDto>.Failure("Only a playoff match that has not started can be changed.");
        }

        List<FloorballMatch> matches = (await _matchRepository.GetByCompetitionIdAsync(tournament.Id)).ToList();
        FloorballPlayoffMatchInput input = request.Match;
        try
        {
            ResolvedTeams teams = await ResolveTeamsAsync(tournament, input);
            string? error = teams.Error ?? ValidateBracketPosition(input, matches, match.Id);
            if (error != null)
            {
                return Result<FloorballMatchDto>.Failure(error);
            }

            // Clear both slots first so swapping home and away does not trip the same-team guard.
            match.AssignTeam(FloorballPlayoffSlot.Home, null);
            match.AssignTeam(FloorballPlayoffSlot.Away, null);
            match.AssignTeam(FloorballPlayoffSlot.Home, teams.Home);
            match.AssignTeam(FloorballPlayoffSlot.Away, teams.Away);
            match.Reschedule(input.ScheduledDateTime, string.IsNullOrWhiteSpace(input.Venue) ? tournament.Venue : input.Venue.Trim());
            match.SetPlayoffInfo(input.Round, input.Order, input.NextMatchId, input.NextMatchSlot, input.PlacementPosition, input.Label);

            await _matchRepository.UpdateAsync(match);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Updated playoff match {MatchId} in tournament {TournamentId}", match.Id, tournament.Id);
            return Result<FloorballMatchDto>.Success(FloorballMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
    }

    public async Task<Result<FloorballMatchDto>> Handle(ConvertFloorballMatchToPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        FloorballTournament? tournament = await _tournamentRepository.GetByIdWithGroupsAsync(request.CompetitionId, cancellationToken);
        if (tournament == null)
        {
            return Result<FloorballMatchDto>.NotFound("FloorballTournament", request.CompetitionId);
        }

        FloorballMatch? match = await _matchRepository.GetByIdAsync(request.MatchId);
        if (match == null || match.CompetitionId != tournament.Id)
        {
            return Result<FloorballMatchDto>.NotFound("FloorballMatch", request.MatchId);
        }

        List<FloorballMatch> matches = (await _matchRepository.GetByCompetitionIdAsync(tournament.Id)).ToList();
        try
        {
            tournament.EnsureCanAddPlayoffMatch();
            if (request.Round != FloorballPlayoffRound.PlacementGame
                && matches.Any(m => m.Id != match.Id && m.PlayoffRound == request.Round && m.PlayoffMatchOrder == request.Order))
            {
                return Result<FloorballMatchDto>.Failure($"The tournament already has a {request.Round} match with order {request.Order}.");
            }

            // Group standings and the tournament table only count matches that belong to a group,
            // so clearing the group is enough. Team and player statistics stay as they are, the
            // same as for any other playoff match.
            match.ConvertToPlayoffMatch(request.Round, request.Order, request.PlacementPosition, request.Label);

            await _matchRepository.UpdateAsync(match);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Converted group match {MatchId} to {Round} #{Order} in tournament {TournamentId}",
                match.Id, request.Round, request.Order, tournament.Id);
            return Result<FloorballMatchDto>.Success(FloorballMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<FloorballMatchDto>.Failure(ex.Message);
        }
    }

    private async Task<ResolvedTeams> ResolveTeamsAsync(FloorballTournament tournament, FloorballPlayoffMatchInput input)
    {
        HashSet<Guid> tournamentTeamIds = tournament.Groups
            .SelectMany(g => g.Teams)
            .Select(t => t.TeamId)
            .ToHashSet();

        FloorballTeam? home = null;
        FloorballTeam? away = null;
        foreach ((Guid? teamId, bool isHome) in new[] { (input.HomeTeamId, true), (input.AwayTeamId, false) })
        {
            if (!teamId.HasValue)
            {
                continue;
            }
            if (!tournamentTeamIds.Contains(teamId.Value))
            {
                return new ResolvedTeams(null, null, "The team does not play in this tournament.");
            }
            FloorballTeam? team = await _teamRepository.GetByIdAsync(teamId.Value);
            if (team == null)
            {
                return new ResolvedTeams(null, null, $"Team {teamId.Value} was not found.");
            }
            if (isHome)
                home = team;
            else
                away = team;
        }
        return new ResolvedTeams(home, away, null);
    }

    private static string? ValidateBracketPosition(
        FloorballPlayoffMatchInput input,
        IReadOnlyList<FloorballMatch> matches,
        Guid? currentMatchId)
    {
        if (input.Round != FloorballPlayoffRound.PlacementGame
            && matches.Any(m => m.Id != currentMatchId && m.PlayoffRound == input.Round && m.PlayoffMatchOrder == input.Order))
        {
            return $"The tournament already has a {input.Round} match with order {input.Order}.";
        }

        if (input.NextMatchId is Guid nextMatchId)
        {
            if (nextMatchId == currentMatchId)
            {
                return "A match cannot advance into itself.";
            }
            FloorballMatch? next = matches.FirstOrDefault(m => m.Id == nextMatchId);
            if (next == null || next.PlayoffRound == null)
            {
                return "The next match must be a playoff match of the same tournament.";
            }
            if (matches.Any(m => m.Id != currentMatchId
                && m.NextMatchId == nextMatchId
                && m.NextMatchSlot == input.NextMatchSlot))
            {
                return "Another match already advances into that slot.";
            }
        }

        return null;
    }

    private sealed record ResolvedTeams(FloorballTeam? Home, FloorballTeam? Away, string? Error);
}
