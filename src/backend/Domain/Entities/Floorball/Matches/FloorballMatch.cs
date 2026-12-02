using Domain.Enums;
using Domain.Enums.Common;
using Domain.Enums.Floorball;
using Domain.ValueObjects.Floorball;
using System.Collections.Generic;

using Domain.Entities.Floorball.Competitions;
using Domain.Entities.Floorball.Matches.Events;
using Domain.Entities.Floorball.Officials;
using Domain.Entities.Floorball.Statistics;
using Domain.Entities.Floorball.Teams;

namespace Domain.Entities.Floorball.Matches;

/// <summary>
/// Represents a floorball match
/// </summary>
public class FloorballMatch : BaseEntity
{
    /// <summary>
    /// Gets the competition this match belongs to
    /// </summary>
    public FloorballCompetition Competition { get; private set; }

    /// <summary>
    /// Gets the ID of the competition
    /// </summary>
    public Guid CompetitionId { get; private set; }

    /// <summary>
    /// Gets the home team. May be <c>null</c> when the match has been scheduled before the
    /// participants are known (e.g. season fixture published in advance, or playoff slot whose
    /// feeder has not yet completed).
    /// </summary>
    public FloorballTeam? HomeTeam { get; private set; }

    /// <summary>
    /// Gets the ID of the home team, or <c>null</c> when the participant has not yet been
    /// assigned. See <see cref="HomeTeam"/>.
    /// </summary>
    public Guid? HomeTeamId { get; private set; }

    /// <summary>
    /// Gets the away team. May be <c>null</c>; see <see cref="HomeTeam"/>.
    /// </summary>
    public FloorballTeam? AwayTeam { get; private set; }

    /// <summary>
    /// Gets the ID of the away team, or <c>null</c> when not yet assigned. See <see cref="AwayTeam"/>.
    /// </summary>
    public Guid? AwayTeamId { get; private set; }

    /// <summary>
    /// Gets the scheduled date and time of the match
    /// </summary>
    public DateTime ScheduledDateTime { get; private set; }

    /// <summary>
    /// Gets the venue where the match will be played
    /// </summary>
    public string? Venue { get; private set; }
    
    /// <summary>
    /// Gets the current status of the match
    /// </summary>
    public FloorballMatchStatus Status { get; private set; }
    
    /// <summary>
    /// Gets the home team's score
    /// </summary>
    public int HomeScore { get; private set; }
    
    /// <summary>
    /// Gets the away team's score
    /// </summary>
    public int AwayScore { get; private set; }

    /// <summary>
    /// Gets whether the match went to overtime
    /// </summary>
    public bool WentToOvertime { get; private set; }

    /// <summary>
    /// Gets whether the match went to shootout
    /// </summary>
    public bool WentToShootout { get; private set; }

    /// <summary>
    /// Gets the match rules configuration snapshot, copied from the season at match creation time.
    /// </summary>
    public FloorballMatchRules MatchRules { get; private set; }
    
    /// <summary>
    /// Gets all match events (goals, penalties, etc.)
    /// </summary>
    public IReadOnlyCollection<FloorballMatchEvent> Events => _events.AsReadOnly();
    private readonly List<FloorballMatchEvent> _events = new();

    /// <summary>
    /// Gets all goal events
    /// </summary>
    public IReadOnlyCollection<FloorballGoal> GoalEvents => 
        _events.OfType<FloorballGoal>().ToList().AsReadOnly();

    /// <summary>
    /// Gets all penalty events
    /// </summary>
    public IReadOnlyCollection<FloorballPenalty> PenaltyEvents => 
        _events.OfType<FloorballPenalty>().ToList().AsReadOnly();
    
    /// <summary>
    /// Gets all save events
    /// </summary>
    public IReadOnlyCollection<FloorballSave> SaveEvents =>
        _events.OfType<FloorballSave>().ToList().AsReadOnly();

    /// <summary>
    /// Gets all missed penalty shot events
    /// </summary>
    public IReadOnlyCollection<FloorballMissedPenalty> MissedPenaltyEvents =>
        _events.OfType<FloorballMissedPenalty>().ToList().AsReadOnly();

    /// <summary>
    /// Gets the ID of the current active goalie for the home team
    /// </summary>
    public Guid? HomeActiveGoalieId { get; private set; }

    /// <summary>
    /// Gets the ID of the current active goalie for the away team
    /// </summary>
    public Guid? AwayActiveGoalieId { get; private set; }
    
    /// <summary>
    /// Gets the tournament stage for this match (null for regular season matches)
    /// </summary>
    public FloorballTournamentStage? TournamentStage { get; private set; }

    /// <summary>
    /// Gets the tournament group ID for group-stage matches (null for non-tournament or playoff matches)
    /// </summary>
    public Guid? TournamentGroupId { get; private set; }

    /// <summary>
    /// Gets the playoff round for playoff matches (null for non-playoff matches)
    /// </summary>
    public FloorballPlayoffRound? PlayoffRound { get; private set; }

    /// <summary>
    /// Gets the display order of this match within its playoff round (0-based, deterministic).
    /// E.g. QF1 = 0, QF2 = 1, ... Used to render the bracket in a stable order.
    /// </summary>
    public int? PlayoffMatchOrder { get; private set; }

    /// <summary>
    /// Gets the next match (the match that the winner of this match advances into).
    /// Null for the final and the optional 3rd place match.
    /// </summary>
    public Guid? NextMatchId { get; private set; }

    /// <summary>
    /// Gets the slot in <see cref="NextMatchId"/> the winner of this match should be placed into.
    /// </summary>
    public FloorballPlayoffSlot? NextMatchSlot { get; private set; }

    /// <summary>
    /// Gets the placing a placement game decides (for example 5 for the match for 5th place).
    /// Null for other matches.
    /// </summary>
    public int? PlacementPosition { get; private set; }

    /// <summary>
    /// Gets an optional label shown for a playoff or placement match (for example "Match for 7th place").
    /// </summary>
    public string? PlayoffLabel { get; private set; }

    /// <summary>
    /// Gets whether the final result was entered without match events. Such a match has no goals,
    /// penalties or period breakdown, only the final score.
    /// </summary>
    public bool IsResultOnly { get; private set; }

    /// <summary>
    /// Gets whether this match is part of the championship bracket (quarterfinal, semifinal,
    /// third-place match or final). Placement games are not.
    /// </summary>
    public bool IsChampionshipBracketMatch =>
        PlayoffRound is FloorballPlayoffRound.QuarterFinal
            or FloorballPlayoffRound.SemiFinal
            or FloorballPlayoffRound.ThirdPlaceMatch
            or FloorballPlayoffRound.Final;

    /// <summary>
    /// Gets whether the match needs at least one official before it can start. Tournaments can
    /// turn this off; other competitions always require it.
    /// </summary>
    public bool RequiresOfficialsToStart => Competition is not FloorballTournament tournament || tournament.RequireOfficialsToStart;

    /// <summary>
    /// Gets whether the match needs both active goalies before it can start. Tournaments can turn
    /// this off; other competitions always require it.
    /// </summary>
    public bool RequiresLineupToStart => Competition is not FloorballTournament tournament || tournament.RequireLineupToStart;

    /// <summary>
    /// Gets the match officials (referees)
    /// </summary>
    public IReadOnlyCollection<FloorballReferee> Officials => _officials.AsReadOnly();
    private readonly List<FloorballReferee> _officials = new();

    /// <summary>
    /// Gets the optional scorekeepers (toimitsijat) of the match
    /// </summary>
    public IReadOnlyCollection<FloorballMatchScorekeeper> Scorekeepers => _scorekeepers.AsReadOnly();
    private readonly List<FloorballMatchScorekeeper> _scorekeepers = new();
    
    /// <summary>
    /// Gets the period scores (per period)
    /// </summary>
    public IReadOnlyCollection<FloorballPeriodScore> PeriodScores => _periodScores.AsReadOnly();
    private readonly List<FloorballPeriodScore> _periodScores = new();

    /// <summary>
    /// Gets the active field player lineup entries for both teams. Goalies are stored separately
    /// on <see cref="HomeActiveGoalieId"/> and <see cref="AwayActiveGoalieId"/>.
    /// </summary>
    public IReadOnlyCollection<FloorballMatchActivePlayer> ActivePlayers => _activePlayers.AsReadOnly();
    private readonly List<FloorballMatchActivePlayer> _activePlayers = new();

    /// <summary>
    /// Gets the active field player IDs for the home team.
    /// </summary>
    public IReadOnlyCollection<Guid> HomeActivePlayerIds =>
        _activePlayers.Where(p => p.TeamId == HomeTeamId).Select(p => p.PlayerId).ToList().AsReadOnly();

    /// <summary>
    /// Gets the active field player IDs for the away team.
    /// </summary>
    public IReadOnlyCollection<Guid> AwayActivePlayerIds =>
        _activePlayers.Where(p => p.TeamId == AwayTeamId).Select(p => p.PlayerId).ToList().AsReadOnly();

    /// <summary>
    /// Private constructor for EF Core
    /// </summary>
    private FloorballMatch()
    {
        Id = Guid.NewGuid();
        Status = FloorballMatchStatus.Scheduled;
        HomeScore = 0;
        AwayScore = 0;
        WentToOvertime = false;
        WentToShootout = false;
        MatchRules = FloorballMatchRules.Default();
        HomeActiveGoalieId = null;
        AwayActiveGoalieId = null;
        _events = new List<FloorballMatchEvent>();
        _officials = new List<FloorballReferee>();
        _periodScores = new List<FloorballPeriodScore>();
        _activePlayers = new List<FloorballMatchActivePlayer>();
        Competition = null!; // EF Core will set this
        HomeTeam = null;
        AwayTeam = null;
        HomeTeamId = null;
        AwayTeamId = null;
        Venue = string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of the FloorballMatch class. Home and/or away team may be
    /// <c>null</c> when the match is scheduled before its participants are known. Teams can later
    /// be filled in via <see cref="AssignTeam"/> (or automatically by the playoff propagation
    /// pipeline). <see cref="Start"/> refuses to start a match while either side is unassigned.
    /// </summary>
    /// <param name="competition">The competition this match belongs to</param>
    /// <param name="homeTeam">The home team, or <c>null</c> when not yet known</param>
    /// <param name="awayTeam">The away team, or <c>null</c> when not yet known</param>
    /// <param name="scheduledDateTime">The scheduled date and time of the match</param>
    /// <param name="venue">The venue where the match will be played</param>
    public FloorballMatch(
        FloorballCompetition competition,
        FloorballTeam? homeTeam,
        FloorballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue)
        : this(Guid.NewGuid(), competition, homeTeam, awayTeam, scheduledDateTime, venue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the FloorballMatch class with a predefined identifier.
    /// Home and away team may be <c>null</c>; see the primary constructor for details.
    /// </summary>
    /// <param name="id">The identifier that should be used for the match.</param>
    /// <param name="competition">The competition this match belongs to</param>
    /// <param name="homeTeam">The home team, or <c>null</c> when not yet known</param>
    /// <param name="awayTeam">The away team, or <c>null</c> when not yet known</param>
    /// <param name="scheduledDateTime">The scheduled date and time of the match</param>
    /// <param name="venue">The venue where the match will be played</param>
    public FloorballMatch(
        Guid id,
        FloorballCompetition competition,
        FloorballTeam? homeTeam,
        FloorballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue)
        : this(id, competition, homeTeam, awayTeam, scheduledDateTime, venue, matchRulesOverride: null)
    {
    }

    /// <summary>
    /// Internal constructor that accepts an explicit match-rules override. Used by playoff bracket
    /// generation where the competition exposes group-stage rules but we need to copy the playoff
    /// match rules instead.
    /// </summary>
    private FloorballMatch(
        Guid id,
        FloorballCompetition competition,
        FloorballTeam? homeTeam,
        FloorballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue,
        FloorballMatchRules? matchRulesOverride)
    {
        ArgumentNullException.ThrowIfNull(competition);

        // Two participants must be distinct when both are known. Two unassigned slots are fine —
        // they will be filled in independently later.
        if (homeTeam != null && awayTeam != null && homeTeam == awayTeam)
            throw new ArgumentException("Home team and away team cannot be the same team.");

        Id = id;
        Competition = competition;
        CompetitionId = competition.Id;
        HomeTeam = homeTeam;
        HomeTeamId = homeTeam?.Id;
        AwayTeam = awayTeam;
        AwayTeamId = awayTeam?.Id;
        ScheduledDateTime = scheduledDateTime;
        Venue = venue;
        Status = FloorballMatchStatus.Scheduled;
        HomeScore = 0;
        AwayScore = 0;
        WentToOvertime = false;
        WentToShootout = false;
        FloorballMatchRules effectiveRules = matchRulesOverride ?? new FloorballMatchRules(
            competition.MatchRules.NumberOfPeriods,
            competition.MatchRules.PeriodDurationMinutes,
            competition.MatchRules.AllowOvertime,
            competition.MatchRules.OvertimeDurationMinutes,
            competition.MatchRules.AllowShootout);
        MatchRules = effectiveRules;
        HomeActiveGoalieId = null;
        AwayActiveGoalieId = null;
        _events = new List<FloorballMatchEvent>();
        _officials = new List<FloorballReferee>();
        _periodScores = new List<FloorballPeriodScore>();
        _activePlayers = new List<FloorballMatchActivePlayer>();
        // Period scores are denormalized snapshots; when teams are unknown we stamp Guid.Empty
        // and the period score's team IDs get backfilled by AssignTeam when the participant is
        // eventually set.
        Guid homeIdForPeriods = homeTeam?.Id ?? Guid.Empty;
        Guid awayIdForPeriods = awayTeam?.Id ?? Guid.Empty;
        for (int i = 1; i <= MatchRules.NumberOfPeriods; i++)
        {
            _periodScores.Add(new FloorballPeriodScore(Id, i, homeIdForPeriods, awayIdForPeriods));
        }
    }

    /// <summary>
    /// Creates a playoff bracket match. The match rules override defaults to the playoff rules
    /// from the tournament rather than the competition's group-stage rules. Bracket metadata
    /// (round, ordering, forward references) is set after construction via <see cref="SetPlayoffInfo"/>.
    /// </summary>
    public static FloorballMatch CreatePlayoffMatch(
        Guid id,
        FloorballCompetition competition,
        FloorballTeam? homeTeam,
        FloorballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue,
        FloorballMatchRules playoffMatchRules)
    {
        ArgumentNullException.ThrowIfNull(playoffMatchRules);
        return new FloorballMatch(id, competition, homeTeam, awayTeam, scheduledDateTime, venue, playoffMatchRules);
    }

    /// <summary>
    /// Changes the competition for this match
    /// </summary>
    /// <param name="competition">The new competition</param>
    public void ChangeCompetition(FloorballCompetition competition)
    {
        ArgumentNullException.ThrowIfNull(competition);
        Competition = competition;
        CompetitionId = competition.Id;
    }

    /// <summary>
    /// Changes the teams for this match. Either side may be <c>null</c> to clear that slot back
    /// to "to be determined". Prefer <see cref="AssignTeam"/> for single-slot updates; this method
    /// exists for bulk replacement scenarios (e.g. legacy admin tools).
    /// </summary>
    /// <param name="homeTeam">The new home team, or <c>null</c></param>
    /// <param name="awayTeam">The new away team, or <c>null</c></param>
    public void ChangeTeams(FloorballTeam? homeTeam, FloorballTeam? awayTeam)
    {
        if (homeTeam != null && awayTeam != null && homeTeam == awayTeam)
            throw new ArgumentException("Home team and away team cannot be the same team.");

        bool homeChanges = HomeTeamId != homeTeam?.Id;
        bool awayChanges = AwayTeamId != awayTeam?.Id;

        // Clear a slot before writing its replacement. A straight swap would otherwise fail the
        // opposite-slot check while the team being moved is still sitting on the other side.
        if (homeChanges)
            AssignTeam(FloorballPlayoffSlot.Home, null);
        if (awayChanges)
            AssignTeam(FloorballPlayoffSlot.Away, null);
        if (homeChanges && homeTeam != null)
            AssignTeam(FloorballPlayoffSlot.Home, homeTeam);
        if (awayChanges && awayTeam != null)
            AssignTeam(FloorballPlayoffSlot.Away, awayTeam);
    }

    /// <summary>
    /// Changes the venue for this match
    /// </summary>
    /// <param name="venue">The new venue</param>
    /// <exception cref="ArgumentNullException">Thrown when venue is null</exception>
    public void ChangeVenue(string venue)
    {
        ArgumentNullException.ThrowIfNull(venue);
        Venue = venue;
    }

    /// <summary>
    /// Reschedules the match
    /// </summary>
    /// <param name="newDateTime">The new date and time</param>
    /// <param name="newVenue">The new venue (optional)</param>
    /// <exception cref="InvalidOperationException">Thrown when the match status doesn't allow rescheduling</exception>
    public void Reschedule(DateTime newDateTime, string? newVenue = null)
    {
        if (Status != FloorballMatchStatus.Scheduled && Status != FloorballMatchStatus.Postponed)
            throw new InvalidOperationException($"Cannot reschedule a match with status {Status}.");

        ScheduledDateTime = newDateTime;
        
        if (!string.IsNullOrWhiteSpace(newVenue))
            Venue = newVenue;

        Status = FloorballMatchStatus.Scheduled;
        
    }

    /// <summary>
    /// Postpones the match
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match status doesn't allow postponing</exception>
    public void Postpone()
    {
        if (Status != FloorballMatchStatus.Scheduled)
            throw new InvalidOperationException($"Cannot postpone a match with status {Status}.");

        Status = FloorballMatchStatus.Postponed;
    }

    /// <summary>
    /// Starts the match. The status guard runs first so the caller gets a clear "wrong state"
    /// message before any other prerequisite check. Order of the prerequisite checks is significant:
    /// teams come first because every other downstream check (goalies on a team, lineups) is
    /// meaningless until both participants are known.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match cannot be started.</exception>
    public void Start()
    {
        if (Status != FloorballMatchStatus.Scheduled)
            throw new InvalidOperationException($"Cannot start a match with status {Status}.");

        if (HomeTeamId is null || AwayTeamId is null)
            throw new InvalidOperationException(
                "Ottelua ei voi aloittaa: molempien joukkueiden tulee olla valittuina.");

        if (RequiresOfficialsToStart && _officials.Count == 0)
            throw new InvalidOperationException("Cannot start a match without officials.");

        if (RequiresLineupToStart && (HomeActiveGoalieId is null || AwayActiveGoalieId is null))
        {
            throw new InvalidOperationException("A match cannot start without goalies assigned for both teams.");
        }

        Status = FloorballMatchStatus.InProgress;
    }

    /// <summary>
    /// Records a goal
    /// </summary>
    /// <param name="scoringTeam">The team that scored</param>
    /// <param name="scoringPlayer">The player who scored</param>
    /// <param name="assistingPlayer">The player who assisted (optional)</param>
    /// <param name="periodNumber">The period number (1-3)</param>
    /// <param name="timeInSeconds">The time in seconds when the goal was scored</param>
    /// <param name="description">The description of the goal</param>
    /// <param name="goalType">The type of goal</param>
    /// <param name="wasDelayedPenalty">Whether the goal was scored during a delayed penalty</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public FloorballGoal RecordGoal(
        FloorballTeam scoringTeam, 
        FloorballPlayer scoringPlayer,
        FloorballPlayer? assistingPlayer,
        FloorballPlayer? secondaryAssistingPlayer,
        int periodNumber,
        int timeInSeconds,
        string? description = null,
        int? goalType = null,
        bool wasDelayedPenalty = false)
    {
        EnsureInProgress("record a goal");

        ArgumentNullException.ThrowIfNull(scoringTeam);
        ArgumentNullException.ThrowIfNull(scoringPlayer);

        if (periodNumber < 1 || periodNumber > ShootoutPeriodNumber)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), $"Period number must be between 1 and {ShootoutPeriodNumber}.");

        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");

        if (scoringTeam.Id != HomeTeamId && scoringTeam.Id != AwayTeamId)
            throw new ArgumentException("Scoring team is not participating in this match.", nameof(scoringTeam));

        ValidatePlayerOnRoster(scoringTeam, scoringPlayer.Id, "Scoring player");

        if (assistingPlayer != null)
            ValidatePlayerOnRoster(scoringTeam, assistingPlayer.Id, "Assisting player");

        if (secondaryAssistingPlayer != null)
            ValidatePlayerOnRoster(scoringTeam, secondaryAssistingPlayer.Id, "Secondary assisting player");

        FloorballGoalType? mappedGoalType = goalType.HasValue
            ? (FloorballGoalType)goalType.Value
            : null;

        Guid? goalieId = ResolveChargedGoalieId(scoringTeam.Id, periodNumber, mappedGoalType);

        FloorballGoal goalEvent = new FloorballGoal(
            matchId: Id,
            scoringTeam.Id,
            scoringPlayer.Id,
            assistingPlayer?.Id,
            secondaryAssistingPlayer?.Id,
            periodNumber,
            timeInSeconds,
            mappedGoalType,
            description,
            goalieId,
            wasDelayedPenalty);

        _events.Add(goalEvent);
        AdjustScore(scoringTeam.Id, periodNumber, increment: true);

        return goalEvent;
    }

    /// <summary>
    /// Records a penalty
    /// </summary>
    /// <param name="team">The team that received the penalty</param>
    /// <param name="player">The player who received the penalty</param>
    /// <param name="penaltyType">The type of penalty</param>
    /// <param name="minutes">The duration of the penalty in minutes</param>
    /// <param name="periodNumber">The period number</param>
    /// <param name="timeInSeconds">The time in seconds when the penalty was given</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public FloorballPenalty RecordPenalty(
        FloorballTeam team,
        FloorballPlayer player,
        FloorballPenaltyType penaltyType,
        int minutes,
        int periodNumber,
        int timeInSeconds,
        string description = "")
    {
        EnsureInProgress("record a penalty");
        ArgumentNullException.ThrowIfNull(team);

        if (periodNumber < 1 || periodNumber > _periodScores.Count)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), $"Period number must be between 1 and {_periodScores.Count}.");
        // Only enforce a non-negative floor on the timestamp: the match clock runs
        // continuously across periods so any per-period upper bound would be wrong
        // (e.g. a penalty in period 2 of a 15-minute match has time >= 900s).
        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (minutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(minutes), "Penalty minutes must be positive.");

        FloorballPenalty penaltyEvent = new FloorballPenalty(
            Id,
            team.Id,
            player?.Id,
            penaltyType,
            minutes,
            periodNumber,
            timeInSeconds,
            description ?? string.Empty);
        _events.Add(penaltyEvent);

        return penaltyEvent;
    }

    /// <summary>
    /// Records a save
    /// </summary>
    /// <param name="team">The team whose goalie made the save</param>
    /// <param name="goalie">The goalie who made the save</param>
    /// <param name="periodNumber">The period number</param>
    /// <param name="timeInSeconds">The time in seconds when the save was made</param>
    /// <param name="wasInOvertime">Whether the save was made in overtime</param>
    /// <param name="wasInShootout">Whether the save was made in shootout</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public FloorballSave RecordSave(
        FloorballTeam team,
        FloorballPlayer goalie,
        int periodNumber,
        int timeInSeconds,
        bool wasInOvertime = false,
        bool wasInShootout = false)
    {
        EnsureInProgress("record a save");

        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(goalie);

        if (periodNumber < 1 || periodNumber > ShootoutPeriodNumber)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), $"Period number must be between 1 and {ShootoutPeriodNumber}.");
        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (team.Id != HomeTeamId && team.Id != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(team));

        ValidatePlayerOnRoster(team, goalie.Id, "Goalie");

        FloorballSave saveEvent = new FloorballSave(
            Guid.NewGuid(),
            Id,
            team.Id,
            goalie.Id,
            periodNumber,
            timeInSeconds,
            wasInOvertime,
            wasInShootout);
        _events.Add(saveEvent);

        return saveEvent;
    }

    /// <summary>
    /// Records a missed penalty shot, in play or in the shootout. The score is not affected.
    /// </summary>
    /// <param name="team">The shooting team</param>
    /// <param name="shooter">The player who took the shot</param>
    /// <param name="periodNumber">The period number</param>
    /// <param name="timeInSeconds">The time in seconds</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public FloorballMissedPenalty RecordMissedPenalty(
        FloorballTeam team,
        FloorballPlayer shooter,
        int periodNumber,
        int timeInSeconds)
    {
        EnsureInProgress("record a missed penalty");

        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(shooter);

        if (periodNumber < 1 || periodNumber > ShootoutPeriodNumber)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), $"Period number must be between 1 and {ShootoutPeriodNumber}.");
        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (team.Id != HomeTeamId && team.Id != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(team));

        ValidatePlayerOnRoster(team, shooter.Id, "Shooter");

        FloorballMissedPenalty missedPenalty = new FloorballMissedPenalty(
            Id,
            team.Id,
            shooter.Id,
            periodNumber,
            timeInSeconds);
        _events.Add(missedPenalty);

        return missedPenalty;
    }

    /// <summary>
    /// Deletes a missed penalty event from the match
    /// </summary>
    /// <param name="missedPenaltyEventId">The ID of the event to delete</param>
    /// <returns>The deleted event</returns>
    /// <exception cref="ArgumentException">Thrown when the event is not found</exception>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public FloorballMissedPenalty DeleteMissedPenaltyEvent(Guid missedPenaltyEventId)
    {
        EnsureInProgress("delete a missed penalty");

        FloorballMissedPenalty? missedPenalty = _events.OfType<FloorballMissedPenalty>()
            .FirstOrDefault(e => e.Id == missedPenaltyEventId);
        if (missedPenalty == null)
            throw new ArgumentException($"Missed penalty event with ID {missedPenaltyEventId} not found in this match.", nameof(missedPenaltyEventId));

        _events.Remove(missedPenalty);

        return missedPenalty;
    }

    /// <summary>
    /// Counts a team's shots from the recorded events: its goals (own goals excluded) are the shots
    /// on goal, and the saves of the opposing goalies complete the total.
    /// </summary>
    /// <param name="teamId">The shooting team (must be home or away)</param>
    public FloorballTeamShots CalculateTeamShots(Guid teamId)
    {
        int goals = GoalEvents.Count(g => g.TeamId == teamId && g.GoalType != FloorballGoalType.OwnGoal);
        int savedShots = SaveEvents.Count(s => s.TeamId != teamId);

        return new FloorballTeamShots(goals, goals + savedShots);
    }

    /// <summary>
    /// Gets every goalie who was in goal for a team: the active goalie and anyone with a save or
    /// a conceded goal in this match.
    /// </summary>
    /// <param name="teamId">The defending team (must be home or away)</param>
    public IReadOnlyCollection<Guid> GetGoaliesInGoal(Guid teamId)
    {
        HashSet<Guid> goalies = SaveEvents
            .Where(s => s.TeamId == teamId)
            .Select(s => s.GoalieId)
            .ToHashSet();

        foreach (FloorballGoal goal in GoalEvents.Where(g => g.TeamId != teamId && g.GoalieId.HasValue))
        {
            goalies.Add(goal.GoalieId!.Value);
        }

        Guid? activeGoalieId = GetActiveGoalieId(teamId);
        if (activeGoalieId.HasValue)
            goalies.Add(activeGoalieId.Value);

        return goalies;
    }

    /// <summary>
    /// Moves every save and conceded goal of a team to one goalie, for when the events were
    /// recorded on the wrong goalie.
    /// </summary>
    /// <param name="teamId">The defending team (must be home or away)</param>
    /// <param name="goalieId">The goalie who gets the events</param>
    /// <returns>What was taken from each previous goalie</returns>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public IReadOnlyCollection<FloorballGoalieEventTransfer> MoveGoalieEvents(Guid teamId, Guid goalieId)
    {
        EnsureInProgress("move goalie events");
        if (teamId != HomeTeamId && teamId != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(teamId));

        List<FloorballSave> saves = SaveEvents
            .Where(s => s.TeamId == teamId && s.GoalieId != goalieId)
            .ToList();
        List<FloorballGoal> goals = GoalEvents
            .Where(g => g.TeamId != teamId && g.GoalieId.HasValue && g.GoalieId != goalieId)
            .ToList();

        List<FloorballGoalieEventTransfer> transfers = saves.Select(s => s.GoalieId)
            .Concat(goals.Select(g => g.GoalieId!.Value))
            .Distinct()
            .Select(previousId => new FloorballGoalieEventTransfer(
                previousId,
                saves.Count(s => s.GoalieId == previousId),
                goals.Count(g => g.GoalieId == previousId)))
            .ToList();

        foreach (FloorballSave save in saves)
        {
            save.CreditToGoalie(goalieId);
        }

        foreach (FloorballGoal goal in goals)
        {
            goal.ChargeToGoalie(goalieId);
        }

        return transfers;
    }

    /// <summary>
    /// Adds an official (referee) to the match
    /// </summary>
    /// <param name="referee">The referee to add</param>
    /// <param name="addDomainEvent">Whether to add a domain event</param>
    /// <exception cref="ArgumentNullException">Thrown when the referee is null</exception>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in a state that allows adding officials</exception>
    public void AddOfficial(FloorballReferee referee)
    {
        ArgumentNullException.ThrowIfNull(referee);

        if (Status == FloorballMatchStatus.Completed || Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot add officials to a match with status {Status}.");

        if (_officials.Contains(referee))
            return;

        _officials.Add(referee);
    }

    /// <summary>
    /// Removes an official (referee) from the match. Ensures at least one official remains.
    /// </summary>
    /// <param name="refereeId">The referee ID to remove</param>
    /// <exception cref="InvalidOperationException">Thrown when removal would leave zero officials or match status disallows change</exception>
    public void RemoveOfficial(Guid refereeId)
    {
        if (Status == FloorballMatchStatus.Completed || Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot remove officials from a match with status {Status}.");

        FloorballReferee? existing = _officials.FirstOrDefault(o => o.Id == refereeId);
        if (existing == null)
            return;

        if (_officials.Count <= 1)
            throw new InvalidOperationException("Cannot remove the last official from the match.");

        _officials.Remove(existing);
    }

    /// <summary>
    /// Replaces the officials collection with the provided set. Requires at least one official.
    /// </summary>
    public void SetOfficials(IEnumerable<FloorballReferee> officials)
    {
        ArgumentNullException.ThrowIfNull(officials);
        if (Status == FloorballMatchStatus.Completed || Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot update officials when match status is {Status}.");

        List<FloorballReferee> refs = officials.Distinct().ToList();
        if (refs.Count == 0)
            throw new InvalidOperationException("Match must have at least one official.");

        _officials.Clear();
        _officials.AddRange(refs);
    }

    /// <summary>
    /// Adds a scorekeeper (toimitsija) to the match. Adding the same person twice is a no-op.
    /// </summary>
    /// <param name="personId">The person acting as scorekeeper</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is completed or cancelled</exception>
    public void AddScorekeeper(Guid personId)
    {
        if (Status == FloorballMatchStatus.Completed || Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot add scorekeepers to a match with status {Status}.");

        if (_scorekeepers.Any(s => s.PersonId == personId))
            return;

        _scorekeepers.Add(new FloorballMatchScorekeeper(personId));
    }

    /// <summary>
    /// Removes a scorekeeper (toimitsija) from the match. Scorekeepers are optional, so the list may become empty.
    /// </summary>
    /// <param name="personId">The person to remove</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is completed or cancelled</exception>
    public void RemoveScorekeeper(Guid personId)
    {
        if (Status == FloorballMatchStatus.Completed || Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot remove scorekeepers from a match with status {Status}.");

        FloorballMatchScorekeeper? existing = _scorekeepers.FirstOrDefault(s => s.PersonId == personId);
        if (existing is null)
            return;

        _scorekeepers.Remove(existing);
    }

    /// <summary>
    /// Gets the period number used for overtime (regular periods + 1).
    /// </summary>
    public int OvertimePeriodNumber => MatchRules.NumberOfPeriods + 1;

    /// <summary>
    /// Gets the period number used for shootout (regular periods + 2).
    /// </summary>
    public int ShootoutPeriodNumber => MatchRules.NumberOfPeriods + 2;

    /// <summary>
    /// Records that the match went to overtime
    /// </summary>
    public void RecordOvertime()
    {
        if (!MatchRules.AllowOvertime)
            throw new InvalidOperationException("Overtime is not allowed by the match rules.");

        WentToOvertime = true;

        EnsurePeriodScore(OvertimePeriodNumber);
    }

    /// <summary>
    /// Records that the match went to shootout
    /// </summary>
    public void RecordShootout()
    {
        if (!MatchRules.AllowShootout)
            throw new InvalidOperationException("Shootout is not allowed by the match rules.");

        WentToShootout = true;

        EnsurePeriodScore(ShootoutPeriodNumber);
    }

    /// <summary>
    /// Adds the score row of an extra period. The row starts from the goals already recorded in the
    /// period, because events can be recorded before the period itself is marked as played.
    /// </summary>
    private void EnsurePeriodScore(int periodNumber)
    {
        if (_periodScores.Any(ps => ps.PeriodNumber == periodNumber))
            return;

        FloorballPeriodScore periodScore = new FloorballPeriodScore(
            Id, periodNumber, HomeTeamId ?? Guid.Empty, AwayTeamId ?? Guid.Empty);
        periodScore.UpdateScore(
            GoalEvents.Count(g => g.PeriodNumber == periodNumber && g.TeamId == HomeTeamId),
            GoalEvents.Count(g => g.PeriodNumber == periodNumber && g.TeamId == AwayTeamId));
        _periodScores.Add(periodScore);
    }

    /// <summary>
    /// Corrects the phase of play that decided the match, so the standings award the right points.
    /// For example, a goal recorded as the winner in the last regular period can be moved to the
    /// shootout afterwards. When the score is not level and the target period has no goals yet, the
    /// deciding goal is moved there: the goal already typed as overtime/shootout, otherwise the last
    /// goal of the match.
    /// </summary>
    /// <param name="decision">How the match was decided</param>
    /// <returns>The moved goal and the goalie it was charged to before, or null when nothing moved</returns>
    /// <exception cref="InvalidOperationException">Thrown when the match state does not allow the decision</exception>
    public FloorballMovedGoal? SetDecidedIn(MatchDecision decision)
    {
        EnsureInProgress("change how the match was decided");

        int regularPeriods = MatchRules.NumberOfPeriods;
        FloorballMovedGoal? moved = null;

        switch (decision)
        {
            case MatchDecision.Regulation:
                EnsureNoEventsAfterPeriod(regularPeriods);
                _periodScores.RemoveAll(ps => ps.PeriodNumber > regularPeriods);
                WentToOvertime = false;
                WentToShootout = false;
                break;

            case MatchDecision.Overtime:
                RecordOvertime();
                moved = MoveDecidingGoal(OvertimePeriodNumber, FloorballGoalType.Overtime);
                EnsureNoEventsAfterPeriod(OvertimePeriodNumber);
                _periodScores.RemoveAll(ps => ps.PeriodNumber == ShootoutPeriodNumber);
                WentToShootout = false;
                break;

            case MatchDecision.Shootout:
                RecordShootout();
                moved = MoveDecidingGoal(ShootoutPeriodNumber, FloorballGoalType.Shootout);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision.");
        }

        return moved;
    }

    private void EnsureNoEventsAfterPeriod(int periodNumber)
    {
        if (_events.Any(e => e.PeriodNumber > periodNumber))
            throw new InvalidOperationException("Delete the events of the later periods before changing how the match was decided.");
    }

    private FloorballMovedGoal? MoveDecidingGoal(int periodNumber, FloorballGoalType goalType)
    {
        if (HomeScore == AwayScore || GoalEvents.Any(g => g.PeriodNumber == periodNumber))
            return null;

        Guid? winnerId = HomeScore > AwayScore ? HomeTeamId : AwayTeamId;
        List<FloorballGoal> goals = GoalEvents
            .OrderByDescending(g => g.PeriodNumber)
            .ThenByDescending(g => g.TimeInSeconds)
            .ThenByDescending(g => g.CreatedAt)
            .ToList();
        FloorballGoal? deciding = goals.FirstOrDefault(g => g.TeamId == winnerId
                && g.GoalType is FloorballGoalType.Overtime or FloorballGoalType.Shootout)
            ?? goals.FirstOrDefault();

        if (Math.Abs(HomeScore - AwayScore) != 1 || deciding == null || deciding.TeamId != winnerId)
            throw new InvalidOperationException("The score must be level without the deciding goal. Correct the goals first.");

        Guid? previousGoalieId = deciding.GoalieId;
        AdjustScore(deciding.TeamId, deciding.PeriodNumber, increment: false);
        deciding.MoveToPeriod(periodNumber, goalType);
        AdjustScore(deciding.TeamId, periodNumber, increment: true);
        deciding.ChargeToGoalie(goalType == FloorballGoalType.Shootout
            ? null
            : previousGoalieId ?? ResolveChargedGoalieId(deciding.TeamId, periodNumber, goalType));

        return new FloorballMovedGoal(deciding, previousGoalieId);
    }

    /// <summary>
    /// Resolves the goalie who is charged with a goal. Own goals, empty-net goals and shootout
    /// goals are not charged to anyone.
    /// </summary>
    private Guid? ResolveChargedGoalieId(Guid scoringTeamId, int periodNumber, FloorballGoalType? goalType)
    {
        if (periodNumber == ShootoutPeriodNumber
            || goalType is FloorballGoalType.OwnGoal or FloorballGoalType.EmptyNet or FloorballGoalType.Shootout)
        {
            return null;
        }

        return scoringTeamId == HomeTeamId ? AwayActiveGoalieId : HomeActiveGoalieId;
    }

    /// <summary>
    /// Completes the match
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress</exception>
    public void Complete()
    {
        if (Status != FloorballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot complete a match with status {Status}.");

        // Playoff matches must have a winner: overtime/shootout codepaths increment scores on the
        // OT/SO period scores and feed back into HomeScore/AwayScore, so an equal final score here
        // means the tie was never resolved. Bracket advancement relies on a unique winner.
        if (PlayoffRound != null && HomeScore == AwayScore)
            throw new InvalidOperationException("Playoff matches cannot end in a draw. Record overtime or shootout result first.");

        FinishCompletion();
    }

    /// <summary>
    /// Completes the match with a final score and no events. Used when only the result is known,
    /// so the match does not need to be started, and no players, goalies or officials are needed.
    /// The regular periods stay 0-0; an overtime or shootout decision adds that period with the
    /// one deciding goal.
    /// </summary>
    /// <param name="homeGoals">Home team goals.</param>
    /// <param name="awayGoals">Away team goals.</param>
    /// <param name="decision">How the match was decided.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match state or the score does not allow it.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a goal count is negative.</exception>
    public void EnterFinalResult(int homeGoals, int awayGoals, MatchDecision decision)
    {
        if (Status is not (FloorballMatchStatus.Scheduled or FloorballMatchStatus.InProgress or FloorballMatchStatus.Postponed))
            throw new InvalidOperationException($"Cannot enter a final result when match status is {Status}.");
        if (HomeTeamId is null || AwayTeamId is null)
            throw new InvalidOperationException("Both teams must be set before the result can be entered.");
        if (homeGoals < 0)
            throw new ArgumentOutOfRangeException(nameof(homeGoals), "Goals cannot be negative.");
        if (awayGoals < 0)
            throw new ArgumentOutOfRangeException(nameof(awayGoals), "Goals cannot be negative.");
        if (_events.Count > 0)
            throw new InvalidOperationException("The match already has events. Record the rest of the match with events, or delete them first.");

        bool isDraw = homeGoals == awayGoals;
        switch (decision)
        {
            case MatchDecision.Regulation:
                if (isDraw && PlayoffRound != null)
                    throw new InvalidOperationException("Playoff matches cannot end in a draw.");
                break;
            case MatchDecision.Overtime:
                if (!MatchRules.AllowOvertime)
                    throw new InvalidOperationException("Overtime is not allowed by the match rules.");
                if (Math.Abs(homeGoals - awayGoals) != 1)
                    throw new InvalidOperationException("A match decided in overtime must end with a one-goal difference.");
                break;
            case MatchDecision.Shootout:
                if (!MatchRules.AllowShootout)
                    throw new InvalidOperationException("Shootout is not allowed by the match rules.");
                if (Math.Abs(homeGoals - awayGoals) != 1)
                    throw new InvalidOperationException("A match decided in a shootout must end with a one-goal difference.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision.");
        }

        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfPeriods);
        WentToOvertime = decision == MatchDecision.Overtime;
        WentToShootout = decision == MatchDecision.Shootout;
        HomeScore = homeGoals;
        AwayScore = awayGoals;
        IsResultOnly = true;

        if (decision != MatchDecision.Regulation)
        {
            int extraPeriod = decision == MatchDecision.Overtime ? OvertimePeriodNumber : ShootoutPeriodNumber;
            EnsurePeriodScore(extraPeriod);
            FloorballPeriodScore deciding = _periodScores.First(ps => ps.PeriodNumber == extraPeriod);
            if (homeGoals > awayGoals)
                deciding.IncrementHomeScore();
            else
                deciding.IncrementAwayScore();
        }

        FinishCompletion();
    }

    private void FinishCompletion()
    {
        Status = FloorballMatchStatus.Completed;

        // A completed match has no open periods. The desk typically finishes straight from the
        // overtime or shootout period without an explicit EndPeriod call, so close them here.
        foreach (FloorballPeriodScore periodScore in _periodScores.Where(ps => !ps.IsCompleted))
        {
            periodScore.Complete();
        }

        // Record that the match has been officiated by all referees
        foreach (FloorballReferee referee in _officials)
        {
            referee.RecordMatchOfficiated();
        }
    }

    /// <summary>
    /// Cancels the match
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match is already completed</exception>
    public void Cancel()
    {
        if (Status == FloorballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed match.");
            
        Status = FloorballMatchStatus.Cancelled;
    }

    /// <summary>
    /// Reactivates a cancelled match back to Scheduled status
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match is not cancelled</exception>
    public void Reactivate()
    {
        if (Status != FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException("Can only reactivate a cancelled match.");

        Status = FloorballMatchStatus.Scheduled;
    }

    /// <summary>
    /// Puts a match that was started by mistake back to Scheduled. Only allowed while the match is
    /// in progress, the score is 0-0 and nothing has been recorded, so no statistics need undoing.
    /// Overtime and shootout periods are removed and the regular periods are reopened.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress, has a score, or has events.</exception>
    public void RevertToScheduled()
    {
        if (Status != FloorballMatchStatus.InProgress)
            throw new InvalidOperationException($"Only a match in progress can be reverted to not started. Current status: {Status}.");
        if (HomeScore != 0 || AwayScore != 0)
            throw new InvalidOperationException("Only a match with a 0-0 score can be reverted to not started.");
        if (_events.Count > 0)
            throw new InvalidOperationException("A match with recorded events cannot be reverted to not started. Delete the events first.");

        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfPeriods);
        foreach (FloorballPeriodScore periodScore in _periodScores)
        {
            periodScore.Reopen();
        }

        WentToOvertime = false;
        WentToShootout = false;
        Status = FloorballMatchStatus.Scheduled;
    }

    /// <summary>
    /// Reopens a previously completed match back into the InProgress state so the operator can
    /// continue recording events or correct mistakes (e.g. when the match was finished by
    /// accident). The caller is responsible for reverting any per-match aggregates that were
    /// applied at completion time (team/player/goalie season statistics, playoff propagation,
    /// tournament championship) — see <c>ReopenFloorballMatchHandler</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match is not completed.</exception>
    public void ReopenFromCompleted()
    {
        if (Status != FloorballMatchStatus.Completed)
            throw new InvalidOperationException($"Can only reopen a completed match. Current status: {Status}.");

        if (IsResultOnly)
        {
            // A result entered without events has nothing to continue from: start again at 0-0.
            ClearResultOnly();
        }

        Status = FloorballMatchStatus.InProgress;
    }

    /// <summary>
    /// Clears a final result that was entered without events, back to 0-0 with open periods.
    /// </summary>
    private void ClearResultOnly()
    {
        HomeScore = 0;
        AwayScore = 0;
        WentToOvertime = false;
        WentToShootout = false;
        IsResultOnly = false;
        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfPeriods);
        foreach (FloorballPeriodScore periodScore in _periodScores)
        {
            periodScore.Reopen();
        }
    }

    /// <summary>
    /// Deletes a goal event from the match
    /// </summary>
    /// <param name="goalEventId">The ID of the goal event to delete</param>
    /// <returns>The deleted goal event</returns>
    /// <exception cref="ArgumentException">Thrown when the goal event is not found</exception>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in a state that allows deleting goals</exception>
    public FloorballGoal DeleteGoalEvent(Guid goalEventId)
    {
        if (Status == FloorballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot delete goal events from a completed match.");

        // Find the goal event
        FloorballGoal? goalEvent = _events.OfType<FloorballGoal>().FirstOrDefault(g => g.Id == goalEventId);
        if (goalEvent == null)
            throw new ArgumentException($"Goal event with ID {goalEventId} not found in this match.", nameof(goalEventId));

        // Remove the goal event
        _events.Remove(goalEvent);
        AdjustScore(goalEvent.TeamId, goalEvent.PeriodNumber, increment: false);

        return goalEvent;
    }

    /// <summary>
    /// Deletes a penalty event from the match
    /// </summary>
    /// <param name="penaltyEventId">The ID of the penalty event to delete</param>
    /// <returns>The deleted penalty event</returns>
    /// <exception cref="ArgumentException">Thrown when the penalty event is not found</exception>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in a state that allows deleting penalties</exception>
    public FloorballPenalty DeletePenaltyEvent(Guid penaltyEventId)
    {
        if (Status == FloorballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot delete penalty events from a completed match.");

        // Find the penalty event
        FloorballPenalty? penaltyEvent = _events.OfType<FloorballPenalty>().FirstOrDefault(p => p.Id == penaltyEventId);
        if (penaltyEvent == null)
            throw new ArgumentException($"Penalty event with ID {penaltyEventId} not found in this match.", nameof(penaltyEventId));

        // Remove the penalty event
        _events.Remove(penaltyEvent);

        return penaltyEvent;
    }

    /// <summary>
    /// Deletes a save event from the match
    /// </summary>
    /// <param name="saveEventId">The ID of the save event to delete</param>
    /// <returns>The deleted save event</returns>
    /// <exception cref="ArgumentException">Thrown when the save event is not found</exception>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in a state that allows deleting saves</exception>
    public FloorballSave DeleteSaveEvent(Guid saveEventId)
    {
        if (Status != FloorballMatchStatus.InProgress)
            throw new InvalidOperationException("Cannot delete save events unless match is in progress.");

        // Find the save event
        FloorballSave? saveEvent = _events.OfType<FloorballSave>().FirstOrDefault(s => s.Id == saveEventId);
        if (saveEvent == null)
            throw new ArgumentException($"Save event with ID {saveEventId} not found in this match.", nameof(saveEventId));

        // Remove the save event
        _events.Remove(saveEvent);

        // No direct score changes for saves

        return saveEvent;
    }

    public void EndPeriod(int periodNumber)
    {
        EnsureInProgress("end a period");
        if (periodNumber < 1 || periodNumber > ShootoutPeriodNumber)
            throw new ArgumentOutOfRangeException(nameof(periodNumber));

        FloorballPeriodScore? periodScore = _periodScores.FirstOrDefault(ps => ps.PeriodNumber == periodNumber);

        if(periodScore == null)
            throw new InvalidOperationException($"Period {periodNumber} has not been started.");

        periodScore.Complete();
    }

    /// <summary>
    /// Sets the active goalie for a team participating in this match.
    /// </summary>
    /// <param name="teamId">The ID of the team (must be home or away)</param>
    /// <param name="goalieId">The ID of the goalie to set as active</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not in progress or scheduled</exception>
    /// <exception cref="ArgumentException">Thrown when the team is not part of this match or the goalie is not on the team</exception>
    public void SetActiveGoalie(Guid teamId, Guid goalieId)
    {
        if (Status != FloorballMatchStatus.InProgress && Status != FloorballMatchStatus.Scheduled)
            throw new InvalidOperationException("Cannot change goalie when match is not in progress or scheduled.");

        // Match the team by ID only after confirming the slot is actually assigned. Otherwise a
        // teamless match would let a caller pass an arbitrary teamId and trigger a confusing
        // "not participating" message — being explicit about the missing slot is clearer.
        if (HomeTeamId.HasValue && teamId == HomeTeamId.Value)
        {
            ValidatePlayerOnRoster(HomeTeam!, goalieId, "Goalie");
            HomeActiveGoalieId = goalieId;
        }
        else if (AwayTeamId.HasValue && teamId == AwayTeamId.Value)
        {
            ValidatePlayerOnRoster(AwayTeam!, goalieId, "Goalie");
            AwayActiveGoalieId = goalieId;
        }
        else
        {
            throw new ArgumentException("Team is not participating in this match.", nameof(teamId));
        }
    }

    /// <summary>
    /// Gets the active goalie ID for a specific team
    /// </summary>
    /// <param name="teamId">The team ID</param>
    /// <returns>The active goalie ID, or null if no goalie is set</returns>
    public Guid? GetActiveGoalieId(Guid teamId)
    {
        if (HomeTeamId.HasValue && teamId == HomeTeamId.Value)
            return HomeActiveGoalieId;
        else if (AwayTeamId.HasValue && teamId == AwayTeamId.Value)
            return AwayActiveGoalieId;
        else
            throw new ArgumentException("Team is not participating in this match.", nameof(teamId));
    }

    /// <summary>
    /// Replaces the active field player lineup for a single team and optionally updates the active
    /// goalie in the same operation. Each selection carries the per-match role (Forward, Center
    /// or Defender) so the same player can be deployed differently across matches without
    /// mutating their player profile. Players are validated against the team's full roster but
    /// are not required to be marked active in their player profile (that flag governs season
    /// eligibility, not per-match availability). The goalie, when supplied, is also validated
    /// against the roster.
    /// </summary>
    /// <param name="teamId">Team to update (must be home or away).</param>
    /// <param name="selections">Player selections (player ID + per-match role). Pass an empty collection to clear the lineup.</param>
    /// <param name="goalieId">Optional goalie player ID. Pass <c>null</c> to leave the current goalie untouched.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match status disallows lineup changes.</exception>
    /// <exception cref="ArgumentException">Thrown when the team is not part of this match, or any provided player is invalid.</exception>
    public void SetActiveRoster(Guid teamId, IEnumerable<ActivePlayerSelection> selections, Guid? goalieId)
    {
        ArgumentNullException.ThrowIfNull(selections);

        if (Status != FloorballMatchStatus.Scheduled && Status != FloorballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot change active roster when match status is {Status}.");

        FloorballTeam team;
        if (HomeTeamId.HasValue && teamId == HomeTeamId.Value)
            team = HomeTeam!;
        else if (AwayTeamId.HasValue && teamId == AwayTeamId.Value)
            team = AwayTeam!;
        else
            throw new ArgumentException("Team is not participating in this match.", nameof(teamId));

        // De-duplicate by player ID — if the same player appears twice with different roles,
        // the first entry wins (callers should not send duplicates, but we tolerate it).
        List<ActivePlayerSelection> distinctSelections = selections
            .GroupBy(s => s.PlayerId)
            .Select(g => g.First())
            .ToList();

        if (distinctSelections.Any(s => s.PlayerId == Guid.Empty))
            throw new ArgumentException("Player IDs cannot contain Guid.Empty.", nameof(selections));

        foreach (ActivePlayerSelection selection in distinctSelections)
        {
            ValidatePlayerOnRoster(team, selection.PlayerId, "Active player");
        }

        if (goalieId.HasValue && distinctSelections.Any(s => s.PlayerId == goalieId.Value))
            throw new ArgumentException("A player cannot be both an active field player and the active goalie.", nameof(selections));

        HashSet<Guid> keptPlayerIds = distinctSelections.Select(s => s.PlayerId).ToHashSet();
        if (goalieId.HasValue)
            keptPlayerIds.Add(goalieId.Value);
        FloorballMatchActivePlayer? droppedWithEvents = _activePlayers.FirstOrDefault(p =>
            p.TeamId == teamId && !keptPlayerIds.Contains(p.PlayerId) && HasEventsForPlayer(p.PlayerId));
        if (droppedWithEvents is not null)
        {
            throw new InvalidOperationException(
                $"Player {DescribeRosterPlayer(team, droppedWithEvents.PlayerId)} has recorded events in this match. Delete those events before removing the player from the lineup.");
        }

        _activePlayers.RemoveAll(p => p.TeamId == teamId);
        foreach (ActivePlayerSelection selection in distinctSelections)
        {
            _activePlayers.Add(new FloorballMatchActivePlayer(Id, teamId, selection.PlayerId, selection.Position));
        }

        if (goalieId.HasValue)
        {
            SetActiveGoalie(teamId, goalieId.Value);
        }
    }

    /// <summary>
    /// Sets tournament-specific metadata on this match
    /// </summary>
    public void SetTournamentInfo(FloorballTournamentStage stage, Guid? groupId = null)
    {
        TournamentStage = stage;
        TournamentGroupId = groupId;
    }

    /// <summary>
    /// Sets playoff bracket metadata on this match. Called by the bracket generator when the
    /// playoff stage is started so the read-side can render rounds, ordering and forward references.
    /// </summary>
    public void SetPlayoffInfo(
        FloorballPlayoffRound round,
        int matchOrder,
        Guid? nextMatchId,
        FloorballPlayoffSlot? nextMatchSlot,
        int? placementPosition = null,
        string? label = null)
    {
        if (round == FloorballPlayoffRound.None)
            throw new ArgumentException("A playoff match needs a round.", nameof(round));
        if (matchOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(matchOrder), "Playoff match order must be non-negative.");
        if (nextMatchId.HasValue != nextMatchSlot.HasValue)
            throw new ArgumentException("NextMatchId and NextMatchSlot must be provided together.");
        if (nextMatchId.HasValue && nextMatchId.Value == Id)
            throw new ArgumentException("A match cannot advance into itself.", nameof(nextMatchId));
        if (placementPosition.HasValue && round != FloorballPlayoffRound.PlacementGame)
            throw new ArgumentException("Only a placement game has a placing.", nameof(placementPosition));
        if (placementPosition is < 1)
            throw new ArgumentOutOfRangeException(nameof(placementPosition), "The placing must be at least 1.");
        string? trimmedLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        if (trimmedLabel is { Length: > 100 })
            throw new ArgumentException("The label can be at most 100 characters.", nameof(label));

        PlayoffRound = round;
        PlayoffMatchOrder = matchOrder;
        NextMatchId = nextMatchId;
        NextMatchSlot = nextMatchSlot;
        PlacementPosition = placementPosition;
        PlayoffLabel = trimmedLabel;
        TournamentStage = MapRoundToStage(round);
        TournamentGroupId = null;
    }

    /// <summary>
    /// Turns a group match into a playoff or placement match, for example when an admin entered a
    /// placement game as a group match. The match leaves the group and its standings. A played
    /// match keeps its result, so it must not be a draw.
    /// </summary>
    /// <param name="round">The playoff round.</param>
    /// <param name="matchOrder">The order of the match within the round.</param>
    /// <param name="placementPosition">The better placing at stake, for a placement game only.</param>
    /// <param name="label">An optional display name.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not a group match, is cancelled, or ended in a draw.</exception>
    public void ConvertToPlayoffMatch(FloorballPlayoffRound round, int matchOrder, int? placementPosition, string? label)
    {
        if (TournamentGroupId is null || PlayoffRound is not null)
            throw new InvalidOperationException("Only a group match can be turned into a playoff match.");
        if (Status == FloorballMatchStatus.Cancelled)
            throw new InvalidOperationException("A cancelled match cannot be turned into a playoff match.");
        if (Status == FloorballMatchStatus.Completed && HomeScore == AwayScore)
            throw new InvalidOperationException("A playoff match cannot end in a draw.");

        SetPlayoffInfo(round, matchOrder, null, null, placementPosition, label);
    }

    /// <summary>
    /// Removes the link to the match the winner advances to, for example when that match is deleted.
    /// </summary>
    public void UnlinkNextMatch()
    {
        NextMatchId = null;
        NextMatchSlot = null;
    }

    /// <summary>
    /// Assigns or clears a single team slot on this match. Used both by the playoff propagation
    /// pipeline when a feeder completes (<see cref="AssignPlayoffTeam"/> wraps this) and by the
    /// manual "assign teams to a scheduled match" admin command. Passing <c>null</c> clears the
    /// slot back to "to be determined", which is useful when the wrong team has been propagated
    /// and the admin needs to wait for a corrected feeder result.
    /// </summary>
    /// <param name="slot">The slot to update (Home or Away).</param>
    /// <param name="team">The new team for the slot, or <c>null</c> to clear it.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match status disallows team changes.</exception>
    /// <exception cref="ArgumentException">Thrown when the new team equals the team already in the opposite slot.</exception>
    public void AssignTeam(FloorballPlayoffSlot slot, FloorballTeam? team)
    {
        if (Status != FloorballMatchStatus.Scheduled && Status != FloorballMatchStatus.Postponed)
            throw new InvalidOperationException($"Cannot assign a team when match status is {Status}.");

        // Reject same-team conflicts against whichever team is currently in the opposite slot.
        if (team != null)
        {
            Guid? otherTeamId = slot == FloorballPlayoffSlot.Home ? AwayTeamId : HomeTeamId;
            if (otherTeamId.HasValue && otherTeamId.Value == team.Id)
                throw new ArgumentException("Home team and away team cannot be the same team.");
        }

        Guid? previousTeamId = slot == FloorballPlayoffSlot.Home ? HomeTeamId : AwayTeamId;

        if (slot == FloorballPlayoffSlot.Home)
        {
            HomeTeam = team;
            HomeTeamId = team?.Id;
        }
        else
        {
            AwayTeam = team;
            AwayTeamId = team?.Id;
        }

        // A replaced slot no longer belongs to the previous club. Drop that side's goalie and
        // active field players so the match page does not keep showing the old roster.
        if (previousTeamId != team?.Id)
        {
            if (slot == FloorballPlayoffSlot.Home)
                HomeActiveGoalieId = null;
            else
                AwayActiveGoalieId = null;

            if (previousTeamId.HasValue)
            {
                Guid previousTeamIdValue = previousTeamId.Value;
                _activePlayers.RemoveAll(player => player.TeamId == previousTeamIdValue);
            }
        }

        // Backfill the denormalized team IDs on each existing period score so per-period
        // statistics queries can still attribute scores to the correct team once the slot is set.
        Guid stampedId = team?.Id ?? Guid.Empty;
        foreach (FloorballPeriodScore ps in _periodScores)
        {
            ps.UpdateTeamId(slot, stampedId);
        }
    }

    /// <summary>
    /// Replaces a team slot on this playoff match. Thin wrapper around <see cref="AssignTeam"/>
    /// retained for call-site clarity in the playoff propagation handler; new callers should
    /// prefer <see cref="AssignTeam"/> directly.
    /// </summary>
    public void AssignPlayoffTeam(FloorballPlayoffSlot slot, FloorballTeam team)
    {
        ArgumentNullException.ThrowIfNull(team);
        AssignTeam(slot, team);
    }

    private static FloorballTournamentStage MapRoundToStage(FloorballPlayoffRound round) =>
        round switch
        {
            FloorballPlayoffRound.QuarterFinal => FloorballTournamentStage.Quarterfinal,
            FloorballPlayoffRound.SemiFinal => FloorballTournamentStage.Semifinal,
            FloorballPlayoffRound.ThirdPlaceMatch => FloorballTournamentStage.ThirdPlace,
            FloorballPlayoffRound.Final => FloorballTournamentStage.Final,
            FloorballPlayoffRound.PlacementGame => FloorballTournamentStage.Placement,
            _ => FloorballTournamentStage.None
        };

    // ── Private helpers ──────────────────────────────────────────────────

    /// <summary>
    /// Guards that the match is currently in progress.
    /// </summary>
    private void EnsureInProgress(string action)
    {
        if (Status != FloorballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot {action} when match status is {Status}.");
    }

    /// <summary>
    /// Validates that a player is on the given team's roster.
    /// </summary>
    /// <summary>
    /// Whether a goal, assist, penalty or missed penalty in this match points at the player.
    /// </summary>
    private bool HasEventsForPlayer(Guid playerId) =>
        _events.Any(e => e switch
        {
            FloorballGoal goal => goal.ScoringPlayerId == playerId
                || goal.AssistingPlayerId == playerId
                || goal.SecondaryAssistingPlayerId == playerId,
            FloorballPenalty penalty => penalty.PlayerId == playerId,
            FloorballMissedPenalty missedPenalty => missedPenalty.ShooterPlayerId == playerId,
            _ => false,
        });

    /// <summary>
    /// "#12" when the roster entry for this competition has a jersey number, otherwise a neutral label.
    /// </summary>
    private string DescribeRosterPlayer(FloorballTeam team, Guid playerId)
    {
        FloorballTeamPlayer? entry = team.Roster.FirstOrDefault(r => r.PlayerId == playerId && r.CompetitionId == CompetitionId)
            ?? team.Roster.FirstOrDefault(r => r.PlayerId == playerId);
        return entry?.JerseyNumber is int jersey ? $"#{jersey}" : "in the lineup";
    }

    private void ValidatePlayerOnRoster(FloorballTeam team, Guid playerId, string roleName)
    {
        if (!team.IsPlayerOnRoster(playerId, CompetitionId))
            throw new ArgumentException($"{roleName} is not on the team's roster for this competition.");
    }

    /// <summary>
    /// Adjusts match and period scores when a goal is added or removed.
    /// </summary>
    /// <param name="teamId">Scoring team id</param>
    /// <param name="periodNumber">Period the goal belongs to</param>
    /// <param name="increment">True to add, false to subtract</param>
    private void AdjustScore(Guid teamId, int periodNumber, bool increment)
    {
        bool isHome = teamId == HomeTeamId;

        if (isHome)
        {
            if (increment) HomeScore++; else HomeScore--;
        }
        else
        {
            if (increment) AwayScore++; else AwayScore--;
        }

        FloorballPeriodScore? periodScore = _periodScores.FirstOrDefault(ps => ps.PeriodNumber == periodNumber);
        if (periodScore != null)
        {
            if (isHome)
            {
                if (increment) periodScore.IncrementHomeScore(); else periodScore.DecrementHomeScore();
            }
            else
            {
                if (increment) periodScore.IncrementAwayScore(); else periodScore.DecrementAwayScore();
            }
        }
    }
}
