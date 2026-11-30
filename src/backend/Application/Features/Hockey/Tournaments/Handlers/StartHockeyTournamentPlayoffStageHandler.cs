using Application.Common;
using Application.Features.Common.CrossCutting.Tournaments;
using Application.Features.Hockey.Competitions.Mappings;
using Application.Features.Hockey.Statistics.DTOs;
using Application.Features.Hockey.Statistics.Queries;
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
/// Starts the playoff stage of a hockey tournament. Unless the admin builds the playoffs by hand,
/// the knockout bracket is generated from the group standings with <see cref="KnockoutBracketPlanner"/>:
/// 2–8 qualifiers, seeded across groups (A1, B1, A2, B2, …), byes for the top seeds. Bracket
/// matches do not count towards the standings. Running it again once a bracket exists only
/// changes the stage.
/// </summary>
public class StartHockeyTournamentPlayoffStageHandler : IRequestHandler<StartHockeyTournamentPlayoffStageCommand, Result<HockeyTournamentDto>>
{
    private readonly IHockeyCompetitionRepository _competitionRepository;
    private readonly IHockeyUnitOfWork _unitOfWork;
    private readonly IMediator _mediator;
    private readonly ILogger<StartHockeyTournamentPlayoffStageHandler> _logger;

    public StartHockeyTournamentPlayoffStageHandler(
        IHockeyCompetitionRepository competitionRepository,
        IHockeyUnitOfWork unitOfWork,
        IMediator mediator,
        ILogger<StartHockeyTournamentPlayoffStageHandler> logger)
    {
        _competitionRepository = competitionRepository;
        _unitOfWork = unitOfWork;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<HockeyTournamentDto>> Handle(
        StartHockeyTournamentPlayoffStageCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            HockeyTournament? tournament = await _competitionRepository.GetTournamentByIdAsync(request.TournamentId);
            if (tournament is null)
            {
                return Result<HockeyTournamentDto>.NotFound("HockeyTournament", request.TournamentId);
            }

            bool bracketExists = tournament.Matches.Any(match => match.IsChampionshipBracketMatch);
            if (request.GenerateBracket && !bracketExists)
            {
                string? error = await GenerateBracketAsync(tournament, cancellationToken);
                if (error is not null)
                {
                    return Result<HockeyTournamentDto>.Failure(error);
                }
            }

            if (tournament.CurrentStage == HockeyTournamentStage.GroupStage)
            {
                tournament.AdvanceToPlayoffs();
            }
            else if (!bracketExists && request.GenerateBracket)
            {
                return Result<HockeyTournamentDto>.Failure(
                    $"Cannot start playoffs when current stage is {tournament.CurrentStage}.");
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("StartHockeyTournamentPlayoffStage completed for tournament {TournamentId}", request.TournamentId);
            return Result<HockeyTournamentDto>.Success(HockeyCompetitionMapper.ToTournamentDto(tournament));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Domain rejected StartHockeyTournamentPlayoffStage for tournament {TournamentId}", request.TournamentId);
            return Result<HockeyTournamentDto>.Failure(ex.Message, ex.Flatten());
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid StartHockeyTournamentPlayoffStage for tournament {TournamentId}", request.TournamentId);
            return Result<HockeyTournamentDto>.Failure(ex.Message, ex.Flatten());
        }
    }

    /// <summary>
    /// Creates the bracket matches. Returns an error message when the tournament is not ready.
    /// </summary>
    private async Task<string?> GenerateBracketAsync(HockeyTournament tournament, CancellationToken cancellationToken)
    {
        if (!tournament.TournamentRules.HasPlayoffs)
            return "This tournament does not have playoffs.";
        if (tournament.CurrentStage != HockeyTournamentStage.GroupStage)
            return $"Cannot start playoffs when current stage is {tournament.CurrentStage}.";

        List<HockeyTournamentGroup> groups = tournament.Groups.OrderBy(group => group.SortOrder).ToList();
        if (groups.Count == 0)
            return "Cannot start playoffs: the tournament has no groups.";

        List<HockeyMatch> groupMatches = tournament.Matches.Where(match => match.TournamentGroupId is not null).ToList();
        if (groupMatches.Count == 0)
            return "Cannot start playoffs: no group-stage matches have been played.";
        int unfinished = groupMatches.Count(match =>
            match.Status is not (HockeyMatchStatus.Finished or HockeyMatchStatus.Forfeit or HockeyMatchStatus.Cancelled));
        if (unfinished > 0)
            return $"Cannot start playoffs: {unfinished} group-stage match(es) are still unfinished.";

        int perGroup = tournament.TournamentRules.TeamsAdvancingPerGroup;
        Dictionary<Guid, HockeyCompetitionTeam> competitionTeams = tournament.Teams
            .Where(team => team.IsActive)
            .GroupBy(team => team.TeamId)
            .ToDictionary(group => group.Key, group => group.First());

        List<IReadOnlyList<HockeyCompetitionTeam>> rankings = new();
        foreach (HockeyTournamentGroup group in groups)
        {
            Result<List<HockeyTeamCompetitionStatisticsDto>> standings = await _mediator.Send(
                new GetHockeyTournamentGroupStandingsQuery(tournament.Id, group.Id),
                cancellationToken);
            if (!standings.IsSuccess || standings.Data is null)
                return $"Cannot start playoffs: standings of group '{group.Name}' could not be read.";

            List<HockeyCompetitionTeam> ranked = standings.Data
                .Where(row => competitionTeams.ContainsKey(row.TeamId))
                .Select(row => competitionTeams[row.TeamId])
                .Take(perGroup)
                .ToList();
            rankings.Add(ranked);
        }

        IReadOnlyList<HockeyCompetitionTeam> seeds = KnockoutBracketPlanner.BuildSeedList(rankings, perGroup);
        if (!KnockoutBracketPlanner.IsSupported(seeds.Count))
        {
            return $"Unsupported playoff size {seeds.Count}. The bracket needs {KnockoutBracketPlanner.MinTeams}–{KnockoutBracketPlanner.MaxTeams} teams. " +
                "Start the playoffs without generating and add the matches by hand instead.";
        }

        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan =
            KnockoutBracketPlanner.Plan(seeds.Count, tournament.TournamentRules.HasBronzeGame);

        HockeyCompetitionRules effective = tournament.GetEffectiveRules();
        HockeyMatchRules matchRules = tournament.TournamentRules.MatchRulesOverride ?? effective.MatchRules;
        DateTime baseDate = (tournament.EndDate < DateTime.UtcNow ? DateTime.UtcNow : tournament.EndDate)
            .ToUniversalTime()
            .Date
            .AddDays(1)
            .AddHours(16);

        // Create every match first so the planner's ids can be mapped to the real match ids.
        Dictionary<Guid, HockeyMatch> created = new();
        Dictionary<HockeyPlayoffRound, int> roundCounters = new();
        foreach (KnockoutBracketPlanner.PlannedMatch planned in plan)
        {
            HockeyPlayoffRound round = MapRound(planned);
            int sameRound = roundCounters.TryGetValue(round, out int count) ? count : 0;
            roundCounters[round] = sameRound + 1;
            int dayOffset = round switch
            {
                HockeyPlayoffRound.QuarterFinal => 0,
                HockeyPlayoffRound.SemiFinal => 1,
                _ => 2
            };

            HockeyMatch match = new(
                baseDate.AddDays(dayOffset).AddHours(2d * sameRound),
                HockeyMatchType.TournamentPlayoff,
                matchRules: matchRules,
                competitionId: tournament.Id,
                venue: tournament.Venue,
                countsTowardStandings: false,
                usesLineManagement: effective.RosterRules.LineManagementEnabled);
            created[planned.Id] = match;
        }

        foreach (KnockoutBracketPlanner.PlannedMatch planned in plan)
        {
            HockeyMatch match = created[planned.Id];
            Guid? nextMatchId = planned.NextMatchId is Guid nextPlannedId ? created[nextPlannedId].Id : null;
            HockeyTeamSlot? nextSlot = planned.NextSlotIsHome switch
            {
                true => HockeyTeamSlot.Home,
                false => HockeyTeamSlot.Away,
                null => null
            };
            match.SetPlayoffInfo(MapRound(planned), planned.Order, nextMatchId, nextSlot);

            if (planned.HomeSeed is int homeSeed)
            {
                HockeyCompetitionTeam home = seeds[homeSeed - 1];
                match.AssignPlayoffTeam(HockeyTeamSlot.Home, home.TeamId, home);
            }
            if (planned.AwaySeed is int awaySeed)
            {
                HockeyCompetitionTeam away = seeds[awaySeed - 1];
                match.AssignPlayoffTeam(HockeyTeamSlot.Away, away.TeamId, away);
            }

            tournament.AddMatch(match);
        }

        _logger.LogInformation(
            "Generated {Count} playoff matches for hockey tournament {TournamentId}",
            created.Count,
            tournament.Id);
        return null;
    }

    private static HockeyPlayoffRound MapRound(KnockoutBracketPlanner.PlannedMatch planned)
    {
        if (planned.IsThirdPlace)
            return HockeyPlayoffRound.BronzeGame;

        return planned.Depth switch
        {
            0 => HockeyPlayoffRound.Final,
            1 => HockeyPlayoffRound.SemiFinal,
            _ => HockeyPlayoffRound.QuarterFinal
        };
    }
}
