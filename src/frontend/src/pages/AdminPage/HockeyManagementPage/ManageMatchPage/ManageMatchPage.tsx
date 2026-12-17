import { useCallback, useEffect, useMemo, useRef, useState, type ReactElement, type ReactNode } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import PageTemplate from '../../../../components/PageTemplate/AdminPageTemplate';
import OfficialPageTemplate from '../../../OfficialPage/components/OfficialPageTemplate';
import { matchDecisionOf, type MatchDecision } from '../../../../types/common/matchDecision';
import type { ManageMatchMode } from '../../../../types/common/manageMatchMode';
import ErrorPopup from '../../../../components/ErrorPopup/ErrorPopup';
import ConfirmationDialog from '../../../../components/ConfirmationDialog/ConfirmationDialog';
import { MatchTimerProvider, useMatchTimerContext } from '../../../../components/MatchTimer';
import { hockeyMatchService } from '../../../../api/hockey/hockeyMatchService';
import { hockeyTeamService } from '../../../../api/hockey/hockeyTeamService';
import { hockeyOfficialService } from '../../../../api/hockey/hockeyOfficialService';
import { hockeyStatisticsService } from '../../../../api/hockey/hockeyStatisticsService';
import { timerService } from '../../../../api/common/timerService';
import { useIntervalWhen } from '../../../../hooks/useIntervalWhen';
import {
  hockeyActiveGoalieId,
  hockeyAwayTeam,
  hockeyHomeTeam,
  hockeyOpposingGoalieId,
  hockeyShotCreditsGoalieSave,
  hockeyShotIsOnGoal,
  isHockeyMatchFinished,
  isHockeyMatchLive,
  HOCKEY_FACEOFF_SPOTS_BY_ZONE,
  type HockeyFaceoffSpot,
  type HockeyFaceoffZone,
  type HockeyGoalStrength,
  type HockeyMatchDto,
  type HockeyMatchEventDto,
  type HockeyMatchTeamDto,
  type HockeyOfficialRole,
  type HockeyPenaltyOffence,
  type HockeyPenaltySeverity,
  type HockeyShotResult,
  type HockeyTeamDto,
} from '../../../../types/hockey/hockeyTypes';
import {
  hockeyActivePlayerLabel,
  loadHockeyRosterNameMaps,
  loadPersonNameMap,
  loadTeamNameMap,
} from '../../../../utils/hockeyLookups';
import { hockeyCompetitionKind, loadHockeyEnrolledTeams } from '../../../../utils/enrolledCompetitionTeams';
import {
  DEFAULT_HOCKEY_MATCH_RULES,
  useHockeyPeriodManagement,
} from './hooks/useHockeyPeriodManagement';
import LiveMatchModalHeader from '../../../../components/match/LiveMatchModalHeader';
import RevertToScheduledDialog from '../../../../components/match/RevertToScheduledDialog';
import LiveMatchScoreboard from '../../../../components/match/LiveMatchScoreboard';
import LiveMatchTimer from './components/LiveMatchTimer';
import LiveMatchQuickActions from './components/LiveMatchQuickActions';
import GoalRecordingForm from './components/GoalRecordingForm';
import PenaltyRecordingForm from './components/PenaltyRecordingForm';
import ShotRecordingForm from './components/ShotRecordingForm';
import FaceoffRecordingForm from './components/FaceoffRecordingForm';
import LiveMatchEventsHistory from './components/LiveMatchEventsHistory';
import ActiveRosterCard from './components/ActiveRosterCard';
import EditActiveRosterDialog from './components/EditActiveRosterDialog';
import OfficialsSelectorSection from '../../../../components/match/OfficialsSelectorSection';
import ScorekeepersSection from '../../../../components/match/ScorekeepersSection';
import MatchDecisionDialog from '../../../../components/match/MatchDecisionDialog';
import FinalResultDialog from '../../../../components/match/FinalResultDialog';
import { tournamentFormatService, type MatchFinalResultRequest } from '../../../../api/common/tournamentFormatService';
import MissedPenaltyDialog, { type MissedPenaltyPayload } from '../../../../components/match/MissedPenaltyDialog';
import BulkSaveDialog, { type BulkSavePayload } from '../../../../components/match/BulkSaveDialog';
import {
  formatPlayerOptionLabel,
  hockeyRecordablePeriods,
  NO_GOAL_FLAGS,
  sortPlayersForSelect,
  toFormPlayers,
  type HockeyGoalFlags,
} from './components/eventFormHelpers';
import './ManageMatchPage.scss';

type EventFormKind = 'goal' | 'penalty' | 'shot' | 'faceoff' | null;

/** Minimum gap between two quick-save key presses for the same goalie. */
const QUICK_SAVE_THROTTLE_MS = 250;

function theoreticalPeriodStartSeconds(
  period: number,
  overtimePeriodNumber: number,
  shootoutPeriodNumber: number,
  wentToOvertime: boolean,
): number {
  const periodDurationSeconds = DEFAULT_HOCKEY_MATCH_RULES.periodDurationMinutes * 60;
  const overtimeDurationSeconds = DEFAULT_HOCKEY_MATCH_RULES.overtimeDurationMinutes * 60;
  const regulationLength = DEFAULT_HOCKEY_MATCH_RULES.numberOfPeriods * periodDurationSeconds;
  if (period === overtimePeriodNumber) {
    return regulationLength;
  }
  if (period === shootoutPeriodNumber) {
    return wentToOvertime ? regulationLength + overtimeDurationSeconds : regulationLength;
  }
  return Math.max(0, (period - 1) * periodDurationSeconds);
}

interface ManageHockeyMatchContentProps {
  match: HockeyMatchDto;
  setMatch: (match: HockeyMatchDto) => void;
  onClose: () => void;
  /** `official` hides officials and scorekeeper assignment, which stay admin-only. */
  mode: ManageMatchMode;
}

function ManageHockeyMatchContent({ match, setMatch, onClose, mode }: ManageHockeyMatchContentProps) {
  const isOfficialMode: boolean = mode === 'official';
  const { t } = useTranslation();
  const timer = useMatchTimerContext();
  const [teams, setTeams] = useState<HockeyTeamDto[]>([]);
  const [teamNames, setTeamNames] = useState<Map<string, string>>(new Map());
  const [playerNames, setPlayerNames] = useState<Map<string, string>>(new Map());
  const [officials, setOfficials] = useState<Array<{ id: string; personId: string; officialRole: string }>>([]);
  const [officialNames, setOfficialNames] = useState<Map<string, string>>(new Map());
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [isSidesSwapped, setIsSidesSwapped] = useState(false);
  const [eventForm, setEventForm] = useState<EventFormKind>(null);
  const [selectedTeamId, setSelectedTeamId] = useState(hockeyHomeTeam(match)?.id ?? '');
  const [playerId, setPlayerId] = useState('');
  const [assistId, setAssistId] = useState('');
  const [secondaryAssistId, setSecondaryAssistId] = useState('');
  const [goalStrength, setGoalStrength] = useState<HockeyGoalStrength>('EvenStrength');
  const [goalFlags, setGoalFlags] = useState<HockeyGoalFlags>(NO_GOAL_FLAGS);
  const [missedPenaltySideId, setMissedPenaltySideId] = useState<string | null>(null);
  const [showDecisionDialog, setShowDecisionDialog] = useState(false);
  const [showFinalResultDialog, setShowFinalResultDialog] = useState<boolean>(false);
  const [eventPeriodNumber, setEventPeriodNumber] = useState(1);
  const [eventTimeMinutes, setEventTimeMinutes] = useState(0);
  const [eventTimeSeconds, setEventTimeSeconds] = useState(0);
  const [penaltyMinutes, setPenaltyMinutes] = useState(2);
  const [penaltyOffence, setPenaltyOffence] = useState<HockeyPenaltyOffence>('Tripping');
  const [penaltySeverity, setPenaltySeverity] = useState<HockeyPenaltySeverity>('Minor');
  const [shotResult, setShotResult] = useState<HockeyShotResult>('Saved');
  const [faceoffWinnerId, setFaceoffWinnerId] = useState('');
  const [faceoffZone, setFaceoffZone] = useState<HockeyFaceoffZone>('NeutralZone');
  const [faceoffSpot, setFaceoffSpot] = useState<HockeyFaceoffSpot>('CenterIce');
  const [faceoffWinnerPlayerId, setFaceoffWinnerPlayerId] = useState('');
  const [faceoffLoserPlayerId, setFaceoffLoserPlayerId] = useState('');
  const [showFinishConfirm, setShowFinishConfirm] = useState(false);
  const [pendingDelete, setPendingDelete] = useState<HockeyMatchEventDto[] | null>(null);
  const [showReopenConfirm, setShowReopenConfirm] = useState(false);
  const [showRevertConfirm, setShowRevertConfirm] = useState(false);
  const [isLineupDialogOpen, setIsLineupDialogOpen] = useState(false);
  const [shouldStartTimer, setShouldStartTimer] = useState(false);
  const [showOfficialDraft, setShowOfficialDraft] = useState(false);
  // The match side whose goalie made the saves.
  const [bulkSaveGoalieSideId, setBulkSaveGoalieSideId] = useState<string | null>(null);
  const [bulkSaveError, setBulkSaveError] = useState<string | null>(null);
  const restoredStatusRef = useRef('');
  // Roster name lookups only need the two teams in this match; resolving every team would be
  // one request per player and per person across the whole league.
  const matchTeamIdsRef = useRef<string[]>([]);
  matchTeamIdsRef.current = match.matchTeams.map((side) => side.teamId);
  // Quick saves are sent one at a time, so fast key presses cannot collide on the server.
  const quickSaveQueueRef = useRef<Promise<unknown>>(Promise.resolve());
  const lastQuickSaveRef = useRef<Record<string, number>>({});
  const eventStampRef = useRef<{ periodNumber: number; timeInSeconds: number } | null>(null);

  const getElapsedSeconds = useCallback((): number => {
    if (timer.callbacks.getCurrentElapsedSeconds) {
      return timer.callbacks.getCurrentElapsedSeconds();
    }
    return timer.elapsedTimeSeconds;
  }, [timer.callbacks, timer.elapsedTimeSeconds]);

  const periodManagement = useHockeyPeriodManagement({
    currentMatch: match,
    currentPeriod: timer.currentPeriod,
    setCurrentPeriod: timer.setCurrentPeriod,
    getElapsedSeconds,
    onMatchUpdated: setMatch,
  });

  const getInPeriodSeconds = useCallback((): number => {
    return Math.max(0, getElapsedSeconds() - timer.currentPeriodStartSeconds);
  }, [getElapsedSeconds, timer.currentPeriodStartSeconds]);

  const captureEventStamp = useCallback((): { periodNumber: number; timeInSeconds: number } => {
    const stamp = {
      periodNumber: timer.currentPeriod,
      timeInSeconds: getInPeriodSeconds(),
    };
    eventStampRef.current = stamp;
    return stamp;
  }, [timer.currentPeriod, getInPeriodSeconds]);

  const clearEventStamp = useCallback((): void => {
    eventStampRef.current = null;
  }, []);

  const reloadLookups = useCallback(async (): Promise<void> => {
    // The officials list only feeds the admin-only officials selector.
    const [teamList, officialList] = await Promise.all([
      hockeyTeamService.getAll(),
      isOfficialMode ? Promise.resolve([]) : hockeyOfficialService.getAll(true),
    ]);
    setTeams(teamList);
    setTeamNames(await loadTeamNameMap(teamList));
    // Officials first: resolving roster names fetches one request per player and per person,
    // which on a full production database would leave the referee picker empty for minutes.
    setOfficials(officialList);
    setOfficialNames(await loadPersonNameMap(officialList.map((item) => item.personId)));
    const matchTeamIds = new Set(matchTeamIdsRef.current);
    const rosterNames = await loadHockeyRosterNameMaps(
      teamList.filter((team) => matchTeamIds.has(team.id)),
    );
    setPlayerNames(rosterNames.byTeamPlayerId);
  }, [isOfficialMode]);

  useEffect(() => {
    void reloadLookups().catch((err: unknown) => setError(
      err instanceof Error ? err.message : t('hockey.matches.manage.errors.loadExtras', 'Failed to load match extras'),
    ));
  }, [reloadLookups, t]);

  const restoreFromMatch = periodManagement.restoreFromMatch;
  useEffect(() => {
    const key = `${match.id}:${match.status}`;
    if (restoredStatusRef.current === key) {
      return;
    }
    restoredStatusRef.current = key;
    if (isHockeyMatchLive(match.status) || isHockeyMatchFinished(match.status)) {
      restoreFromMatch(match);
    }
  }, [match, restoreFromMatch]);

  useEffect(() => {
    if (shouldStartTimer && timer.callbacks.toggle) {
      void timer.callbacks.toggle();
      setShouldStartTimer(false);
    }
  }, [shouldStartTimer, timer.callbacks]);

  const pollMatch = useCallback(async (): Promise<void> => {
    try {
      const latest = await hockeyMatchService.getById(match.id);
      setMatch(latest);
    } catch {
      /* keep current snapshot */
    }
  }, [match.id, setMatch]);

  useIntervalWhen(isHockeyMatchLive(match.status), () => {
    void pollMatch();
  }, 4000);

  const run = async (action: () => Promise<HockeyMatchDto | void>): Promise<boolean> => {
    setBusy(true);
    setError(null);
    try {
      const result = await action();
      if (result) {
        setMatch(result);
      }
      return true;
    } catch (err) {
      setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.operationFailed', 'Operation failed'));
      return false;
    } finally {
      setBusy(false);
    }
  };

  const stopClock = useCallback((): void => {
    if (timer.callbacks.stop) {
      timer.callbacks.stop();
    }
  }, [timer.callbacks]);

  const startMatchAndTimer = async (): Promise<void> => {
    await run(async () => {
      const started = await hockeyMatchService.start(match.id);
      await hockeyMatchService.setPeriod(started.id, 1);
      try {
        await hockeyMatchService.addPeriodScore(started.id, 1, 'RegularPeriod');
      } catch {
        /* period score may already exist */
      }
      const withPeriod = await hockeyMatchService.recordPeriodEvent(started.id, {
        periodNumber: 1,
        timeInSeconds: 0,
        action: 'PeriodStarted',
        description: 'PeriodStarted',
      });
      periodManagement.setStartedPeriods(new Set([1]));
      periodManagement.setNextPeriodToStart(2);
      timer.setCurrentPeriod(1);
      timer.setPeriodStartTime(1, 0);
      setShouldStartTimer(true);
      return withPeriod;
    });
  };

  /**
   * Ends the current period: freezes the clock, records the period end and anchors the
   * upcoming period's start mark so the intermission read-out shows the next period's
   * 00:00 instead of jumping to the absolute match time.
   */
  const finishCurrentPeriod = async (): Promise<void> => {
    const endingPeriod: number = timer.currentPeriod;
    const next: number = periodManagement.computeNextAfter(endingPeriod);
    if (next > 0) {
      timer.setPeriodStartTime(next, theoreticalPeriodStartSeconds(
        next,
        periodManagement.overtimePeriodNumber,
        periodManagement.shootoutPeriodNumber,
        match.wentToOvertime,
      ));
    }
    if (timer.callbacks.stop) {
      await timer.callbacks.stop();
    }
    await periodManagement.endPeriod();
  };

  const handlePeriodControlClick = (): void => {
    const action = periodManagement.getPeriodControlAction();
    if (action === null) return;

    // Nothing can follow the current period (shootout, last allowed period, or the score
    // is not level): ending it means finishing the match.
    if (action === 'finish') {
      setShowFinishConfirm(true);
      return;
    }

    if (action === 'end') {
      const durationSeconds = periodManagement.isInOvertime()
        ? DEFAULT_HOCKEY_MATCH_RULES.overtimeDurationMinutes * 60
        : DEFAULT_HOCKEY_MATCH_RULES.periodDurationMinutes * 60;
      if (getInPeriodSeconds() < durationSeconds) {
        periodManagement.setShowEndPeriodConfirmation(true);
        return;
      }
      void finishCurrentPeriod().catch((err: unknown) => {
        setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.operationFailed', 'Operation failed'));
      });
      return;
    }

    void (async () => {
      const startingPeriod = periodManagement.nextPeriodToStart;
      const startMark = theoreticalPeriodStartSeconds(
        startingPeriod,
        periodManagement.overtimePeriodNumber,
        periodManagement.shootoutPeriodNumber,
        match.wentToOvertime,
      );
      if (startingPeriod > 0) {
        timer.setPeriodStartTime(startingPeriod, startMark);
        timer.setCurrentPeriod(startingPeriod);
      }
      if (startMark > 0) {
        try {
          await timerService.setTimer(match.id, startMark);
        } catch (err) {
          console.warn('Failed to align timer with period start mark:', err);
        }
      }
      await periodManagement.startPeriod();
      if (startingPeriod !== periodManagement.shootoutPeriodNumber) {
        if (timer.callbacks.start) {
          await timer.callbacks.start();
        } else if (timer.callbacks.toggle) {
          await timer.callbacks.toggle();
        }
      }
    })();
  };

  // A shootout only makes sense when regulation ended level.
  const showSkipToShootout: boolean = isHockeyMatchLive(match.status)
    && DEFAULT_HOCKEY_MATCH_RULES.allowShootout
    && periodManagement.scoreTied
    && !match.wentToOvertime
    && !match.wentToShootout
    && periodManagement.nextPeriodToStart === periodManagement.overtimePeriodNumber
    && periodManagement.endedPeriods.has(periodManagement.rules.numberOfPeriods);

  const handleSkipToShootout = (): void => {
    void (async () => {
      setError(null);
      stopClock();
      try {
        await periodManagement.skipToShootout();
      } catch (err) {
        setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.startShootout', 'Failed to start penalty shootout'));
      }
    })();
  };

  const home = hockeyHomeTeam(match);
  const away = hockeyAwayTeam(match);
  const leftSide = isSidesSwapped ? away : home;
  const rightSide = isSidesSwapped ? home : away;
  const tbdLabel: string = t('hockey.matches.manage.tbd', 'TBD');
  const leftName: string = leftSide ? teamNames.get(leftSide.teamId) ?? tbdLabel : tbdLabel;
  const rightName: string = rightSide ? teamNames.get(rightSide.teamId) ?? tbdLabel : tbdLabel;
  const selectedSide = match.matchTeams.find((side) => side.id === selectedTeamId);
  const selectedTeamName = selectedSide ? teamNames.get(selectedSide.teamId) ?? '' : '';
  const formPlayers = toFormPlayers(selectedSide?.activePlayers ?? [], playerNames);
  const homeFormPlayers = toFormPlayers(home?.activePlayers ?? [], playerNames);
  const awayFormPlayers = toFormPlayers(away?.activePlayers ?? [], playerNames);
  const finished = isHockeyMatchFinished(match.status);
  const canRecord = isHockeyMatchLive(match.status);
  // Keyboard shortcuts stay off while any dialog or form is open.
  const isDialogOpen = Boolean(
    eventForm || isLineupDialogOpen || missedPenaltySideId || showDecisionDialog || showFinalResultDialog
      || bulkSaveGoalieSideId || pendingDelete || showFinishConfirm || showReopenConfirm || showRevertConfirm
      || periodManagement.showEndPeriodConfirmation,
  );
  // Tournaments can drop the goalie requirement, for example when they only record results.
  const requiresGoalies: boolean = match.requiresLineupToStart !== false;
  const canEnterFinalResult: boolean = !finished
    && match.status !== 'Cancelled'
    && Boolean(match.homeTeamId)
    && Boolean(match.awayTeamId)
    && match.events.every((eventItem) => eventItem.eventType.toLowerCase() !== 'goal');
  const homeTeamEntity = teams.find((item) => item.id === home?.teamId);
  const awayTeamEntity = teams.find((item) => item.id === away?.teamId);
  const homeGoalieId = home?.activeGoalieMatchPlayerId ?? home?.activePlayers.find((player) => player.isGoalie)?.id ?? '';
  const awayGoalieId = away?.activeGoalieMatchPlayerId ?? away?.activePlayers.find((player) => player.isGoalie)?.id ?? '';
  const bulkSaveDefendingSide: HockeyMatchTeamDto | undefined = bulkSaveGoalieSideId
    ? match.matchTeams.find((side) => side.id === bulkSaveGoalieSideId)
    : undefined;
  const bulkSaveGoalieId: string = hockeyActiveGoalieId(bulkSaveDefendingSide);
  const bulkSavePeriod: number = Math.max(1, Math.min(timer.currentPeriod, periodManagement.overtimePeriodNumber));
  const recordablePeriods: number[] = useMemo(
    () => hockeyRecordablePeriods(periodManagement.startedPeriods, timer.currentPeriod),
    [periodManagement.startedPeriods, timer.currentPeriod],
  );

  const applyEventStamp = (): void => {
    const stamp = captureEventStamp();
    setEventPeriodNumber(stamp.periodNumber);
    setEventTimeMinutes(Math.floor(stamp.timeInSeconds / 60));
    setEventTimeSeconds(stamp.timeInSeconds % 60);
  };

  const openEventForm = (kind: EventFormKind, side: HockeyMatchTeamDto | undefined): void => {
    if (!side) {
      return;
    }
    applyEventStamp();
    if (kind === 'goal' || kind === 'penalty') {
      stopClock();
    }
    setSelectedTeamId(side.id);
    if (playerId && !side.activePlayers.some((player) => player.id === playerId)) {
      setPlayerId('');
    }
    setAssistId('');
    setSecondaryAssistId('');
    setGoalFlags(NO_GOAL_FLAGS);
    setEventForm(kind);
  };

  const resumeClock = useCallback((): void => {
    if (timer.callbacks.start) {
      void timer.callbacks.start();
      return;
    }
    if (timer.callbacks.toggle && !timer.isRunning) {
      void timer.callbacks.toggle();
    }
  }, [timer.callbacks, timer.isRunning]);

  const openFaceoffForm = (): void => {
    applyEventStamp();
    resumeClock();
    const defaultWinner = home?.id ?? away?.id ?? '';
    setFaceoffWinnerId((current) => current || defaultWinner);
    setFaceoffWinnerPlayerId('');
    setFaceoffLoserPlayerId('');
    setEventForm('faceoff');
  };

  const handleEventTimeChange = (minutes: number, seconds: number): void => {
    setEventTimeMinutes(minutes);
    setEventTimeSeconds(seconds);
  };

  const closeEventForm = (): void => {
    clearEventStamp();
    setEventForm(null);
  };

  const submitEvent = async (): Promise<void> => {
    const periodNumber = eventPeriodNumber >= 1 ? eventPeriodNumber : timer.currentPeriod;
    const timeInSeconds = eventTimeMinutes * 60 + eventTimeSeconds;
    if (eventForm === 'goal' && playerId) {
      const defendingGoalieId = goalFlags.wasEmptyNet ? '' : hockeyOpposingGoalieId(match, selectedTeamId);
      await run(() => hockeyMatchService.recordGoal(match.id, {
        scoringMatchTeamId: selectedTeamId,
        scorerActivePlayerId: playerId,
        periodNumber,
        timeInSeconds,
        goalStrength,
        primaryAssistActivePlayerId: assistId || undefined,
        secondaryAssistActivePlayerId: secondaryAssistId || undefined,
        goalieActivePlayerId: defendingGoalieId || undefined,
        ...goalFlags,
      }));
    } else if (eventForm === 'penalty') {
      await run(() => hockeyMatchService.recordPenalty(match.id, {
        penaltyMatchTeamId: selectedTeamId,
        periodNumber,
        timeInSeconds,
        severity: penaltySeverity,
        offence: penaltyOffence,
        penaltyMinutes,
        penalizedActivePlayerId: playerId || undefined,
      }));
    } else if (eventForm === 'shot') {
      const defendingGoalieId = hockeyOpposingGoalieId(match, selectedTeamId);
      const creditsSave = hockeyShotCreditsGoalieSave(shotResult);
      if (creditsSave && !defendingGoalieId) {
        setError(t('hockey.matches.shotNeedsGoalie', 'A save requires an opposing goalie in the lineup.'));
        return;
      }
      await run(() => hockeyMatchService.recordShot(match.id, {
        shootingMatchTeamId: selectedTeamId,
        periodNumber,
        timeInSeconds,
        shotResult,
        countsAsShotOnGoal: hockeyShotIsOnGoal(shotResult),
        shooterActivePlayerId: playerId || undefined,
        goalieActivePlayerId: creditsSave ? (defendingGoalieId || undefined) : undefined,
        description: shotResult,
      }));
    } else if (eventForm === 'faceoff' && faceoffWinnerId) {
      const losingMatchTeamId = faceoffWinnerId === home?.id ? away?.id : home?.id;
      if (!losingMatchTeamId) {
        setError(t('hockey.matches.assignTeamsFirst', 'Assign both teams before starting'));
        return;
      }
      await run(() => hockeyMatchService.recordFaceoff(match.id, {
        winningMatchTeamId: faceoffWinnerId,
        losingMatchTeamId,
        periodNumber,
        timeInSeconds,
        zone: faceoffZone,
        spot: faceoffSpot,
        winningActivePlayerId: faceoffWinnerPlayerId || undefined,
        losingActivePlayerId: faceoffLoserPlayerId || undefined,
        description: `${faceoffZone} ${faceoffSpot}`,
      }));
    }
    clearEventStamp();
    setEventForm(null);
  };

  const recordOffside = async (): Promise<void> => {
    const stamp = captureEventStamp();
    stopClock();
    await run(() => hockeyMatchService.recordStoppage(match.id, {
      periodNumber: stamp.periodNumber,
      timeInSeconds: stamp.timeInSeconds,
      reason: 'Offside',
      description: 'Offside',
    }));
    clearEventStamp();
  };

  const openBulkSaveForm = (goalieSideId: string): void => {
    const goalieSide = match.matchTeams.find((side) => side.id === goalieSideId);
    if (!hockeyActiveGoalieId(goalieSide)) {
      setError(t('hockey.matches.manage.bulkSavesNeedGoalie', 'This team has no goalie in the lineup.'));
      return;
    }
    setBulkSaveError(null);
    setBulkSaveGoalieSideId(goalieSideId);
  };

  const recordQuickSave = (goalieSideId: string): void => {
    const goalieSide = match.matchTeams.find((side) => side.id === goalieSideId);
    const shootingSide = match.matchTeams.find((side) => side.id !== goalieSideId);
    const goalieId = hockeyActiveGoalieId(goalieSide);
    if (!goalieId || !shootingSide) {
      setError(t('hockey.matches.manage.bulkSavesNeedGoalie', 'This team has no goalie in the lineup.'));
      return;
    }
    const now = Date.now();
    if (now - (lastQuickSaveRef.current[goalieSideId] ?? 0) < QUICK_SAVE_THROTTLE_MS) {
      return;
    }
    lastQuickSaveRef.current[goalieSideId] = now;
    // Stamp at the key press, not when the queued request is sent.
    const periodNumber = timer.currentPeriod;
    const timeInSeconds = getInPeriodSeconds();
    quickSaveQueueRef.current = quickSaveQueueRef.current.then(() =>
      run(() => hockeyMatchService.recordShot(match.id, {
        shootingMatchTeamId: shootingSide.id,
        periodNumber,
        timeInSeconds,
        shotResult: 'Saved',
        countsAsShotOnGoal: true,
        goalieActivePlayerId: goalieId,
        description: 'Saved',
      })));
  };

  const closeBulkSaveForm = (): void => {
    setBulkSaveGoalieSideId(null);
    setBulkSaveError(null);
  };

  const submitBulkSaves = async ({ count, periodNumber, timeInSeconds }: BulkSavePayload): Promise<void> => {
    const shootingSide = match.matchTeams.find((side) => side.id !== bulkSaveGoalieSideId);
    if (!bulkSaveGoalieSideId || !shootingSide) {
      return;
    }
    const goalieId = bulkSaveGoalieId;
    if (!goalieId) {
      setBulkSaveError(t('hockey.matches.manage.bulkSavesNeedGoalie', 'This team has no goalie in the lineup.'));
      return;
    }
    setBusy(true);
    setBulkSaveError(null);
    try {
      const updated = await hockeyMatchService.recordShot(match.id, {
        shootingMatchTeamId: shootingSide.id,
        periodNumber,
        timeInSeconds,
        shotResult: 'Saved',
        countsAsShotOnGoal: true,
        goalieActivePlayerId: goalieId,
        description: 'Saved',
        count,
      });
      setMatch(updated);
      setBulkSaveGoalieSideId(null);
    } catch (err) {
      setBulkSaveError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.operationFailed', 'Operation failed'));
    } finally {
      setBusy(false);
    }
  };

  const deleteEventGroup = async (eventIds: string[]): Promise<void> => {
    await run(async () => {
      let latest: HockeyMatchDto | undefined;
      for (const eventId of eventIds) {
        latest = await hockeyMatchService.deleteShot(match.id, eventId);
      }
      return latest;
    });
  };

  const deleteEvent = async (eventId: string, eventType: string): Promise<void> => {
    const type = eventType.toLowerCase();
    if (type === 'goal') {
      await run(() => hockeyMatchService.deleteGoal(match.id, eventId));
    } else if (type === 'penalty') {
      await run(() => hockeyMatchService.deletePenalty(match.id, eventId));
    } else if (type === 'missedpenaltyshot') {
      await run(() => hockeyMatchService.deleteMissedPenaltyShot(match.id, eventId));
    } else if (type === 'shot') {
      await run(() => hockeyMatchService.deleteShot(match.id, eventId));
    }
  };

  const missedPenaltySide: HockeyMatchTeamDto | undefined = match.matchTeams.find((side) => side.id === missedPenaltySideId);

  const recordMissedPenalty = async (payload: MissedPenaltyPayload): Promise<void> => {
    if (!missedPenaltySideId) return;
    setMatch(await hockeyMatchService.recordMissedPenaltyShot(match.id, {
      matchTeamId: missedPenaltySideId,
      shooterActivePlayerId: payload.playerId,
      periodNumber: payload.periodNumber,
      timeInSeconds: payload.timeInSeconds,
    }));
  };

  const changeDecision = async (decision: MatchDecision): Promise<void> => {
    const updated = await hockeyMatchService.setDecidedIn(match.id, decision);
    setMatch(updated);
    restoreFromMatch(updated);
  };


  const teamNamesByMatchTeamId = useMemo(() => {
    const names = new Map<string, string>();
    for (const side of match.matchTeams) {
      names.set(side.id, teamNames.get(side.teamId) ?? side.teamId.slice(0, 8));
    }
    return names;
  }, [match.matchTeams, teamNames]);

  const activePlayerLabels = useMemo(() => {
    const labels = new Map<string, string>();
    for (const side of match.matchTeams) {
      for (const active of side.activePlayers) {
        labels.set(active.id, hockeyActivePlayerLabel(match, active.id, playerNames));
      }
    }
    return labels;
  }, [match, playerNames]);

  const selectedOfficialIds = match.officials.map((item) => item.officialId);
  const officialOptions = officials.map((item) => ({
    id: item.id,
    name: `${officialNames.get(item.personId) ?? item.id.slice(0, 8)} (${item.officialRole})`,
  }));

  return (
    <>
      <ErrorPopup message={error} />
      <LiveMatchModalHeader
        homeTeam={{ name: (home ? teamNames.get(home.teamId) : undefined) ?? t('hockey.matches.manage.home', 'Home') }}
        awayTeam={{ name: (away ? teamNames.get(away.teamId) : undefined) ?? t('hockey.matches.manage.away', 'Away') }}
        isLive={isHockeyMatchLive(match.status)}
        isFinished={isHockeyMatchFinished(match.status)}
        isSidesSwapped={isSidesSwapped}
        onToggleSides={() => setIsSidesSwapped((prev) => !prev)}
        onClose={onClose}
        onCompleteLive={() => setShowFinishConfirm(true)}
        onReopen={() => setShowReopenConfirm(true)}
        canRevertToScheduled={
          isHockeyMatchLive(match.status)
          && match.homeScore === 0
          && match.awayScore === 0
          && match.events.every((eventItem) => eventItem.eventType === 'Period')
        }
        onRevertToScheduled={() => setShowRevertConfirm(true)}
        onChangeDecision={() => setShowDecisionDialog(true)}
      />
      <RevertToScheduledDialog
        isOpen={showRevertConfirm}
        isLoading={busy}
        onConfirm={() => {
          // Stop the clock first: the backend removes the timer when the match is reverted.
          stopClock();
          void run(async () => {
            const reverted = await hockeyMatchService.revertToScheduled(match.id);
            restoreFromMatch(reverted);
            timer.setElapsedTimeSeconds(0);
            setShowRevertConfirm(false);
            return reverted;
          });
        }}
        onCancel={() => setShowRevertConfirm(false)}
      />
      <LiveMatchScoreboard
        sport="hockey"
        leftTeam={{ name: leftName }}
        rightTeam={{ name: rightName }}
        leftScore={leftSide?.goals ?? 0}
        rightScore={rightSide?.goals ?? 0}
      />
      <div className="modal-content">
        <div className="left-section">
          <LiveMatchTimer
            currentMatch={match}
            isOpen
            loading={busy}
            startedPeriods={periodManagement.startedPeriods}
            endedPeriods={periodManagement.endedPeriods}
            nextPeriodToStart={periodManagement.nextPeriodToStart}
            periodLoading={periodManagement.periodLoading}
            onStartMatch={startMatchAndTimer}
            onPeriodControlClick={handlePeriodControlClick}
            canEndPeriod={periodManagement.canEndPeriod}
            getPeriodControlButtonText={periodManagement.getPeriodControlButtonText}
            getPeriodControlAction={periodManagement.getPeriodControlAction}
            keybindsEnabled={!isDialogOpen}
            isStartMatchDisabled={(requiresGoalies && (!homeGoalieId || !awayGoalieId)) || !match.homeTeamId || !match.awayTeamId}
            startDisabledReason={
              !match.homeTeamId || !match.awayTeamId
                ? t('hockey.matches.assignTeamsFirst', 'Assign both teams before starting')
                : (requiresGoalies && (!homeGoalieId || !awayGoalieId))
                  ? t('hockey.matches.selectGoalies', 'Select goalies to start')
                  : undefined
            }
            overtimePeriodNumber={periodManagement.overtimePeriodNumber}
            shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
            showSkipToShootout={showSkipToShootout}
            skipToShootoutLoading={Boolean(periodManagement.periodLoading[periodManagement.shootoutPeriodNumber])}
            onSkipToShootout={handleSkipToShootout}
          />
          {(canEnterFinalResult || match.isResultOnly) && (
            <div className="manage-match-final-result">
              {match.isResultOnly && (
                <span className="manage-match-final-result__badge">
                  {t('tournamentFormat.finalResult.resultOnlyBadge')}
                </span>
              )}
              {canEnterFinalResult && (
                <button
                  type="button"
                  className="manage-match-final-result__button"
                  onClick={() => setShowFinalResultDialog(true)}
                  disabled={busy}
                >
                  {t('tournamentFormat.finalResult.action')}
                </button>
              )}
            </div>
          )}
          <LiveMatchQuickActions
            loading={busy}
            currentMatch={match}
            leftTeamId={leftSide?.id}
            rightTeamId={rightSide?.id}
            leftTeamName={leftName}
            rightTeamName={rightName}
            onShowGoalForm={(teamId) => openEventForm('goal', match.matchTeams.find((side) => side.id === teamId))}
            onShowPenaltyForm={(teamId) => openEventForm('penalty', match.matchTeams.find((side) => side.id === teamId))}
            onShowShotForm={(teamId) => openEventForm('shot', match.matchTeams.find((side) => side.id === teamId))}
            onShowMissedPenaltyForm={setMissedPenaltySideId}
            onShowBulkSaveForm={openBulkSaveForm}
            onQuickSave={recordQuickSave}
            onShowFaceoffForm={openFaceoffForm}
            onRecordOffside={() => void recordOffside()}
            keybindsEnabled={!isDialogOpen && canRecord}
          />
          <ActiveRosterCard
            leftTeamName={leftName}
            rightTeamName={rightName}
            leftPlayers={leftSide?.activePlayers ?? []}
            rightPlayers={rightSide?.activePlayers ?? []}
            playerNames={playerNames}
            leftGoalieId={isSidesSwapped ? awayGoalieId : homeGoalieId}
            rightGoalieId={isSidesSwapped ? homeGoalieId : awayGoalieId}
            onEditLineup={() => setIsLineupDialogOpen(true)}
            selectedPlayerId={playerId}
            onSelectPlayer={(id, side) => {
              const matchTeam = side === 'left' ? leftSide : rightSide;
              if (matchTeam) {
                setSelectedTeamId(matchTeam.id);
                setPlayerId(id);
              }
            }}
            disabled={finished || match.status === 'Cancelled'}
            editDisabled={match.status === 'Cancelled'}
          />
        </div>
        <div className="right-section">
          <LiveMatchEventsHistory
            events={match.events}
            teamNamesByMatchTeamId={teamNamesByMatchTeamId}
            activePlayerLabels={activePlayerLabels}
            canDelete={canRecord}
            busy={busy}
            onDeleteEvent={(eventItem) => setPendingDelete([eventItem])}
            onDeleteEvents={(eventItems) => setPendingDelete(eventItems)}
          />
          {!isOfficialMode && (
            <>
              <OfficialsSelectorSection
                selectedOfficials={
                  selectedOfficialIds.length === 0
                    ? ['']
                    : showOfficialDraft
                      ? [...selectedOfficialIds, '']
                      : selectedOfficialIds
                }
                options={officialOptions}
                saving={busy}
                disabled={finished || match.status === 'Cancelled'}
                onAddRow={() => setShowOfficialDraft(true)}
                onSelect={(_index, officialId) => {
                  if (!officialId || selectedOfficialIds.includes(officialId)) {
                    return;
                  }
                  const profile = officials.find((item) => item.id === officialId);
                  setShowOfficialDraft(false);
                  void run(() => hockeyMatchService.addOfficial(match.id, officialId, (profile?.officialRole ?? 'Referee') as HockeyOfficialRole, profile?.officialRole === 'Referee'));
                }}
                onRemove={(_index, officialId) => {
                  if (officialId) {
                    void run(() => hockeyMatchService.removeOfficial(match.id, officialId));
                  } else {
                    setShowOfficialDraft(false);
                  }
                }}
              />
              <ScorekeepersSection
                scorekeepers={match.scorekeepers ?? []}
                saving={busy}
                disabled={finished || match.status === 'Cancelled'}
                onAdd={async (personId) => {
                  await run(() => hockeyMatchService.addScorekeeper(match.id, personId));
                }}
                onRemove={async (personId) => {
                  await run(() => hockeyMatchService.removeScorekeeper(match.id, personId));
                }}
              />
            </>
          )}
        </div>
      </div>

      <GoalRecordingForm
        showGoalForm={eventForm === 'goal'}
        teamName={selectedTeamName}
        players={formPlayers}
        playerId={playerId}
        assistId={assistId}
        secondaryAssistId={secondaryAssistId}
        goalStrength={goalStrength}
        loading={busy}
        onPlayerChange={setPlayerId}
        onAssistChange={setAssistId}
        onSecondaryAssistChange={setSecondaryAssistId}
        goalFlags={goalFlags}
        onStrengthChange={setGoalStrength}
        onFlagsChange={setGoalFlags}
        periodNumber={eventPeriodNumber}
        periods={recordablePeriods}
        overtimePeriodNumber={periodManagement.overtimePeriodNumber}
        shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
        onPeriodChange={setEventPeriodNumber}
        timeMinutes={eventTimeMinutes}
        timeSeconds={eventTimeSeconds}
        onTimeChange={handleEventTimeChange}
        onRecordGoal={submitEvent}
        onClose={closeEventForm}
      />
      <PenaltyRecordingForm
        showPenaltyForm={eventForm === 'penalty'}
        teamName={selectedTeamName}
        players={formPlayers}
        playerId={playerId}
        penaltyOffence={penaltyOffence}
        penaltySeverity={penaltySeverity}
        penaltyMinutes={penaltyMinutes}
        loading={busy}
        onPlayerChange={setPlayerId}
        onOffenceChange={setPenaltyOffence}
        onSeverityChange={setPenaltySeverity}
        onMinutesChange={setPenaltyMinutes}
        periodNumber={eventPeriodNumber}
        periods={recordablePeriods}
        overtimePeriodNumber={periodManagement.overtimePeriodNumber}
        shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
        onPeriodChange={setEventPeriodNumber}
        timeMinutes={eventTimeMinutes}
        timeSeconds={eventTimeSeconds}
        onTimeChange={handleEventTimeChange}
        onRecordPenalty={submitEvent}
        onClose={closeEventForm}
      />
      {bulkSaveDefendingSide && (
        <BulkSaveDialog
          isOpen
          goalieName={activePlayerLabels.get(bulkSaveGoalieId) ?? ''}
          teamName={teamNames.get(bulkSaveDefendingSide.teamId) ?? ''}
          currentPeriod={bulkSavePeriod}
          numberOfPeriods={Math.max(periodManagement.rules.numberOfPeriods, bulkSavePeriod)}
          periodDurationMinutes={DEFAULT_HOCKEY_MATCH_RULES.periodDurationMinutes}
          currentElapsedSeconds={getInPeriodSeconds()}
          onSubmit={submitBulkSaves}
          onClose={closeBulkSaveForm}
          loading={busy}
          errorMessage={bulkSaveError}
        />
      )}
      {missedPenaltySide && (
        <MissedPenaltyDialog
          teamName={teamNames.get(missedPenaltySide.teamId) ?? ''}
          shooters={sortPlayersForSelect(toFormPlayers(missedPenaltySide.activePlayers, playerNames))
            .map((player) => ({ id: player.id, label: formatPlayerOptionLabel(player) }))}
          periods={recordablePeriods}
          overtimePeriodNumber={periodManagement.overtimePeriodNumber}
          shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
          periodLabels={{
            field: t('hockey.matches.eventPeriod', 'Period'),
            period: (number: number) => t('hockey.matches.periodN', 'Period {{number}}', { number }),
            overtime: t('hockey.matches.overtime', 'Overtime'),
            shootout: t('hockey.matches.shootout', 'Shootout'),
          }}
          initialPeriod={timer.currentPeriod}
          initialTimeInSeconds={getInPeriodSeconds()}
          onSubmit={recordMissedPenalty}
          onClose={() => setMissedPenaltySideId(null)}
        />
      )}
      {showFinalResultDialog && (
        <FinalResultDialog
          homeTeamName={(home ? teamNames.get(home.teamId) : undefined) ?? t('hockey.matches.manage.home', 'Home')}
          awayTeamName={(away ? teamNames.get(away.teamId) : undefined) ?? t('hockey.matches.manage.away', 'Away')}
          allowOvertime
          allowShootout
          isPlayoff={match.playoffRound != null}
          onSubmit={async (result: MatchFinalResultRequest): Promise<void> => {
            stopClock();
            const updated: HockeyMatchDto = await tournamentFormatService.enterFinalResult<HockeyMatchDto>('hockey', match.id, result);
            restoreFromMatch(updated);
            setMatch(updated);
          }}
          onClose={() => setShowFinalResultDialog(false)}
        />
      )}
      {showDecisionDialog && (
        <MatchDecisionDialog
          current={matchDecisionOf(match.wentToOvertime, match.wentToShootout)}
          allowOvertime
          allowShootout
          onSubmit={changeDecision}
          onClose={() => setShowDecisionDialog(false)}
        />
      )}
      <ShotRecordingForm
        showShotForm={eventForm === 'shot'}
        teamName={selectedTeamName}
        players={formPlayers}
        playerId={playerId}
        shotResult={shotResult}
        loading={busy}
        onPlayerChange={setPlayerId}
        onResultChange={setShotResult}
        periodNumber={eventPeriodNumber}
        periods={recordablePeriods}
        overtimePeriodNumber={periodManagement.overtimePeriodNumber}
        shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
        onPeriodChange={setEventPeriodNumber}
        timeMinutes={eventTimeMinutes}
        timeSeconds={eventTimeSeconds}
        onTimeChange={handleEventTimeChange}
        onRecordShot={submitEvent}
        onClose={closeEventForm}
      />
      <FaceoffRecordingForm
        showFaceoffForm={eventForm === 'faceoff'}
        homeTeamId={home?.id ?? ''}
        awayTeamId={away?.id ?? ''}
        homeTeamName={home ? teamNames.get(home.teamId) ?? t('hockey.matches.home', 'Home') : t('hockey.matches.home', 'Home')}
        awayTeamName={away ? teamNames.get(away.teamId) ?? t('hockey.matches.away', 'Away') : t('hockey.matches.away', 'Away')}
        homePlayers={homeFormPlayers}
        awayPlayers={awayFormPlayers}
        winningMatchTeamId={faceoffWinnerId}
        zone={faceoffZone}
        spot={faceoffSpot}
        winningPlayerId={faceoffWinnerPlayerId}
        losingPlayerId={faceoffLoserPlayerId}
        loading={busy}
        onWinnerChange={(teamId) => {
          setFaceoffWinnerId(teamId);
          setFaceoffWinnerPlayerId('');
          setFaceoffLoserPlayerId('');
        }}
        onZoneChange={(zone) => {
          setFaceoffZone(zone);
          const nextSpots = HOCKEY_FACEOFF_SPOTS_BY_ZONE[zone];
          setFaceoffSpot(nextSpots.includes(faceoffSpot) ? faceoffSpot : nextSpots[0]);
        }}
        onSpotChange={setFaceoffSpot}
        onWinningPlayerChange={setFaceoffWinnerPlayerId}
        onLosingPlayerChange={setFaceoffLoserPlayerId}
        periodNumber={eventPeriodNumber}
        periods={recordablePeriods}
        overtimePeriodNumber={periodManagement.overtimePeriodNumber}
        shootoutPeriodNumber={periodManagement.shootoutPeriodNumber}
        onPeriodChange={setEventPeriodNumber}
        timeMinutes={eventTimeMinutes}
        timeSeconds={eventTimeSeconds}
        onTimeChange={handleEventTimeChange}
        onRecordFaceoff={submitEvent}
        onClose={closeEventForm}
      />
      <EditActiveRosterDialog
        isOpen={isLineupDialogOpen}
        match={match}
        homeTeam={homeTeamEntity}
        awayTeam={awayTeamEntity}
        playerNames={playerNames}
        onLoanGoalkeeperAdded={(teamId, row, displayName) => {
          setTeams((current) => current.map((team) => {
            if (team.id !== teamId) {
              return team;
            }
            if (team.roster.some((item) => item.id === row.id)) {
              return team;
            }
            return { ...team, roster: [...team.roster, row] };
          }));
          setPlayerNames((current) => {
            const next = new Map(current);
            next.set(row.id, displayName);
            return next;
          });
        }}
        onClose={() => setIsLineupDialogOpen(false)}
        onSaved={setMatch}
        onError={setError}
      />
      <ConfirmationDialog
        isOpen={periodManagement.showEndPeriodConfirmation}
        icon="⏱️"
        title={t('hockey.matches.endPeriodEarlyTitle', 'End period early?')}
        message={t('hockey.matches.endPeriodEarlyConfirm', 'The configured period length has not been reached yet. End the period anyway?')}
        confirmText={t('hockey.matches.endPeriod', 'End period')}
        cancelText={t('common.cancel', 'Cancel')}
        isLoading={busy || Boolean(periodManagement.periodLoading[timer.currentPeriod])}
        onConfirm={() => {
          void (async () => {
            try {
              await finishCurrentPeriod();
            } catch (err) {
              setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.operationFailed', 'Operation failed'));
            } finally {
              periodManagement.setShowEndPeriodConfirmation(false);
            }
          })();
        }}
        onCancel={() => periodManagement.setShowEndPeriodConfirmation(false)}
      />
      <ConfirmationDialog
        isOpen={showFinishConfirm}
        icon="⏹️"
        title={t('hockey.matches.finishTitle', 'Finish match')}
        message={t('hockey.matches.finishConfirm', 'Mark this match as finished and recalculate statistics?')}
        confirmText={t('hockey.matches.finish', 'Finish')}
        cancelText={t('common.cancel', 'Cancel')}
        isLoading={busy}
        onConfirm={() => {
          void run(async () => {
            const finishedMatch = await hockeyMatchService.finish(match.id);
            try {
              await hockeyStatisticsService.recalculateMatch(match.id);
            } catch {
              /* stats recalculation is best-effort */
            }
            setShowFinishConfirm(false);
            return finishedMatch;
          });
        }}
        onCancel={() => setShowFinishConfirm(false)}
      />
      <ConfirmationDialog
        isOpen={showReopenConfirm}
        icon="🔓"
        title={t('hockey.matches.manage.reopenMatch', 'Open match')}
        message={t('hockey.matches.manage.reopenConfirm', 'Reopen this match for live recording?')}
        confirmText={t('hockey.matches.manage.reopenMatch', 'Open match')}
        cancelText={t('common.cancel', 'Cancel')}
        isLoading={busy}
        onConfirm={() => {
          void run(async () => {
            const reopened = await hockeyMatchService.setStatus(match.id, 'InProgress');
            setShowReopenConfirm(false);
            return reopened;
          });
        }}
        onCancel={() => setShowReopenConfirm(false)}
      />
      <ConfirmationDialog
        isOpen={pendingDelete !== null}
        icon="🗑️"
        title={
          (pendingDelete?.length ?? 0) > 1
            ? t('matchManage.confirmDelete.titleMany', { count: pendingDelete?.length ?? 0, defaultValue: 'Delete {{count}} events' })
            : t('matchManage.confirmDelete.title', 'Delete event')
        }
        message={
          (pendingDelete?.length ?? 0) > 1
            ? t('matchManage.confirmDelete.messageMany', { count: pendingDelete?.length ?? 0, defaultValue: 'Delete {{count}} selected events?' })
            : t('matchManage.confirmDelete.message', 'Delete the selected event?')
        }
        warningMessage={t('matchManage.confirmDelete.warning', 'This action cannot be undone.')}
        confirmText={t('matchManage.confirmDelete.confirm', 'Delete')}
        isLoading={busy}
        onConfirm={() => {
          const events: HockeyMatchEventDto[] = pendingDelete ?? [];
          setPendingDelete(null);
          if (events.length > 1) {
            void deleteEventGroup(events.map((eventItem) => eventItem.id));
          } else if (events.length === 1) {
            void deleteEvent(events[0].id, events[0].eventType);
          }
        }}
        onCancel={() => setPendingDelete(null)}
      />
    </>
  );
}

interface ManageHockeyMatchPageProps {
  /** Which area opened the desk. Defaults to the admin view. */
  mode?: ManageMatchMode;
}

function ManageHockeyMatchPage({ mode = 'admin' }: ManageHockeyMatchPageProps) {
  const isOfficialMode: boolean = mode === 'official';
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { matchId } = useParams<{ matchId: string }>();
  const [searchParams] = useSearchParams();
  const [match, setMatch] = useState<HockeyMatchDto | null>(null);
  const [teams, setTeams] = useState<Array<{ id: string; name: string }>>([]);
  const [homeTeamId, setHomeTeamId] = useState('');
  const [awayTeamId, setAwayTeamId] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [assigning, setAssigning] = useState(false);

  const returnTo = searchParams.get('returnTo') || (isOfficialMode ? '/official' : '/admin/hockey/matches');

  useEffect(() => {
    if (!matchId) {
      setError(t('hockey.matches.manage.errors.matchIdMissing', 'Match ID is missing'));
      setLoading(false);
      return;
    }
    const fetchMatch = async (): Promise<void> => {
      try {
        const loaded = await hockeyMatchService.getById(matchId);
        setMatch(loaded);
        // Team options only feed the admin-only team assignment.
        if (!isOfficialMode) {
          const kind = hockeyCompetitionKind(String(loaded.matchType));
          const enrolled = loaded.competitionId
            ? await loadHockeyEnrolledTeams(loaded.competitionId, kind)
            : (await hockeyTeamService.getAll()).map((team) => ({ id: team.id, name: team.name }));
          setTeams(enrolled);
        }
        setHomeTeamId(loaded.homeTeamId ?? '');
        setAwayTeamId(loaded.awayTeamId ?? '');
      } catch (err) {
        setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.loadMatch', 'An error occurred while fetching match data.'));
      } finally {
        setLoading(false);
      }
    };
    void fetchMatch();
  }, [matchId, t, isOfficialMode]);

  // The admin view keeps its bare loading and error states; the official view always shows its header.
  const wrapOfficial = (content: ReactElement): ReactElement => (
    isOfficialMode
      ? <OfficialPageTemplate documentTitle={t('hockey.matches.manage.title', 'Match management')} wide>{content}</OfficialPageTemplate>
      : content
  );

  if (loading) {
    return wrapOfficial(<div>{t('common.loading', 'Loading...')}</div>);
  }

  if (error && !match) {
    return wrapOfficial(
      <div className="manage-match-page">
        <ErrorPopup message={error} />
      </div>
    );
  }

  if (!match) {
    return wrapOfficial(<div>{t('hockey.matches.manage.notFound', 'Match not found.')}</div>);
  }

  const isTeamsAssignable = match.status === 'Scheduled' || match.status === 'Postponed';
  const isMissingTeams = !match.homeTeamId || !match.awayTeamId;

  const renderShell = (content: ReactNode): ReactElement => (
    isOfficialMode
      ? <OfficialPageTemplate documentTitle={t('hockey.matches.manage.title', 'Match management')} wide>{content}</OfficialPageTemplate>
      : <PageTemplate title="Manage match page">{content}</PageTemplate>
  );

  return renderShell(
      <div className="manage-match-page">
        <div className="page-header">
          <div className="page-header__top">
            <h1 className="page-title-compact font-title">{t('hockey.matches.manage.title', 'Match management')}</h1>
            <div className="page-header__actions">
              {!isOfficialMode && isTeamsAssignable && (
                <button
                  type="button"
                  className="edit-match-button"
                  onClick={() => navigate(`/admin/hockey/matches/${match.id}/edit`)}
                >
                  <span className="edit-match-button__icon" aria-hidden="true">👥</span>
                  <span className="edit-match-button__label">
                    {isMissingTeams
                      ? t('hockey.matches.assignTeams.actionMissing', 'Assign teams')
                      : t('hockey.matches.assignTeams.actionChange', 'Change teams')}
                  </span>
                </button>
              )}
              {!isOfficialMode && !isHockeyMatchFinished(match.status) && (
                <button
                  type="button"
                  className="edit-match-button"
                  onClick={() => navigate(`/admin/hockey/matches/${match.id}/edit`)}
                >
                  <span className="edit-match-button__icon" aria-hidden="true">✏️</span>
                  <span className="edit-match-button__label">{t('hockey.matches.actions.edit', 'Edit')}</span>
                </button>
              )}
            </div>
          </div>
          {!isOfficialMode && isMissingTeams && isTeamsAssignable && (
            <div className="page-header__missing-teams" role="status">
              <i className="fas fa-info-circle" aria-hidden="true"></i>
              {t('hockey.matches.assignTeams.missingBanner', 'This match does not have both teams yet. Assign teams before starting.')}
            </div>
          )}
        </div>
        {isMissingTeams ? (
          <div className="manage-match-page__placeholder">
            <i className="fas fa-users-slash" aria-hidden="true"></i>
            <p>{t('hockey.matches.assignTeams.placeholderBody', 'Both teams must be assigned before the live desk can open.')}</p>
            {!isOfficialMode && (
              <>
                <div className="form-row" style={{ display: 'flex', gap: '8px', flexWrap: 'wrap', justifyContent: 'center' }}>
                  <select value={homeTeamId} onChange={(event) => setHomeTeamId(event.target.value)}>
                    <option value="">{t('hockey.matches.homeTeamPlaceholder', 'Select home team')}</option>
                    {teams.map((team) => <option key={team.id} value={team.id}>{team.name}</option>)}
                  </select>
                  <select value={awayTeamId} onChange={(event) => setAwayTeamId(event.target.value)}>
                    <option value="">{t('hockey.matches.awayTeamPlaceholder', 'Select away team')}</option>
                    {teams.map((team) => <option key={team.id} value={team.id}>{team.name}</option>)}
                  </select>
                </div>
                <button
                  type="button"
                  className="manage-match-page__placeholder-action"
                  disabled={!homeTeamId || !awayTeamId || homeTeamId === awayTeamId || assigning}
                  onClick={() => {
                    void (async () => {
                      setAssigning(true);
                      try {
                        setMatch(await hockeyMatchService.assignTeams(match.id, homeTeamId, awayTeamId));
                      } catch (err) {
                        setError(err instanceof Error ? err.message : t('hockey.matches.manage.errors.assignTeams', 'Failed to assign teams'));
                      } finally {
                        setAssigning(false);
                      }
                    })();
                  }}
                >
                  <i className="fas fa-user-plus" aria-hidden="true"></i>
                  {t('hockey.matches.assignTeams.action', 'Assign teams')}
                </button>
              </>
            )}
          </div>
        ) : (
          <MatchTimerProvider matchId={match.id} initialPeriod={match.currentPeriodNumber || 1}>
            <ManageHockeyMatchContent match={match} setMatch={setMatch} onClose={() => navigate(returnTo)} mode={mode} />
          </MatchTimerProvider>
        )}
      </div>
  );
}

export default ManageHockeyMatchPage;
