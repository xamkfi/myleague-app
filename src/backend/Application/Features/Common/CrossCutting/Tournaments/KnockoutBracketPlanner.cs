namespace Application.Features.Common.CrossCutting.Tournaments;

/// <summary>
/// Sport-neutral layout of a single-elimination bracket for 2 to 8 qualifying teams.
///
/// The bracket size is the next power of two (2, 4 or 8). Seeds use the standard positions
/// (1v8, 4v5 | 2v7, 3v6), so the top seeds meet as late as possible. When there are fewer teams
/// than bracket slots, the highest seeds get a bye: they are placed straight into the next round
/// and no match is created for the empty slot. Match orders follow the bracket position, so a
/// round with byes can have gaps (for example quarterfinal orders 1 and 3 only).
/// </summary>
public static class KnockoutBracketPlanner
{
    /// <summary>Smallest supported number of qualifying teams.</summary>
    public const int MinTeams = 2;

    /// <summary>Largest supported number of qualifying teams.</summary>
    public const int MaxTeams = 8;

    /// <summary>
    /// One planned match. <see cref="Depth"/> counts rounds back from the final: 0 = final,
    /// 1 = semifinal, 2 = quarterfinal. Seeds are 1-based positions in the seed list.
    /// </summary>
    public sealed class PlannedMatch
    {
        /// <summary>Id the sport adapter gives the created match.</summary>
        public required Guid Id { get; init; }

        /// <summary>Rounds before the final (0 = final).</summary>
        public required int Depth { get; init; }

        /// <summary>True for the third-place match between the semifinal losers.</summary>
        public bool IsThirdPlace { get; init; }

        /// <summary>Position of the match within its round.</summary>
        public required int Order { get; init; }

        /// <summary>Seed placed in the home slot, or null when the slot waits for a winner.</summary>
        public int? HomeSeed { get; init; }

        /// <summary>Seed placed in the away slot, or null when the slot waits for a winner.</summary>
        public int? AwaySeed { get; init; }

        /// <summary>Match the winner advances to.</summary>
        public Guid? NextMatchId { get; set; }

        /// <summary>True when the winner takes the home slot of <see cref="NextMatchId"/>.</summary>
        public bool? NextSlotIsHome { get; set; }
    }

    /// <summary>
    /// Returns true when <paramref name="teamCount"/> qualifying teams can form a bracket.
    /// </summary>
    public static bool IsSupported(int teamCount) => teamCount >= MinTeams && teamCount <= MaxTeams;

    /// <summary>
    /// Plans the bracket for <paramref name="teamCount"/> seeded teams.
    /// </summary>
    /// <param name="teamCount">Number of qualifying teams (2–8).</param>
    /// <param name="hasThirdPlace">Whether to add a third-place match. It is added only when both semifinals are played.</param>
    /// <returns>Planned matches ordered by round (earliest first) and order.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the team count is not supported.</exception>
    public static IReadOnlyList<PlannedMatch> Plan(int teamCount, bool hasThirdPlace)
    {
        if (!IsSupported(teamCount))
        {
            throw new ArgumentOutOfRangeException(
                nameof(teamCount),
                teamCount,
                $"A playoff bracket needs {MinTeams}–{MaxTeams} teams.");
        }

        int bracketSize = teamCount <= 2 ? 2 : teamCount <= 4 ? 4 : 8;
        int[] positions = bracketSize switch
        {
            2 => new[] { 1, 2 },
            4 => new[] { 1, 4, 2, 3 },
            _ => new[] { 1, 8, 4, 5, 2, 7, 3, 6 }
        };

        // Each slot holds either a seed (bye or first-round team) or the match whose winner fills it.
        List<Source?> slots = positions
            .Select(seed => seed <= teamCount ? new Source(seed, null) : (Source?)null)
            .ToList();

        List<PlannedMatch> result = new List<PlannedMatch>();
        int depth = (int)Math.Log2(bracketSize) - 1;
        List<PlannedMatch?> semifinals = new List<PlannedMatch?>();

        while (slots.Count > 1)
        {
            List<Source?> nextSlots = new List<Source?>();
            for (int pair = 0; pair < slots.Count / 2; pair++)
            {
                Source? home = slots[pair * 2];
                Source? away = slots[(pair * 2) + 1];

                if (home is null || away is null)
                {
                    // Bye: the present side goes straight to the next round.
                    nextSlots.Add(home ?? away);
                    if (depth == 1)
                    {
                        semifinals.Add(null);
                    }
                    continue;
                }

                PlannedMatch match = new PlannedMatch
                {
                    Id = Guid.NewGuid(),
                    Depth = depth,
                    Order = pair,
                    HomeSeed = home.Seed,
                    AwaySeed = away.Seed
                };
                Link(home.Match, match, isHome: true);
                Link(away.Match, match, isHome: false);
                result.Add(match);
                nextSlots.Add(new Source(null, match));
                if (depth == 1)
                {
                    semifinals.Add(match);
                }
            }

            slots = nextSlots;
            depth--;
        }

        if (hasThirdPlace && semifinals.Count == 2 && semifinals.All(m => m != null))
        {
            int finalIndex = result.FindIndex(m => m.Depth == 0);
            result.Insert(finalIndex, new PlannedMatch
            {
                Id = Guid.NewGuid(),
                Depth = 0,
                IsThirdPlace = true,
                Order = 0
            });
        }

        return result;
    }

    /// <summary>
    /// Orders the qualifiers of each group in cross-group seeding order (A1, B1, A2, B2, …), so
    /// group winners get the top seeds and teams from the same group meet as late as possible.
    /// Groups with fewer ranked teams than <paramref name="teamsAdvancingPerGroup"/> contribute
    /// what they have.
    /// </summary>
    /// <typeparam name="TTeam">Team type of the calling sport.</typeparam>
    /// <param name="groupRankings">Ranked teams per group, in group order.</param>
    /// <param name="teamsAdvancingPerGroup">How many teams advance from each group.</param>
    /// <returns>The seed list; seed n is at index n − 1.</returns>
    public static IReadOnlyList<TTeam> BuildSeedList<TTeam>(
        IReadOnlyList<IReadOnlyList<TTeam>> groupRankings,
        int teamsAdvancingPerGroup)
    {
        ArgumentNullException.ThrowIfNull(groupRankings);

        List<TTeam> seeds = new List<TTeam>();
        for (int rank = 0; rank < teamsAdvancingPerGroup; rank++)
        {
            foreach (IReadOnlyList<TTeam> group in groupRankings)
            {
                if (rank < group.Count)
                {
                    seeds.Add(group[rank]);
                }
            }
        }
        return seeds;
    }

    private static void Link(PlannedMatch? feeder, PlannedMatch target, bool isHome)
    {
        if (feeder == null)
        {
            return;
        }
        feeder.NextMatchId = target.Id;
        feeder.NextSlotIsHome = isHome;
    }

    private sealed record Source(int? Seed, PlannedMatch? Match);
}
