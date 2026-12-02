import { useMemo, useState, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import PlayoffMatchFormDialog, { type PlayoffFormOption } from '../../match/PlayoffMatchFormDialog';
import ConvertToPlayoffDialog from '../../match/ConvertToPlayoffDialog';
import {
  tournamentFormatService,
  type ConvertToPlayoffMatchRequest,
  type TournamentPlayoffMatchRequest,
  type TournamentSport,
} from '../../../api/common/tournamentFormatService';
import './TournamentPlayoffMatchesPanel.scss';

/** Fields the panel reads from a sport's match DTO. */
export interface PlayoffMatchRow {
  id: string;
  status: string;
  homeTeamId: string | null;
  awayTeamId: string | null;
  homeTeamName: string | null;
  awayTeamName: string | null;
  scheduledDateTime: string;
  venue?: string | null;
  playoffRound?: string | null;
  playoffMatchOrder?: number | null;
  nextMatchId?: string | null;
  nextMatchSlot?: string | null;
  placementPosition?: number | null;
  playoffLabel?: string | null;
  tournamentGroupId?: string | null;
}

interface TournamentPlayoffMatchesPanelProps {
  sport: TournamentSport;
  tournamentId: string;
  /** Round enum names of the sport, in display order. */
  rounds: string[];
  /** All matches of the tournament; the panel lists the playoff ones. */
  matches: PlayoffMatchRow[];
  /** Teams of the tournament. */
  teams: PlayoffFormOption[];
  defaultVenue?: string | null;
  /** False when the tournament has no playoff stage or has ended. */
  canEdit: boolean;
  /** Called after a match was created or changed. */
  onChanged: () => void;
}

const EDITABLE_STATUSES: string[] = ['Scheduled', 'Postponed'];

/**
 * Lists a tournament's playoff and placement matches and lets the admin add or change them by
 * hand, for formats the bracket generator does not cover. Shared by floorball and football.
 */
function TournamentPlayoffMatchesPanel({
  sport,
  tournamentId,
  rounds,
  matches,
  teams,
  defaultVenue,
  canEdit,
  onChanged,
}: TournamentPlayoffMatchesPanelProps): ReactElement {
  const { t } = useTranslation();
  const [editing, setEditing] = useState<PlayoffMatchRow | null>(null);
  const [adding, setAdding] = useState<boolean>(false);
  const [converting, setConverting] = useState<boolean>(false);

  const playoffMatches = useMemo<PlayoffMatchRow[]>(() => {
    const roundIndex = (round: string | null | undefined): number => {
      const index: number = round ? rounds.indexOf(round) : -1;
      return index === -1 ? rounds.length : index;
    };
    return matches
      .filter((match) => match.playoffRound != null && match.playoffRound !== 'None')
      .sort((a, b) =>
        roundIndex(a.playoffRound) - roundIndex(b.playoffRound)
        || (a.placementPosition ?? 0) - (b.placementPosition ?? 0)
        || (a.playoffMatchOrder ?? 0) - (b.playoffMatchOrder ?? 0));
  }, [matches, rounds]);

  const describe = (match: PlayoffMatchRow): string => {
    const round: string = t(`tournamentFormat.playoffs.rounds.${match.playoffRound ?? ''}`);
    const title: string = match.playoffLabel
      ?? (match.placementPosition != null
        ? t('tournamentFormat.playoffs.placementFor', { position: match.placementPosition })
        : `${round} ${(match.playoffMatchOrder ?? 0) + 1}`);
    const tbd: string = t('tournamentFormat.playoffs.manual.teamTbd');
    return `${title}: ${match.homeTeamName ?? tbd} – ${match.awayTeamName ?? tbd}`;
  };

  const groupMatchOptions = useMemo<PlayoffFormOption[]>(() => {
    const tbd: string = t('tournamentFormat.playoffs.manual.teamTbd');
    return matches
      .filter((match) => match.tournamentGroupId && (match.playoffRound == null || match.playoffRound === 'None')
        && match.status !== 'Cancelled')
      .sort((a, b) => a.scheduledDateTime.localeCompare(b.scheduledDateTime))
      .map((match) => ({
        value: match.id,
        label: `${new Date(match.scheduledDateTime).toLocaleString()} · ${match.homeTeamName ?? tbd} – ${match.awayTeamName ?? tbd}`,
      }));
  }, [matches, t]);

  const nextMatchOptions = (current: PlayoffMatchRow | null): PlayoffFormOption[] =>
    playoffMatches
      .filter((match) => match.id !== current?.id && match.playoffRound !== 'PlacementGame')
      .map((match) => ({ value: match.id, label: describe(match) }));

  const toRequest = (match: PlayoffMatchRow): TournamentPlayoffMatchRequest => ({
    round: match.playoffRound ?? rounds[0],
    order: match.playoffMatchOrder ?? 0,
    homeTeamId: match.homeTeamId,
    awayTeamId: match.awayTeamId,
    scheduledDateTime: match.scheduledDateTime,
    venue: match.venue ?? null,
    nextMatchId: match.nextMatchId ?? null,
    nextMatchSlot: match.nextMatchSlot === 'Away' ? 'Away' : match.nextMatchSlot === 'Home' ? 'Home' : null,
    placementPosition: match.placementPosition ?? null,
    label: match.playoffLabel ?? null,
  });

  const handleCreate = async (request: TournamentPlayoffMatchRequest): Promise<void> => {
    await tournamentFormatService.createPlayoffMatch(sport, tournamentId, request);
    onChanged();
  };

  const handleUpdate = async (request: TournamentPlayoffMatchRequest): Promise<void> => {
    if (!editing) return;
    await tournamentFormatService.updatePlayoffMatch(sport, tournamentId, editing.id, request);
    onChanged();
  };

  const handleConvert = async (matchId: string, request: ConvertToPlayoffMatchRequest): Promise<void> => {
    await tournamentFormatService.convertToPlayoffMatch(sport, tournamentId, matchId, request);
    onChanged();
  };

  return (
    <section className="tournament-playoff-matches">
      <header className="tournament-playoff-matches__header">
        <h3>{t('tournamentFormat.playoffs.manual.title')}</h3>
        {canEdit && (
          <div className="tournament-playoff-matches__actions">
            {groupMatchOptions.length > 0 && (
              <button type="button" className="btn btn-secondary" onClick={() => setConverting(true)}>
                <i className="fas fa-exchange-alt" aria-hidden="true"></i> {t('tournamentFormat.playoffs.convert.open')}
              </button>
            )}
            <button type="button" className="btn btn-primary" onClick={() => setAdding(true)}>
              <i className="fas fa-plus" aria-hidden="true"></i> {t('tournamentFormat.playoffs.manual.add')}
            </button>
          </div>
        )}
      </header>

      {playoffMatches.length === 0 ? (
        <p className="tournament-playoff-matches__empty">{t('tournamentFormat.playoffs.manual.empty')}</p>
      ) : (
        <ul className="tournament-playoff-matches__list">
          {playoffMatches.map((match) => (
            <li key={match.id} className="tournament-playoff-matches__item">
              <span className="tournament-playoff-matches__name">{describe(match)}</span>
              <span className="tournament-playoff-matches__time">
                {new Date(match.scheduledDateTime).toLocaleString()}
              </span>
              {canEdit && EDITABLE_STATUSES.includes(match.status) && (
                <button
                  type="button"
                  className="btn btn-secondary tournament-playoff-matches__edit"
                  onClick={() => setEditing(match)}
                  aria-label={t('tournamentFormat.playoffs.manual.edit')}
                  title={t('tournamentFormat.playoffs.manual.edit')}
                >
                  <i className="fas fa-pen" aria-hidden="true"></i>
                </button>
              )}
            </li>
          ))}
        </ul>
      )}

      {adding && (
        <PlayoffMatchFormDialog
          rounds={rounds}
          teams={teams}
          nextMatches={nextMatchOptions(null)}
          defaultVenue={defaultVenue}
          onSubmit={handleCreate}
          onClose={() => setAdding(false)}
        />
      )}

      {converting && (
        <ConvertToPlayoffDialog
          rounds={rounds}
          groupMatches={groupMatchOptions}
          onSubmit={handleConvert}
          onClose={() => setConverting(false)}
        />
      )}

      {editing && (
        <PlayoffMatchFormDialog
          rounds={rounds}
          teams={teams}
          nextMatches={nextMatchOptions(editing)}
          initial={toRequest(editing)}
          defaultVenue={defaultVenue}
          onSubmit={handleUpdate}
          onClose={() => setEditing(null)}
        />
      )}
    </section>
  );
}

export default TournamentPlayoffMatchesPanel;
