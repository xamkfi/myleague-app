using Application.Features.Common.CrossCutting.Tournaments;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Floorball;
using Domain.ValueObjects.Floorball;

namespace Application.Features.Floorball.Tournaments.Services;

/// <summary>
/// Floorball adapter for <see cref="KnockoutBracketPlanner"/>. Seeds are cross-group ordered
/// (A1, B1, A2, B2, …) and placed in standard bracket positions, so 2–8 qualifiers from any
/// number of groups are supported. Missing teams are byes for the top seeds.
/// </summary>
public static class PlayoffBracketBuilder
{
    /// <summary>
    /// Single seed in the seeded list of qualifying teams (group order + standings rank).
    /// </summary>
    public sealed record Seed(int GroupIndex, int SeedWithinGroup, FloorballTeam Team);

    /// <summary>
    /// One match in the planned bracket. The handler turns these into actual <see cref="FloorballMatch"/>
    /// entities and assigns deterministic Guids before persisting them.
    /// </summary>
    public sealed class PlannedMatch
    {
        public required Guid Id { get; init; }
        public required FloorballPlayoffRound Round { get; init; }
        public required int Order { get; init; }
        public FloorballTeam? HomeTeam { get; set; }
        public FloorballTeam? AwayTeam { get; set; }
        public Guid? NextMatchId { get; set; }
        public FloorballPlayoffSlot? NextMatchSlot { get; set; }
    }

    /// <summary>
    /// Builds the playoff matches for a tournament.
    /// </summary>
    /// <param name="seeds">Seeded qualifying teams (cross-group order: A1, B1, A2, B2, ...).</param>
    /// <param name="hasThirdPlaceMatch">Whether the tournament includes a 3rd-place match.</param>
    /// <returns>The list of planned matches across all rounds, earliest round first.</returns>
    public static IReadOnlyList<PlannedMatch> Build(IReadOnlyList<Seed> seeds, bool hasThirdPlaceMatch)
    {
        ArgumentNullException.ThrowIfNull(seeds);
        if (!KnockoutBracketPlanner.IsSupported(seeds.Count))
        {
            throw new ArgumentException(
                $"Unsupported playoff team count {seeds.Count}. Supported sizes are {KnockoutBracketPlanner.MinTeams}–{KnockoutBracketPlanner.MaxTeams}.",
                nameof(seeds));
        }

        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(seeds.Count, hasThirdPlaceMatch);
        return plan.Select(p => new PlannedMatch
        {
            Id = p.Id,
            Round = MapRound(p),
            Order = p.Order,
            HomeTeam = p.HomeSeed.HasValue ? seeds[p.HomeSeed.Value - 1].Team : null,
            AwayTeam = p.AwaySeed.HasValue ? seeds[p.AwaySeed.Value - 1].Team : null,
            NextMatchId = p.NextMatchId,
            NextMatchSlot = p.NextSlotIsHome.HasValue
                ? (p.NextSlotIsHome.Value ? FloorballPlayoffSlot.Home : FloorballPlayoffSlot.Away)
                : null
        }).ToList();
    }

    /// <summary>
    /// Orders the qualifying teams from each group in cross-group seeding order (A1, B1, A2, B2, …).
    /// </summary>
    public static IReadOnlyList<Seed> BuildSeedList(
        IReadOnlyList<IReadOnlyList<FloorballTeam>> groupRankings,
        int teamsAdvancingPerGroup)
    {
        ArgumentNullException.ThrowIfNull(groupRankings);

        List<IReadOnlyList<Seed>> rankedSeeds = groupRankings
            .Select((teams, groupIndex) => (IReadOnlyList<Seed>)teams
                .Select((team, rank) => new Seed(groupIndex, rank, team))
                .ToList())
            .ToList();
        return KnockoutBracketPlanner.BuildSeedList(rankedSeeds, teamsAdvancingPerGroup);
    }

    private static FloorballPlayoffRound MapRound(KnockoutBracketPlanner.PlannedMatch planned)
    {
        if (planned.IsThirdPlace)
        {
            return FloorballPlayoffRound.ThirdPlaceMatch;
        }
        return planned.Depth switch
        {
            0 => FloorballPlayoffRound.Final,
            1 => FloorballPlayoffRound.SemiFinal,
            _ => FloorballPlayoffRound.QuarterFinal
        };
    }
}

/// <summary>
/// Helper used by the bracket generator to scan the existing competition matches and decide whether
/// the playoffs are ready to start (or already started).
/// </summary>
public static class PlayoffBracketReadiness
{
    /// <summary>
    /// Validation outcome for the "Start Playoff Stage" action.
    /// </summary>
    public sealed class Outcome
    {
        public bool IsReady { get; init; }
        public string? Error { get; init; }
        /// <summary>
        /// True when the bracket already exists (re-running the action is a no-op).
        /// </summary>
        public bool BracketAlreadyExists { get; init; }
    }

    /// <summary>
    /// Checks that:
    ///  - HasPlayoffStage is enabled;
    ///  - the qualifiers (TeamsAdvancingPerGroup from each group, capped at the group size) number 2–8;
    ///  - Every group-stage match has been completed (no Scheduled/InProgress/Postponed left);
    ///  - At least <c>TeamsAdvancingPerGroup</c> teams in each group played at least one match.
    /// </summary>
    public static Outcome Evaluate(FloorballTournament tournament, IEnumerable<FloorballMatch> tournamentMatches)
    {
        ArgumentNullException.ThrowIfNull(tournament);
        ArgumentNullException.ThrowIfNull(tournamentMatches);

        FloorballTournamentRules rules = tournament.TournamentRules;
        if (!rules.HasPlayoffStage)
        {
            return new Outcome
            {
                IsReady = false,
                Error = "This tournament does not have a playoff stage enabled."
            };
        }

        int groupCount = tournament.Groups.Count;
        if (groupCount == 0)
        {
            return new Outcome
            {
                IsReady = false,
                Error = "Cannot start playoff stage: tournament has no groups."
            };
        }

        int playoffTeamCount = tournament.Groups.Sum(g => Math.Min(rules.TeamsAdvancingPerGroup, g.Teams.Count));
        if (!KnockoutBracketPlanner.IsSupported(playoffTeamCount))
        {
            return new Outcome
            {
                IsReady = false,
                Error = $"Unsupported playoff size {playoffTeamCount}. " +
                        $"The bracket needs {KnockoutBracketPlanner.MinTeams}–{KnockoutBracketPlanner.MaxTeams} teams " +
                        $"(got {rules.TeamsAdvancingPerGroup} per group from {groupCount} group(s)). " +
                        "Start the playoffs without generating and add the matches by hand instead."
            };
        }

        List<FloorballMatch> matchList = tournamentMatches.ToList();
        bool bracketAlreadyExists = matchList.Any(m => m.IsChampionshipBracketMatch);
        if (bracketAlreadyExists)
        {
            return new Outcome
            {
                IsReady = true,
                BracketAlreadyExists = true
            };
        }

        // Every group-stage match must be completed before the bracket is generated.
        int groupStageMatchCount = matchList.Count(m => m.TournamentGroupId != null);
        if (groupStageMatchCount == 0)
        {
            return new Outcome
            {
                IsReady = false,
                Error = "Cannot start playoff stage: no group-stage matches have been played."
            };
        }

        int unfinished = matchList.Count(m =>
            m.TournamentGroupId != null
            && m.Status != FloorballMatchStatus.Completed
            && m.Status != FloorballMatchStatus.Cancelled);
        if (unfinished > 0)
        {
            return new Outcome
            {
                IsReady = false,
                Error = $"Cannot start playoff stage: {unfinished} group-stage match(es) are still unfinished."
            };
        }

        return new Outcome { IsReady = true };
    }
}
