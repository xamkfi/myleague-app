using Domain.Entities.Hockey.Competitions;
using Domain.Entities.Hockey.Matches.Events;
using Domain.Entities.Hockey.Teams;
using Domain.Enums.Common;
using Domain.Enums.Hockey.Competitions;
using Domain.Enums.Hockey.Matches;
using Domain.Enums.Hockey.Teams;
using Domain.ValueObjects.Hockey.Rules;

namespace Domain.Entities.Hockey.Matches;

/// <summary>
/// Hockey match aggregate. Home/away truth lives in <see cref="MatchTeams"/>
/// (<see cref="HockeyTeamSlot"/>), not as separate HomeTeamId / AwayTeamId columns.
/// A match may be a standalone scrimmage (<see cref="CompetitionId"/> null) or belong
/// to an optional competition, division, tournament group and/or playoff series.
/// </summary>
public class HockeyMatch : BaseEntity
{
    public Guid? CompetitionId { get; private set; }
    public HockeyCompetition? Competition { get; private set; }

    public Guid? CompetitionDivisionId { get; private set; }
    public HockeyCompetitionDivision? CompetitionDivision { get; private set; }

    public Guid? TournamentGroupId { get; private set; }
    public HockeyTournamentGroup? TournamentGroup { get; private set; }

    public Guid? PlayoffSeriesId { get; private set; }
    public HockeyPlayoffSeries? PlayoffSeries { get; private set; }

    public HockeyPlayoffRound? PlayoffRound { get; private set; }
    public int? PlayoffMatchOrder { get; private set; }
    public Guid? NextMatchId { get; private set; }
    public HockeyTeamSlot? NextMatchSlot { get; private set; }

    /// <summary>Gets the placing a placement game decides (for example 5). Null for other matches.</summary>
    public int? PlacementPosition { get; private set; }

    /// <summary>Gets an optional label shown for a playoff or placement match.</summary>
    public string? PlayoffLabel { get; private set; }

    /// <summary>
    /// Gets whether the final result was entered without match events. Such a match has only the
    /// final score, no goals, penalties or period breakdown.
    /// </summary>
    public bool IsResultOnly { get; private set; }

    public DateTime ScheduledStartTime { get; private set; }
    public DateTime? ActualStartTime { get; private set; }
    public DateTime? ActualEndTime { get; private set; }
    public string? Venue { get; private set; }

    public HockeyMatchType MatchType { get; private set; }
    public HockeyMatchStatus Status { get; private set; }
    public HockeyMatchResultType? ResultType { get; private set; }
    public HockeyMatchRules MatchRules { get; private set; } = null!;

    public bool CountsTowardStandings { get; private set; }
    public bool CountsTowardPlayerStatistics { get; private set; }
    public bool CountsTowardTeamStatistics { get; private set; }
    public bool CountsTowardGoalieStatistics { get; private set; }
    public bool UsesLineManagement { get; private set; }

    public int CurrentPeriodNumber { get; private set; }
    public bool WentToOvertime { get; private set; }
    public bool WentToShootout { get; private set; }

    public IReadOnlyCollection<HockeyMatchTeam> MatchTeams => _matchTeams.AsReadOnly();
    private readonly List<HockeyMatchTeam> _matchTeams = new();

    public IReadOnlyCollection<HockeyMatchOfficial> Officials => _officials.AsReadOnly();
    private readonly List<HockeyMatchOfficial> _officials = new();

    public IReadOnlyCollection<HockeyMatchScorekeeper> Scorekeepers => _scorekeepers.AsReadOnly();
    private readonly List<HockeyMatchScorekeeper> _scorekeepers = new();

    public IReadOnlyCollection<HockeyPeriodScore> PeriodScores => _periodScores.AsReadOnly();
    private readonly List<HockeyPeriodScore> _periodScores = new();

    public IReadOnlyCollection<HockeyMatchEvent> Events => _events.AsReadOnly();
    private readonly List<HockeyMatchEvent> _events = new();

    /// <summary>Gets the home side match-team, if assigned.</summary>
    public HockeyMatchTeam? HomeMatchTeam =>
        _matchTeams.FirstOrDefault(t => t.TeamSlot == HockeyTeamSlot.Home);

    /// <summary>Gets the away side match-team, if assigned.</summary>
    public HockeyMatchTeam? AwayMatchTeam =>
        _matchTeams.FirstOrDefault(t => t.TeamSlot == HockeyTeamSlot.Away);

    /// <summary>Computed home team id from <see cref="HomeMatchTeam"/>.</summary>
    public Guid? HomeTeamId => HomeMatchTeam?.TeamId;

    /// <summary>Computed away team id from <see cref="AwayMatchTeam"/>.</summary>
    public Guid? AwayTeamId => AwayMatchTeam?.TeamId;

    /// <summary>Computed home score from <see cref="HomeMatchTeam"/> goals (0 if unassigned).</summary>
    public int HomeScore => HomeMatchTeam?.Goals ?? 0;

    /// <summary>Computed away score from <see cref="AwayMatchTeam"/> goals (0 if unassigned).</summary>
    public int AwayScore => AwayMatchTeam?.Goals ?? 0;

    private HockeyMatch() { }

    public HockeyMatch(
        DateTime scheduledStartTime,
        HockeyMatchType matchType,
        HockeyMatchRules? matchRules = null,
        Guid? competitionId = null,
        Guid? competitionDivisionId = null,
        Guid? tournamentGroupId = null,
        Guid? playoffSeriesId = null,
        string? venue = null,
        bool countsTowardStandings = true,
        bool countsTowardPlayerStatistics = true,
        bool countsTowardTeamStatistics = true,
        bool countsTowardGoalieStatistics = true,
        bool usesLineManagement = false)
    {
        if (competitionId == Guid.Empty)
            throw new ArgumentException("Competition id cannot be empty.", nameof(competitionId));
        if (competitionDivisionId == Guid.Empty)
            throw new ArgumentException("Competition division id cannot be empty.", nameof(competitionDivisionId));
        if (tournamentGroupId == Guid.Empty)
            throw new ArgumentException("Tournament group id cannot be empty.", nameof(tournamentGroupId));
        if (playoffSeriesId == Guid.Empty)
            throw new ArgumentException("Playoff series id cannot be empty.", nameof(playoffSeriesId));

        if (competitionId is null)
        {
            if (competitionDivisionId is not null || tournamentGroupId is not null || playoffSeriesId is not null)
                throw new InvalidOperationException("Division, tournament group and playoff series require a competition.");
        }

        ScheduledStartTime = scheduledStartTime;
        MatchType = matchType;
        MatchRules = matchRules ?? HockeyMatchRules.Default();
        CompetitionId = competitionId;
        CompetitionDivisionId = competitionDivisionId;
        TournamentGroupId = tournamentGroupId;
        PlayoffSeriesId = playoffSeriesId;
        Venue = venue;
        CountsTowardStandings = countsTowardStandings;
        CountsTowardPlayerStatistics = countsTowardPlayerStatistics;
        CountsTowardTeamStatistics = countsTowardTeamStatistics;
        CountsTowardGoalieStatistics = countsTowardGoalieStatistics;
        UsesLineManagement = usesLineManagement;
        Status = HockeyMatchStatus.Scheduled;
        CurrentPeriodNumber = 0;
    }

    /// <summary>
    /// Assigns home or away side. At most one team per slot.
    /// When the match has a <see cref="CompetitionId"/>, <paramref name="competitionTeam"/> is required
    /// and must belong to that competition and the given <paramref name="teamId"/>.
    /// For standalone matches, competition team must not be provided.
    /// </summary>
    public HockeyMatchTeam AssignMatchTeam(
        Guid teamId,
        HockeyTeamSlot slot,
        HockeyCompetitionTeam? competitionTeam = null,
        bool tracksOnIcePlayers = false)
    {
        if (teamId == Guid.Empty)
            throw new ArgumentException("Team id cannot be empty.", nameof(teamId));
        if (slot is not (HockeyTeamSlot.Home or HockeyTeamSlot.Away))
            throw new ArgumentException("Match team slot must be Home or Away.", nameof(slot));

        if (_matchTeams.Any(t => t.TeamSlot == slot))
            throw new InvalidOperationException($"A {slot} team is already assigned to this match.");

        if (_matchTeams.Any(t => t.TeamId == teamId))
            throw new InvalidOperationException("Team is already assigned to the other side of this match.");

        Guid? competitionTeamId = null;
        if (CompetitionId is Guid competitionId)
        {
            if (competitionTeam is not HockeyCompetitionTeam assignedTeam)
                throw new ArgumentNullException(nameof(competitionTeam));
            if (assignedTeam.CompetitionId != competitionId)
                throw new InvalidOperationException("Competition team must belong to the same competition as the match.");
            if (assignedTeam.TeamId != teamId)
                throw new InvalidOperationException("Competition team must reference the same team id.");
            if (!assignedTeam.IsActive)
                throw new InvalidOperationException("Competition team is not active.");

            competitionTeamId = assignedTeam.Id;
        }
        else if (competitionTeam is not null)
        {
            throw new InvalidOperationException("Standalone matches cannot reference a competition team.");
        }

        HockeyMatchTeam matchTeam = new(Id, teamId, slot, competitionTeamId, tracksOnIcePlayers);
        _matchTeams.Add(matchTeam);
        return matchTeam;
    }

    public HockeyMatchOfficial AddOfficial(Guid officialId, HockeyOfficialRole role, bool isMainOfficial = false)
    {
        if (officialId == Guid.Empty)
            throw new ArgumentException("Official id cannot be empty.", nameof(officialId));
        if (_officials.Any(o => o.OfficialId == officialId))
            throw new InvalidOperationException("Official is already assigned to this match.");

        HockeyMatchOfficial matchOfficial = new(Id, officialId, role, isMainOfficial);
        _officials.Add(matchOfficial);
        return matchOfficial;
    }

    public void RemoveOfficial(Guid officialId)
    {
        if (Status is HockeyMatchStatus.Finished
            or HockeyMatchStatus.Cancelled
            or HockeyMatchStatus.Postponed
            or HockeyMatchStatus.Forfeit)
        {
            throw new InvalidOperationException($"Cannot remove officials from a match with status {Status}.");
        }

        HockeyMatchOfficial? existing = _officials.FirstOrDefault(o => o.OfficialId == officialId);
        if (existing is null)
            return;

        _officials.Remove(existing);
    }

    /// <summary>
    /// Adds a scorekeeper (toimitsija) to the match. Adding the same person twice is a no-op.
    /// </summary>
    public void AddScorekeeper(Guid personId)
    {
        EnsureCanModifyScorekeepers();

        if (_scorekeepers.Any(s => s.PersonId == personId))
            return;

        _scorekeepers.Add(new HockeyMatchScorekeeper(personId));
    }

    /// <summary>
    /// Removes a scorekeeper (toimitsija) from the match. Scorekeepers are optional, so the list may become empty.
    /// </summary>
    public void RemoveScorekeeper(Guid personId)
    {
        EnsureCanModifyScorekeepers();

        HockeyMatchScorekeeper? existing = _scorekeepers.FirstOrDefault(s => s.PersonId == personId);
        if (existing is null)
            return;

        _scorekeepers.Remove(existing);
    }

    private void EnsureCanModifyScorekeepers()
    {
        if (Status is HockeyMatchStatus.Finished
            or HockeyMatchStatus.Cancelled
            or HockeyMatchStatus.Postponed
            or HockeyMatchStatus.Forfeit)
        {
            throw new InvalidOperationException($"Cannot modify scorekeepers when the match status is {Status}.");
        }
    }

    public HockeyPeriodScore AddPeriodScore(int periodNumber, HockeyPeriodType periodType)
    {
        HockeyMatchTeam home = HomeMatchTeam
            ?? throw new InvalidOperationException("Home team must be assigned before adding period scores.");
        HockeyMatchTeam away = AwayMatchTeam
            ?? throw new InvalidOperationException("Away team must be assigned before adding period scores.");

        if (_periodScores.Any(p => p.PeriodNumber == periodNumber))
            throw new InvalidOperationException($"Period score for period {periodNumber} already exists.");

        HockeyPeriodScore periodScore = new(Id, periodNumber, periodType, home.Id, away.Id);
        _periodScores.Add(periodScore);
        RecalculatePeriodGoals();
        return periodScore;
    }

    /// <summary>
    /// Recounts each period row's goals from the goal events, so period scores always match the events.
    /// </summary>
    public void RecalculatePeriodGoals()
    {
        List<HockeyGoal> goals = _events.OfType<HockeyGoal>().ToList();
        foreach (HockeyPeriodScore periodScore in _periodScores)
        {
            int homeGoals = goals.Count(g =>
                g.PeriodNumber == periodScore.PeriodNumber && g.ScoringMatchTeamId == periodScore.HomeMatchTeamId);
            int awayGoals = goals.Count(g =>
                g.PeriodNumber == periodScore.PeriodNumber && g.ScoringMatchTeamId == periodScore.AwayMatchTeamId);
            periodScore.SetGoals(homeGoals, awayGoals);
        }
    }

    public void UpdateVenue(string? venue) => Venue = venue;

    public void UpdateScheduledStartTime(DateTime scheduledStartTime) => ScheduledStartTime = scheduledStartTime;

    /// <summary>
    /// Sets the match status. A finished match that goes back into play loses its stored result and end
    /// time, so finishing it again derives them from the corrected score.
    /// </summary>
    public void SetStatus(HockeyMatchStatus status)
    {
        bool reopened = Status == HockeyMatchStatus.Finished
            && status is HockeyMatchStatus.InProgress
                or HockeyMatchStatus.Intermission
                or HockeyMatchStatus.Overtime
                or HockeyMatchStatus.Shootout;
        Status = status;
        if (reopened)
        {
            ResultType = null;
            ActualEndTime = null;
            if (IsResultOnly)
            {
                // A result entered without events has nothing to continue from: start again at 0-0.
                foreach (HockeyMatchTeam matchTeam in _matchTeams)
                {
                    matchTeam.SetGoals(0);
                }
                WentToOvertime = false;
                WentToShootout = false;
                IsResultOnly = false;
            }
        }
    }

    /// <summary>
    /// Finishes the match with a final score and no events. Used when only the result is known, so
    /// the match does not need to be started and no players, goalies or officials are needed.
    /// </summary>
    /// <param name="homeGoals">Home team goals.</param>
    /// <param name="awayGoals">Away team goals.</param>
    /// <param name="decision">How the match was decided.</param>
    /// <param name="finishedAt">When the result was entered; now when null.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match state or the score does not allow it.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a goal count is negative.</exception>
    public void EnterFinalResult(int homeGoals, int awayGoals, MatchDecision decision, DateTime? finishedAt = null)
    {
        if (Status is HockeyMatchStatus.Finished or HockeyMatchStatus.Cancelled or HockeyMatchStatus.Forfeit)
            throw new InvalidOperationException($"Cannot enter a final result when match status is {Status}.");
        if (HomeMatchTeam is null || AwayMatchTeam is null)
            throw new InvalidOperationException("Both teams must be set before the result can be entered.");
        if (homeGoals < 0)
            throw new ArgumentOutOfRangeException(nameof(homeGoals), "Goals cannot be negative.");
        if (awayGoals < 0)
            throw new ArgumentOutOfRangeException(nameof(awayGoals), "Goals cannot be negative.");
        if (_events.Any(e => e is not HockeyPeriodEvent))
            throw new InvalidOperationException("The match already has events. Record the rest of the match with events, or delete them first.");

        switch (decision)
        {
            case MatchDecision.Regulation:
                if (homeGoals == awayGoals && IsPlayoffBracketMatch)
                    throw new InvalidOperationException("Playoff matches cannot end in a draw.");
                break;
            case MatchDecision.Overtime:
            case MatchDecision.Shootout:
                if (Math.Abs(homeGoals - awayGoals) != 1)
                    throw new InvalidOperationException("A match decided in overtime or a shootout must end with a one-goal difference.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision.");
        }

        HomeMatchTeam.SetGoals(homeGoals);
        AwayMatchTeam.SetGoals(awayGoals);
        WentToOvertime = decision == MatchDecision.Overtime;
        WentToShootout = decision == MatchDecision.Shootout;
        IsResultOnly = true;
        ResultType = null;
        ActualStartTime ??= finishedAt ?? DateTime.UtcNow;
        MarkFinished(finishedAt);
    }

    public void SetResultType(HockeyMatchResultType? resultType) => ResultType = resultType;

    public void MarkStarted(DateTime? actualStartTime = null)
    {
        ActualStartTime = actualStartTime ?? DateTime.UtcNow;
        if (Status == HockeyMatchStatus.Scheduled || Status == HockeyMatchStatus.Warmup)
            Status = HockeyMatchStatus.InProgress;
        if (CurrentPeriodNumber < 1)
            CurrentPeriodNumber = 1;
    }

    /// <summary>
    /// Puts a match that was started by mistake back to Scheduled. Only allowed while the match is
    /// live, the score is 0-0 and nothing but period start/end markers has been recorded.
    /// Returns the removed period events so the caller can delete them from the store.
    /// </summary>
    public IReadOnlyList<HockeyMatchEvent> RevertToScheduled()
    {
        if (Status is not (HockeyMatchStatus.Warmup
            or HockeyMatchStatus.InProgress
            or HockeyMatchStatus.Intermission
            or HockeyMatchStatus.Overtime
            or HockeyMatchStatus.Shootout))
        {
            throw new InvalidOperationException($"Only a live match can be reverted to not started. Current status: {Status}.");
        }
        if (HomeScore != 0 || AwayScore != 0)
            throw new InvalidOperationException("Only a match with a 0-0 score can be reverted to not started.");
        if (_events.Any(e => e is not HockeyPeriodEvent))
            throw new InvalidOperationException("A match with recorded events cannot be reverted to not started. Delete the events first.");

        List<HockeyMatchEvent> removedEvents = _events.ToList();
        _events.Clear();
        _periodScores.Clear();
        ActualStartTime = null;
        ActualEndTime = null;
        ResultType = null;
        CurrentPeriodNumber = 0;
        WentToOvertime = false;
        WentToShootout = false;
        Status = HockeyMatchStatus.Scheduled;
        return removedEvents;
    }

    public void MarkFinished(DateTime? actualEndTime = null, HockeyMatchResultType? resultType = null)
    {
        if (IsPlayoffBracketMatch && HomeScore == AwayScore)
        {
            throw new InvalidOperationException("Playoff matches cannot end in a draw.");
        }

        ActualEndTime = actualEndTime ?? DateTime.UtcNow;
        Status = HockeyMatchStatus.Finished;
        ResultType = resultType ?? ResultType ?? InferResultType();
    }

    /// <summary>
    /// Derives the result from the score and the overtime / shootout flags.
    /// </summary>
    public HockeyMatchResultType InferResultType()
    {
        if (HomeScore == AwayScore)
            return HockeyMatchResultType.Draw;

        bool homeWon = HomeScore > AwayScore;
        if (WentToShootout)
            return homeWon ? HockeyMatchResultType.ShootoutHomeWin : HockeyMatchResultType.ShootoutAwayWin;
        if (WentToOvertime)
            return homeWon ? HockeyMatchResultType.OvertimeHomeWin : HockeyMatchResultType.OvertimeAwayWin;
        return homeWon ? HockeyMatchResultType.HomeWin : HockeyMatchResultType.AwayWin;
    }

    /// <summary>
    /// Result used for standings: the stored result, or one inferred from the score once the match is finished.
    /// Null while the match has not been decided.
    /// </summary>
    public HockeyMatchResultType? StandingResultType =>
        ResultType ?? (Status == HockeyMatchStatus.Finished ? InferResultType() : null);

    /// <summary>
    /// Stores floorball-style bracket forwarding: round, order, and the next match slot for the winner.
    /// </summary>
    public void SetPlayoffInfo(
        HockeyPlayoffRound round,
        int matchOrder,
        Guid? nextMatchId,
        HockeyTeamSlot? nextMatchSlot,
        int? placementPosition = null,
        string? label = null)
    {
        if (nextMatchId.HasValue && nextMatchId.Value == Id)
            throw new ArgumentException("A match cannot advance into itself.", nameof(nextMatchId));
        if (placementPosition.HasValue && round != HockeyPlayoffRound.PlacementGame)
            throw new ArgumentException("Only a placement game has a placing.", nameof(placementPosition));
        if (placementPosition is < 1)
            throw new ArgumentOutOfRangeException(nameof(placementPosition), "The placing must be at least 1.");
        string? trimmedLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        if (trimmedLabel is { Length: > 100 })
            throw new ArgumentException("The label can be at most 100 characters.", nameof(label));

        if (matchOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(matchOrder), "Playoff match order must be non-negative.");
        if (nextMatchId.HasValue != nextMatchSlot.HasValue)
            throw new ArgumentException("NextMatchId and NextMatchSlot must be provided together.");
        if (nextMatchId == Guid.Empty)
            throw new ArgumentException("Next match id cannot be empty.", nameof(nextMatchId));
        if (nextMatchSlot is HockeyTeamSlot slot && slot is not (HockeyTeamSlot.Home or HockeyTeamSlot.Away))
            throw new ArgumentException("Next match slot must be Home or Away.", nameof(nextMatchSlot));

        PlayoffRound = round;
        PlayoffMatchOrder = matchOrder;
        NextMatchId = nextMatchId;
        NextMatchSlot = nextMatchSlot;
        PlacementPosition = placementPosition;
        PlayoffLabel = trimmedLabel;
    }

    /// <summary>
    /// Turns a tournament group match into a playoff or placement match, for example when an admin
    /// entered a placement game as a group match. The match leaves the group and no longer counts
    /// toward standings. A played match keeps its result, so it must not be a draw.
    /// </summary>
    /// <param name="round">The playoff round.</param>
    /// <param name="matchOrder">The order of the match within the round.</param>
    /// <param name="placementPosition">The better placing at stake, for a placement game only.</param>
    /// <param name="label">An optional display name.</param>
    /// <exception cref="InvalidOperationException">Thrown when the match is not a group match, is cancelled, or ended in a draw.</exception>
    public void ConvertToPlayoffMatch(HockeyPlayoffRound round, int matchOrder, int? placementPosition, string? label)
    {
        if (MatchType != HockeyMatchType.TournamentGroup || PlayoffRound is not null)
            throw new InvalidOperationException("Only a group match can be turned into a playoff match.");
        if (Status == HockeyMatchStatus.Cancelled)
            throw new InvalidOperationException("A cancelled match cannot be turned into a playoff match.");
        if ((Status is HockeyMatchStatus.Finished or HockeyMatchStatus.Forfeit) && HomeScore == AwayScore)
            throw new InvalidOperationException("A playoff match cannot end in a draw.");

        SetPlayoffInfo(round, matchOrder, null, null, placementPosition, label);
        MatchType = HockeyMatchType.TournamentPlayoff;
        TournamentGroupId = null;
        CountsTowardStandings = false;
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
    /// Places a team into a playoff home/away slot, replacing any previous occupant of that slot.
    /// </summary>
    public HockeyMatchTeam AssignPlayoffTeam(
        HockeyTeamSlot slot,
        Guid teamId,
        HockeyCompetitionTeam? competitionTeam = null,
        bool tracksOnIcePlayers = false)
    {
        if (Status is not HockeyMatchStatus.Scheduled and not HockeyMatchStatus.Warmup)
            throw new InvalidOperationException("Playoff teams can only be assigned before the match starts.");

        HockeyMatchTeam? existing = _matchTeams.FirstOrDefault(t => t.TeamSlot == slot);
        if (existing is not null)
        {
            if (existing.TeamId == teamId)
                return existing;

            if (_matchTeams.Any(t => t.TeamSlot != slot && t.TeamId == teamId))
                throw new InvalidOperationException("Team is already assigned to the other side of this match.");

            Guid? competitionTeamId = ResolveCompetitionTeamId(teamId, competitionTeam);
            existing.ReassignTeam(teamId, competitionTeamId);
            return existing;
        }

        return AssignMatchTeam(teamId, slot, competitionTeam, tracksOnIcePlayers);
    }

    public void SetCurrentPeriodNumber(int periodNumber)
    {
        if (periodNumber < 0)
            throw new ArgumentOutOfRangeException(nameof(periodNumber), "Period number cannot be negative.");
        CurrentPeriodNumber = periodNumber;
    }

    public void SetWentToOvertime(bool wentToOvertime) => WentToOvertime = wentToOvertime;

    public void SetWentToShootout(bool wentToShootout) => WentToShootout = wentToShootout;

    /// <summary>
    /// Gets the period number used for overtime (regular periods + 1).
    /// </summary>
    public int OvertimePeriodNumber => MatchRules.RegularPeriodCount + 1;

    /// <summary>
    /// Gets the period number used for the shootout (regular periods + 2).
    /// </summary>
    public int ShootoutPeriodNumber => MatchRules.RegularPeriodCount + 2;

    /// <summary>
    /// Corrects the phase of play that decided the match, so the standings award the right points.
    /// When the score is not level and the target period has no goals yet, the last goal of the match
    /// is moved there. Period markers of the removed extra periods are returned so the caller can
    /// delete them from the store.
    /// </summary>
    public IReadOnlyList<HockeyMatchEvent> SetDecidedIn(MatchDecision decision)
    {
        EnsureCanModifyEvents();
        if (Status is HockeyMatchStatus.Scheduled or HockeyMatchStatus.Warmup)
            throw new InvalidOperationException("The match has not been started.");

        int lastPeriod = decision switch
        {
            MatchDecision.Regulation => MatchRules.RegularPeriodCount,
            MatchDecision.Overtime => OvertimePeriodNumber,
            MatchDecision.Shootout => ShootoutPeriodNumber,
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "Unknown match decision."),
        };

        if (decision != MatchDecision.Regulation)
        {
            EnsurePeriodScore(lastPeriod, decision == MatchDecision.Overtime ? HockeyPeriodType.Overtime : HockeyPeriodType.Shootout);
            MoveDecidingGoal(lastPeriod);
        }

        if (_events.Any(e => e.PeriodNumber > lastPeriod && e is not HockeyPeriodEvent))
            throw new InvalidOperationException("Delete the events of the later periods before changing how the match was decided.");

        List<HockeyMatchEvent> removedMarkers = _events
            .Where(e => e.PeriodNumber > lastPeriod && e is HockeyPeriodEvent)
            .ToList();
        _events.RemoveAll(removedMarkers.Contains);
        _periodScores.RemoveAll(p => p.PeriodNumber > lastPeriod);

        WentToOvertime = decision == MatchDecision.Overtime
            || (decision == MatchDecision.Shootout && WentToOvertime);
        WentToShootout = decision == MatchDecision.Shootout;
        CurrentPeriodNumber = lastPeriod;
        RecalculatePeriodGoals();

        return removedMarkers;
    }

    private void EnsurePeriodScore(int periodNumber, HockeyPeriodType periodType)
    {
        if (_periodScores.All(p => p.PeriodNumber != periodNumber))
            AddPeriodScore(periodNumber, periodType);
    }

    private void MoveDecidingGoal(int periodNumber)
    {
        List<HockeyGoal> goals = _events.OfType<HockeyGoal>()
            .OrderByDescending(g => g.PeriodNumber)
            .ThenByDescending(g => g.GameTime)
            .ThenByDescending(g => g.CreatedAt)
            .ToList();
        if (HomeScore == AwayScore || goals.Any(g => g.PeriodNumber == periodNumber))
            return;

        Guid? winningMatchTeamId = HomeScore > AwayScore ? HomeMatchTeam?.Id : AwayMatchTeam?.Id;
        HockeyGoal? deciding = goals.FirstOrDefault();
        if (Math.Abs(HomeScore - AwayScore) != 1 || deciding is null || deciding.ScoringMatchTeamId != winningMatchTeamId)
            throw new InvalidOperationException("The score must be level without the deciding goal. Correct the goals first.");

        deciding.MoveToPeriod(periodNumber);
    }

    public void SetTeamGoals(HockeyTeamSlot slot, int goals)
    {
        HockeyMatchTeam matchTeam = GetRequiredMatchTeam(slot);
        matchTeam.SetGoals(goals);
    }

    public void AddEvent(HockeyMatchEvent matchEvent)
    {
        ArgumentNullException.ThrowIfNull(matchEvent);
        if (matchEvent.MatchId != Id)
            throw new InvalidOperationException("Event must belong to this match.");
        if (matchEvent.MatchTeamId is Guid matchTeamId && !_matchTeams.Any(t => t.Id == matchTeamId))
            throw new InvalidOperationException("Event match team must belong to this match.");
        if (_events.Any(e => e.Id == matchEvent.Id))
            throw new InvalidOperationException("Event is already part of this match.");

        if (matchEvent is HockeyGoal && IsResultOnly)
            throw new InvalidOperationException("The result was entered without events. Reopen the match to record goals.");

        _events.Add(matchEvent);

        if (matchEvent is HockeyGoal goal)
        {
            HockeyMatchTeam scoringTeam = _matchTeams.FirstOrDefault(t => t.Id == goal.ScoringMatchTeamId)
                ?? throw new InvalidOperationException("Scoring match team must belong to this match.");
            scoringTeam.IncrementGoals();
            RecalculatePeriodGoals();
        }
    }

    /// <summary>
    /// Removes a match event for live-ops undo. Reverses goal scoreboard side effects.
    /// Competition/season statistics are not adjusted here — recalculate from remaining events.
    /// </summary>
    public HockeyMatchEvent RemoveEvent(Guid eventId)
    {
        EnsureCanModifyEvents();

        HockeyMatchEvent matchEvent = _events.FirstOrDefault(e => e.Id == eventId)
            ?? throw new ArgumentException($"Event with id '{eventId}' was not found on this match.", nameof(eventId));

        if (matchEvent is HockeyGoal goal)
        {
            HockeyMatchTeam scoringTeam = _matchTeams.FirstOrDefault(t => t.Id == goal.ScoringMatchTeamId)
                ?? throw new InvalidOperationException("Scoring match team must belong to this match.");
            scoringTeam.DecrementGoals();
        }

        _events.Remove(matchEvent);
        RecalculatePeriodGoals();
        return matchEvent;
    }

    /// <summary>
    /// Removes a goal event. Equivalent to <see cref="RemoveEvent"/> with a goal type check.
    /// </summary>
    public HockeyGoal DeleteGoalEvent(Guid goalEventId) =>
        DeleteEventOfType<HockeyGoal>(goalEventId, "Goal");

    /// <summary>
    /// Removes a penalty event.
    /// </summary>
    public HockeyPenalty DeletePenaltyEvent(Guid penaltyEventId) =>
        DeleteEventOfType<HockeyPenalty>(penaltyEventId, "Penalty");

    /// <summary>
    /// Removes a missed penalty shot event.
    /// </summary>
    public HockeyMissedPenaltyShot DeleteMissedPenaltyShotEvent(Guid missedPenaltyShotEventId) =>
        DeleteEventOfType<HockeyMissedPenaltyShot>(missedPenaltyShotEventId, "Missed penalty shot");

    /// <summary>
    /// Removes a shot event.
    /// </summary>
    public HockeyShot DeleteShotEvent(Guid shotEventId) =>
        DeleteEventOfType<HockeyShot>(shotEventId, "Shot");

    /// <summary>
    /// Corrects a goal event during live match operations. Adjusts the scoreboard when the scoring team changes.
    /// </summary>
    public HockeyGoal UpdateGoalEvent(
        Guid goalEventId,
        Guid scoringMatchTeamId,
        Guid scorerActivePlayerId,
        int periodNumber,
        TimeSpan gameTime,
        HockeyGoalStrength goalStrength,
        Guid? primaryAssistActivePlayerId = null,
        Guid? secondaryAssistActivePlayerId = null,
        Guid? goalieActivePlayerId = null,
        bool wasEmptyNet = false,
        string? description = null,
        bool wasDelayedPenalty = false,
        bool wasPenaltyShotGoal = false)
    {
        EnsureCanModifyEvents();

        HockeyGoal goal = _events.OfType<HockeyGoal>().FirstOrDefault(e => e.Id == goalEventId)
            ?? throw new ArgumentException($"Goal event with id '{goalEventId}' was not found on this match.", nameof(goalEventId));

        if (!_matchTeams.Any(t => t.Id == scoringMatchTeamId))
            throw new InvalidOperationException("Scoring match team must belong to this match.");

        if (goal.ScoringMatchTeamId != scoringMatchTeamId)
        {
            HockeyMatchTeam previousTeam = _matchTeams.First(t => t.Id == goal.ScoringMatchTeamId);
            HockeyMatchTeam nextTeam = _matchTeams.First(t => t.Id == scoringMatchTeamId);
            previousTeam.DecrementGoals();
            nextTeam.IncrementGoals();
        }

        goal.UpdateDetails(
            scoringMatchTeamId,
            scorerActivePlayerId,
            periodNumber,
            gameTime,
            goalStrength,
            primaryAssistActivePlayerId,
            secondaryAssistActivePlayerId,
            goalieActivePlayerId,
            wasEmptyNet,
            description,
            wasDelayedPenalty,
            wasPenaltyShotGoal);

        RecalculatePeriodGoals();
        return goal;
    }

    /// <summary>
    /// Corrects a penalty event during live match operations.
    /// </summary>
    public HockeyPenalty UpdatePenaltyEvent(
        Guid penaltyEventId,
        Guid penaltyMatchTeamId,
        int periodNumber,
        TimeSpan gameTime,
        HockeyPenaltySeverity severity,
        HockeyPenaltyOffence offence,
        int penaltyMinutes,
        Guid? penalizedActivePlayerId = null,
        Guid? servedByActivePlayerId = null,
        bool isBenchPenalty = false,
        string? description = null)
    {
        EnsureCanModifyEvents();

        HockeyPenalty penalty = _events.OfType<HockeyPenalty>().FirstOrDefault(e => e.Id == penaltyEventId)
            ?? throw new ArgumentException(
                $"Penalty event with id '{penaltyEventId}' was not found on this match.",
                nameof(penaltyEventId));

        if (!_matchTeams.Any(t => t.Id == penaltyMatchTeamId))
            throw new InvalidOperationException("Penalty match team must belong to this match.");

        penalty.UpdateDetails(
            penaltyMatchTeamId,
            periodNumber,
            gameTime,
            severity,
            offence,
            penaltyMinutes,
            penalizedActivePlayerId,
            servedByActivePlayerId,
            isBenchPenalty,
            description);

        return penalty;
    }

    /// <summary>
    /// Corrects a shot event during live match operations.
    /// </summary>
    public HockeyShot UpdateShotEvent(
        Guid shotEventId,
        Guid shootingMatchTeamId,
        int periodNumber,
        TimeSpan gameTime,
        HockeyShotResult shotResult,
        bool countsAsShotOnGoal,
        Guid? shooterActivePlayerId = null,
        Guid? goalieActivePlayerId = null,
        string? description = null)
    {
        EnsureCanModifyEvents();

        HockeyShot shot = _events.OfType<HockeyShot>().FirstOrDefault(e => e.Id == shotEventId)
            ?? throw new ArgumentException($"Shot event with id '{shotEventId}' was not found on this match.", nameof(shotEventId));

        if (!_matchTeams.Any(t => t.Id == shootingMatchTeamId))
            throw new InvalidOperationException("Shooting match team must belong to this match.");

        shot.UpdateDetails(
            shootingMatchTeamId,
            periodNumber,
            gameTime,
            shotResult,
            countsAsShotOnGoal,
            shooterActivePlayerId,
            goalieActivePlayerId,
            description);

        return shot;
    }

    private T DeleteEventOfType<T>(Guid eventId, string eventLabel) where T : HockeyMatchEvent
    {
        EnsureCanModifyEvents();

        T? matchEvent = _events.OfType<T>().FirstOrDefault(e => e.Id == eventId);
        if (matchEvent is null)
            throw new ArgumentException($"{eventLabel} event with id '{eventId}' was not found on this match.", nameof(eventId));

        if (matchEvent is HockeyGoal goal)
        {
            HockeyMatchTeam scoringTeam = _matchTeams.FirstOrDefault(t => t.Id == goal.ScoringMatchTeamId)
                ?? throw new InvalidOperationException("Scoring match team must belong to this match.");
            scoringTeam.DecrementGoals();
        }

        _events.Remove(matchEvent);
        RecalculatePeriodGoals();
        return matchEvent;
    }

    private bool CanModifyEvents =>
        Status is not (HockeyMatchStatus.Finished
            or HockeyMatchStatus.Cancelled
            or HockeyMatchStatus.Postponed
            or HockeyMatchStatus.Forfeit);

    private void EnsureCanModifyEvents()
    {
        if (!CanModifyEvents)
        {
            throw new InvalidOperationException(
                $"Cannot modify match events when the match status is {Status}.");
        }
    }

    /// <summary>
    /// Creates and records a failed coach-challenge penalty when rules require it,
    /// and links it to the given video review.
    /// </summary>
    public HockeyPenalty RecordFailedCoachChallengePenalty(
        HockeyVideoReview review,
        HockeyCoachChallengeRules rules,
        Guid penaltyMatchTeamId)
    {
        ArgumentNullException.ThrowIfNull(review);
        ArgumentNullException.ThrowIfNull(rules);
        if (review.MatchId != Id)
            throw new InvalidOperationException("Video review must belong to this match.");
        if (!_events.Any(e => e.Id == review.Id))
            throw new InvalidOperationException("Video review must be recorded on this match before creating a penalty.");
        if (!_matchTeams.Any(t => t.Id == penaltyMatchTeamId))
            throw new InvalidOperationException("Penalty match team must belong to this match.");

        HockeyPenalty penalty = review.CreateAndLinkFailedChallengePenalty(rules, penaltyMatchTeamId);
        AddEvent(penalty);
        return penalty;
    }

    /// <summary>
    /// Returns true when any match side references the given competition-team id.
    /// Used by the competition aggregate to block removal of still-referenced teams.
    /// </summary>
    /// <summary>
    /// Sets one side's lineup to exactly <paramref name="teamPlayers"/>. Existing match-player rows are kept,
    /// so recorded events keep their references: removed players are deactivated and returning players are
    /// reactivated. Allowed in any match status, so a lineup can be corrected after the match.
    /// A player who has recorded events in this match cannot be removed.
    /// Any dressed player can keep goal: when <paramref name="goalieTeamPlayerId"/> is given, that player
    /// and the registered goalies are the match's goalies.
    /// </summary>
    public HockeyMatchPlayerSelection SyncPlayerSelection(
        Guid matchTeamId,
        IReadOnlyCollection<HockeyTeamPlayer> teamPlayers,
        HockeyPlayerSelectionSource source,
        Guid? userId = null,
        Guid? goalieTeamPlayerId = null)
    {
        ArgumentNullException.ThrowIfNull(teamPlayers);
        HockeyMatchTeam matchTeam = _matchTeams.FirstOrDefault(t => t.Id == matchTeamId)
            ?? throw new InvalidOperationException("Match team is not part of this match.");

        HockeyMatchPlayerSelection selection = matchTeam.PlayerSelection
            ?? matchTeam.CreateOrReplacePlayerSelection(source, userId);
        selection.AttachMatchTeam(matchTeam);

        HashSet<Guid> keptTeamPlayerIds = teamPlayers.Select(p => p.Id).ToHashSet();
        if (goalieTeamPlayerId is Guid goalieId && !keptTeamPlayerIds.Contains(goalieId))
        {
            throw new InvalidOperationException("The goalkeeper must be one of the dressed players.");
        }

        List<HockeyMatchActivePlayer> removed = selection.ActivePlayers
            .Where(p => p.IsActive && !keptTeamPlayerIds.Contains(p.TeamPlayerId))
            .ToList();
        foreach (HockeyMatchActivePlayer player in removed)
        {
            if (HasEventsForActivePlayer(player.Id))
            {
                string howToEditEvents = CanModifyEvents
                    ? string.Empty
                    : " Reopen the match to edit its events, then finish it again.";
                throw new InvalidOperationException(
                    $"Player #{player.JerseyNumber} has recorded events in this match. Edit or delete those events before removing the player from the lineup.{howToEditEvents}");
            }

            selection.DeactivatePlayer(player.Id);
            if (matchTeam.ActiveGoalieMatchPlayerId == player.Id)
                matchTeam.ClearActiveGoalie();
        }

        IEnumerable<HockeyTeamPlayer> playersToAdd = teamPlayers
            .DistinctBy(p => p.Id)
            .Where(teamPlayer => !selection.ActivePlayers.Any(p => p.TeamPlayerId == teamPlayer.Id && p.IsActive));
        foreach (HockeyTeamPlayer teamPlayer in playersToAdd)
        {
            selection.AddActivePlayer(teamPlayer, isGoalie: teamPlayer.Position == HockeyPosition.Goalie);
        }

        if (goalieTeamPlayerId.HasValue)
        {
            foreach (HockeyMatchActivePlayer player in selection.ActivePlayers.Where(p => p.IsActive))
            {
                player.SetGoalie(
                    player.TeamPlayerId == goalieTeamPlayerId
                    || teamPlayers.Any(p => p.Id == player.TeamPlayerId && p.Position == HockeyPosition.Goalie));
                if (!player.IsGoalie && !player.IsEmergencyGoalie && matchTeam.ActiveGoalieMatchPlayerId == player.Id)
                    matchTeam.ClearActiveGoalie();
            }
        }

        return selection;
    }

    /// <summary>
    /// Whether any event in this match points at the given match player.
    /// </summary>
    public bool HasEventsForActivePlayer(Guid activePlayerId) =>
        _events.Any(e => ReferencedActivePlayerIds(e).Contains(activePlayerId));

    private static IEnumerable<Guid?> ReferencedActivePlayerIds(HockeyMatchEvent matchEvent) => matchEvent switch
    {
        HockeyGoal goal =>
        [
            goal.MatchActivePlayerId, goal.ScorerActivePlayerId, goal.PrimaryAssistActivePlayerId,
            goal.SecondaryAssistActivePlayerId, goal.GoalieActivePlayerId,
        ],
        HockeyPenalty penalty =>
            [penalty.MatchActivePlayerId, penalty.PenalizedActivePlayerId, penalty.ServedByActivePlayerId],
        HockeyShot shot => [shot.MatchActivePlayerId, shot.ShooterActivePlayerId, shot.GoalieActivePlayerId],
        HockeyFaceoff faceoff =>
            [faceoff.MatchActivePlayerId, faceoff.WinningActivePlayerId, faceoff.LosingActivePlayerId],
        HockeyGoalieChange change =>
            [change.MatchActivePlayerId, change.OutgoingGoalieActivePlayerId, change.IncomingGoalieActivePlayerId],
        HockeyShootoutAttempt attempt =>
            [attempt.MatchActivePlayerId, attempt.ShooterActivePlayerId, attempt.GoalieActivePlayerId],
        HockeyStoppage stoppage => [stoppage.MatchActivePlayerId, stoppage.ResponsibleActivePlayerId],
        _ => [matchEvent.MatchActivePlayerId],
    };

    public bool ReferencesCompetitionTeam(Guid competitionTeamId) =>
        _matchTeams.Any(t => t.CompetitionTeamId == competitionTeamId);

    /// <summary>
    /// Whether the match belongs to a playoff bracket or series.
    /// </summary>
    public bool IsPlayoffBracketMatch =>
        PlayoffRound is not null || NextMatchId is not null || PlayoffSeriesId is not null;

    /// <summary>
    /// Whether the match is part of the championship bracket. Placement games and series are not.
    /// </summary>
    public bool IsChampionshipBracketMatch =>
        PlayoffRound is not null and not HockeyPlayoffRound.PlacementGame && PlayoffSeriesId is null;

    /// <summary>
    /// Whether the match needs officials before it can start. Tournaments can turn this off.
    /// Read from the loaded competition; strict when it is not loaded.
    /// </summary>
    public bool RequiresOfficialsToStart => Competition is not HockeyTournament tournament || tournament.RequireOfficialsToStart;

    /// <summary>
    /// Whether the match needs both goalies before it can start. Tournaments can turn this off.
    /// Read from the loaded competition; strict when it is not loaded.
    /// </summary>
    public bool RequiresLineupToStart => Competition is not HockeyTournament tournament || tournament.RequireLineupToStart;

    private Guid? ResolveCompetitionTeamId(Guid teamId, HockeyCompetitionTeam? competitionTeam)
    {
        if (CompetitionId is Guid competitionId)
        {
            if (competitionTeam is not HockeyCompetitionTeam assignedTeam)
                throw new ArgumentNullException(nameof(competitionTeam));
            if (assignedTeam.CompetitionId != competitionId)
                throw new InvalidOperationException("Competition team must belong to the same competition as the match.");
            if (assignedTeam.TeamId != teamId)
                throw new InvalidOperationException("Competition team must reference the same team id.");
            if (!assignedTeam.IsActive)
                throw new InvalidOperationException("Competition team is not active.");

            return assignedTeam.Id;
        }

        if (competitionTeam is not null)
            throw new InvalidOperationException("Standalone matches cannot reference a competition team.");

        return null;
    }

    private HockeyMatchTeam GetRequiredMatchTeam(HockeyTeamSlot slot) =>
        _matchTeams.FirstOrDefault(t => t.TeamSlot == slot)
        ?? throw new InvalidOperationException($"No {slot} team is assigned to this match.");
}
