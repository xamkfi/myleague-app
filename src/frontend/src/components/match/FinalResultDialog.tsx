import { useRef, useState, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import { useDialogBehavior } from '../../hooks/useDialogBehavior';
import type { MatchDecision } from '../../types/common/matchDecision';
import type { MatchFinalResultRequest } from '../../api/common/tournamentFormatService';
import SegmentedControl, { type SegmentedOption } from '../SegmentedControl/SegmentedControl';
import './BulkSaveDialog.scss';
import './FinalResultDialog.scss';

interface FinalResultDialogProps {
  homeTeamName: string;
  awayTeamName: string;
  /** False when the match rules have no overtime / extra time. */
  allowOvertime: boolean;
  /** False when the match rules have no shootout. */
  allowShootout: boolean;
  /** True for playoff and placement matches, which cannot end in a draw. */
  isPlayoff: boolean;
  /** Rejects with the backend's error when the result could not be saved. */
  onSubmit: (result: MatchFinalResultRequest) => Promise<void>;
  onClose: () => void;
}

/** Translates the backend's refusals, which are in English. */
function finalResultErrorKey(error: unknown): string {
  const message: string = error instanceof Error ? error.message : '';
  if (message.includes('draw')) return 'tournamentFormat.finalResult.errors.noDrawInPlayoffs';
  if (message.includes('one-goal difference')) return 'tournamentFormat.finalResult.errors.oneGoalMargin';
  if (message.includes('already has events')) return 'tournamentFormat.finalResult.errors.hasEvents';
  return 'tournamentFormat.finalResult.errors.failed';
}

function parseGoals(value: string): number | null {
  if (!/^\d{1,2}$/.test(value.trim())) return null;
  return Number(value.trim());
}

/**
 * Saves only the final score of a match, for tournaments that do not record events. Shared by
 * the floorball, football and hockey match pages.
 */
function FinalResultDialog({
  homeTeamName,
  awayTeamName,
  allowOvertime,
  allowShootout,
  isPlayoff,
  onSubmit,
  onClose,
}: FinalResultDialogProps): ReactElement {
  const { t } = useTranslation();
  const dialogRef = useRef<HTMLDivElement | null>(null);
  const [homeGoals, setHomeGoals] = useState<string>('0');
  const [awayGoals, setAwayGoals] = useState<string>('0');
  const [decision, setDecision] = useState<MatchDecision>('Regulation');
  const [saving, setSaving] = useState<boolean>(false);
  const [errorKey, setErrorKey] = useState<string | null>(null);

  useDialogBehavior(true, dialogRef, onClose);

  const options: SegmentedOption<MatchDecision>[] = [
    { value: 'Regulation', label: t('matchManage.decision.regulation') },
  ];
  if (allowOvertime) {
    options.push({ value: 'Overtime', label: t('matchManage.decision.overtime') });
  }
  if (allowShootout) {
    options.push({ value: 'Shootout', label: t('matchManage.decision.shootout') });
  }

  const validate = (home: number | null, away: number | null): string | null => {
    if (home === null || away === null) return 'tournamentFormat.finalResult.errors.invalidGoals';
    if (decision === 'Regulation' && isPlayoff && home === away) return 'tournamentFormat.finalResult.errors.noDrawInPlayoffs';
    if (decision !== 'Regulation' && Math.abs(home - away) !== 1) return 'tournamentFormat.finalResult.errors.oneGoalMargin';
    return null;
  };

  const handleSubmit = async (): Promise<void> => {
    const home: number | null = parseGoals(homeGoals);
    const away: number | null = parseGoals(awayGoals);
    const invalid: string | null = validate(home, away);
    if (invalid !== null || home === null || away === null) {
      setErrorKey(invalid);
      return;
    }
    setSaving(true);
    setErrorKey(null);
    try {
      await onSubmit({ homeGoals: home, awayGoals: away, decision });
      onClose();
    } catch (error) {
      setErrorKey(finalResultErrorKey(error));
      setSaving(false);
    }
  };

  return (
    <div className="bulk-save-modal-overlay" onClick={onClose} role="presentation">
      <div
        ref={dialogRef}
        tabIndex={-1}
        className="bulk-save-modal"
        onClick={(event) => event.stopPropagation()}
        role="dialog"
        aria-modal="true"
        aria-labelledby="final-result-title"
      >
        <div className="bulk-save-modal__header">
          <div>
            <h3 id="final-result-title">{t('tournamentFormat.finalResult.title')}</h3>
            <p className="bulk-save-modal__subtitle">{t('tournamentFormat.finalResult.hint')}</p>
          </div>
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

        <div className="bulk-save-modal__body">
          <div className="final-result-dialog__scores">
            <label className="final-result-dialog__score">
              <span>{t('tournamentFormat.finalResult.homeGoals', { team: homeTeamName })}</span>
              <input
                type="number"
                inputMode="numeric"
                min={0}
                max={99}
                value={homeGoals}
                onChange={(event) => setHomeGoals(event.target.value)}
                disabled={saving}
              />
            </label>
            <label className="final-result-dialog__score">
              <span>{t('tournamentFormat.finalResult.awayGoals', { team: awayTeamName })}</span>
              <input
                type="number"
                inputMode="numeric"
                min={0}
                max={99}
                value={awayGoals}
                onChange={(event) => setAwayGoals(event.target.value)}
                disabled={saving}
              />
            </label>
          </div>
          {options.length > 1 && (
            <div className="final-result-dialog__decision">
              <span>{t('tournamentFormat.finalResult.decision')}</span>
              <SegmentedControl
                options={options}
                value={decision}
                onChange={setDecision}
                ariaLabel={t('tournamentFormat.finalResult.decision')}
                layout="stretch"
              />
            </div>
          )}
          {errorKey && (
            <div className="field-error" role="alert">
              {t(errorKey)}
            </div>
          )}
        </div>

        <div className="bulk-save-modal__footer">
          <button onClick={onClose} className="cancel-btn" type="button" disabled={saving}>
            {t('common.cancel')}
          </button>
          <button onClick={() => void handleSubmit()} className="submit-btn" type="button" disabled={saving}>
            {saving ? t('common.saving') : t('tournamentFormat.finalResult.submit')}
          </button>
        </div>
      </div>
    </div>
  );
}

export default FinalResultDialog;
