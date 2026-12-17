using Domain.Common;
using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches;
using Domain.Entities.Hockey.Matches.Events;
using Domain.Enums.Common;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Enums.Hockey.Statistics;
using Domain.Repositories.Hockey;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MyLeague.Infrastructure.Persistence.Contexts;

namespace MyLeague.Infrastructure.Persistence.Repositories.Hockey;

/// <summary>
/// EF Core repository for hockey matches.
/// </summary>
public class HockeyMatchRepository : IHockeyMatchRepository
{
    private readonly HockeyDbContext _dbContext;

    public HockeyMatchRepository(HockeyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(HockeyMatch match)
    {
        await _dbContext.HockeyMatches.AddAsync(match);
    }

    public async Task<HockeyMatch?> GetPreviousWithLineupAsync(
        Guid teamId,
        Guid matchId,
        DateTime before,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.HockeyMatches
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.PlayerSelection!)
                    .ThenInclude(s => s.ActivePlayers)
            .Where(m => m.Id != matchId
                && m.ScheduledStartTime <= before
                && m.Status != HockeyMatchStatus.Cancelled
                && m.MatchTeams.Any(t => t.TeamId == teamId
                    && t.PlayerSelection != null
                    && t.PlayerSelection.ActivePlayers.Any(p => p.IsActive)))
            .OrderByDescending(m => m.ScheduledStartTime)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<HockeyMatch?> GetByIdAsync(Guid id)
    {
        return await BuildDetailQuery().FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetByCompetitionIdAsync(Guid competitionId)
    {
        return await BuildListQuery()
            .Where(m => m.CompetitionId == competitionId)
            .OrderBy(m => m.ScheduledStartTime)
            .ToListAsync();
    }

    public Task<bool> HasMatchThatBlocksSeasonDeleteAsync(Guid competitionId, CancellationToken cancellationToken = default)
    {
        return _dbContext.HockeyMatches
            .AsNoTracking()
            .AnyAsync(
                match => match.CompetitionId == competitionId
                    && match.Status != HockeyMatchStatus.Scheduled
                    && match.Status != HockeyMatchStatus.Postponed,
                cancellationToken);
    }

    public async Task<int> DeleteAllByCompetitionIdAsync(Guid competitionId, CancellationToken cancellationToken = default)
    {
        List<Guid> matchIds = await _dbContext.HockeyMatches
            .AsNoTracking()
            .Where(match => match.CompetitionId == competitionId)
            .Select(match => match.Id)
            .ToListAsync(cancellationToken);

        if (matchIds.Count == 0)
        {
            return 0;
        }

        return await DeleteAllByIdsAsync(matchIds, cancellationToken);
    }

    /// <summary>
    /// Deletes one match with its events, lineups and match statistics. Competition statistics are not
    /// adjusted here; recalculate them afterwards.
    /// </summary>
    public async Task<bool> DeleteMatchAsync(Guid matchId, CancellationToken cancellationToken = default) =>
        await DeleteAllByIdsAsync([matchId], cancellationToken) > 0;

    private Task<int> DeleteAllByIdsAsync(List<Guid> matchIds, CancellationToken cancellationToken)
    {
        // A caller that already has a transaction open (tournament delete) keeps ownership of it.
        if (_dbContext.Database.CurrentTransaction != null)
        {
            return DeleteMatchRowsAsync(matchIds, cancellationToken);
        }

        // The bulk deletes run as separate statements. The transaction keeps a match whole if one of them
        // fails, and retry on failure requires it to run inside the execution strategy.
        IExecutionStrategy strategy = _dbContext.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(
            async token =>
            {
                await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(token);
                int deleted = await DeleteMatchRowsAsync(matchIds, token);
                await transaction.CommitAsync(token);
                return deleted;
            },
            cancellationToken);
    }

    private async Task<int> DeleteMatchRowsAsync(List<Guid> matchIds, CancellationToken cancellationToken)
    {
        // Match statistics restrict the match row. Drop them before the matches.
        await _dbContext.HockeyGoaliePeriodStatistics
            .Where(stat => matchIds.Contains(stat.MatchId))
            .ExecuteDeleteAsync(cancellationToken);
        await _dbContext.HockeyGoalieMatchStatistics
            .Where(stat => matchIds.Contains(stat.MatchId))
            .ExecuteDeleteAsync(cancellationToken);
        await _dbContext.HockeyMatchPlayerStatistics
            .Where(stat => matchIds.Contains(stat.MatchId))
            .ExecuteDeleteAsync(cancellationToken);
        await _dbContext.HockeyMatchTeamStatistics
            .Where(stat => matchIds.Contains(stat.MatchId))
            .ExecuteDeleteAsync(cancellationToken);

        await _dbContext.HockeyMatches
            .Where(match => matchIds.Contains(match.Id) && match.NextMatchId != null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(match => match.NextMatchId, _ => (Guid?)null),
                cancellationToken);
        await _dbContext.HockeyMatches
            .Where(match => match.NextMatchId != null && matchIds.Contains(match.NextMatchId.Value))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(match => match.NextMatchId, _ => (Guid?)null),
                cancellationToken);

        await _dbContext.HockeyStatisticsCache
            .Where(cache => cache.MatchId != null && matchIds.Contains(cache.MatchId.Value))
            .ExecuteDeleteAsync(cancellationToken);

        // Period scores and events restrict the match team, and events the active player. Remove them before those parents.
        await _dbContext.HockeyPeriodScores
            .Where(score => matchIds.Contains(score.MatchId))
            .ExecuteDeleteAsync(cancellationToken);
        await _dbContext.HockeyMatchEvents
            .Where(matchEvent => matchIds.Contains(matchEvent.MatchId))
            .ExecuteDeleteAsync(cancellationToken);

        List<Guid> matchTeamIds = await _dbContext.HockeyMatchTeams
            .Where(matchTeam => matchIds.Contains(matchTeam.MatchId))
            .Select(matchTeam => matchTeam.Id)
            .ToListAsync(cancellationToken);

        if (matchTeamIds.Count > 0)
        {
            List<Guid> onIceStateIds = await _dbContext.HockeyOnIceStates
                .Where(state => matchTeamIds.Contains(state.MatchTeamId))
                .Select(state => state.Id)
                .ToListAsync(cancellationToken);
            if (onIceStateIds.Count > 0)
            {
                await _dbContext.HockeyOnIceChanges
                    .Where(change => onIceStateIds.Contains(change.OnIceStateId))
                    .ExecuteDeleteAsync(cancellationToken);
                await _dbContext.HockeyOnIcePlayers
                    .Where(player => onIceStateIds.Contains(player.OnIceStateId))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            List<Guid> lineIds = await _dbContext.HockeyMatchLines
                .Where(line => matchTeamIds.Contains(line.MatchTeamId))
                .Select(line => line.Id)
                .ToListAsync(cancellationToken);
            if (lineIds.Count > 0)
            {
                await _dbContext.HockeyMatchLinePlayers
                    .Where(player => lineIds.Contains(player.MatchLineId))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            await _dbContext.HockeyMatchTeams
                .Where(matchTeam => matchTeamIds.Contains(matchTeam.Id) && matchTeam.ActiveGoalieMatchPlayerId != null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(matchTeam => matchTeam.ActiveGoalieMatchPlayerId, _ => (Guid?)null),
                    cancellationToken);

            List<Guid> selectionIds = await _dbContext.HockeyMatchPlayerSelections
                .Where(selection => matchTeamIds.Contains(selection.MatchTeamId))
                .Select(selection => selection.Id)
                .ToListAsync(cancellationToken);
            if (selectionIds.Count > 0)
            {
                await _dbContext.HockeyMatchActivePlayers
                    .Where(player => selectionIds.Contains(player.MatchPlayerSelectionId))
                    .ExecuteDeleteAsync(cancellationToken);
                await _dbContext.HockeyMatchPlayerSelections
                    .Where(selection => selectionIds.Contains(selection.Id))
                    .ExecuteDeleteAsync(cancellationToken);
            }

            await _dbContext.HockeyOnIceStates
                .Where(state => matchTeamIds.Contains(state.MatchTeamId))
                .ExecuteDeleteAsync(cancellationToken);
            await _dbContext.HockeyMatchLines
                .Where(line => matchTeamIds.Contains(line.MatchTeamId))
                .ExecuteDeleteAsync(cancellationToken);
            await _dbContext.HockeyMatchTeams
                .Where(matchTeam => matchTeamIds.Contains(matchTeam.Id))
                .ExecuteDeleteAsync(cancellationToken);
        }

        await _dbContext.HockeyMatchOfficials
            .Where(official => matchIds.Contains(official.MatchId))
            .ExecuteDeleteAsync(cancellationToken);

        return await _dbContext.HockeyMatches
            .Where(match => matchIds.Contains(match.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetByTeamIdAsync(Guid teamId)
    {
        return await BuildListQuery()
            .Where(m => m.MatchTeams.Any(t => t.TeamId == teamId))
            .OrderBy(m => m.ScheduledStartTime)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetScheduledForTeamsAsync(
        IReadOnlyCollection<Guid> teamIds,
        DateTime from,
        CancellationToken cancellationToken = default)
    {
        if (teamIds.Count == 0)
            return Array.Empty<HockeyMatch>();

        List<Guid> teamFilter = teamIds.Distinct().ToList();
        DateTime fromUtc = DateTime.SpecifyKind(from, DateTimeKind.Utc);
        return await BuildListQuery()
            .Where(m => m.Status == HockeyMatchStatus.Scheduled && m.ScheduledStartTime >= fromUtc)
            .Where(m => m.MatchTeams.Any(t => teamFilter.Contains(t.TeamId)))
            .OrderBy(m => m.ScheduledStartTime)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetRecentForTeamPlayersAsync(
        IReadOnlyCollection<Guid> teamPlayerIds,
        int limit,
        CancellationToken cancellationToken = default)
    {
        if (teamPlayerIds.Count == 0 || limit <= 0)
            return Array.Empty<HockeyMatch>();

        return await BuildListQuery()
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.PlayerSelection!)
                    .ThenInclude(s => s.ActivePlayers)
            .Where(m => m.MatchTeams.Any(t => t.PlayerSelection != null
                && t.PlayerSelection.ActivePlayers.Any(a => teamPlayerIds.Contains(a.TeamPlayerId))))
            .OrderByDescending(m => m.ScheduledStartTime)
            .ThenBy(m => m.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasAnyForTeamAsync(Guid teamId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.HockeyMatches
            .AnyAsync(m => m.MatchTeams.Any(t => t.TeamId == teamId), cancellationToken);
    }

    public async Task<HockeyMatch?> GetByIdForStatisticsAsync(Guid id)
    {
        return await BuildStatisticsQuery().FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetForStatisticsAsync(
        Guid competitionId,
        HockeyStatisticsScope scope,
        Guid? competitionDivisionId = null,
        Guid? tournamentGroupId = null,
        Guid? playoffSeriesId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<HockeyMatch> query = BuildStatisticsQuery()
            .Where(m => m.CompetitionId == competitionId)
            .Where(m => m.CountsTowardStandings
                || m.CountsTowardTeamStatistics
                || m.CountsTowardPlayerStatistics
                || m.CountsTowardGoalieStatistics);

        query = scope switch
        {
            HockeyStatisticsScope.Competition => query,
            HockeyStatisticsScope.Division => query.Where(m => m.CompetitionDivisionId == competitionDivisionId),
            HockeyStatisticsScope.TournamentGroup => query.Where(m => m.TournamentGroupId == tournamentGroupId),
            HockeyStatisticsScope.PlayoffSeries => query.Where(m => m.PlayoffSeriesId == playoffSeriesId),
            _ => query.Where(_ => false)
        };

        return await query.ToListAsync(cancellationToken);
    }

    public void MarkEventAsAdded(HockeyMatchEvent matchEvent)
    {
        _dbContext.Entry(matchEvent).State = EntityState.Added;
    }

    public void MarkEventAsDeleted(HockeyMatchEvent matchEvent)
    {
        _dbContext.Entry(matchEvent).State = EntityState.Deleted;
    }

    public async Task<IReadOnlyList<HockeyMatch>> GetLiveAsync(
        Guid? competitionId,
        DateTime upcomingUntil,
        DateTime finishedSince,
        CancellationToken cancellationToken = default)
    {
        HockeyMatchStatus[] liveStatuses =
        [
            HockeyMatchStatus.Warmup,
            HockeyMatchStatus.InProgress,
            HockeyMatchStatus.Intermission,
            HockeyMatchStatus.Overtime,
            HockeyMatchStatus.Shootout,
        ];
        DateTime upcomingUntilUtc = DateTime.SpecifyKind(upcomingUntil, DateTimeKind.Utc);
        DateTime finishedSinceUtc = DateTime.SpecifyKind(finishedSince, DateTimeKind.Utc);
        DateTime staleScheduledBefore = finishedSinceUtc.AddHours(-12);

        IQueryable<HockeyMatch> query = _dbContext.HockeyMatches
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.MatchTeams)
            .Include(m => m.Competition);

        if (competitionId is Guid competitionFilter)
        {
            query = query.Where(m => m.CompetitionId == competitionFilter);
        }

        return await query
            .Where(m =>
                liveStatuses.Contains(m.Status)
                || (m.Status == HockeyMatchStatus.Scheduled
                    && m.ScheduledStartTime <= upcomingUntilUtc
                    && m.ScheduledStartTime >= staleScheduledBefore)
                || ((m.Status == HockeyMatchStatus.Finished || m.Status == HockeyMatchStatus.Forfeit)
                    && m.ActualEndTime >= finishedSinceUtc))
            .OrderBy(m => m.ScheduledStartTime)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<HockeyMatch>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? competitionId = null,
        Guid? teamId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        HockeyMatchStatus? status = null,
        string sortOrder = "desc",
        string? searchQuery = null,
        TeamCategory? teamCategory = null,
        bool excludeDraftCompetitions = false,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<HockeyMatchStatus>? statuses = null,
        bool activeSeasonsOnly = false)
    {
        IQueryable<HockeyMatch> query = BuildListQuery();

        if (competitionId is Guid competitionFilter)
        {
            query = query.Where(m => m.CompetitionId == competitionFilter);
        }

        if (activeSeasonsOnly)
        {
            query = query.Where(m =>
                m.Competition is HockeySeason && m.Competition.Status == HockeyCompetitionStatus.Active);
        }

        if (teamId is Guid teamFilter)
        {
            query = query.Where(m => m.MatchTeams.Any(t => t.TeamId == teamFilter));
        }

        if (startDate is DateTime start)
        {
            DateTime startDateUtc = DateTime.SpecifyKind(start, DateTimeKind.Utc);
            query = query.Where(m => m.ScheduledStartTime >= startDateUtc);
        }

        if (endDate is DateTime end)
        {
            DateTime endDateUtc = DateTime.SpecifyKind(end, DateTimeKind.Utc);
            query = query.Where(m => m.ScheduledStartTime <= endDateUtc);
        }

        if (status is HockeyMatchStatus statusFilter)
        {
            query = query.Where(m => m.Status == statusFilter);
        }

        if (statuses is { Count: > 0 })
        {
            List<HockeyMatchStatus> statusFilters = statuses.Distinct().ToList();
            query = query.Where(match => statusFilters.Contains(match.Status));
        }

        if (teamCategory is TeamCategory categoryFilter)
        {
            query = query.Where(m => m.Competition != null && m.Competition.TeamCategory == categoryFilter);
        }

        if (excludeDraftCompetitions)
        {
            query = query.Where(match =>
                match.CompetitionId == null
                || (match.Competition != null && match.Competition.Status != HockeyCompetitionStatus.Draft)
                || (match.Competition is HockeySeason && match.Competition.EndDate < DateTime.UtcNow));
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string loweredSearch = searchQuery.ToLower();
            query = query.Where(m => m.Venue != null && m.Venue.ToLower().Contains(loweredSearch));
        }

        query = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(m => m.ScheduledStartTime).ThenBy(m => m.Id)
            : query.OrderByDescending(m => m.ScheduledStartTime).ThenBy(m => m.Id);

        int totalCount = await query.CountAsync(cancellationToken);
        List<HockeyMatch> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return PagedResult.Create(items, totalCount, page, pageSize);
    }

    private IQueryable<HockeyMatch> BuildListQuery() =>
        _dbContext.HockeyMatches
            .AsNoTracking()
            .AsSplitQuery()
            .Include(m => m.MatchTeams)
            .Include(m => m.Officials)
            .Include(m => m.PeriodScores)
            .Include(m => m.Competition);

    private IQueryable<HockeyMatch> BuildDetailQuery() =>
        _dbContext.HockeyMatches
            .AsSplitQuery()
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.PlayerSelection!)
                    .ThenInclude(s => s.ActivePlayers)
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.Lines)
                    .ThenInclude(l => l.Players)
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.OnIceState!)
                    .ThenInclude(s => s.PlayersOnIce)
            .Include(m => m.Events)
            .Include(m => m.Officials)
            .Include(m => m.PeriodScores)
            .Include(m => m.Competition);

    private IQueryable<HockeyMatch> BuildStatisticsQuery() =>
        _dbContext.HockeyMatches
            .AsSplitQuery()
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.PlayerSelection!)
                    .ThenInclude(s => s.ActivePlayers)
            .Include(m => m.MatchTeams)
                .ThenInclude(t => t.OnIceState!)
                    .ThenInclude(s => s.ChangeLog)
            .Include(m => m.Events);
}
