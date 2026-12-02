import { useRef, useState, type FormEvent, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import { useDialogBehavior } from '../../hooks/useDialogBehavior';
import type { ConvertToPlayoffMatchRequest } from '../../api/common/tournamentFormatService';
import type { PlayoffFormOption } from './PlayoffMatchFormDialog';
import './BulkSaveDialog.scss';
import './PlayoffMatchFormDialog.scss';

interface ConvertToPlayoffDialogProps {
  /** Round enum names of the sport, in display order. */
  rounds: string[];
  /** Group matches the admin can pick (value = match id). */
  groupMatches: PlayoffFormOption[];
  /** Rejects with the backend's error when the match could not be converted. */
  onSubmit: (matchId: string, request: ConvertToPlayoffMatchRequest) => Promise<void>;
  onClose: () => void;
}

const PLACEMENT_ROUND = 'PlacementGame';

/**
 * Turns a group match into a playoff or placement match, for example a placement game that was
 * entered as a group match. The match leaves the group standings and keeps its result. Shared by
 * the floorball, football and hockey tournament admin pages.
 */
function ConvertToPlayoffDialog({ rounds, groupMatches, onSubmit, onClose }: ConvertToPlayoffDialogProps): ReactElement {
  const { t } = useTranslation();
  const dialogRef = useRef<HTMLDivElement | null>(null);
  const [matchId, setMatchId] = useState<string>(groupMatches[0]?.value ?? '');
  const [round, setRound] = useState<string>(rounds.includes(PLACEMENT_ROUND) ? PLACEMENT_ROUND : rounds[0] ?? PLACEMENT_ROUND);
  const [order, setOrder] = useState<string>('0');
  const [placementPosition, setPlacementPosition] = useState<string>('');
  const [label, setLabel] = useState<string>('');
  const [saving, setSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  useDialogBehavior(true, dialogRef, onClose);

  const isPlacement: boolean = round === PLACEMENT_ROUND;

  const handleSubmit = async (event: FormEvent<HTMLFormElement>): Promise<void> => {
    event.preventDefault();
    const parsedOrder: number = isPlacement ? 0 : Number(order);
    const parsedPosition: number | null = isPlacement && placementPosition.trim() !== '' ? Number(placementPosition) : null;
    if (!matchId || Number.isNaN(parsedOrder) || (parsedPosition !== null && Number.isNaN(parsedPosition))) {
      setError(t('tournamentFormat.playoffs.convert.failed'));
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await onSubmit(matchId, {
        round,
        order: parsedOrder,
        placementPosition: parsedPosition,
        label: label.trim() || null,
      });
      onClose();
    } catch (submitError) {
      setError(submitError instanceof Error && submitError.message
        ? submitError.message
        : t('tournamentFormat.playoffs.convert.failed'));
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
        aria-labelledby="convert-to-playoff-title"
      >
        <form onSubmit={(event) => void handleSubmit(event)}>
          <div className="bulk-save-modal__header">
            <h3 id="convert-to-playoff-title">{t('tournamentFormat.playoffs.convert.title')}</h3>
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
            <p className="form-hint playoff-match-form__field--wide">{t('tournamentFormat.playoffs.convert.hint')}</p>

            <label className="playoff-match-form__field playoff-match-form__field--wide">
              <span>{t('tournamentFormat.playoffs.convert.match')}</span>
              <select value={matchId} onChange={(event) => setMatchId(event.target.value)} disabled={saving} required>
                {groupMatches.map((match) => (
                  <option key={match.value} value={match.value}>{match.label}</option>
                ))}
              </select>
            </label>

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
            <button className="submit-btn" type="submit" disabled={saving || !matchId}>
              {saving ? t('common.saving') : t('tournamentFormat.playoffs.convert.submit')}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default ConvertToPlayoffDialog;
