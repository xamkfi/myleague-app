using Application.Features.Common.CrossCutting.Tournaments;

namespace ApplicationTestProject.Features.Common;

/// <summary>
/// Bracket layout for 2–8 qualifiers: byes for the top seeds, standard seed positions and links.
/// </summary>
public class KnockoutBracketPlannerTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Plan_AnySupportedSize_CreatesOneMatchPerEliminatedTeam(int teams)
    {
        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(teams, hasThirdPlace: false);

        plan.Should().HaveCount(teams - 1);
        plan.Count(m => m.Depth == 0).Should().Be(1);
        plan.Where(m => m.Depth > 0).All(m => m.NextMatchId != null).Should().BeTrue();
        plan.Single(m => m.Depth == 0).NextMatchId.Should().BeNull();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    public void Plan_EverySeedEntersExactlyOnce_AndEverySlotHasASource(int teams)
    {
        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(teams, hasThirdPlace: false);

        List<int> seeds = plan
            .SelectMany(m => new[] { m.HomeSeed, m.AwaySeed })
            .OfType<int>()
            .ToList();
        seeds.Should().BeEquivalentTo(Enumerable.Range(1, teams));

        foreach (KnockoutBracketPlanner.PlannedMatch match in plan)
        {
            bool homeFed = match.HomeSeed.HasValue || plan.Any(f => f.NextMatchId == match.Id && f.NextSlotIsHome == true);
            bool awayFed = match.AwaySeed.HasValue || plan.Any(f => f.NextMatchId == match.Id && f.NextSlotIsHome == false);
            homeFed.Should().BeTrue();
            awayFed.Should().BeTrue();
        }
    }

    [Fact]
    public void Plan_ThreeTeams_TopSeedHasByeToFinal()
    {
        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(3, hasThirdPlace: true);

        KnockoutBracketPlanner.PlannedMatch semi = plan.Single(m => m.Depth == 1);
        KnockoutBracketPlanner.PlannedMatch final = plan.Single(m => m.Depth == 0 && !m.IsThirdPlace);
        semi.HomeSeed.Should().Be(2);
        semi.AwaySeed.Should().Be(3);
        semi.Order.Should().Be(1);
        final.HomeSeed.Should().Be(1);
        semi.NextMatchId.Should().Be(final.Id);
        semi.NextSlotIsHome.Should().BeFalse();
        plan.Should().NotContain(m => m.IsThirdPlace, "with one semifinal its loser is already third");
    }

    [Fact]
    public void Plan_SixTeams_GroupWinnersGetByesIntoSemifinals()
    {
        // Seeds 1-6 are A1, B1, A2, B2, A3, B3 for two groups of three.
        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(6, hasThirdPlace: true);

        List<KnockoutBracketPlanner.PlannedMatch> quarters = plan.Where(m => m.Depth == 2).OrderBy(m => m.Order).ToList();
        quarters.Select(m => (m.Order, m.HomeSeed, m.AwaySeed)).Should().Equal((1, 4, 5), (3, 3, 6));

        List<KnockoutBracketPlanner.PlannedMatch> semis = plan.Where(m => m.Depth == 1).OrderBy(m => m.Order).ToList();
        semis[0].HomeSeed.Should().Be(1);
        semis[1].HomeSeed.Should().Be(2);
        quarters[0].NextMatchId.Should().Be(semis[0].Id);
        quarters[1].NextMatchId.Should().Be(semis[1].Id);

        plan.Should().ContainSingle(m => m.IsThirdPlace);
        plan.Should().HaveCount(6);
    }

    [Fact]
    public void Plan_EightTeams_UsesStandardSeeding()
    {
        IReadOnlyList<KnockoutBracketPlanner.PlannedMatch> plan = KnockoutBracketPlanner.Plan(8, hasThirdPlace: false);

        plan.Where(m => m.Depth == 2)
            .OrderBy(m => m.Order)
            .Select(m => (m.HomeSeed, m.AwaySeed))
            .Should().Equal((1, 8), (4, 5), (2, 7), (3, 6));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void Plan_UnsupportedSize_Throws(int teams)
    {
        Action act = () => KnockoutBracketPlanner.Plan(teams, hasThirdPlace: false);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void BuildSeedList_TwoGroups_InterleavesByRank()
    {
        IReadOnlyList<IReadOnlyList<string>> groups = new List<IReadOnlyList<string>>
        {
            new List<string> { "A1", "A2", "A3" },
            new List<string> { "B1", "B2" }
        };

        IReadOnlyList<string> seeds = KnockoutBracketPlanner.BuildSeedList(groups, teamsAdvancingPerGroup: 3);

        seeds.Should().Equal("A1", "B1", "A2", "B2", "A3");
    }
}
