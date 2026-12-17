using Domain.Common;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Common;

namespace Domain.Repositories.Hockey;

/// <summary>
/// Repository for hockey teams.
/// </summary>
public interface IHockeyTeamRepository
{
    Task AddAsync(HockeyTeam team);

    Task<HockeyTeam?> GetByIdAsync(Guid id);

    /// <summary>
    /// Gets the teams with the given ids, without rosters. Read-only.
    /// </summary>
    Task<IReadOnlyList<HockeyTeam>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads teams with rosters only (no lines or staff) in one query. Does not track entities.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, HockeyTeam>> GetByIdsWithRosterAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HockeyTeam>> GetAllAsync();

    Task<IReadOnlyList<HockeyTeam>> GetByClubIdAsync(Guid clubId);

    Task<IReadOnlyList<HockeyTeam>> GetByPlayerIdAsync(Guid playerId);

    /// <summary>
    /// Every roster row id (current and past) that belongs to the career player.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetTeamPlayerIdsByPlayerIdAsync(
        Guid playerId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<HockeyTeam>> GetPagedAsync(
        int page,
        int pageSize,
        string searchTerm = "",
        Guid? clubId = null,
        IReadOnlyCollection<TeamCategory>? teamCategories = null,
        Guid? competitionId = null,
        Guid? competitionDivisionId = null,
        Guid? divisionId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountCompetitionRostersAsync(
        IReadOnlyCollection<Guid> teamIds,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Guid>> GetTeamIdsWithOpenRosterAsync(
        IReadOnlyCollection<Guid> teamIds,
        CancellationToken cancellationToken = default);

    Task<bool> HasAnyForClubAsync(Guid clubId, CancellationToken cancellationToken = default);

    Task<bool> HasAnyForDivisionAsync(Guid divisionId, CancellationToken cancellationToken = default);

    Task<int> DeactivateOpenPlayerLicencesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlayerLicenceRow>> GetOpenPlayerLicencesAsync(
        Guid playerId,
        CancellationToken cancellationToken = default);
}
