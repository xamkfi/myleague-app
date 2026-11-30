import { useEffect, useState, type ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import { tournamentFormatService, type TournamentSport } from '../../../api/common/tournamentFormatService';
import './TournamentStartRequirements.scss';

interface TournamentStartRequirementsProps {
  sport: TournamentSport;
  tournamentId: string;
  requireOfficials: boolean;
  requireLineup: boolean;
  /** i18n key of the lineup label (goalies in floorball and hockey, lineup in football). */
  lineupLabelKey: string;
  /** True when the tournament has ended and the settings can no longer change. */
  disabled: boolean;
  /** Called with the saved values after a successful save. */
  onSaved: (requireOfficials: boolean, requireLineup: boolean) => void;
}

/**
 * Tournament setting for what a match needs before it can start. Saved on every change, because
 * it is its own endpoint and can change while the tournament runs.
 */
function TournamentStartRequirements({
  sport,
  tournamentId,
  requireOfficials,
  requireLineup,
  lineupLabelKey,
  disabled,
  onSaved,
}: TournamentStartRequirementsProps): ReactElement {
  const { t } = useTranslation();
  const [officials, setOfficials] = useState<boolean>(requireOfficials);
  const [lineup, setLineup] = useState<boolean>(requireLineup);
  const [saving, setSaving] = useState<boolean>(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setOfficials(requireOfficials);
    setLineup(requireLineup);
  }, [requireOfficials, requireLineup]);

  const save = async (nextOfficials: boolean, nextLineup: boolean): Promise<void> => {
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      await tournamentFormatService.setStartRequirements(sport, tournamentId, {
        requireOfficials: nextOfficials,
        requireLineup: nextLineup,
      });
      setOfficials(nextOfficials);
      setLineup(nextLineup);
      setMessage(t('tournamentFormat.startRequirements.saved'));
      onSaved(nextOfficials, nextLineup);
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : t('tournamentFormat.finalResult.errors.failed'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="form-section tournament-start-requirements">
      <h3 className="form-section__title">
        <i className="fas fa-play-circle" aria-hidden="true"></i>
        {t('tournamentFormat.startRequirements.title')}
      </h3>
      <p className="tournament-start-requirements__hint">{t('tournamentFormat.startRequirements.hint')}</p>
      <label className="tournament-start-requirements__option">
        <input
          type="checkbox"
          checked={officials}
          disabled={disabled || saving}
          onChange={(event) => void save(event.target.checked, lineup)}
        />
        <span>{t('tournamentFormat.startRequirements.requireOfficials')}</span>
      </label>
      <label className="tournament-start-requirements__option">
        <input
          type="checkbox"
          checked={lineup}
          disabled={disabled || saving}
          onChange={(event) => void save(officials, event.target.checked)}
        />
        <span>{t(lineupLabelKey)}</span>
      </label>
      {message && <p className="tournament-start-requirements__saved" role="status">{message}</p>}
      {error && <p className="field-error" role="alert">{error}</p>}
    </div>
  );
}

export default TournamentStartRequirements;
