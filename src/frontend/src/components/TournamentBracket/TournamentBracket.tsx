import { useMemo, type KeyboardEvent, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import type {
  FloorballPlayoffMatchDto,
  FloorballPlayoffTeamDto
} from '../../types/floorball/tournamentTypes';
import './TournamentBracket.scss';

/** One round of any sport's bracket. Hockey adds Qualification, RoundOf16 and BronzeGame. */
export interface BracketRoundView {
  round: string;
  matches: FloorballPlayoffMatchDto[];
}

/** Bracket shape shared by the floorball, football and hockey bracket endpoints. */
export interface BracketView {
  champion: FloorballPlayoffTeamDto | null;
  rounds: BracketRoundView[];
}

interface TournamentBracketProps {
  bracket: BracketView;
  /**
   * Compact mode trims the card padding and font sizes so the bracket fits inside narrower
   * containers (e.g. the admin EditTournamentPage right column). Optional.
   */
  compact?: boolean;
  /**
   * Where to navigate when a match card is clicked.
   *  - 'public' (default): navigate to the public match detail page (`/match/{id}`).
   *  - 'admin': navigate to the admin match management view (`/admin/floorball/matches/manage/{id}`).
   */
  linkMode?: 'public' | 'admin';
  /**
   * Optional return path appended as a `returnTo` query parameter when `linkMode='admin'`.
   * The manage-match view honours this when the user clicks Close, so opening a match from
   * the tournament bracket sends them back to the bracket tab instead of the global match
   * list. Ignored in `'public'` mode.
   */
  adminReturnTo?: string;
  /**
   * Optional handler invoked when the operator clicks the inline "Assign teams" affordance on
   * a still-scheduled / postponed playoff card. Only rendered when `linkMode='admin'` and the
   * caller has supplied this prop — callers typically use it to open an AssignTeamsDialog
   * over the bracket without navigating away. When omitted the affordance is hidden.
   */
  onAssignTeams?: (matchId: string) => void;
  /** Admin match path for a match id. Defaults to the floorball manage-match view. */
  adminMatchPath?: (matchId: string) => string;
  /** Public match path for a match id. Defaults to `/match/{id}`. */
  publicMatchPath?: (matchId: string) => string;
}

const ROUND_DISPLAY_ORDER: string[] = [
  'Qualification',
  'RoundOf16',
  'QuarterFinal',
  'SemiFinal',
  'ThirdPlaceMatch',
  'BronzeGame',
  'Final'
];

const PLACEMENT_ROUND = 'PlacementGame';

function formatScheduledDateTime(iso: string): string {
  const date = new Date(iso);
  return date.toLocaleString('fi-FI', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  });
}

function isCompleted(status: string): boolean {
  const normalized = status.toLowerCase();
  return normalized === 'completed' || normalized === 'finished' || normalized === 'forfeit';
}

function isInProgress(status: string): boolean {
  const normalized = status.toLowerCase();
  return ['inprogress', 'live', 'paused', 'warmup', 'intermission', 'overtime', 'shootout'].includes(normalized);
}

interface TeamSlotProps {
  team: FloorballPlayoffTeamDto | null;
  resolved: boolean;
  score: number | null;
  isWinner: boolean;
  tbdLabel: string;
}

function TeamSlot({ team, resolved, score, isWinner, tbdLabel }: TeamSlotProps): ReactElement {
  const showTbd = !resolved || team == null;
  return (
    <div className={`tournament-bracket__slot${isWinner ? ' tournament-bracket__slot--winner' : ''}${showTbd ? ' tournament-bracket__slot--tbd' : ''}`}>
      <div className="tournament-bracket__slot-team">
        {showTbd ? (
          <>
            <div className="tournament-bracket__slot-logo tournament-bracket__slot-logo--placeholder" aria-hidden="true" />
            <span className="tournament-bracket__slot-name tournament-bracket__slot-name--tbd">{tbdLabel}</span>
          </>
        ) : (
          <>
            {team!.teamLogo && team!.teamLogo.trim() !== '' ? (
              <img
                className="tournament-bracket__slot-logo"
                src={team!.teamLogo}
                alt={team!.teamName}
                onError={(e) => {
                  const target = e.target as HTMLImageElement;
                  target.style.display = 'none';
                }}
              />
            ) : (
              <div className="tournament-bracket__slot-logo tournament-bracket__slot-logo--placeholder" aria-hidden="true" />
            )}
            <span className="tournament-bracket__slot-name">{team!.teamName}</span>
          </>
        )}
      </div>
      <div className="tournament-bracket__slot-score">
        {score == null ? '–' : score}
      </div>
    </div>
  );
}

interface MatchCardProps {
  match: FloorballPlayoffMatchDto;
  roundKey: string;
  /** Title shown above the teams, for example "Match for 5th place". */
  title?: string;
  onSelect: (matchId: string) => void;
  tbdLabel: string;
  notStartedLabel: string;
  liveLabel: string;
  completedLabel: string;
  /**
   * Optional handler for the inline "Assign teams" admin affordance. When provided, an icon
   * button is rendered on the card and clicking it short-circuits the card's own
   * navigation `onSelect` via `stopPropagation`.
   */
  onAssignTeams?: (matchId: string) => void;
  assignTeamsLabel: string;
}

function MatchCard({
  match,
  roundKey,
  title,
  onSelect,
  tbdLabel,
  notStartedLabel,
  liveLabel,
  completedLabel,
  onAssignTeams,
  assignTeamsLabel
}: MatchCardProps): ReactElement {
  const completed = isCompleted(match.status);
  const live = isInProgress(match.status);
  const homeWon = completed && match.homeScore > match.awayScore;
  const awayWon = completed && match.awayScore > match.homeScore;

  // Show scores only when something has been entered. For not-yet-started matches the slots show "–".
  const showScores = completed || live;

  const statusLabel = completed ? completedLabel : live ? liveLabel : notStartedLabel;

  const handleClick = (): void => {
    onSelect(match.matchId);
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLDivElement>): void => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      onSelect(match.matchId);
    }
  };

  return (
    <div
      className={`tournament-bracket__match${completed ? ' tournament-bracket__match--completed' : ''}${live ? ' tournament-bracket__match--live' : ''}${roundKey === 'ThirdPlaceMatch' || roundKey === 'BronzeGame' ? ' tournament-bracket__match--bronze' : ''}`}
      role="button"
      tabIndex={0}
      onClick={handleClick}
      onKeyDown={handleKeyDown}
    >
      <div className="tournament-bracket__match-header">
        <span className="tournament-bracket__match-date">
          {formatScheduledDateTime(match.scheduledDateTime)}
        </span>
        <span className={`tournament-bracket__match-status tournament-bracket__match-status--${completed ? 'completed' : live ? 'live' : 'scheduled'}`}>
          {statusLabel}
        </span>
        {onAssignTeams && !completed && !live && (
          <button
            type="button"
            className="tournament-bracket__match-assign"
            onClick={(e) => {
              // Don't propagate to the card's navigation handler — the operator wants to
              // edit the team slots in place, not jump to the manage-match view.
              e.stopPropagation();
              onAssignTeams(match.matchId);
            }}
            onKeyDown={(e) => {
              // The card itself listens for Enter/Space to navigate; intercept those keys
              // here so triggering the button via keyboard does not also bubble up.
              if (e.key === 'Enter' || e.key === ' ') {
                e.stopPropagation();
              }
            }}
            title={assignTeamsLabel}
            aria-label={assignTeamsLabel}
          >
            <i className="fas fa-user-edit" aria-hidden="true"></i>
          </button>
        )}
      </div>
      {title && <div className="tournament-bracket__match-title">{title}</div>}
      <TeamSlot
        team={match.homeTeam}
        resolved={match.isHomeFeederResolved}
        score={showScores ? match.homeScore : null}
        isWinner={homeWon}
        tbdLabel={tbdLabel}
      />
      <TeamSlot
        team={match.awayTeam}
        resolved={match.isAwayFeederResolved}
        score={showScores ? match.awayScore : null}
        isWinner={awayWon}
        tbdLabel={tbdLabel}
      />
      {match.venue && (
        <div className="tournament-bracket__match-venue">
          <i className="fas fa-map-marker-alt" aria-hidden="true"></i>
          {match.venue}
        </div>
      )}
    </div>
  );
}

export default function TournamentBracket({
  bracket,
  compact = false,
  linkMode = 'public',
  adminReturnTo,
  onAssignTeams,
  adminMatchPath,
  publicMatchPath
}: TournamentBracketProps): ReactElement {
  const { t } = useTranslation();
  const navigate = useNavigate();

  const orderedRounds = useMemo<BracketRoundView[]>(() => {
    const roundMap = new Map<string, BracketRoundView>();
    bracket.rounds.forEach((r) => {
      roundMap.set(r.round, r);
    });
    return ROUND_DISPLAY_ORDER
      .map((key) => roundMap.get(key))
      .filter((r): r is BracketRoundView => r !== undefined);
  }, [bracket.rounds]);

  const placementMatches = useMemo<FloorballPlayoffMatchDto[]>(
    () => bracket.rounds.find((r) => r.round === PLACEMENT_ROUND)?.matches ?? [],
    [bracket.rounds]
  );

  const handleSelectMatch = (matchId: string): void => {
    if (linkMode === 'admin') {
      const base: string = adminMatchPath ? adminMatchPath(matchId) : `/admin/floorball/matches/manage/${matchId}`;
      const target: string = adminReturnTo
        ? `${base}?returnTo=${encodeURIComponent(adminReturnTo)}`
        : base;
      navigate(target);
      return;
    }
    navigate(publicMatchPath ? publicMatchPath(matchId) : `/match/${matchId}`);
  };

  const tbdLabel = t('tournaments.playoffs.tbd', 'TBD');
  const notStartedLabel = t('tournaments.playoffs.statusScheduled', 'Aikataulutettu');
  const liveLabel = t('tournaments.playoffs.statusLive', 'Käynnissä');
  const completedLabel = t('tournaments.playoffs.statusCompleted', 'Päättynyt');
  const assignTeamsLabel = t('floorball.matches.assignTeams.action', 'Aseta joukkueet');

  if (orderedRounds.length === 0 && placementMatches.length === 0) {
    return (
      <div className="tournament-bracket tournament-bracket--empty">
        <p>{t('tournaments.playoffs.empty', 'Pudotuspelikaaviota ei ole vielä luotu.')}</p>
      </div>
    );
  }

  const roundLabel = (round: string): string => t(`tournamentFormat.playoffs.rounds.${round}`);
  const placementTitle = (match: FloorballPlayoffMatchDto): string | undefined =>
    match.label
      ?? (match.placementPosition != null
        ? t('tournamentFormat.playoffs.placementFor', { position: match.placementPosition })
        : undefined);

  return (
    <div className={`tournament-bracket${compact ? ' tournament-bracket--compact' : ''}`}>
      {bracket.champion && (
        <div className="tournament-bracket__champion" role="status">
          <span className="tournament-bracket__champion-label">
            <span className="tournament-bracket__champion-icon" aria-hidden="true">🏆</span>
            {t('tournaments.playoffs.champion', 'Mestari')}
          </span>
          <div className="tournament-bracket__champion-team">
            {bracket.champion.teamLogo && bracket.champion.teamLogo.trim() !== '' ? (
              <img
                className="tournament-bracket__champion-logo"
                src={bracket.champion.teamLogo}
                alt={bracket.champion.teamName}
              />
            ) : (
              <div className="tournament-bracket__champion-logo tournament-bracket__champion-logo--placeholder" aria-hidden="true" />
            )}
            <span className="tournament-bracket__champion-name">{bracket.champion.teamName}</span>
          </div>
        </div>
      )}

      <div className="tournament-bracket__scroller">
        <div className="tournament-bracket__rounds">
          {orderedRounds.map((round) => (
            <section key={round.round} className={`tournament-bracket__round tournament-bracket__round--${round.round.toLowerCase()}`}>
              <header className="tournament-bracket__round-header">
                <h3>{roundLabel(round.round)}</h3>
              </header>
              <div className="tournament-bracket__round-matches">
                {round.matches.map((match) => (
                  <MatchCard
                    key={match.matchId}
                    match={match}
                    roundKey={round.round}
                    title={match.label ?? undefined}
                    onSelect={handleSelectMatch}
                    tbdLabel={tbdLabel}
                    notStartedLabel={notStartedLabel}
                    liveLabel={liveLabel}
                    completedLabel={completedLabel}
                    onAssignTeams={linkMode === 'admin' ? onAssignTeams : undefined}
                    assignTeamsLabel={assignTeamsLabel}
                  />
                ))}
              </div>
            </section>
          ))}
        </div>
      </div>

      {placementMatches.length > 0 && (
        <section className="tournament-bracket__placement">
          <header className="tournament-bracket__round-header">
            <h3>{t('tournamentFormat.playoffs.placementGames')}</h3>
          </header>
          <div className="tournament-bracket__placement-matches">
            {placementMatches.map((match) => (
              <MatchCard
                key={match.matchId}
                match={match}
                roundKey={PLACEMENT_ROUND}
                title={placementTitle(match)}
                onSelect={handleSelectMatch}
                tbdLabel={tbdLabel}
                notStartedLabel={notStartedLabel}
                liveLabel={liveLabel}
                completedLabel={completedLabel}
                onAssignTeams={linkMode === 'admin' ? onAssignTeams : undefined}
                assignTeamsLabel={assignTeamsLabel}
              />
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
