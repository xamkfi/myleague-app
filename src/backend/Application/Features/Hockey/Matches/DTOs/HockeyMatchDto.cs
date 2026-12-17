using Application.Features.Common.Shared.DTOs;

namespace Application.Features.Hockey.Matches.DTOs;

/// <summary>
/// Summary DTO for a hockey match. <c>RefereeDetails</c> (Id = official ID) and <c>Scorekeepers</c>
/// (Id = person ID) carry display names, which are empty unless the handler resolved them.
/// <c>IsResultOnly</c> is true when only the final score was entered. <c>RequiresOfficialsToStart</c>
/// and <c>RequiresLineupToStart</c> tell the admin UI what the match needs before it can start.
/// </summary>
public record HockeyMatchDto(
    Guid Id,
    Guid? CompetitionId,
    Guid? CompetitionDivisionId,
    Guid? TournamentGroupId,
    Guid? PlayoffSeriesId,
    string? PlayoffRound,
    int? PlayoffMatchOrder,
    Guid? NextMatchId,
    string? NextMatchSlot,
    DateTime ScheduledStartTime,
    DateTime? ActualStartTime,
    DateTime? ActualEndTime,
    string? Venue,
    string MatchType,
    string Status,
    string? ResultType,
    int CurrentPeriodNumber,
    bool WentToOvertime,
    bool WentToShootout,
    Guid? HomeTeamId,
    Guid? AwayTeamId,
    int HomeScore,
    int AwayScore,
    IReadOnlyCollection<HockeyMatchTeamDto> MatchTeams,
    IReadOnlyCollection<HockeyMatchEventDto> Events,
    IReadOnlyCollection<HockeyMatchOfficialDto> Officials,
    IReadOnlyCollection<HockeyPeriodScoreDto> PeriodScores,
    IReadOnlyCollection<MatchPersonDto>? RefereeDetails = null,
    IReadOnlyCollection<MatchPersonDto>? Scorekeepers = null,
    int? PlacementPosition = null,
    string? PlayoffLabel = null,
    bool IsResultOnly = false,
    bool RequiresOfficialsToStart = true,
    bool RequiresLineupToStart = true);

/// <summary>
/// One side of a hockey match (home/away).
/// </summary>
public record HockeyMatchTeamDto(
    Guid Id,
    Guid MatchId,
    Guid TeamId,
    Guid? CompetitionTeamId,
    string TeamSlot,
    int Goals,
    bool IsConfirmedRoster,
    bool TracksOnIcePlayers,
    Guid? ActiveGoalieMatchPlayerId,
    IReadOnlyCollection<HockeyMatchActivePlayerDto> ActivePlayers,
    IReadOnlyCollection<HockeyMatchLineDto> Lines,
    HockeyOnIceStateDto? OnIceState);

/// <summary>
/// Dressed player on a match roster.
/// </summary>
public record HockeyMatchActivePlayerDto(
    Guid Id,
    Guid TeamPlayerId,
    int? JerseyNumber,
    string Position,
    bool IsActive,
    bool IsStartingPlayer,
    bool IsGoalie);

/// <summary>
/// Summary of a match event.
/// </summary>
public record HockeyMatchEventDto(
    Guid Id,
    string EventType,
    int PeriodNumber,
    int GameTimeSeconds,
    Guid? MatchTeamId,
    Guid? MatchActivePlayerId,
    string? Description,
    Guid? LosingActivePlayerId = null,
    Guid? PrimaryAssistActivePlayerId = null,
    Guid? SecondaryAssistActivePlayerId = null,
    string? GoalStrength = null,
    string? PenaltyOffence = null,
    string? PenaltySeverity = null,
    int? PenaltyMinutes = null,
    bool WasEmptyNet = false,
    bool WasDelayedPenalty = false,
    bool WasPenaltyShotGoal = false);

/// <summary>
/// Official assigned to a match.
/// </summary>
public record HockeyMatchOfficialDto(
    Guid Id,
    Guid OfficialId,
    string Role,
    bool IsMainOfficial);

/// <summary>
/// Period score row for a match.
/// </summary>
public record HockeyPeriodScoreDto(
    Guid Id,
    int PeriodNumber,
    string PeriodType,
    Guid HomeMatchTeamId,
    Guid AwayMatchTeamId,
    int HomeGoals,
    int AwayGoals,
    bool IsCompleted);

/// <summary>
/// Match-side line.
/// </summary>
public record HockeyMatchLineDto(
    Guid Id,
    Guid MatchTeamId,
    string Name,
    int? LineNumber,
    string LineType,
    bool IsActive,
    bool IsLocked,
    string? Notes,
    IReadOnlyCollection<HockeyMatchLinePlayerDto> Players);

/// <summary>
/// Player placement on a match line.
/// </summary>
public record HockeyMatchLinePlayerDto(
    Guid Id,
    Guid MatchActivePlayerId,
    string? Slot,
    int? Order);

/// <summary>
/// On-ice tracking state for a match side.
/// </summary>
public record HockeyOnIceStateDto(
    Guid Id,
    Guid MatchTeamId,
    bool IsEnabled,
    int Version,
    IReadOnlyCollection<HockeyOnIcePlayerDto> PlayersOnIce);

/// <summary>
/// Player currently on the ice.
/// </summary>
public record HockeyOnIcePlayerDto(
    Guid Id,
    Guid MatchActivePlayerId,
    string? Slot,
    int? Order,
    bool IsGoalie,
    bool IsExtraAttacker);
