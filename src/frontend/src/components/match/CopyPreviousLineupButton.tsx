import { useState } from 'react';
import type { ReactElement } from 'react';
import { useTranslation } from 'react-i18next';
import type { PreviousLineup } from '../../api/common/previousLineupService';
import { apiErrorToText } from '../../utils/apiErrorMessages';
import './CopyPreviousLineupButton.scss';

interface CopyPreviousLineupButtonProps {
  load: () => Promise<PreviousLineup>;
  /** Fills the lineup selection and returns the ids of the players that could not be copied. */
  onCopy: (lineup: PreviousLineup) => string[];
  disabled?: boolean;
}

/** Fills a lineup from the team's previous match. Nothing is saved until the user saves the lineup. */
function CopyPreviousLineupButton({ load, onCopy, disabled = false }: CopyPreviousLineupButtonProps): ReactElement {
  const { t, i18n } = useTranslation();
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const handleClick = async (): Promise<void> => {
    setBusy(true);
    setMessage(null);
    try {
      const lineup = await load();
      if (!lineup.sourceMatchId || !lineup.sourceMatchDate) {
        setMessage(t('copyLineup.none'));
        return;
      }
      const missingIds = onCopy(lineup);
      const nameById = new Map<string, string>(lineup.players.map((player) => [player.playerId, player.name]));
      if (lineup.goaliePlayerId && lineup.goalieName) nameById.set(lineup.goaliePlayerId, lineup.goalieName);
      const missing = [...new Set(missingIds)].map((id) => nameById.get(id) || t('copyLineup.unknownPlayer'));
      const date = new Date(lineup.sourceMatchDate).toLocaleString(i18n.language === 'fi' ? 'fi-FI' : 'en-GB', {
        day: 'numeric', month: 'numeric', hour: '2-digit', minute: '2-digit',
      });
      const copied = t('copyLineup.copied', { date });
      setMessage(missing.length > 0
        ? `${copied} ${t('copyLineup.missing', { count: missing.length, names: missing.join(', ') })}`
        : copied);
    } catch (error) {
      setMessage(apiErrorToText(error, t('copyLineup.failed'), t));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="copy-lineup">
      <button
        type="button"
        className="copy-lineup__button"
        onClick={() => void handleClick()}
        disabled={disabled || busy}
      >
        <i className="fas fa-copy" aria-hidden="true"></i>
        {busy ? t('common.loading', 'Loading...') : t('copyLineup.button')}
      </button>
      {message && <p className="copy-lineup__message" role="status">{message}</p>}
    </div>
  );
}

export default CopyPreviousLineupButton;
