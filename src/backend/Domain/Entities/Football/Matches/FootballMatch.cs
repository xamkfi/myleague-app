using Domain.Entities.Football.Competitions;
using Domain.Entities.Football.Teams;
using Domain.Enums.Common;
using Domain.Enums.Football;
using Domain.ValueObjects.Football;

using Domain.Entities.Football.Officials;

namespace Domain.Entities.Football.Matches;

/// <summary>
/// Football match aggregate: score, events, halves, lineup, officials, and knockout metadata.
/// </summary>
public class FootballMatch : BaseEntity
{
    public FootballCompetition Competition { get; private set; }
    public Guid CompetitionId { get; private set; }
    public FootballTeam? HomeTeam { get; private set; }
    public Guid? HomeTeamId { get; private set; }
    public FootballTeam? AwayTeam { get; private set; }
    public Guid? AwayTeamId { get; private set; }
    public DateTime ScheduledDateTime { get; private set; }
    public string? Venue { get; private set; }
    public FootballMatchStatus Status { get; private set; }
    public int HomeScore { get; private set; }
    public int AwayScore { get; private set; }
    public bool WentToExtraTime { get; private set; }
    public bool WentToPenaltyShootout { get; private set; }
    public FootballMatchRules MatchRules { get; private set; }

    public IReadOnlyCollection<FootballMatchEvent> Events => _events.AsReadOnly();
    private readonly List<FootballMatchEvent> _events = new();

    public IReadOnlyCollection<FootballGoal> GoalEvents =>
        _events.OfType<FootballGoal>().ToList().AsReadOnly();

    public IReadOnlyCollection<FootballCard> CardEvents =>
        _events.OfType<FootballCard>().ToList().AsReadOnly();

    public IReadOnlyCollection<FootballSubstitution> SubstitutionEvents =>
        _events.OfType<FootballSubstitution>().ToList().AsReadOnly();

    public FootballTournamentStage? TournamentStage { get; private set; }
    public Guid? TournamentGroupId { get; private set; }
    public FootballPlayoffRound? PlayoffRound { get; private set; }
    public int? PlayoffMatchOrder { get; private set; }
    public Guid? NextMatchId { get; private set; }
    public FootballPlayoffSlot? NextMatchSlot { get; private set; }

    /// <summary>
    /// Gets the placing a placement game decides (for example 5 for the match for 5th place).
    /// </summary>
    public int? PlacementPosition { get; private set; }

    /// <summary>
    /// Gets an optional label shown for a playoff or placement match.
    /// </summary>
    public string? PlayoffLabel { get; private set; }

    /// <summary>
    /// Gets whether the final result was entered without match events.
    /// </summary>
    public bool IsResultOnly { get; private set; }

    /// <summary>
    /// Gets whether this match is part of the championship bracket (quarterfinal, semifinal,
    /// third-place match or final). Placement games are not.
    /// </summary>
    public bool IsChampionshipBracketMatch =>
        PlayoffRound is FootballPlayoffRound.QuarterFinal
            or FootballPlayoffRound.SemiFinal
            or FootballPlayoffRound.ThirdPlaceMatch
            or FootballPlayoffRound.Final;

    /// <summary>
    /// Gets whether the match needs at least one official before it can start: the match rules
    /// ask for it and, in a tournament, the tournament has not turned it off.
    /// </summary>
    public bool RequiresOfficialsToStart =>
        MatchRules.RequireOfficialsToStart
        && (Competition is not FootballTournament tournament || tournament.RequireOfficialsToStart);

    /// <summary>
    /// Gets whether the match needs a ready lineup for both teams before it can start. Tournaments
    /// can turn this off; other competitions always require it.
    /// </summary>
    public bool RequiresLineupToStart => Competition is not FootballTournament tournament || tournament.RequireLineupToStart;

    public IReadOnlyCollection<FootballReferee> Officials => _officials.AsReadOnly();
    private readonly List<FootballReferee> _officials = new();

    public IReadOnlyCollection<FootballMatchScorekeeper> Scorekeepers => _scorekeepers.AsReadOnly();
    private readonly List<FootballMatchScorekeeper> _scorekeepers = new();

    public IReadOnlyCollection<FootballPeriodScore> PeriodScores => _periodScores.AsReadOnly();
    private readonly List<FootballPeriodScore> _periodScores = new();

    public IReadOnlyCollection<FootballMatchLineupPlayer> Lineup => _lineup.AsReadOnly();
    private readonly List<FootballMatchLineupPlayer> _lineup = new();

    public IReadOnlyCollection<FootballMatchLineupPlayer> HomeOnFieldPlayers =>
        _lineup.Where(p => p.TeamId == HomeTeamId && p.IsOnField).ToList().AsReadOnly();

    public IReadOnlyCollection<FootballMatchLineupPlayer> AwayOnFieldPlayers =>
        _lineup.Where(p => p.TeamId == AwayTeamId && p.IsOnField).ToList().AsReadOnly();

    private FootballMatch()
    {
        Status = FootballMatchStatus.Scheduled;
        MatchRules = FootballMatchRules.Default();
        Competition = null!;
        Venue = string.Empty;
    }

    public FootballMatch(
        FootballCompetition competition,
        FootballTeam? homeTeam,
        FootballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue)
        : this(Guid.NewGuid(), competition, homeTeam, awayTeam, scheduledDateTime, venue)
    {
    }

    public FootballMatch(
        Guid id,
        FootballCompetition competition,
        FootballTeam? homeTeam,
        FootballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue)
        : this(id, competition, homeTeam, awayTeam, scheduledDateTime, venue, matchRulesOverride: null)
    {
    }

    private FootballMatch(
        Guid id,
        FootballCompetition competition,
        FootballTeam? homeTeam,
        FootballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue,
        FootballMatchRules? matchRulesOverride)
    {
        ArgumentNullException.ThrowIfNull(competition);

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
        Status = FootballMatchStatus.Scheduled;
        MatchRules = matchRulesOverride ?? CloneRules(competition.MatchRules);

        Guid homeIdForPeriods = homeTeam?.Id ?? Guid.Empty;
        Guid awayIdForPeriods = awayTeam?.Id ?? Guid.Empty;
        for (int i = 1; i <= MatchRules.NumberOfHalves; i++)
        {
            _periodScores.Add(new FootballPeriodScore(Id, i, homeIdForPeriods, awayIdForPeriods));
        }
    }

    public static FootballMatch CreatePlayoffMatch(
        Guid id,
        FootballCompetition competition,
        FootballTeam? homeTeam,
        FootballTeam? awayTeam,
        DateTime scheduledDateTime,
        string? venue,
        FootballMatchRules playoffMatchRules)
    {
        ArgumentNullException.ThrowIfNull(playoffMatchRules);
        return new FootballMatch(id, competition, homeTeam, awayTeam, scheduledDateTime, venue, playoffMatchRules);
    }

    public void ChangeCompetition(FootballCompetition competition)
    {
        ArgumentNullException.ThrowIfNull(competition);
        Competition = competition;
        CompetitionId = competition.Id;
    }

    public void ChangeTeams(FootballTeam? homeTeam, FootballTeam? awayTeam)
    {
        if (homeTeam != null && awayTeam != null && homeTeam == awayTeam)
            throw new ArgumentException("Home team and away team cannot be the same team.");

        bool homeChanges = HomeTeamId != homeTeam?.Id;
        bool awayChanges = AwayTeamId != awayTeam?.Id;

        if (homeChanges)
            AssignTeam(FootballPlayoffSlot.Home, null);
        if (awayChanges)
            AssignTeam(FootballPlayoffSlot.Away, null);
        if (homeChanges && homeTeam != null)
            AssignTeam(FootballPlayoffSlot.Home, homeTeam);
        if (awayChanges && awayTeam != null)
            AssignTeam(FootballPlayoffSlot.Away, awayTeam);
    }

    public void ChangeVenue(string venue)
    {
        ArgumentNullException.ThrowIfNull(venue);
        Venue = venue;
    }

    public void Reschedule(DateTime newDateTime, string? newVenue = null)
    {
        if (Status != FootballMatchStatus.Scheduled && Status != FootballMatchStatus.Postponed)
            throw new InvalidOperationException($"Cannot reschedule a match with status {Status}.");

        ScheduledDateTime = newDateTime;
        if (!string.IsNullOrWhiteSpace(newVenue))
            Venue = newVenue;
        Status = FootballMatchStatus.Scheduled;
    }

    public void Postpone()
    {
        if (Status != FootballMatchStatus.Scheduled)
            throw new InvalidOperationException($"Cannot postpone a match with status {Status}.");
        Status = FootballMatchStatus.Postponed;
    }

    public void Start()
    {
        if (Status != FootballMatchStatus.Scheduled)
            throw new InvalidOperationException($"Cannot start a match with status {Status}.");

        if (HomeTeamId is null || AwayTeamId is null)
            throw new InvalidOperationException("Cannot start a match until both teams have been assigned.");

        if (RequiresOfficialsToStart && _officials.Count == 0)
            throw new InvalidOperationException("Cannot start a match without officials.");

        if (RequiresLineupToStart)
        {
            EnsureLineupReady(HomeTeamId.Value, "home");
            EnsureLineupReady(AwayTeamId.Value, "away");
        }

        Status = FootballMatchStatus.InProgress;
    }

    public FootballGoal RecordGoal(
        FootballTeam scoringTeam,
        FootballPlayer scoringPlayer,
        FootballPlayer? assistingPlayer,
        int periodNumber,
        int timeInSeconds,
        FootballGoalType? goalType = null,
        string? description = null)
    {
        EnsureInProgress("record a goal");
        ArgumentNullException.ThrowIfNull(scoringTeam);
        ArgumentNullException.ThrowIfNull(scoringPlayer);
        EnsureValidPeriod(periodNumber);

        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");

        if (scoringTeam.Id != HomeTeamId && scoringTeam.Id != AwayTeamId)
            throw new ArgumentException("Scoring team is not participating in this match.", nameof(scoringTeam));

        bool isOwnGoal = goalType == FootballGoalType.OwnGoal;
        FootballTeam scorerTeam = isOwnGoal ? OpponentOf(scoringTeam) : scoringTeam;
        ValidatePlayerOnRoster(scorerTeam, scoringPlayer.Id, "Scoring player");

        if (assistingPlayer != null)
        {
            if (isOwnGoal)
                throw new ArgumentException("Own goals cannot have an assist.", nameof(assistingPlayer));
            ValidatePlayerOnRoster(scoringTeam, assistingPlayer.Id, "Assisting player");
        }

        FootballGoalType? mappedType = goalType;
        if (mappedType is null && MatchRules.IsExtraTimePeriod(periodNumber))
            mappedType = FootballGoalType.ExtraTime;
        if (mappedType is null && MatchRules.IsPenaltyShootoutPeriod(periodNumber))
            mappedType = FootballGoalType.PenaltyShootout;

        FootballGoal goalEvent = new(
            Id,
            scoringTeam.Id,
            scoringPlayer.Id,
            assistingPlayer?.Id,
            periodNumber,
            timeInSeconds,
            mappedType,
            description);

        _events.Add(goalEvent);
        AdjustScore(scoringTeam.Id, periodNumber, increment: true);
        return goalEvent;
    }

    public FootballCard RecordCard(
        FootballTeam team,
        FootballPlayer player,
        FootballCardType cardType,
        int periodNumber,
        int timeInSeconds,
        string? description = null)
    {
        EnsureInProgress("record a card");
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(player);
        EnsureValidPeriod(periodNumber);

        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (team.Id != HomeTeamId && team.Id != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(team));

        ValidatePlayerOnRoster(team, player.Id, "Carded player");

        FootballMatchLineupPlayer? lineupPlayer = _lineup.FirstOrDefault(p => p.TeamId == team.Id && p.PlayerId == player.Id);
        if (lineupPlayer is { IsSentOff: true })
            throw new InvalidOperationException("Cannot show a card to a player who has already been sent off.");

        FootballCardType effectiveType = cardType;
        if (cardType == FootballCardType.Yellow && HasUnconvertedYellow(team.Id, player.Id))
            effectiveType = FootballCardType.SecondYellow;

        FootballCard cardEvent = new(
            Id,
            team.Id,
            player.Id,
            effectiveType,
            periodNumber,
            timeInSeconds,
            description);
        _events.Add(cardEvent);

        if (cardEvent.ResultsInSendingOff && lineupPlayer != null)
            lineupPlayer.SendOff();

        return cardEvent;
    }

    public FootballSubstitution RecordSubstitution(
        FootballTeam team,
        FootballPlayer playerOff,
        FootballPlayer playerOn,
        int periodNumber,
        int timeInSeconds,
        string? description = null)
    {
        EnsureInProgress("record a substitution");
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(playerOff);
        ArgumentNullException.ThrowIfNull(playerOn);
        EnsureValidPeriod(periodNumber);

        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (team.Id != HomeTeamId && team.Id != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(team));
        if (MatchRules.IsPenaltyShootoutPeriod(periodNumber))
            throw new InvalidOperationException("Substitutions are not allowed during a penalty shootout.");

        ValidatePlayerOnRoster(team, playerOff.Id, "Player going off");
        ValidatePlayerOnRoster(team, playerOn.Id, "Player coming on");

        FootballMatchLineupPlayer offEntry = GetLineupEntry(team.Id, playerOff.Id, "Player going off");
        FootballMatchLineupPlayer onEntry = GetLineupEntry(team.Id, playerOn.Id, "Player coming on");

        if (offEntry.IsSentOff)
            throw new InvalidOperationException("A sent-off player cannot be substituted.");
        if (!offEntry.IsOnField)
            throw new InvalidOperationException("Player going off is not currently on the field.");
        if (onEntry.IsOnField)
            throw new InvalidOperationException("Player coming on is already on the field.");
        if (onEntry.IsSentOff)
            throw new InvalidOperationException("A sent-off player cannot come on.");

        if (!MatchRules.HasUnlimitedSubstitutions)
        {
            int used = _events.OfType<FootballSubstitution>().Count(s => s.TeamId == team.Id);
            if (used >= MatchRules.MaxSubstitutions)
                throw new InvalidOperationException($"Team has already used all {MatchRules.MaxSubstitutions} substitutions.");
        }

        offEntry.TakeOffField();
        onEntry.PutOnField();

        FootballSubstitution substitution = new(
            Id,
            team.Id,
            playerOff.Id,
            playerOn.Id,
            periodNumber,
            timeInSeconds,
            description);
        _events.Add(substitution);
        return substitution;
    }

    /// <summary>
    /// Records a missed penalty kick, in play or in the shootout. The score is not affected.
    /// </summary>
    public FootballMissedPenalty RecordMissedPenalty(
        FootballTeam team,
        FootballPlayer shooter,
        int periodNumber,
        int timeInSeconds)
    {
        EnsureInProgress("record a missed penalty");
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(shooter);
        EnsureValidPeriod(periodNumber);

        if (timeInSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(timeInSeconds), "Time must be non-negative.");
        if (team.Id != HomeTeamId && team.Id != AwayTeamId)
            throw new ArgumentException("Team is not participating in this match.", nameof(team));

        ValidatePlayerOnRoster(team, shooter.Id, "Shooter");

        FootballMissedPenalty missedPenalty = new(Id, team.Id, shooter.Id, periodNumber, timeInSeconds);
        _events.Add(missedPenalty);
        return missedPenalty;
    }

    /// <summary>
    /// Deletes a missed penalty kick from the match.
    /// </summary>
    public FootballMissedPenalty DeleteMissedPenaltyEvent(Guid missedPenaltyEventId)
    {
        EnsureInProgress("delete a missed penalty");

        FootballMissedPenalty? missedPenalty = _events.OfType<FootballMissedPenalty>()
            .FirstOrDefault(e => e.Id == missedPenaltyEventId);
        if (missedPenalty == null)
            throw new ArgumentException($"Missed penalty event with ID {missedPenaltyEventId} not found in this match.", nameof(missedPenaltyEventId));

        _events.Remove(missedPenalty);
        return missedPenalty;
    }

    /// <summary>
    /// Whether a team conceded no goals. Penalty shootout goals do not count.
    /// </summary>
    public bool HasCleanSheet(Guid teamId)
    {
        bool isHome = teamId == HomeTeamId;
        FootballPeriodScore? shootout = _periodScores
            .FirstOrDefault(ps => MatchRules.IsPenaltyShootoutPeriod(ps.PeriodNumber));
        int conceded = isHome
            ? AwayScore - (shootout?.AwayScore ?? 0)
            : HomeScore - (shootout?.HomeScore ?? 0);

        return conceded <= 0;
    }

    public void AddOfficial(FootballReferee referee)
    {
        ArgumentNullException.ThrowIfNull(referee);
        if (Status == FootballMatchStatus.Completed || Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot add officials to a match with status {Status}.");
        if (_officials.Contains(referee))
            return;
        _officials.Add(referee);
    }

    public void RemoveOfficial(Guid refereeId)
    {
        if (Status == FootballMatchStatus.Completed || Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot remove officials from a match with status {Status}.");

        FootballReferee? existing = _officials.FirstOrDefault(o => o.Id == refereeId);
        if (existing == null)
            return;

        if (MatchRules.RequireOfficialsToStart && _officials.Count <= 1 && Status == FootballMatchStatus.InProgress)
            throw new InvalidOperationException("Cannot remove the last official from an in-progress match.");

        _officials.Remove(existing);
    }

    public void SetOfficials(IEnumerable<FootballReferee> officials)
    {
        ArgumentNullException.ThrowIfNull(officials);
        if (Status == FootballMatchStatus.Completed || Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot update officials when match status is {Status}.");

        List<FootballReferee> refs = officials.Distinct().ToList();
        if (MatchRules.RequireOfficialsToStart && refs.Count == 0)
            throw new InvalidOperationException("Match must have at least one official.");

        _officials.Clear();
        _officials.AddRange(refs);
    }

    /// <summary>
    /// Adds a scorekeeper (toimitsija) to the match. Adding the same person twice is a no-op.
    /// </summary>
    public void AddScorekeeper(Guid personId)
    {
        if (Status == FootballMatchStatus.Completed || Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot add scorekeepers to a match with status {Status}.");

        if (_scorekeepers.Any(s => s.PersonId == personId))
            return;

        _scorekeepers.Add(new FootballMatchScorekeeper(personId));
    }

    /// <summary>
    /// Removes a scorekeeper (toimitsija) from the match. Scorekeepers are optional, so the list may become empty.
    /// </summary>
    public void RemoveScorekeeper(Guid personId)
    {
        if (Status == FootballMatchStatus.Completed || Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException($"Cannot remove scorekeepers from a match with status {Status}.");

        FootballMatchScorekeeper? existing = _scorekeepers.FirstOrDefault(s => s.PersonId == personId);
        if (existing is null)
            return;

        _scorekeepers.Remove(existing);
    }

    public void RecordExtraTime()
    {
        if (!MatchRules.AllowExtraTime)
            throw new InvalidOperationException("Extra time is not allowed by the match rules.");

        WentToExtraTime = true;
        for (int i = 0; i < MatchRules.ExtraTimeHalfCount; i++)
            EnsurePeriodScore(MatchRules.ExtraTimeStartPeriodNumber + i);
    }

    public void RecordPenaltyShootout()
    {
        if (!MatchRules.AllowPenaltyShootout)
            throw new InvalidOperationException("Penalty shootout is not allowed by the match rules.");

        WentToPenaltyShootout = true;
        EnsurePeriodScore(MatchRules.PenaltyShootoutPeriodNumber);
    }

    /// <summary>
    /// Adds the score row of an extra period. The row starts from the goals already recorded in the
    /// period, because events can be recorded before the period itself is marked as played.
    /// </summary>
    private void EnsurePeriodScore(int periodNumber)
    {
        if (_periodScores.Any(ps => ps.PeriodNumber == periodNumber))
            return;

        FootballPeriodScore periodScore = new FootballPeriodScore(
            Id, periodNumber, HomeTeamId ?? Guid.Empty, AwayTeamId ?? Guid.Empty);
        periodScore.UpdateHomeScore(GoalEvents.Count(g => g.PeriodNumber == periodNumber && g.TeamId == HomeTeamId));
        periodScore.UpdateAwayScore(GoalEvents.Count(g => g.PeriodNumber == periodNumber && g.TeamId == AwayTeamId));
        _periodScores.Add(periodScore);
    }

    /// <summary>
    /// Corrects the phase of play that decided the match, so the standings award the right points.
    /// When the score is not level and the target phase has no goals yet, the deciding goal is moved
    /// there: the goal already typed as extra time/shootout, otherwise the last goal of the match.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the match state does not allow the decision</exception>
    public void SetDecidedIn(MatchDecision decision)
    {
        EnsureInProgress("change how the match was decided");

        switch (decision)
        {
            case MatchDecision.Regulation:
                EnsureNoEventsAfterPeriod(MatchRules.NumberOfHalves);
                _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfHalves);
                WentToExtraTime = false;
                WentToPenaltyShootout = false;
                break;

            case MatchDecision.Overtime:
                RecordExtraTime();
                MoveDecidingGoal(MatchRules.ExtraTimeStartPeriodNumber, MatchRules.IsExtraTimePeriod, FootballGoalType.ExtraTime);
                EnsureNoEventsAfterPeriod(MatchRules.PenaltyShootoutPeriodNumber - 1);
                _periodScores.RemoveAll(ps => ps.PeriodNumber >= MatchRules.PenaltyShootoutPeriodNumber);
                WentToPenaltyShootout = false;
                break;

            case MatchDecision.Shootout:
                RecordPenaltyShootout();
                MoveDecidingGoal(MatchRules.PenaltyShootoutPeriodNumber, MatchRules.IsPenaltyShootoutPeriod, FootballGoalType.PenaltyShootout);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision.");
        }
    }

    private void EnsureNoEventsAfterPeriod(int periodNumber)
    {
        if (_events.Any(e => e.PeriodNumber > periodNumber))
            throw new InvalidOperationException("Delete the events of the later periods before changing how the match was decided.");
    }

    private void MoveDecidingGoal(int periodNumber, Func<int, bool> isTargetPeriod, FootballGoalType goalType)
    {
        List<FootballGoal> goals = _events.OfType<FootballGoal>()
            .OrderByDescending(g => g.PeriodNumber)
            .ThenByDescending(g => g.TimeInSeconds)
            .ThenByDescending(g => g.CreatedAt)
            .ToList();
        if (HomeScore == AwayScore || goals.Any(g => isTargetPeriod(g.PeriodNumber)))
            return;

        Guid? winnerId = HomeScore > AwayScore ? HomeTeamId : AwayTeamId;
        FootballGoal? deciding = goals.FirstOrDefault(g => g.TeamId == winnerId
                && g.GoalType is FootballGoalType.ExtraTime or FootballGoalType.PenaltyShootout)
            ?? goals.FirstOrDefault();

        if (Math.Abs(HomeScore - AwayScore) != 1 || deciding == null || deciding.TeamId != winnerId)
            throw new InvalidOperationException("The score must be level without the deciding goal. Correct the goals first.");

        // An own goal keeps its type: the scorer plays for the other team.
        FootballGoalType movedType = deciding.IsOwnGoal ? FootballGoalType.OwnGoal : goalType;
        AdjustScore(deciding.TeamId, deciding.PeriodNumber, increment: false);
        deciding.MoveToPeriod(periodNumber, movedType);
        AdjustScore(deciding.TeamId, periodNumber, increment: true);
    }

    public void Complete()
    {
        if (Status != FootballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot complete a match with status {Status}.");

        if (PlayoffRound != null && HomeScore == AwayScore)
            throw new InvalidOperationException("Playoff matches cannot end in a draw. Record extra time or a penalty shootout result first.");

        FinishCompletion();
    }

    /// <summary>
    /// Completes the match with a final score and no events. Used when only the result is known,
    /// so the match does not need to be started, and no lineups or officials are needed. The halves
    /// stay 0-0; an extra time or penalty shootout decision adds that period with the one deciding goal.
    /// </summary>
    /// <param name="homeGoals">Home team goals.</param>
    /// <param name="awayGoals">Away team goals.</param>
    /// <param name="decision">How the match was decided (overtime means extra time, shootout means penalties).</param>
    /// <exception cref="InvalidOperationException">Thrown when the match state or the score does not allow it.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a goal count is negative.</exception>
    public void EnterFinalResult(int homeGoals, int awayGoals, MatchDecision decision)
    {
        if (Status is not (FootballMatchStatus.Scheduled or FootballMatchStatus.InProgress or FootballMatchStatus.Postponed))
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
                if (!MatchRules.AllowExtraTime)
                    throw new InvalidOperationException("Extra time is not allowed by the match rules.");
                if (isDraw)
                    throw new InvalidOperationException("A match decided in extra time cannot end in a draw.");
                break;
            case MatchDecision.Shootout:
                if (!MatchRules.AllowPenaltyShootout)
                    throw new InvalidOperationException("Penalty shootout is not allowed by the match rules.");
                if (Math.Abs(homeGoals - awayGoals) != 1)
                    throw new InvalidOperationException("A match decided in a penalty shootout must end with a one-goal difference.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision.");
        }

        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfHalves);
        WentToExtraTime = decision is MatchDecision.Overtime or MatchDecision.Shootout;
        WentToPenaltyShootout = decision == MatchDecision.Shootout;
        HomeScore = homeGoals;
        AwayScore = awayGoals;
        IsResultOnly = true;

        if (decision == MatchDecision.Shootout)
        {
            for (int i = 0; i < MatchRules.ExtraTimeHalfCount; i++)
                EnsurePeriodScore(MatchRules.ExtraTimeStartPeriodNumber + i);
            EnsurePeriodScore(MatchRules.PenaltyShootoutPeriodNumber);
            FootballPeriodScore deciding = _periodScores.First(ps => ps.PeriodNumber == MatchRules.PenaltyShootoutPeriodNumber);
            if (homeGoals > awayGoals)
                deciding.IncrementHomeScore();
            else
                deciding.IncrementAwayScore();
        }
        else if (decision == MatchDecision.Overtime)
        {
            for (int i = 0; i < MatchRules.ExtraTimeHalfCount; i++)
                EnsurePeriodScore(MatchRules.ExtraTimeStartPeriodNumber + i);
        }

        FinishCompletion();
    }

    private void FinishCompletion()
    {
        Status = FootballMatchStatus.Completed;
        foreach (FootballReferee referee in _officials)
            referee.RecordMatchOfficiated();
    }

    public void Cancel()
    {
        if (Status == FootballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed match.");
        Status = FootballMatchStatus.Cancelled;
    }

    public void Reactivate()
    {
        if (Status != FootballMatchStatus.Cancelled)
            throw new InvalidOperationException("Can only reactivate a cancelled match.");
        Status = FootballMatchStatus.Scheduled;
    }

    /// <summary>
    /// Puts a match that was started by mistake back to Scheduled. Only allowed while the match is
    /// in progress, the score is 0-0 and nothing has been recorded, so no statistics need undoing.
    /// Extra time and shootout periods are removed and the halves are reopened.
    /// </summary>
    public void RevertToScheduled()
    {
        if (Status != FootballMatchStatus.InProgress)
            throw new InvalidOperationException($"Only a match in progress can be reverted to not started. Current status: {Status}.");
        if (HomeScore != 0 || AwayScore != 0)
            throw new InvalidOperationException("Only a match with a 0-0 score can be reverted to not started.");
        if (_events.Count > 0)
            throw new InvalidOperationException("A match with recorded events cannot be reverted to not started. Delete the events first.");

        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfHalves);
        foreach (FootballPeriodScore periodScore in _periodScores)
            periodScore.Reopen();

        WentToExtraTime = false;
        WentToPenaltyShootout = false;
        Status = FootballMatchStatus.Scheduled;
    }

    public void ReopenFromCompleted()
    {
        if (Status != FootballMatchStatus.Completed)
            throw new InvalidOperationException($"Can only reopen a completed match. Current status: {Status}.");

        if (IsResultOnly)
        {
            // A result entered without events has nothing to continue from: start again at 0-0.
            ClearResultOnly();
        }

        Status = FootballMatchStatus.InProgress;
    }

    /// <summary>
    /// Clears a final result that was entered without events, back to 0-0 with open halves.
    /// </summary>
    private void ClearResultOnly()
    {
        HomeScore = 0;
        AwayScore = 0;
        WentToExtraTime = false;
        WentToPenaltyShootout = false;
        IsResultOnly = false;
        _periodScores.RemoveAll(ps => ps.PeriodNumber > MatchRules.NumberOfHalves);
        foreach (FootballPeriodScore periodScore in _periodScores)
            periodScore.Reopen();
    }

    public FootballGoal DeleteGoalEvent(Guid goalEventId)
    {
        if (Status == FootballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot delete goal events from a completed match.");

        FootballGoal? goalEvent = _events.OfType<FootballGoal>().FirstOrDefault(g => g.Id == goalEventId);
        if (goalEvent == null)
            throw new ArgumentException($"Goal event with ID {goalEventId} not found in this match.", nameof(goalEventId));

        _events.Remove(goalEvent);
        AdjustScore(goalEvent.TeamId, goalEvent.PeriodNumber, increment: false);
        return goalEvent;
    }

    public FootballCard DeleteCardEvent(Guid cardEventId)
    {
        if (Status == FootballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot delete card events from a completed match.");

        FootballCard? cardEvent = _events.OfType<FootballCard>().FirstOrDefault(c => c.Id == cardEventId);
        if (cardEvent == null)
            throw new ArgumentException($"Card event with ID {cardEventId} not found in this match.", nameof(cardEventId));

        _events.Remove(cardEvent);

        if (cardEvent.ResultsInSendingOff)
        {
            FootballMatchLineupPlayer? lineupPlayer = _lineup.FirstOrDefault(
                p => p.TeamId == cardEvent.TeamId && p.PlayerId == cardEvent.PlayerId);
            if (lineupPlayer != null && !HasSendingOffRemaining(cardEvent.TeamId, cardEvent.PlayerId))
                lineupPlayer.ClearSendingOff();
        }

        return cardEvent;
    }

    public FootballSubstitution DeleteSubstitutionEvent(Guid substitutionEventId)
    {
        if (Status == FootballMatchStatus.Completed)
            throw new InvalidOperationException("Cannot delete substitution events from a completed match.");

        FootballSubstitution? substitution = _events.OfType<FootballSubstitution>()
            .FirstOrDefault(s => s.Id == substitutionEventId);
        if (substitution == null)
            throw new ArgumentException($"Substitution event with ID {substitutionEventId} not found in this match.", nameof(substitutionEventId));

        FootballMatchLineupPlayer offEntry = GetLineupEntry(substitution.TeamId, substitution.PlayerOffId, "Player who went off");
        FootballMatchLineupPlayer onEntry = GetLineupEntry(substitution.TeamId, substitution.PlayerOnId, "Player who came on");
        if (!onEntry.IsSentOff)
        {
            onEntry.TakeOffField();
            offEntry.PutOnField();
        }

        _events.Remove(substitution);
        return substitution;
    }

    public void EndPeriod(int periodNumber)
    {
        EnsureInProgress("end a period");
        EnsureValidPeriod(periodNumber);

        FootballPeriodScore? periodScore = _periodScores.FirstOrDefault(ps => ps.PeriodNumber == periodNumber);
        if (periodScore == null)
            throw new InvalidOperationException($"Period {periodNumber} has not been started.");
        periodScore.Complete();
    }

    public void SetLineup(Guid teamId, IEnumerable<FootballLineupSelection> selections)
    {
        ArgumentNullException.ThrowIfNull(selections);
        if (Status != FootballMatchStatus.Scheduled && Status != FootballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot change lineup when match status is {Status}.");

        FootballTeam team = ResolveParticipatingTeam(teamId);

        List<FootballLineupSelection> distinct = selections
            .GroupBy(s => s.PlayerId)
            .Select(g => g.First())
            .ToList();

        if (distinct.Any(s => s.PlayerId == Guid.Empty))
            throw new ArgumentException("Player IDs cannot contain Guid.Empty.", nameof(selections));

        foreach (FootballLineupSelection selection in distinct)
            ValidatePlayerOnRoster(team, selection.PlayerId, "Lineup player");

        Dictionary<Guid, FootballMatchLineupPlayer> existingByPlayer = _lineup
            .Where(p => p.TeamId == teamId)
            .ToDictionary(p => p.PlayerId);

        HashSet<Guid> keptPlayerIds = distinct.Select(s => s.PlayerId).ToHashSet();
        Guid droppedWithEvents = existingByPlayer.Keys.FirstOrDefault(playerId =>
            !keptPlayerIds.Contains(playerId) && HasEventsForPlayer(playerId));
        if (droppedWithEvents != Guid.Empty)
        {
            throw new InvalidOperationException(
                $"Player {DescribeRosterPlayer(team, droppedWithEvents)} has recorded events in this match. Delete those events before removing the player from the lineup.");
        }

        _lineup.RemoveAll(p => p.TeamId == teamId);
        foreach (FootballLineupSelection selection in distinct)
        {
            FootballMatchLineupPlayer entry = new(Id, teamId, selection.PlayerId, selection.Position, selection.IsOnField);
            if (existingByPlayer.TryGetValue(selection.PlayerId, out FootballMatchLineupPlayer? previous) && previous.IsSentOff)
                entry.SendOff();
            _lineup.Add(entry);
        }
    }

    public void SetTournamentInfo(FootballTournamentStage stage, Guid? groupId = null)
    {
        TournamentStage = stage;
        TournamentGroupId = groupId;
    }

    public void SetPlayoffInfo(
        FootballPlayoffRound round,
        int matchOrder,
        Guid? nextMatchId,
        FootballPlayoffSlot? nextMatchSlot,
        int? placementPosition = null,
        string? label = null)
    {
        if (round == FootballPlayoffRound.None)
            throw new ArgumentException("A playoff match needs a round.", nameof(round));
        if (matchOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(matchOrder), "Playoff match order must be non-negative.");
        if (nextMatchId.HasValue != nextMatchSlot.HasValue)
            throw new ArgumentException("NextMatchId and NextMatchSlot must be provided together.");
        if (nextMatchId.HasValue && nextMatchId.Value == Id)
            throw new ArgumentException("A match cannot advance into itself.", nameof(nextMatchId));
        if (placementPosition.HasValue && round != FootballPlayoffRound.PlacementGame)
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
    public void ConvertToPlayoffMatch(FootballPlayoffRound round, int matchOrder, int? placementPosition, string? label)
    {
        if (TournamentGroupId is null || PlayoffRound is not null)
            throw new InvalidOperationException("Only a group match can be turned into a playoff match.");
        if (Status == FootballMatchStatus.Cancelled)
            throw new InvalidOperationException("A cancelled match cannot be turned into a playoff match.");
        if (Status == FootballMatchStatus.Completed && HomeScore == AwayScore)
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

    public void AssignTeam(FootballPlayoffSlot slot, FootballTeam? team)
    {
        if (Status != FootballMatchStatus.Scheduled && Status != FootballMatchStatus.Postponed)
            throw new InvalidOperationException($"Cannot assign a team when match status is {Status}.");

        if (team != null)
        {
            Guid? otherTeamId = slot == FootballPlayoffSlot.Home ? AwayTeamId : HomeTeamId;
            if (otherTeamId.HasValue && otherTeamId.Value == team.Id)
                throw new ArgumentException("Home team and away team cannot be the same team.");
        }

        Guid? previousTeamId = slot == FootballPlayoffSlot.Home ? HomeTeamId : AwayTeamId;

        if (slot == FootballPlayoffSlot.Home)
        {
            HomeTeam = team;
            HomeTeamId = team?.Id;
        }
        else
        {
            AwayTeam = team;
            AwayTeamId = team?.Id;
        }

        if (previousTeamId != team?.Id && previousTeamId.HasValue)
        {
            Guid previousTeamIdValue = previousTeamId.Value;
            _lineup.RemoveAll(player => player.TeamId == previousTeamIdValue);
        }

        Guid stampedId = team?.Id ?? Guid.Empty;
        foreach (FootballPeriodScore ps in _periodScores)
            ps.UpdateTeamId(slot, stampedId);
    }

    public void AssignPlayoffTeam(FootballPlayoffSlot slot, FootballTeam team)
    {
        ArgumentNullException.ThrowIfNull(team);
        AssignTeam(slot, team);
    }

    private static FootballTournamentStage MapRoundToStage(FootballPlayoffRound round) =>
        round switch
        {
            FootballPlayoffRound.QuarterFinal => FootballTournamentStage.Quarterfinal,
            FootballPlayoffRound.SemiFinal => FootballTournamentStage.Semifinal,
            FootballPlayoffRound.ThirdPlaceMatch => FootballTournamentStage.ThirdPlace,
            FootballPlayoffRound.Final => FootballTournamentStage.Final,
            FootballPlayoffRound.PlacementGame => FootballTournamentStage.Placement,
            _ => FootballTournamentStage.None
        };

    private void EnsureInProgress(string action)
    {
        if (Status != FootballMatchStatus.InProgress)
            throw new InvalidOperationException($"Cannot {action} when match status is {Status}.");
    }

    private void EnsureValidPeriod(int periodNumber)
    {
        if (periodNumber < 1 || periodNumber > MatchRules.MaxPeriodNumber)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), $"Period number must be between 1 and {MatchRules.MaxPeriodNumber}.");
    }

    /// <summary>
    /// Whether a goal, assist, card, substitution or missed penalty in this match points at the player.
    /// </summary>
    private bool HasEventsForPlayer(Guid playerId) =>
        _events.Any(e => e switch
        {
            FootballGoal goal => goal.ScoringPlayerId == playerId || goal.AssistingPlayerId == playerId,
            FootballCard card => card.PlayerId == playerId,
            FootballSubstitution substitution => substitution.PlayerOffId == playerId || substitution.PlayerOnId == playerId,
            FootballMissedPenalty missedPenalty => missedPenalty.ShooterPlayerId == playerId,
            _ => false,
        });

    /// <summary>
    /// "#12" when the roster entry for this competition has a jersey number, otherwise a neutral label.
    /// </summary>
    private string DescribeRosterPlayer(FootballTeam team, Guid playerId)
    {
        FootballTeamPlayer? entry = team.Roster.FirstOrDefault(r => r.PlayerId == playerId && r.CompetitionId == CompetitionId)
            ?? team.Roster.FirstOrDefault(r => r.PlayerId == playerId);
        return entry?.JerseyNumber is int jersey ? $"#{jersey}" : "in the lineup";
    }

    private void ValidatePlayerOnRoster(FootballTeam team, Guid playerId, string roleName)
    {
        if (!team.IsPlayerOnRoster(playerId, CompetitionId))
            throw new ArgumentException($"{roleName} is not on the team's roster for this competition.");
    }

    private FootballTeam ResolveParticipatingTeam(Guid teamId)
    {
        if (HomeTeamId.HasValue && teamId == HomeTeamId.Value)
            return HomeTeam!;
        if (AwayTeamId.HasValue && teamId == AwayTeamId.Value)
            return AwayTeam!;
        throw new ArgumentException("Team is not participating in this match.", nameof(teamId));
    }

    private FootballTeam OpponentOf(FootballTeam team)
    {
        if (HomeTeamId.HasValue && team.Id == HomeTeamId.Value)
            return AwayTeam ?? throw new InvalidOperationException("Away team is not assigned.");
        if (AwayTeamId.HasValue && team.Id == AwayTeamId.Value)
            return HomeTeam ?? throw new InvalidOperationException("Home team is not assigned.");
        throw new ArgumentException("Team is not participating in this match.", nameof(team));
    }

    private FootballMatchLineupPlayer GetLineupEntry(Guid teamId, Guid playerId, string roleName)
    {
        FootballMatchLineupPlayer? entry = _lineup.FirstOrDefault(p => p.TeamId == teamId && p.PlayerId == playerId);
        if (entry == null)
            throw new InvalidOperationException($"{roleName} is not in the match squad.");
        return entry;
    }

    private void EnsureLineupReady(Guid teamId, string side)
    {
        List<FootballMatchLineupPlayer> lineup = _lineup.Where(p => p.TeamId == teamId).ToList();
        if (lineup.Count == 0)
            throw new InvalidOperationException($"Cannot start: {side} team has no players in the lineup.");

        if (MatchRules.RequireGoalkeeper && lineup.All(p => p.Position != FootballPosition.Goalkeeper))
            throw new InvalidOperationException($"Cannot start: {side} team must have a goalkeeper in the lineup.");
    }

    private bool HasUnconvertedYellow(Guid teamId, Guid playerId)
    {
        List<FootballCard> cards = _events.OfType<FootballCard>()
            .Where(c => c.TeamId == teamId && c.PlayerId == playerId)
            .ToList();
        int yellows = cards.Count(c => c.CardType == FootballCardType.Yellow);
        int secondYellows = cards.Count(c => c.CardType == FootballCardType.SecondYellow);
        return yellows > secondYellows;
    }

    private bool HasSendingOffRemaining(Guid teamId, Guid playerId) =>
        _events.OfType<FootballCard>().Any(c =>
            c.TeamId == teamId && c.PlayerId == playerId && c.ResultsInSendingOff);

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

        FootballPeriodScore? periodScore = _periodScores.FirstOrDefault(ps => ps.PeriodNumber == periodNumber);
        if (periodScore == null)
            return;

        if (isHome)
        {
            if (increment) periodScore.IncrementHomeScore(); else periodScore.DecrementHomeScore();
        }
        else
        {
            if (increment) periodScore.IncrementAwayScore(); else periodScore.DecrementAwayScore();
        }
    }

    private static FootballMatchRules CloneRules(FootballMatchRules source) =>
        new(
            source.NumberOfHalves,
            source.HalfDurationMinutes,
            source.PlayersOnField,
            source.RequireGoalkeeper,
            source.MaxSubstitutions,
            source.RequireOfficialsToStart,
            source.AllowExtraTime,
            source.ExtraTimeHalfCount == 0 ? 2 : source.ExtraTimeHalfCount,
            source.ExtraTimeHalfDurationMinutes == 0 ? 15 : source.ExtraTimeHalfDurationMinutes,
            source.AllowPenaltyShootout);
}
