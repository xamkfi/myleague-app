namespace Domain.Enums.Football;

/// <summary>
/// Stage of a match within a tournament bracket.
/// </summary>
public enum FootballTournamentStage
{
    None = 0,
    GroupStage = 1,
    Quarterfinal = 2,
    Semifinal = 3,
    ThirdPlace = 4,
    Final = 5,
    Placement = 6
}
