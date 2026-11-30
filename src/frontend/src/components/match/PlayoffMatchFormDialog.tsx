import { useRef, useState, type FormEvent, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import { useDialogBehavior } from '../../hooks/useDialogBehavior';
import type { TournamentPlayoffMatchRequest } from '../../api/common/tournamentFormatService';
import './BulkSaveDialog.scss';
import './PlayoffMatchFormDialog.scss';

/** Option in one of the dialog's selects. */
export interface PlayoffFormOption {
  value: string;
  label: string;
}

interface PlayoffMatchFormDialogProps {
  /** Round enum names of the sport, in display order. */
  rounds: string[];
  /** Teams of the tournament. */
  teams: PlayoffFormOption[];
  /** Other playoff matches the winner can advance to (value = match id). */
  nextMatches: PlayoffFormOption[];
  /** Existing values when editing; empty for a new match. */
  initial?: TournamentPlayoffMatchRequest;
  /** Venue filled in for a new match. */
  defaultVenue?: string | null;
  /** Rejects with the backend's error when the match could not be saved. */
  onSubmit: (request: TournamentPlayoffMatchRequest) => Promise<void>;
  onClose: () => void;
}

const PLACEMENT_ROUND = 'PlacementGame';

/** Formats an ISO date for a `datetime-local` input, in local time. */
function toLocalInput(iso: string | undefined): string {
  if (!iso) return '';
  const date: Date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (value: number): string => value.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/**
 * Adds or edits a playoff or placement match by hand, for formats the bracket generator does not
 * cover. Shared by the floorball, football and hockey tournament admin pages.
 */
function PlayoffMatchFormDialog({
  rounds,
  teams,
  nextMatches,
  initial,
  defaultVenue,
  onSubmit,
  onClose,
}: PlayoffMatchFormDialogProps): ReactElement {
  const { t } = useTranslation();
  const dialogRef = useRef<HTMLDivElement | null>(null);
  const [round, setRound] = useState<string>(initial?.round ?? rounds[0] ?? PLACEMENT_ROUND);
  const [order, setOrder] = useState<string>(String(initial?.order ?? 0));
  const [placementPosition, setPlacementPosition] = useState<string>(
    initial?.placementPosition != null ? String(initial.placementPosition) : '',
  );
  const [label, setLabel] = useState<string>(initial?.label ?? '');
  const [homeTeamId, setHomeTeamId] = useState<string>(initial?.homeTeamId ?? '');
  const [awayTeamId, setAwayTeamId] = useState<string>(initial?.awayTeamId ?? '');
  const [dateTime, setDateTime] = useState<string>(toLocalInput(initial?.scheduledDateTime));
  const [venue, setVenue] = useState<string>(initial?.venue ?? defaultVenue ?? '');
  const [nextMatchId, setNextMatchId] = useState<string>(initial?.nextMatchId ?? '');
  const [nextMatchSlot, setNextMatchSlot] = useState<'Home' | 'Away'>(initial?.nextMatchSlot ?? 'Home');
  const [saving, setSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  useDialogBehavior(true, dialogRef, onClose);

  const isPlacement: boolean = round === PLACEMENT_ROUND;

  const handleSubmit = async (event: FormEvent<HTMLFormElement>): Promise<void> => {
    event.preventDefault();
    const parsedOrder: number = Number(order);
    const parsedPosition: number | null = isPlacement && placementPosition.trim() !== '' ? Number(placementPosition) : null;
    if (!dateTime || Number.isNaN(parsedOrder) || (parsedPosition !== null && Number.isNaN(parsedPosition))) {
      setError(t('tournamentFormat.playoffs.manual.failed'));
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await onSubmit({
        round,
        order: parsedOrder,
        homeTeamId: homeTeamId || null,
        awayTeamId: awayTeamId || null,
        scheduledDateTime: new Date(dateTime).toISOString(),
        venue: venue.trim() || null,
        nextMatchId: isPlacement ? null : nextMatchId || null,
        nextMatchSlot: !isPlacement && nextMatchId ? nextMatchSlot : null,
        placementPosition: parsedPosition,
        label: label.trim() || null,
      });
      onClose();
    } catch (submitError) {
      setError(submitError instanceof Error && submitError.message
        ? submitError.message
        : t('tournamentFormat.playoffs.manual.failed'));
      setSaving(false);
    }
  };

  return (
    <div className="bulk-save-modal-overlay" onClick={onClose} role="presentation">
      <div
        ref={dialogRef}
        tabIndex={-1}
        className="bulk-save-modal playoff-match-form"
        onClick={(event) => event.stopPropagation()}
        role="dialog"
        aria-modal="true"
        aria-labelledby="playoff-match-form-title"
      >
        <form onSubmit={(event) => void handleSubmit(event)}>
          <div className="bulk-save-modal__header">
            <h3 id="playoff-match-form-title">
              {initial ? t('tournamentFormat.playoffs.manual.edit') : t('tournamentFormat.playoffs.manual.add')}
            </h3>
            <button
              className="bulk-save-modal__close"
              onClick={onClose}
              disabled={saving}
              type="button"
              aria-label={t('common.close')}
            >
              ×
            </button>
          </div>

          <div className="bulk-save-modal__body playoff-match-form__grid">
            <label className="playoff-match-form__field">
              <span>{t('tournamentFormat.playoffs.manual.round')}</span>
              <select value={round} onChange={(event) => setRound(event.target.value)} disabled={saving}>
                {rounds.map((value) => (
                  <option key={value} value={value}>
                    {t(`tournamentFormat.playoffs.rounds.${value}`)}
                  </option>
                ))}
              </select>
            </label>

            {isPlacement ? (
              <label className="playoff-match-form__field">
                <span>{t('tournamentFormat.playoffs.manual.placementPosition')}</span>
                <input
                  type="number"
                  min={1}
                  max={99}
                  value={placementPosition}
                  onChange={(event) => setPlacementPosition(event.target.value)}
                  disabled={saving}
                />
                <small>{t('tournamentFormat.playoffs.manual.placementPositionHint')}</small>
              </label>
            ) : (
              <label className="playoff-match-form__field">
                <span>{t('tournamentFormat.playoffs.manual.order')}</span>
                <input
                  type="number"
                  min={0}
                  max={63}
                  value={order}
                  onChange={(event) => setOrder(event.target.value)}
                  disabled={saving}
                />
                <small>{t('tournamentFormat.playoffs.manual.orderHint')}</small>
              </label>
            )}

            <label className="playoff-match-form__field playoff-match-form__field--wide">
              <span>{t('tournamentFormat.playoffs.manual.label')}</span>
              <input type="text" maxLength={100} value={label} onChange={(event) => setLabel(event.target.value)} disabled={saving} />
            </label>

            <label className="playoff-match-form__field">
              <span>{t('tournamentFormat.playoffs.manual.homeTeam')}</span>
              <select value={homeTeamId} onChange={(event) => setHomeTeamId(event.target.value)} disabled={saving}>
                <option value="">{t('tournamentFormat.playoffs.manual.teamTbd')}</option>
                {teams.map((team) => (
                  <option key={team.value} value={team.value}>{team.label}</option>
                ))}
              </select>
            </label>

            <label className="playoff-match-form__field">
              <span>{t('tournamentFormat.playoffs.manual.awayTeam')}</span>
              <select value={awayTeamId} onChange={(event) => setAwayTeamId(event.target.value)} disabled={saving}>
                <option value="">{t('tournamentFormat.playoffs.manual.teamTbd')}</option>
                {teams.map((team) => (
                  <option key={team.value} value={team.value}>{team.label}</option>
                ))}
              </select>
            </label>

            <label className="playoff-match-form__field">
              <span>{t('tournamentFormat.playoffs.manual.dateTime')}</span>
              <input
                type="datetime-local"
                required
                value={dateTime}
                onChange={(event) => setDateTime(event.target.value)}
                disabled={saving}
              />
            </label>

            <label className="playoff-match-form__field">
              <span>{t('tournamentFormat.playoffs.manual.venue')}</span>
              <input type="text" maxLength={200} value={venue} onChange={(event) => setVenue(event.target.value)} disabled={saving} />
            </label>

            {!isPlacement && (
              <>
                <label className="playoff-match-form__field">
                  <span>{t('tournamentFormat.playoffs.manual.nextMatch')}</span>
                  <select value={nextMatchId} onChange={(event) => setNextMatchId(event.target.value)} disabled={saving}>
                    <option value="">{t('tournamentFormat.playoffs.manual.nextMatchNone')}</option>
                    {nextMatches.map((match) => (
                      <option key={match.value} value={match.value}>{match.label}</option>
                    ))}
                  </select>
                </label>
                <label className="playoff-match-form__field">
                  <span>{t('tournamentFormat.playoffs.manual.nextSlot')}</span>
                  <select
                    value={nextMatchSlot}
                    onChange={(event) => setNextMatchSlot(event.target.value === 'Away' ? 'Away' : 'Home')}
                    disabled={saving || !nextMatchId}
                  >
                    <option value="Home">{t('tournamentFormat.playoffs.manual.slotHome')}</option>
                    <option value="Away">{t('tournamentFormat.playoffs.manual.slotAway')}</option>
                  </select>
                </label>
              </>
            )}

            {error && (
              <div className="field-error playoff-match-form__field--wide" role="alert">
                {error}
              </div>
            )}
          </div>

          <div className="bulk-save-modal__footer">
            <button onClick={onClose} className="cancel-btn" type="button" disabled={saving}>
              {t('common.cancel')}
            </button>
            <button className="submit-btn" type="submit" disabled={saving}>
              {saving ? t('common.saving') : t('common.save')}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default PlayoffMatchFormDialog;
