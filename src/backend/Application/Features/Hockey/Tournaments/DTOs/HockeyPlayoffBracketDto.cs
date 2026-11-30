namespace Application.Features.Hockey.Tournaments.DTOs;

/// <summary>
/// Playoff bracket of a hockey tournament, in the same shape as the floorball and football
/// bracket so the frontend can render all three with one component.
/// </summary>
/// <param name="TournamentId">Tournament id.</param>
/// <param name="TournamentStatus">Current tournament stage.</param>
/// <param name="HasThirdPlaceMatch">Whether the tournament has a bronze game.</param>
/// <param name="Champion">Winner of the final, once it has been played.</param>
/// <param name="Rounds">Rounds in display order (QuarterFinal, SemiFinal, BronzeGame, Final, PlacementGame).</param>
public record HockeyPlayoffBracketDto(
    Guid TournamentId,
    string TournamentStatus,
    bool HasThirdPlaceMatch,
    HockeyPlayoffTeamDto? Champion,
    List<HockeyPlayoffRoundDto> Rounds);

/// <summary>
/// One round of the bracket.
/// </summary>
public record HockeyPlayoffRoundDto(
    string Round,
    List<HockeyPlayoffMatchDto> Matches);

/// <summary>
/// One bracket match card.
/// </summary>
public record HockeyPlayoffMatchDto(
    Guid MatchId,
    int Order,
    string Status,
    DateTime ScheduledDateTime,
    string? Venue,
    int HomeScore,
    int AwayScore,
    HockeyPlayoffTeamDto? HomeTeam,
    HockeyPlayoffTeamDto? AwayTeam,
    bool IsHomeFeederResolved,
    bool IsAwayFeederResolved,
    Guid? NextMatchId,
    string? NextMatchSlot,
    int? PlacementPosition,
    string? Label);

/// <summary>
/// Compact team shown in the bracket.
/// </summary>
public record HockeyPlayoffTeamDto(
    Guid TeamId,
    string TeamName,
    string? TeamLogo);
