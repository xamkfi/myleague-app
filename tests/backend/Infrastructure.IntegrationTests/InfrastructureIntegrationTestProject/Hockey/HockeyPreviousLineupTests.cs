using Domain.Entities.Hockey.Matches;
using Domain.Enums.Hockey.Matches;
using InfrastructureIntegrationTestProject.Common;

namespace InfrastructureIntegrationTestProject.Hockey;

/// <summary>
/// Which match the "copy previous lineup" action reads from.
/// </summary>
public class HockeyPreviousLineupTests : HockeyIntegrationTestBase
{
    private static readonly DateTime Evening = new(2026, 12, 17, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetPreviousWithLineupAsync_ReturnsLatestEarlierMatchThatHasALineup()
    {
        Guid teamId = Guid.NewGuid();
        HockeyMatch older = AddMatch(teamId, Evening.AddDays(-7), dressed: true);
        HockeyMatch sameEvening = AddMatch(teamId, Evening.AddHours(-1), dressed: true);
        AddMatch(teamId, Evening.AddMinutes(-10), dressed: false);
        HockeyMatch current = AddMatch(teamId, Evening, dressed: false);
        AddMatch(teamId, Evening.AddDays(1), dressed: true);
        await DbContext.SaveChangesAsync();

        HockeyMatch? result = await MatchRepository.GetPreviousWithLineupAsync(teamId, current.Id, Evening);

        result!.Id.Should().Be(sameEvening.Id);
        result.Id.Should().NotBe(older.Id);
    }

    [Fact]
    public async Task GetPreviousWithLineupAsync_ReturnsNull_WhenTeamHasNoEarlierLineup()
    {
        Guid teamId = Guid.NewGuid();
        AddMatch(Guid.NewGuid(), Evening.AddHours(-1), dressed: true);
        HockeyMatch current = AddMatch(teamId, Evening, dressed: false);
        await DbContext.SaveChangesAsync();

        HockeyMatch? result = await MatchRepository.GetPreviousWithLineupAsync(teamId, current.Id, Evening);

        result.Should().BeNull();
    }

    private HockeyMatch AddMatch(Guid teamId, DateTime start, bool dressed)
    {
        HockeyMatch match = new(start, HockeyMatchType.League);
        DbContext.HockeyMatches.Add(match);
        DbContext.Entry(match).State = Microsoft.EntityFrameworkCore.EntityState.Added;
        // Rows are added directly: only the columns the query filters on matter here.
        HockeyMatchTeam side = (HockeyMatchTeam)Activator.CreateInstance(typeof(HockeyMatchTeam), nonPublic: true)!;
        DbContext.Add(side);
        DbContext.Entry(side).Property(t => t.MatchId).CurrentValue = match.Id;
        DbContext.Entry(side).Property(t => t.TeamId).CurrentValue = teamId;
        if (dressed)
        {
            HockeyMatchPlayerSelection selection = (HockeyMatchPlayerSelection)Activator.CreateInstance(
                typeof(HockeyMatchPlayerSelection), nonPublic: true)!;
            DbContext.Add(selection);
            DbContext.Entry(selection).Property(s => s.MatchTeamId).CurrentValue = side.Id;
            HockeyMatchActivePlayer player = (HockeyMatchActivePlayer)Activator.CreateInstance(
                typeof(HockeyMatchActivePlayer), nonPublic: true)!;
            DbContext.Add(player);
            DbContext.Entry(player).Property(p => p.MatchPlayerSelectionId).CurrentValue = selection.Id;
            DbContext.Entry(player).Property(p => p.TeamPlayerId).CurrentValue = Guid.NewGuid();
            DbContext.Entry(player).Property(p => p.IsActive).CurrentValue = true;
        }

        return match;
    }
}
