import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import type { HockeyMatchDto } from '../../../../../types/hockey/hockeyTypes';
import { isHockeyMatchLive } from '../../../../../types/hockey/hockeyTypes';
import './LiveMatchQuickActions.scss';

interface LiveMatchQuickActionsProps {
  loading: boolean;
  currentMatch: HockeyMatchDto;
  leftTeamId?: string;
  rightTeamId?: string;
  leftTeamName?: string;
  rightTeamName?: string;
  onShowGoalForm: (teamId: string) => void;
  onShowPenaltyForm: (teamId: string) => void;
  onShowShotForm: (teamId: string) => void;
  onShowMissedPenaltyForm: (teamId: string) => void;
  /** Opens the bulk dialog for saves made by the goalie of `teamId`. */
  onShowBulkSaveForm?: (teamId: string) => void;
  /** Records one save by the goalie of `teamId`, without opening a form. */
  onQuickSave: (teamId: string) => void;
  onShowFaceoffForm: () => void;
  onRecordOffside: () => void;
  keybindsEnabled?: boolean;
}

function LiveMatchQuickActions({
  loading,
  currentMatch,
  leftTeamId,
  rightTeamId,
  leftTeamName,
  rightTeamName,
  onShowGoalForm,
  onShowPenaltyForm,
  onShowShotForm,
  onShowMissedPenaltyForm,
  onShowBulkSaveForm,
  onQuickSave,
  onShowFaceoffForm,
  onRecordOffside,
  keybindsEnabled,
}: LiveMatchQuickActionsProps) {
  const { t } = useTranslation();
  const canRecord = isHockeyMatchLive(currentMatch.status);

  useEffect(() => {
    if (!keybindsEnabled || !canRecord) {
      return undefined;
    }
    const handleKey = (event: KeyboardEvent): void => {
      const target = event.target as HTMLElement | null;
      // Leave browser shortcuts such as Ctrl+R and Ctrl+F alone, and ignore a held-down key.
      if (event.ctrlKey || event.metaKey || event.altKey || event.repeat) {
        return;
      }
      if (target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.tagName === 'SELECT' || target.isContentEditable)) {
        return;
      }
      if (event.key === 'q' || event.key === 'Q') {
        if (leftTeamId) {
          event.preventDefault();
          onQuickSave(leftTeamId);
        }
      }
      if (event.key === 'r' || event.key === 'R') {
        if (rightTeamId) {
          event.preventDefault();
          onQuickSave(rightTeamId);
        }
      }
      if (event.key === 'o' || event.key === 'O') {
        event.preventDefault();
        onRecordOffside();
      }
      if (event.key === 'f' || event.key === 'F') {
        event.preventDefault();
        onShowFaceoffForm();
      }
    };
    window.addEventListener('keydown', handleKey);
    return () => window.removeEventListener('keydown', handleKey);
  }, [keybindsEnabled, canRecord, leftTeamId, rightTeamId, onQuickSave, onRecordOffside, onShowFaceoffForm]);

  const renderTeamActions = (teamId: string | undefined, saveKeyLabel: string) => (
    <div className="team-actions">
      <button
        type="button"
        onClick={() => teamId && onQuickSave(teamId)}
        className="action-btn goalie-saves-btn"
        disabled={loading || !canRecord || !teamId}
      >
        <span className="btn-label">{t('hockey.matches.manage.quickSave', 'Save')}</span>
        <span className="btn-meta">
          <span className={`btn-key ${keybindsEnabled ? '' : 'disabled'}`}>({saveKeyLabel})</span>
          <span className="btn-icon" aria-hidden="true">🧤</span>
        </span>
      </button>
      <button
        type="button"
        onClick={() => teamId && onShowShotForm(teamId)}
        className="action-btn save-btn"
        disabled={loading || !canRecord || !teamId}
      >
        <span className="btn-label">{t('hockey.matches.shot', 'Record Shot')}</span>
        <span className="btn-icon" aria-hidden="true">🏒</span>
      </button>
      {onShowBulkSaveForm && (
        <button
          type="button"
          onClick={() => teamId && onShowBulkSaveForm(teamId)}
          className="action-btn goalie-saves-btn"
          disabled={loading || !canRecord || !teamId}
          title={t('hockey.matches.manage.bulkSavesTitle', "Record this team's goalie saves at once")}
        >
          <span className="btn-label">{t('hockey.matches.manage.goalieSaves', 'Goalie saves')}</span>
          <span className="btn-meta">
            <span className="btn-key">+N</span>
            <span className="btn-icon" aria-hidden="true">🧤</span>
          </span>
        </button>
      )}
      <button
        type="button"
        onClick={() => teamId && onShowGoalForm(teamId)}
        className="action-btn goal-btn"
        disabled={loading || !canRecord || !teamId}
      >
        <span className="btn-label">{t('hockey.matches.goal', 'Record Goal')}</span>
        <span className="btn-icon" aria-hidden="true">🥅</span>
      </button>
      <button
        type="button"
        onClick={() => teamId && onShowPenaltyForm(teamId)}
        className="action-btn penalty-btn"
        disabled={loading || !canRecord || !teamId}
      >
        <span className="btn-label">{t('hockey.matches.penalty', 'Record Penalty')}</span>
        <span className="btn-icon" aria-hidden="true">🟧</span>
      </button>
      <button
        type="button"
        onClick={() => teamId && onShowMissedPenaltyForm(teamId)}
        className="action-btn faceoff-btn"
        disabled={loading || !canRecord || !teamId}
      >
        <span className="btn-label">{t('matchManage.missedPenalty.quickAction', 'Missed penalty')}</span>
        <span className="btn-icon" aria-hidden="true">❌</span>
      </button>
    </div>
  );

  return (
    <div className="quick-actions-grid">
      <h3 className="qa-title">{t('hockey.matches.recordEvent', 'RECORD EVENT')}</h3>
      <h4 className="team-name left">{leftTeamName || t('hockey.matches.home', 'Home')}</h4>
      <h4 className="team-name right">{rightTeamName || t('hockey.matches.away', 'Away')}</h4>
      {renderTeamActions(leftTeamId, 'Q')}
      {renderTeamActions(rightTeamId, 'R')}
      <div className="shared-actions">
        <button
          type="button"
          onClick={onShowFaceoffForm}
          className="action-btn faceoff-btn"
          disabled={loading || !canRecord}
        >
          <span className="btn-label">{t('hockey.matches.faceoff', 'Face-off')}</span>
          <span className="btn-meta">
            <span className={`btn-key ${keybindsEnabled ? '' : 'disabled'}`}>(F)</span>
            <span className="btn-icon" aria-hidden="true">🏒</span>
          </span>
        </button>
        <button
          type="button"
          onClick={onRecordOffside}
          className="action-btn offside-btn"
          disabled={loading || !canRecord}
        >
          <span className="btn-label">{t('hockey.matches.offside', 'Offside')}</span>
          <span className="btn-meta">
            <span className={`btn-key ${keybindsEnabled ? '' : 'disabled'}`}>(O)</span>
            <span className="btn-icon" aria-hidden="true">🛑</span>
          </span>
        </button>
      </div>
    </div>
  );
}

export default LiveMatchQuickActions;
