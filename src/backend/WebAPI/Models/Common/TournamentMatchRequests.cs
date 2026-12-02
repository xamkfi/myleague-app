using System.ComponentModel.DataAnnotations;
using Domain.Enums.Common;

namespace WebAPI.Models.Common;

/// <summary>
/// Request model for entering only the final result of a match, without events.
/// </summary>
public class EnterMatchFinalResultRequest
{
    /// <summary>
    /// Home team goals
    /// </summary>
    [Range(0, 99)]
    public int HomeGoals { get; set; }

    /// <summary>
    /// Away team goals
    /// </summary>
    [Range(0, 99)]
    public int AwayGoals { get; set; }

    /// <summary>
    /// How the match was decided (regulation, overtime or shootout)
    /// </summary>
    public MatchDecision Decision { get; set; } = MatchDecision.Regulation;
}

/// <summary>
/// Request model for setting what a tournament match needs before it can start.
/// </summary>
public class TournamentStartRequirementsRequest
{
    /// <summary>
    /// Whether at least one official is required
    /// </summary>
    public bool RequireOfficials { get; set; } = true;

    /// <summary>
    /// Whether the lineup (goalies, or the lineup in football) is required
    /// </summary>
    public bool RequireLineup { get; set; } = true;
}

/// <summary>
/// Request model for a playoff or placement match an admin adds by hand. The round and slot are
/// the sport's own enum names, for example "SemiFinal", "PlacementGame", "Home".
/// </summary>
/// <typeparam name="TRound">Playoff round enum of the sport.</typeparam>
/// <typeparam name="TSlot">Playoff slot enum of the sport.</typeparam>
public class TournamentPlayoffMatchRequest<TRound, TSlot>
    where TRound : struct, Enum
    where TSlot : struct, Enum
{
    /// <summary>
    /// Playoff round
    /// </summary>
    [Required]
    public TRound Round { get; set; }

    /// <summary>
    /// Position of the match within its round (0-based)
    /// </summary>
    [Range(0, 63)]
    public int Order { get; set; }

    /// <summary>
    /// Home team, or null while it is not known
    /// </summary>
    public Guid? HomeTeamId { get; set; }

    /// <summary>
    /// Away team, or null while it is not known
    /// </summary>
    public Guid? AwayTeamId { get; set; }

    /// <summary>
    /// Match start time
    /// </summary>
    [Required]
    public DateTime ScheduledDateTime { get; set; }

    /// <summary>
    /// Venue; the tournament venue when empty
    /// </summary>
    [MaxLength(200)]
    public string? Venue { get; set; }

    /// <summary>
    /// Match the winner advances to
    /// </summary>
    public Guid? NextMatchId { get; set; }

    /// <summary>
    /// Slot the winner takes in the next match
    /// </summary>
    public TSlot? NextMatchSlot { get; set; }

    /// <summary>
    /// Placing a placement game decides (for example 5)
    /// </summary>
    [Range(1, 99)]
    public int? PlacementPosition { get; set; }

    /// <summary>
    /// Optional label shown with the match
    /// </summary>
    [MaxLength(100)]
    public string? Label { get; set; }
}

/// <summary>
/// Request model for turning a group match into a playoff or placement match.
/// </summary>
/// <typeparam name="TRound">Playoff round enum of the sport.</typeparam>
public class ConvertToPlayoffMatchRequest<TRound>
    where TRound : struct, Enum
{
    /// <summary>
    /// Playoff round, for example "SemiFinal" or "PlacementGame"
    /// </summary>
    [Required]
    public TRound Round { get; set; }

    /// <summary>
    /// Position of the match within its round (0-based)
    /// </summary>
    [Range(0, 63)]
    public int Order { get; set; }

    /// <summary>
    /// Placing a placement game decides, for example 5
    /// </summary>
    [Range(1, 99)]
    public int? PlacementPosition { get; set; }

    /// <summary>
    /// Optional label shown with the match
    /// </summary>
    [MaxLength(100)]
    public string? Label { get; set; }
}
