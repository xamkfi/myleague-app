using Domain.Common;
using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches;
using Domain.Entities.Floorball.Matches.Events;
using Domain.Entities.Floorball.Officials;
using Domain.Entities.Floorball.Statistics;
using Domain.Entities.Floorball.Teams;
using Domain.Enums.Floorball;
using Domain.Repositories.Floorball;
using Microsoft.EntityFrameworkCore;
using MyLeague.Infrastructure.Persistence.Contexts;
using MyLeague.Infrastructure.Persistence.Repositories;

namespace MyLeague.Infrastructure.Persistence.Repositories.Floorball
{
    /// <summary>
    /// Implementation of the floorball match repository
    /// </summary>
    public class FloorballMatchRepository : RepositoryBase<FloorballMatch, FloorballDbContext>, IFloorballMatchRepository
    {
        /// <summary>
        /// Initializes a new instance of the FloorballMatchRepository class
        /// </summary>
        /// <param name="dbContext">The database context</param>
        public FloorballMatchRepository(FloorballDbContext dbContext) : base(dbContext)
        {
        }

        /// <summary>
        /// Gets a floorball match by ID
        /// </summary>
        /// <param name="id">The match ID</param>
        /// <returns>The match if found, null otherwise</returns>
        public override async Task<FloorballMatch?> GetByIdAsync(Guid id)
        {
            return await _entities
                .AsSplitQuery()
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Officials)
                .Include(m => m.PeriodScores)
                .Include(m => m.ActivePlayers)
                .Include(m => m.Events)
                .FirstOrDefaultAsync(m => m.Id == id) ?? throw new KeyNotFoundException($"Match with ID {id} not found.");
        }

        /// <summary>
        /// Marks a match event as added, so it will be inserted into the database
        /// </summary>
        /// <param name="matchEvent"></param>
        public void MarkEventAsAdded(FloorballMatchEvent matchEvent)
        {
            _dbContext.Entry(matchEvent).State = EntityState.Added;
        }

        /// <summary>
        /// Gets all floorball matches
        /// </summary>
        /// <returns>A collection of all floorball matches</returns>
        public override async Task<IEnumerable<FloorballMatch>> GetAllAsync()
        {
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Officials)
                .Include(m => m.PeriodScores)
                .ToListAsync();
        }

        public async Task<FloorballMatch?> GetPreviousWithLineupAsync(
            Guid teamId,
            Guid matchId,
            DateTime before,
            CancellationToken cancellationToken = default)
        {
            return await _entities
                .AsNoTracking()
                .AsSplitQuery()
                .Include(m => m.ActivePlayers)
                .Where(m => m.Id != matchId
                    && m.ScheduledDateTime <= before
                    && m.Status != FloorballMatchStatus.Cancelled
                    && m.ActivePlayers.Any(p => p.TeamId == teamId))
                .OrderByDescending(m => m.ScheduledDateTime)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>
        /// Gets paginated floorball matches with filtering support
        /// </summary>
        /// <param name="page">Page number (1-based)</param>
        /// <param name="pageSize">Number of items per page</param>
        /// <param name="competitionId">Optional competition ID filter</param>
        /// <param name="teamId">Optional team ID filter (home or away)</param>
        /// <param name="startDate">Optional start date filter</param>
        /// <param name="endDate">Optional end date filter</param>
        /// <param name="status">Optional match status filter</param>
        /// <param name="sortOrder">Optional sort order ("asc" or "desc")</param>
        /// <param name="searchQuery">Optional search query to filter by team names (case-insensitive, partial match)</param>
        /// <param name="tournamentGroupId">Optional tournament group ID filter (only matches assigned to this tournament group)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Paginated collection of floorball matches</returns>
        public async Task<PagedResult<FloorballMatch>> GetPagedAsync(
            int page, 
            int pageSize, 
            Guid? competitionId = null,
            Guid? teamId = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            FloorballMatchStatus? status = null,
            string sortOrder = "desc",
            string? searchQuery = null,
            Guid? tournamentGroupId = null,
            FloorballCompetitionType? competitionType = null,
            Domain.Enums.Common.TeamCategory? teamCategory = null,
            bool excludeDraftCompetitions = false,
            bool activeCompetitionsOnly = false,
            IReadOnlyCollection<Guid>? teamIds = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<FloorballMatch> query = ApplyListFilters(
                _entities
                    .AsNoTracking()
                    .AsSplitQuery()
                    .Include(m => m.Competition)
                    .Include(m => m.HomeTeam)
                    .Include(m => m.AwayTeam)
                    .Include(m => m.Officials)
                    .Include(m => m.PeriodScores),
                competitionId,
                teamId,
                startDate,
                endDate,
                status,
                searchQuery,
                tournamentGroupId,
                competitionType,
                teamCategory,
                excludeDraftCompetitions,
                activeCompetitionsOnly);

            if (teamIds is { Count: > 0 })
            {
                List<Guid?> teamFilter = teamIds.Select(id => (Guid?)id).ToList();
                query = query.Where(m => teamFilter.Contains(m.HomeTeamId) || teamFilter.Contains(m.AwayTeamId));
            }

            // Apply ordering by scheduled date
            IOrderedQueryable<FloorballMatch> ordered = sortOrder == "desc"
                ? query.OrderByDescending(m => m.ScheduledDateTime).ThenBy(m => m.Id)
                : query.OrderBy(m => m.ScheduledDateTime).ThenBy(m => m.Id);

            // Get total count before pagination
            int totalCount = await query.CountAsync(cancellationToken);

            // Apply pagination
            List<FloorballMatch> items = await ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return PagedResult.Create(items, totalCount, page, pageSize);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<FloorballMatchStatus, int>> GetStatusCountsAsync(
            Guid? competitionId,
            string? searchQuery,
            FloorballCompetitionType? competitionType,
            bool excludeDraftCompetitions,
            CancellationToken cancellationToken = default)
        {
            IQueryable<FloorballMatch> query = ApplyListFilters(
                _entities.AsNoTracking(),
                competitionId,
                teamId: null,
                startDate: null,
                endDate: null,
                status: null,
                searchQuery,
                tournamentGroupId: null,
                competitionType,
                teamCategory: null,
                excludeDraftCompetitions,
                activeCompetitionsOnly: false);

            return await query
                .GroupBy(m => m.Status)
                .Select(group => new { Status = group.Key, Count = group.Count() })
                .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);
        }

        private static IQueryable<FloorballMatch> ApplyListFilters(
            IQueryable<FloorballMatch> query,
            Guid? competitionId,
            Guid? teamId,
            DateTime? startDate,
            DateTime? endDate,
            FloorballMatchStatus? status,
            string? searchQuery,
            Guid? tournamentGroupId,
            FloorballCompetitionType? competitionType,
            Domain.Enums.Common.TeamCategory? teamCategory,
            bool excludeDraftCompetitions,
            bool activeCompetitionsOnly)
        {
            DateTime? startDateUtc = startDate.HasValue
                ? DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc)
                : null;
            DateTime? endDateUtc = endDate.HasValue
                ? DateTime.SpecifyKind(endDate.Value, DateTimeKind.Utc)
                : null;

            if (competitionId.HasValue)
            {
                query = query.Where(m => m.CompetitionId == competitionId.Value);
            }

            if (teamId.HasValue)
            {
                query = query.Where(m => m.HomeTeamId == teamId.Value || m.AwayTeamId == teamId.Value);
            }

            if (startDateUtc.HasValue)
            {
                query = query.Where(m => m.ScheduledDateTime >= startDateUtc.Value);
            }

            if (endDateUtc.HasValue)
            {
                query = query.Where(m => m.ScheduledDateTime <= endDateUtc.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(m => m.Status == status.Value);
            }

            if (tournamentGroupId.HasValue)
            {
                query = query.Where(m => m.TournamentGroupId == tournamentGroupId.Value);
            }

            if (competitionType.HasValue)
            {
                if (competitionType.Value == FloorballCompetitionType.Tournament)
                {
                    query = query.Where(m => m.Competition is FloorballTournament);
                }
                else
                {
                    query = query.Where(m => m.Competition is FloorballSeason);
                }
            }

            if (teamCategory.HasValue)
            {
                query = query.Where(m => m.Competition.TeamCategory == teamCategory.Value);
            }

            if (excludeDraftCompetitions)
            {
                query = query.Where(match =>
                    (match.Competition is FloorballSeason && (match.Competition.IsActive || match.Competition.IsCompleted || match.Competition.EndDate < DateTime.UtcNow))
                    || (match.Competition is FloorballTournament
                        && ((FloorballTournament)match.Competition).TournamentStatus != FloorballTournamentStatus.Draft));
            }

            if (activeCompetitionsOnly)
            {
                query = query.Where(match => match.Competition.IsActive);
            }

            // Apply search query filter (team names)
            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string searchTerm = searchQuery.Trim().ToLower();
                query = query.Where(m =>
                    (m.HomeTeam != null && m.HomeTeam.Name.ToLower().Contains(searchTerm)) ||
                    (m.AwayTeam != null && m.AwayTeam.Name.ToLower().Contains(searchTerm))
                );
            }

            return query;
        }

        /// <summary>
        /// Gets the total count of floorball matches with filtering
        /// </summary>
        /// <param name="competitionId">Optional competition ID filter</param>
        /// <param name="teamId">Optional team ID filter (home or away)</param>
        /// <param name="startDate">Optional start date filter</param>
        /// <param name="endDate">Optional end date filter</param>
        /// <param name="status">Optional match status filter</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Total count of matching floorball matches</returns>
        public async Task<int> GetCountAsync(
            Guid? competitionId = null,
            Guid? teamId = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            FloorballMatchStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            DateTime? startDateUtc = startDate.HasValue
                ? DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc)
                : null;
            DateTime? endDateUtc = endDate.HasValue
                ? DateTime.SpecifyKind(endDate.Value, DateTimeKind.Utc)
                : null;

            IQueryable<FloorballMatch> query = _entities.AsQueryable();

            // Apply filters
            if (competitionId.HasValue)
            {
                query = query.Where(m => m.CompetitionId == competitionId.Value);
            }

            if (teamId.HasValue)
            {
                query = query.Where(m => m.HomeTeamId == teamId.Value || m.AwayTeamId == teamId.Value);
            }

            if (startDateUtc.HasValue)
            {
                query = query.Where(m => m.ScheduledDateTime >= startDateUtc.Value);
            }

            if (endDateUtc.HasValue)
            {
                query = query.Where(m => m.ScheduledDateTime <= endDateUtc.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(m => m.Status == status.Value);
            }

            return await query.CountAsync(cancellationToken);
        }

        /// <summary>
        /// Gets matches for a specified competition
        /// </summary>
        /// <param name="competitionId">The competition ID</param>
        /// <returns>A collection of matches in the competition</returns>
        public async Task<IEnumerable<FloorballMatch>> GetByCompetitionIdAsync(Guid competitionId)
        {
            return await CompetitionMatchesQuery(competitionId).ToListAsync();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FloorballMatch>> GetByCompetitionIdReadOnlyAsync(
            Guid competitionId,
            CancellationToken cancellationToken = default)
        {
            return await CompetitionMatchesQuery(competitionId)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        private IQueryable<FloorballMatch> CompetitionMatchesQuery(Guid competitionId) =>
            _entities
                .AsSplitQuery()
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Officials)
                .Include(m => m.PeriodScores)
                .Where(m => m.CompetitionId == competitionId);

        /// <summary>
        /// Gets matches assigned to a specific tournament group, optionally filtered by status.
        /// </summary>
        public async Task<IEnumerable<FloorballMatch>> GetByTournamentGroupAsync(
            Guid tournamentGroupId,
            FloorballMatchStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<FloorballMatch> query = _entities
                .AsNoTracking()
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => m.TournamentGroupId == tournamentGroupId);

            if (status.HasValue)
            {
                query = query.Where(m => m.Status == status.Value);
            }

            return await query
                .OrderBy(m => m.ScheduledDateTime)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets matches for a specified team
        /// </summary>
        /// <param name="teamId">The team ID</param>
        /// <returns>A collection of matches involving the team</returns>
        public async Task<IEnumerable<FloorballMatch>> GetByTeamIdAsync(Guid teamId)
        {
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Officials)
                .Include(m => m.PeriodScores)
                .Include(m => m.Events)
                .Where(m => m.HomeTeamId == teamId || m.AwayTeamId == teamId)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<FloorballMatch>> GetRecentCompletedForPlayerAsync(
            Guid playerId,
            IReadOnlyCollection<Guid> teamIds,
            int limit,
            CancellationToken cancellationToken = default)
        {
            if (teamIds.Count == 0 || limit <= 0)
            {
                return Array.Empty<FloorballMatch>();
            }

            List<Guid?> nullableTeamIds = teamIds.Select(id => (Guid?)id).ToList();
            List<Guid> matchIds = await _entities
                .AsNoTracking()
                .Where(m => m.Status == FloorballMatchStatus.Completed)
                .Where(m => nullableTeamIds.Contains(m.HomeTeamId) || nullableTeamIds.Contains(m.AwayTeamId))
                .Where(m => m.ActivePlayers.Any(p => p.PlayerId == playerId)
                    || m.HomeActiveGoalieId == playerId
                    || m.AwayActiveGoalieId == playerId
                    || m.Events.Any(e =>
                        (e is FloorballGoal
                            && (((FloorballGoal)e).ScoringPlayerId == playerId
                                || ((FloorballGoal)e).AssistingPlayerId == playerId
                                || ((FloorballGoal)e).SecondaryAssistingPlayerId == playerId))
                        || (e is FloorballPenalty && ((FloorballPenalty)e).PlayerId == playerId)
                        || (e is FloorballMissedPenalty && ((FloorballMissedPenalty)e).ShooterPlayerId == playerId)
                        || (e is FloorballSave && ((FloorballSave)e).GoalieId == playerId)))
                .OrderByDescending(m => m.ScheduledDateTime)
                .ThenBy(m => m.Id)
                .Select(m => m.Id)
                .Take(limit)
                .ToListAsync(cancellationToken);

            if (matchIds.Count == 0)
            {
                return Array.Empty<FloorballMatch>();
            }

            return await _entities
                .AsNoTracking()
                .AsSplitQuery()
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.PeriodScores)
                .Include(m => m.Events)
                .Where(m => matchIds.Contains(m.Id))
                .OrderByDescending(m => m.ScheduledDateTime)
                .ThenBy(m => m.Id)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets upcoming matches for a specified team
        /// </summary>
        /// <param name="teamId">The team ID</param>
        /// <param name="count">Maximum number of matches to return</param>
        /// <returns>A collection of upcoming matches for the team</returns>
        public async Task<IEnumerable<FloorballMatch>> GetUpcomingByTeamIdAsync(Guid teamId, int count = 5)
        {
            DateTime now = DateTime.UtcNow;
            
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => (m.HomeTeamId == teamId || m.AwayTeamId == teamId) &&
                            m.ScheduledDateTime > now &&
                            m.Status == FloorballMatchStatus.Scheduled)
                .OrderBy(m => m.ScheduledDateTime)
                .Take(count)
                .ToListAsync();
        }

        /// <summary>
        /// Gets past matches for a specified team
        /// </summary>
        /// <param name="teamId">The team ID</param>
        /// <param name="count">Maximum number of matches to return</param>
        /// <returns>A collection of past matches for the team</returns>
        public async Task<IEnumerable<FloorballMatch>> GetPastByTeamIdAsync(Guid teamId, int count = 5)
        {
            DateTime now = DateTime.UtcNow;
            
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => (m.HomeTeamId == teamId || m.AwayTeamId == teamId) &&
                            (m.ScheduledDateTime < now || m.Status == FloorballMatchStatus.Completed))
                .OrderByDescending(m => m.ScheduledDateTime)
                .Take(count)
                .ToListAsync();
        }

        /// <summary>
        /// Gets matches by status
        /// </summary>
        /// <param name="status">The match status</param>
        /// <returns>A collection of matches with the specified status</returns>
        public async Task<IEnumerable<FloorballMatch>> GetByStatusAsync(FloorballMatchStatus status)
        {
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => m.Status == status)
                .ToListAsync();
        }

        /// <summary>
        /// Gets matches requiring officials
        /// </summary>
        /// <returns>A collection of matches needing officials</returns>
        public async Task<IEnumerable<FloorballMatch>> GetMatchesNeedingOfficialsAsync()
        {
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Officials)
                .Where(m => m.Status == FloorballMatchStatus.Scheduled && 
                           (m.Officials == null || !m.Officials.Any() || m.Officials.Count < 2))
                .OrderBy(m => m.ScheduledDateTime)
                .ToListAsync();
        }

        /// <summary>
        /// Gets matches scheduled for a date range
        /// </summary>
        /// <param name="startDate">The start date</param>
        /// <param name="endDate">The end date</param>
        /// <returns>A collection of matches scheduled in the date range</returns>
        public async Task<IEnumerable<FloorballMatch>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            DateTime startUtc = DateTime.SpecifyKind(startDate, DateTimeKind.Utc);
            DateTime endUtc = DateTime.SpecifyKind(endDate, DateTimeKind.Utc);

            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => m.ScheduledDateTime >= startUtc && m.ScheduledDateTime <= endUtc)
                .OrderBy(m => m.ScheduledDateTime)
                .ToListAsync();
        }

        /// <summary>
        /// Gets matches at a specific venue
        /// </summary>
        /// <param name="venue">The venue name</param>
        /// <returns>A collection of matches at the venue</returns>
        public async Task<IEnumerable<FloorballMatch>> GetByVenueAsync(string venue)
        {
            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => m.Venue!.Contains(venue))
                .OrderBy(m => m.ScheduledDateTime)
                .ToListAsync();
        }

        /// <summary>
        /// Adds a new floorball match
        /// </summary>
        /// <param name="match">The match to add</param>
        public override async Task AddAsync(FloorballMatch match)
        {
            await _entities.AddAsync(match);
        }

        /// <summary>
        /// Updates an existing floorball match
        /// </summary>
        /// <param name="match">The match to update</param>
        public override async Task UpdateAsync(FloorballMatch match)
        {
            _dbContext.Entry(match).State = EntityState.Modified;
            // Ensure related PeriodScores modifications are tracked and persisted
            foreach (FloorballPeriodScore periodScore in match.PeriodScores)
            {
                _dbContext.Entry(periodScore).State = EntityState.Modified;
            }

            // Ensure ActivePlayer additions/removals are tracked. Existing rows can stay Unchanged
            // because the entity is immutable; new rows get Added by EF when attached via
            // navigation, deletions are handled by Remove().
            foreach (FloorballMatchActivePlayer activePlayer in match.ActivePlayers)
            {
                Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<FloorballMatchActivePlayer> entry = _dbContext.Entry(activePlayer);
                if (entry.State == EntityState.Detached)
                {
                    entry.State = EntityState.Added;
                }
            }

            await Task.CompletedTask;
        }

        /// <summary>
        /// Deletes a floorball match by ID
        /// </summary>
        /// <param name="id">The ID of the match to delete</param>
        public async Task DeleteAsync(Guid id)
        {
            FloorballMatch? match = await _entities.FindAsync(id);
            if (match != null)
            {
                await DeleteAsync(match);
            }
        }

        public async Task<bool> HasAnyForTeamAsync(Guid teamId, CancellationToken cancellationToken = default)
        {
            return await _entities.AnyAsync(
                m => m.HomeTeamId == teamId || m.AwayTeamId == teamId,
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> HasMatchThatBlocksSeasonDeleteAsync(Guid competitionId, CancellationToken cancellationToken = default)
        {
            return _entities
                .AsNoTracking()
                .AnyAsync(
                    match => match.CompetitionId == competitionId
                        && match.Status != FloorballMatchStatus.Scheduled
                        && match.Status != FloorballMatchStatus.Postponed,
                    cancellationToken);
        }

        public async Task<int> DeleteAllByCompetitionIdAsync(Guid competitionId, CancellationToken cancellationToken = default)
        {
            // Snapshot the match ids once so all the follow-up cleanups operate on the same set,
            // even if something is concurrently inserted (unlikely for a Draft tournament being
            // deleted, but cheap insurance).
            Guid[] matchIds = await _entities
                .AsNoTracking()
                .Where(m => m.CompetitionId == competitionId)
                .Select(m => m.Id)
                .ToArrayAsync(cancellationToken);

            if (matchIds.Length == 0)
            {
                return 0;
            }

            // 1) FloorballMatchTeamStatistics has no DB-level FK to FloorballMatch (the navigation
            //    is Ignored in the EF configuration so EF never creates one). Without this manual
            //    cleanup the rows would be orphaned after we drop the matches.
            await _dbContext.FloorballMatchTeamStatistics
                .Where(s => matchIds.Contains(s.MatchId))
                .ExecuteDeleteAsync(cancellationToken);

            // 2) Match.NextMatchId is a RESTRICT self-reference used by the playoff bracket. Null
            //    it out first so the subsequent bulk DELETE doesn't fail when bracket parents
            //    reference bracket children we're about to remove.
            await _entities
                .Where(m => m.CompetitionId == competitionId && m.NextMatchId != null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(m => m.NextMatchId, _ => (Guid?)null),
                    cancellationToken);

            // 3) Now wipe the matches. The DB cascades to FloorballPeriodScores,
            //    FloorballMatchEvents (and its TPH subtypes Goals/Penalties/Saves), and the
            //    FloorballMatchOfficial join table.
            int deleted = await _entities
                .Where(m => m.CompetitionId == competitionId)
                .ExecuteDeleteAsync(cancellationToken);

            return deleted;
        }

        /// <summary>
        /// Checks if a floorball match exists
        /// </summary>
        /// <param name="id">The match ID</param>
        /// <returns>True if the match exists, false otherwise</returns>
        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _entities.AnyAsync(m => m.Id == id);
        }

        public async Task<IEnumerable<FloorballMatch>> GetTodaysMatchesByTeamAsync(Guid teamId, CancellationToken cancellationToken)
        {
            DateTime today = DateTime.UtcNow.Date;
            DateTime tomorrow = today.AddDays(1);

            return await _entities
                .Include(m => m.Competition)
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m => (m.HomeTeamId == teamId || m.AwayTeamId == teamId) &&
                               m.ScheduledDateTime >= today && m.ScheduledDateTime < tomorrow)
                .OrderBy(m => m.ScheduledDateTime)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Retrieve last 5 completed matches
        /// </summary>
        /// <param name="teamId"></param>
        /// <param name="competitionId"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        public async Task<IEnumerable<FloorballMatch>> GetLastCompletedByTeamAsync(Guid teamId, Guid? competitionId = null, int count = 5)
        {
            return await _entities
                .AsNoTracking()
                .Include(m => m.Competition)
                .Where(m =>
                    (m.HomeTeamId == teamId || m.AwayTeamId == teamId) &&
                    m.Status == FloorballMatchStatus.Completed &&
                    (!competitionId.HasValue || m.CompetitionId == competitionId.Value))
                .OrderByDescending(m => m.ScheduledDateTime)
                .Take(count)
                .ToListAsync();
        }

        /// <summary>
        /// Completed matches in one competition for the given teams, newest first.
        /// </summary>
        public async Task<IEnumerable<FloorballMatch>> GetLastCompletedForTeamsAsync(
            Guid competitionId,
            IEnumerable<Guid> teamIds,
            CancellationToken cancellationToken = default)
        {
            List<Guid> ids = teamIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return Array.Empty<FloorballMatch>();
            }

            return await _entities
                .AsNoTracking()
                .Where(m =>
                    m.CompetitionId == competitionId &&
                    m.Status == FloorballMatchStatus.Completed &&
                    ((m.HomeTeamId.HasValue && ids.Contains(m.HomeTeamId.Value))
                        || (m.AwayTeamId.HasValue && ids.Contains(m.AwayTeamId.Value))))
                .OrderByDescending(m => m.ScheduledDateTime)
                .ToListAsync(cancellationToken);
        }
        /// <inheritdoc />
        public async Task<(IReadOnlyList<Guid> ScorerIds, IReadOnlyList<Guid> AssistIds)> GetCareerCreditsByCompetitionIdAsync(
            Guid competitionId,
            CancellationToken cancellationToken = default)
        {
            List<FloorballGoal> goals = await _entities
                .AsNoTracking()
                .Where(m => m.CompetitionId == competitionId)
                .SelectMany(m => m.Events)
                .OfType<FloorballGoal>()
                .Where(g => g.GoalType != FloorballGoalType.OwnGoal)
                .ToListAsync(cancellationToken);

            List<Guid> scorers = goals.Select(g => g.ScoringPlayerId).OfType<Guid>().ToList();
            List<Guid> assists = goals
                .SelectMany(g => new[] { g.AssistingPlayerId, g.SecondaryAssistingPlayerId })
                .OfType<Guid>()
                .ToList();
            return (scorers, assists);
        }
    }
}
