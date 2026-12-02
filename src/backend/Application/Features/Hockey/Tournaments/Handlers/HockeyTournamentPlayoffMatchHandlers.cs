using Application.Common;
using Application.Features.Hockey.Competitions.Mappings;
using Application.Features.Hockey.Matches.DTOs;
using Application.Features.Hockey.Matches.Handlers;
using Application.Features.Hockey.Matches.Mappings;
using Application.Features.Hockey.Tournaments.Commands;
using Application.Features.Hockey.Tournaments.DTOs;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Repositories.Hockey;
using Domain.ValueObjects.Hockey.Rules;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Hockey.Tournaments.Handlers;

/// <summary>
/// Handler for <see cref="SetHockeyTournamentStartRequirementsCommand"/>.
/// </summary>
public class SetHockeyTournamentStartRequirementsHandler : IRequestHandler<SetHockeyTournamentStartRequirementsCommand, Result<HockeyTournamentDto>>
{
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly ILogger<SetHockeyTournamentStartRequirementsHandler> _logger;

    public SetHockeyTournamentStartRequirementsHandler(
        IHockeyCompetitionRepository competitionRepository,
        IHockeyUnitOfWork unitOfWork,
        ILogger<SetHockeyTournamentStartRequirementsHandler> logger)
    {
        _competitionRepository = competitionRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<HockeyTournamentDto>> Handle(SetHockeyTournamentStartRequirementsCommand request, CancellationToken cancellationToken)
    {
        HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
        if (tournament is null)
        {
            return Result<HockeyTournamentDto>.NotFound("HockeyTournament", request.TournamentId);
        }

        try
        {
            tournament.SetMatchStartRequirements(request.RequireOfficials, request.RequireLineup);
        }
        catch (InvalidOperationException ex)
        {
            return Result<HockeyTournamentDto>.Failure(ex.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Set match start requirements for hockey tournament {TournamentId}: officials={RequireOfficials}, lineup={RequireLineup}",
            tournament.Id, request.RequireOfficials, request.RequireLineup);
        return Result<HockeyTournamentDto>.Success(HockeyCompetitionMapper.ToTournamentDto(tournament));
    }
}

/// <summary>
/// Creates and updates playoff and placement matches that an admin enters by hand, for formats
/// the bracket generator does not cover. These matches do not count towards the standings.
/// </summary>
public class HockeyTournamentPlayoffMatchHandler :
    IRequestHandler<CreateHockeyTournamentPlayoffMatchCommand, Result<HockeyMatchDto>>,
    IRequestHandler<UpdateHockeyTournamentPlayoffMatchCommand, Result<HockeyMatchDto>>,
    IRequestHandler<ConvertHockeyMatchToPlayoffMatchCommand, Result<HockeyMatchDto>>
{
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;
    private readonly ILogger<HockeyTournamentPlayoffMatchHandler> _logger;

    public HockeyTournamentPlayoffMatchHandler(
        IHockeyCompetitionRepository competitionRepository,
        IHockeyUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<HockeyTournamentPlayoffMatchHandler> logger)
    {
        _competitionRepository = competitionRepository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<HockeyMatchDto>> Handle(CreateHockeyTournamentPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
        if (tournament is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyTournament", request.TournamentId);
        }

        HockeyPlayoffMatchInput input = request.Match;
        try
        {
            tournament.EnsureCanAddPlayoffMatch();
            string? error = ValidateTeams(tournament, input) ?? ValidateBracketPosition(tournament, input, currentMatchId: null);
            if (error is not null)
            {
                return Result<HockeyMatchDto>.Failure(error);
            }

            HockeyCompetitionRules effective = tournament.GetEffectiveRules();
            HockeyMatch match = new(
                DateTimeUtc.Normalize(input.ScheduledDateTime),
                HockeyMatchType.TournamentPlayoff,
                matchRules: tournament.TournamentRules.MatchRulesOverride ?? effective.MatchRules,
                competitionId: tournament.Id,
                venue: string.IsNullOrWhiteSpace(input.Venue) ? tournament.Venue : input.Venue.Trim(),
                countsTowardStandings: false,
                usesLineManagement: effective.RosterRules.LineManagementEnabled);
            match.SetPlayoffInfo(input.Round, input.Order, input.NextMatchId, input.NextMatchSlot, input.PlacementPosition, input.Label);
            AssignTeams(tournament, match, input);
            tournament.AddMatch(match);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Added playoff match {MatchId} ({Round} #{Order}) to hockey tournament {TournamentId}",
                match.Id, input.Round, input.Order, tournament.Id);
            return Result<HockeyMatchDto>.Success(HockeyMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
    }

    public async Task<Result<HockeyMatchDto>> Handle(UpdateHockeyTournamentPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
        if (tournament is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyTournament", request.TournamentId);
        }

        HockeyMatch? match = tournament.Matches.FirstOrDefault(item => item.Id == request.MatchId);
        if (match is null || match.PlayoffRound is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyMatch", request.MatchId);
        }
        if (match.Status is not (HockeyMatchStatus.Scheduled or HockeyMatchStatus.Warmup))
        {
            return Result<HockeyMatchDto>.Failure("Only a playoff match that has not started can be changed.");
        }

        HockeyPlayoffMatchInput input = request.Match;
        try
        {
            string? error = ValidateTeams(tournament, input) ?? ValidateBracketPosition(tournament, input, match.Id);
            if (error is not null)
            {
                return Result<HockeyMatchDto>.Failure(error);
            }

            match.UpdateScheduledStartTime(DateTimeUtc.Normalize(input.ScheduledDateTime));
            match.UpdateVenue(string.IsNullOrWhiteSpace(input.Venue) ? tournament.Venue : input.Venue.Trim());
            match.SetPlayoffInfo(input.Round, input.Order, input.NextMatchId, input.NextMatchSlot, input.PlacementPosition, input.Label);
            AssignTeams(tournament, match, input);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Updated playoff match {MatchId} in hockey tournament {TournamentId}", match.Id, tournament.Id);
            return Result<HockeyMatchDto>.Success(HockeyMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
    }

    public async Task<Result<HockeyMatchDto>> Handle(ConvertHockeyMatchToPlayoffMatchCommand request, CancellationToken cancellationToken)
    {
        HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
        if (tournament is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyTournament", request.TournamentId);
        }

        HockeyMatch? match = tournament.Matches.FirstOrDefault(item => item.Id == request.MatchId);
        if (match is null)
        {
            return Result<HockeyMatchDto>.NotFound("HockeyMatch", request.MatchId);
        }

        try
        {
            tournament.EnsureCanAddPlayoffMatch();
            if (request.Round != HockeyPlayoffRound.PlacementGame
                && tournament.Matches.Any(m => m.Id != match.Id && m.PlayoffRound == request.Round && m.PlayoffMatchOrder == request.Order))
            {
                return Result<HockeyMatchDto>.Failure($"The tournament already has a {request.Round} match with order {request.Order}.");
            }

            // The statistics of the group the match leaves must be recalculated, so keep its
            // scopes from before the change.
            HockeyMatchDto before = HockeyMatchMapper.ToDto(match);
            match.ConvertToPlayoffMatch(request.Round, request.Order, request.PlacementPosition, request.Label);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await HockeyMatchHandlerSupport.RecalculateCompetitionStatisticsAsync(_mediator, _logger, before, cancellationToken);
            _logger.LogInformation(
                "Converted group match {MatchId} to {Round} #{Order} in hockey tournament {TournamentId}",
                match.Id, request.Round, request.Order, tournament.Id);
            return Result<HockeyMatchDto>.Success(HockeyMatchMapper.ToDto(match));
        }
        catch (InvalidOperationException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return Result<HockeyMatchDto>.Failure(ex.Message);
        }
    }

    private static string? ValidateTeams(HockeyTournament tournament, HockeyPlayoffMatchInput input)
    {
        foreach (Guid? teamId in new[] { input.HomeTeamId, input.AwayTeamId })
        {
            if (teamId is Guid id && FindCompetitionTeam(tournament, id) is null)
            {
                return "The team does not play in this tournament.";
            }
        }
        return null;
    }

    /// <summary>
    /// Places the given teams. A slot left empty keeps its current team, because a hockey match
    /// side cannot be cleared once it is set.
    /// </summary>
    private static void AssignTeams(HockeyTournament tournament, HockeyMatch match, HockeyPlayoffMatchInput input)
    {
        // Moving the current away team to home needs the away side changed first.
        bool awayFirst = input.HomeTeamId is Guid newHome && newHome == match.AwayTeamId;
        (HockeyTeamSlot Slot, Guid? TeamId)[] order = awayFirst
            ? new[] { (HockeyTeamSlot.Away, input.AwayTeamId), (HockeyTeamSlot.Home, input.HomeTeamId) }
            : new[] { (HockeyTeamSlot.Home, input.HomeTeamId), (HockeyTeamSlot.Away, input.AwayTeamId) };

        foreach ((HockeyTeamSlot slot, Guid? teamId) in order)
        {
            if (teamId is Guid id)
            {
                HockeyCompetitionTeam competitionTeam = FindCompetitionTeam(tournament, id)!;
                match.AssignPlayoffTeam(slot, id, competitionTeam);
            }
        }
    }

    private static HockeyCompetitionTeam? FindCompetitionTeam(HockeyTournament tournament, Guid teamId) =>
        tournament.Teams.FirstOrDefault(team => team.TeamId == teamId && team.IsActive);

    private static string? ValidateBracketPosition(HockeyTournament tournament, HockeyPlayoffMatchInput input, Guid? currentMatchId)
    {
        List<HockeyMatch> matches = tournament.Matches.ToList();
        if (input.Round != HockeyPlayoffRound.PlacementGame
            && matches.Any(m => m.Id != currentMatchId
                && m.PlayoffSeriesId is null
                && m.PlayoffRound == input.Round
                && m.PlayoffMatchOrder == input.Order))
        {
            return $"The tournament already has a {input.Round} match with order {input.Order}.";
        }

        if (input.NextMatchId is Guid nextId)
        {
            if (nextId == currentMatchId)
            {
                return "A match cannot advance into itself.";
            }
            HockeyMatch? next = matches.FirstOrDefault(m => m.Id == nextId);
            if (next is null || next.PlayoffRound is null)
            {
                return "The next match must be a playoff match of the same tournament.";
            }
            if (matches.Any(m => m.Id != currentMatchId && m.NextMatchId == nextId && m.NextMatchSlot == input.NextMatchSlot))
            {
                return "Another match already advances into that slot.";
            }
        }

        return null;
    }
}
