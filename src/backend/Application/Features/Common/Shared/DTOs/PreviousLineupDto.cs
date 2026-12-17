namespace Application.Features.Common.Shared.DTOs;

/// <summary>
/// The lineup a team used in its latest earlier match, for copying into another match.
/// </summary>
/// <param name="SourceMatchId">Match the lineup comes from, or null when the team has no earlier lineup.</param>
/// <param name="SourceMatchDate">Scheduled start of the source match.</param>
/// <param name="GoaliePlayerId">Player who kept goal. Null when the sport stores it as a position.</param>
/// <param name="GoalieName">Name of the goalkeeper, so the user can be told when they cannot be copied.</param>
/// <param name="Players">Dressed players, including the goalkeeper where the sport lists them.</param>
public record PreviousLineupDto(
    Guid? SourceMatchId,
    DateTime? SourceMatchDate,
    Guid? GoaliePlayerId,
    string? GoalieName,
    IReadOnlyList<PreviousLineupPlayerDto> Players)
{
    public static PreviousLineupDto Empty { get; } = new(null, null, null, null, []);
}

/// <summary>
/// One player of a <see cref="PreviousLineupDto"/>.
/// </summary>
/// <param name="PlayerId">Career player id, stable across competitions.</param>
/// <param name="Name">Player's name, so the user can be told who could not be copied.</param>
/// <param name="Position">Position used in the source match.</param>
/// <param name="IsOnField">Football only: whether the player started on the field.</param>
public record PreviousLineupPlayerDto(Guid PlayerId, string Name, string Position, bool IsOnField = false);
