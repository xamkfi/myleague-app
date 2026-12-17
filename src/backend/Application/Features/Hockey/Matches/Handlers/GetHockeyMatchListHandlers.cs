using Domain.Repositories.Common;
using Domain.Entities.Hockey.Teams;
using Domain.Entities.Common;
using Application.Common;
using Application.Features.Hockey.Matches.DTOs;
using Application.Features.Hockey.Matches.Mappings;
using Application.Features.Hockey.Matches.Queries;
using Application.Services.Common;
using Domain.Common;
using Domain.Entities.Hockey.Matches;
using Domain.Repositories.Hockey;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Features.Hockey.Matches.Handlers;

/// <summary>
/// Handles listing matches for a competition.
/// </summary>
public class GetHockeyMatchesByCompetitionHandler
    : IRequestHandler<GetHockeyMatchesByCompetitionQuery, Result<IEnumerable<HockeyMatchDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly ILogger<GetHockeyMatchesByCompetitionHandler> _logger;

    public GetHockeyMatchesByCompetitionHandler(
        IHockeyMatchRepository matchRepository,
        ILogger<GetHockeyMatchesByCompetitionHandler> logger)
    {
        _matchRepository = matchRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<HockeyMatchDto>>> Handle(
        GetHockeyMatchesByCompetitionQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<HockeyMatch> matches =
                await _matchRepository.GetByCompetitionIdAsync(request.CompetitionId);
            IEnumerable<HockeyMatch> visibleMatches = request.IncludeDrafts
                ? matches
                : matches.Where(match => match.Competition is null || PublicCompetitionVisibility.IsPublic(match.Competition));
            return Result<IEnumerable<HockeyMatchDto>>.Success(
                visibleMatches.Select(HockeyMatchMapper.ToDto).ToList());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(
                ex,
                "Failed GetHockeyMatchesByCompetition for {CompetitionId}",
                request.CompetitionId);
            return Result<IEnumerable<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles listing matches for a career team.
/// </summary>
public class GetHockeyMatchesByTeamHandler
    : IRequestHandler<GetHockeyMatchesByTeamQuery, Result<IEnumerable<HockeyMatchDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly ILogger<GetHockeyMatchesByTeamHandler> _logger;

    public GetHockeyMatchesByTeamHandler(
        IHockeyMatchRepository matchRepository,
        ILogger<GetHockeyMatchesByTeamHandler> logger)
    {
        _matchRepository = matchRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<HockeyMatchDto>>> Handle(
        GetHockeyMatchesByTeamQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<HockeyMatch> matches =
                await _matchRepository.GetByTeamIdAsync(request.TeamId);
            IEnumerable<HockeyMatch> visibleMatches = matches.Where(match =>
                match.Competition is null || PublicCompetitionVisibility.IsPublic(match.Competition));
            return Result<IEnumerable<HockeyMatchDto>>.Success(
                visibleMatches.Select(HockeyMatchMapper.ToDto).ToList());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed GetHockeyMatchesByTeam for {TeamId}", request.TeamId);
            return Result<IEnumerable<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles loading upcoming scheduled matches for several teams in one query.
/// </summary>
public class GetHockeyUpcomingMatchesForTeamsHandler
    : IRequestHandler<GetHockeyUpcomingMatchesForTeamsQuery, Result<IEnumerable<HockeyMatchDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly ILogger<GetHockeyUpcomingMatchesForTeamsHandler> _logger;

    public GetHockeyUpcomingMatchesForTeamsHandler(
        IHockeyMatchRepository matchRepository,
        ILogger<GetHockeyUpcomingMatchesForTeamsHandler> logger)
    {
        _matchRepository = matchRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<HockeyMatchDto>>> Handle(
        GetHockeyUpcomingMatchesForTeamsQuery request,
        CancellationToken cancellationToken)
    {
        List<Guid> teamIds = request.TeamIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (teamIds.Count == 0)
        {
            return Result<IEnumerable<HockeyMatchDto>>.Success(Array.Empty<HockeyMatchDto>());
        }

        try
        {
            IReadOnlyList<HockeyMatch> matches =
                await _matchRepository.GetScheduledForTeamsAsync(teamIds, request.From, cancellationToken);
            IEnumerable<HockeyMatch> visibleMatches = matches.Where(match =>
                match.Competition is null || PublicCompetitionVisibility.IsPublic(match.Competition));
            return Result<IEnumerable<HockeyMatchDto>>.Success(
                visibleMatches.Select(HockeyMatchMapper.ToDto).ToList());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed GetHockeyUpcomingMatchesForTeams for {TeamCount} teams", teamIds.Count);
            return Result<IEnumerable<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles listing the latest matches a career player was dressed for.
/// </summary>
public class GetHockeyPlayerRecentMatchesHandler
    : IRequestHandler<GetHockeyPlayerRecentMatchesQuery, Result<IEnumerable<HockeyMatchDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyTeamRepository _teamRepository;
    private readonly ILogger<GetHockeyPlayerRecentMatchesHandler> _logger;

    public GetHockeyPlayerRecentMatchesHandler(
        IHockeyMatchRepository matchRepository,
        IHockeyTeamRepository teamRepository,
        ILogger<GetHockeyPlayerRecentMatchesHandler> logger)
    {
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<HockeyMatchDto>>> Handle(
        GetHockeyPlayerRecentMatchesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<Guid> teamPlayerIds =
                await _teamRepository.GetTeamPlayerIdsByPlayerIdAsync(request.PlayerId, cancellationToken);
            IReadOnlyList<HockeyMatch> matches = await _matchRepository.GetRecentForTeamPlayersAsync(
                teamPlayerIds,
                request.Limit,
                cancellationToken);
            IEnumerable<HockeyMatch> visibleMatches = matches.Where(match =>
                match.Competition is null || PublicCompetitionVisibility.IsPublic(match.Competition));
            return Result<IEnumerable<HockeyMatchDto>>.Success(
                visibleMatches.Select(HockeyMatchMapper.ToDto).ToList());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed GetHockeyPlayerRecentMatches for {PlayerId}", request.PlayerId);
            return Result<IEnumerable<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles <see cref="GetHockeyLiveMatchesQuery"/> with a slim projection for polling.
/// </summary>
public class GetHockeyLiveMatchesHandler
    : IRequestHandler<GetHockeyLiveMatchesQuery, Result<IEnumerable<HockeyLiveMatchDto>>>
{
    private static readonly TimeSpan UpcomingWindow = TimeSpan.FromHours(2);
    private static readonly TimeSpan RecentlyFinishedWindow = TimeSpan.FromMinutes(10);

    private readonly IHockeyMatchRepository _matchRepository;
    private readonly ILogger<GetHockeyLiveMatchesHandler> _logger;

    public GetHockeyLiveMatchesHandler(
        IHockeyMatchRepository matchRepository,
        ILogger<GetHockeyLiveMatchesHandler> logger)
    {
        _matchRepository = matchRepository;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<HockeyLiveMatchDto>>> Handle(
        GetHockeyLiveMatchesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            DateTime now = DateTime.UtcNow;
            IReadOnlyList<HockeyMatch> matches = await _matchRepository.GetLiveAsync(
                request.CompetitionId,
                now.Add(UpcomingWindow),
                now.Subtract(RecentlyFinishedWindow),
                cancellationToken);
            IEnumerable<HockeyMatch> visibleMatches = request.IncludeDrafts
                ? matches
                : matches.Where(match =>
                    match.Competition is null || PublicCompetitionVisibility.IsPublic(match.Competition));
            return Result<IEnumerable<HockeyLiveMatchDto>>.Success(
                visibleMatches.Select(HockeyMatchMapper.ToLiveDto).ToList());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed GetHockeyLiveMatches for {CompetitionId}", request.CompetitionId);
            return Result<IEnumerable<HockeyLiveMatchDto>>.Failure(
                "An error occurred while retrieving live hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles paginated hockey match listing without event or on-ice graphs.
/// </summary>
public class GetPagedHockeyMatchesHandler
    : IRequestHandler<GetPagedHockeyMatchesQuery, Result<PagedResult<HockeyMatchDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IPaginationService _paginationService;
    private readonly ILogger<GetPagedHockeyMatchesHandler> _logger;

    public GetPagedHockeyMatchesHandler(
        IHockeyMatchRepository matchRepository,
        IPaginationService paginationService,
        ILogger<GetPagedHockeyMatchesHandler> logger)
    {
        _matchRepository = matchRepository;
        _paginationService = paginationService;
        _logger = logger;
    }

    public async Task<Result<PagedResult<HockeyMatchDto>>> Handle(
        GetPagedHockeyMatchesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            int pageSize = _paginationService.ResolvePageSize(
                GetPagedHockeyMatchesQuery.ResourceKey,
                request.PageSize);

            PagedResult<HockeyMatch> pagedMatches = await _matchRepository.GetPagedAsync(
                request.Page,
                pageSize,
                request.CompetitionId,
                request.TeamId,
                request.StartDate,
                request.EndDate,
                request.Status,
                request.SortOrder,
                request.SearchQuery,
                teamCategory: null,
                excludeDraftCompetitions: !request.IncludeDrafts,
                cancellationToken: cancellationToken);

            IReadOnlyList<HockeyMatchDto> items = pagedMatches.Items.Select(HockeyMatchMapper.ToDto).ToList();
            return Result<PagedResult<HockeyMatchDto>>.Success(
                PagedResult.Create(items, pagedMatches.TotalCount, pagedMatches.Page, pagedMatches.PageSize));
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Paged hockey match retrieval was cancelled");
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid paged hockey match query");
            return Result<PagedResult<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to get paged hockey matches");
            return Result<PagedResult<HockeyMatchDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}

/// <summary>
/// Handles the public hockey match list used by the event calendar.
/// </summary>
public class GetHockeyMatchesHandler
    : IRequestHandler<GetHockeyMatchesQuery, Result<PagedResult<HockeyMatchListDto>>>
{
    private readonly IHockeyMatchRepository _matchRepository;
    private readonly IHockeyTeamRepository _teamRepository;
    private readonly IClubRepository _clubRepository;
    private readonly IPaginationService _paginationService;
    private readonly ILogger<GetHockeyMatchesHandler> _logger;

    public GetHockeyMatchesHandler(
        IHockeyMatchRepository matchRepository,
        IHockeyTeamRepository teamRepository,
        IClubRepository clubRepository,
        IPaginationService paginationService,
        ILogger<GetHockeyMatchesHandler> logger)
    {
        _matchRepository = matchRepository;
        _teamRepository = teamRepository;
        _clubRepository = clubRepository;
        _paginationService = paginationService;
        _logger = logger;
    }

    public async Task<Result<PagedResult<HockeyMatchListDto>>> Handle(
        GetHockeyMatchesQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            int pageSize = _paginationService.ResolvePageSize(
                GetHockeyMatchesQuery.ResourceKey,
                request.PageSize);

            PagedResult<HockeyMatch> pagedMatches = await _matchRepository.GetPagedAsync(
                request.Page,
                pageSize,
                request.CompetitionId,
                teamId: null,
                request.StartDate,
                request.EndDate,
                status: null,
                request.SortOrder,
                searchQuery: null,
                request.TeamCategory,
                excludeDraftCompetitions: !request.IncludeDrafts,
                cancellationToken: cancellationToken,
                statuses: request.Statuses,
                activeSeasonsOnly: request.ActiveSeasonsOnly);

            IReadOnlyList<Guid> teamIds = pagedMatches.Items
                .SelectMany(match => match.MatchTeams.Select(team => team.TeamId))
                .Distinct()
                .ToList();

            IReadOnlyList<HockeyTeam> teams = teamIds.Count == 0
                ? []
                : await _teamRepository.GetByIdsAsync(teamIds, cancellationToken);
            Dictionary<Guid, Club> clubs = teams.Count == 0
                ? new Dictionary<Guid, Club>()
                : await _clubRepository.GetByIdsAsync(teams.Select(team => team.ClubId).Distinct(), cancellationToken);

            Dictionary<Guid, string> teamNames = teams.ToDictionary(team => team.Id, team => team.Name);
            Dictionary<Guid, string> teamLogos = new();
            foreach (HockeyTeam team in teams)
            {
                string? logo = PublicLogoUrl.OmitPlaceholder(
                    team.GetEffectiveLogoUrl(clubs.GetValueOrDefault(team.ClubId)?.LogoUrl))?.ToString();
                if (logo is not null)
                {
                    teamLogos[team.Id] = logo;
                }
            }

            IReadOnlyList<HockeyMatchListDto> items =
                HockeyMatchListMapper.ToDtos(pagedMatches.Items, teamNames, teamLogos);

            return Result<PagedResult<HockeyMatchListDto>>.Success(
                PagedResult.Create(items, pagedMatches.TotalCount, pagedMatches.Page, pagedMatches.PageSize));
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Public hockey match retrieval was cancelled");
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid public hockey match query");
            return Result<PagedResult<HockeyMatchListDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to get public hockey matches");
            return Result<PagedResult<HockeyMatchListDto>>.Failure(
                "An error occurred while retrieving hockey matches.",
                ex.Flatten());
        }
    }
}
