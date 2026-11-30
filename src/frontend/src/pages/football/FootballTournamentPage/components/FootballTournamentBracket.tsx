import type { ReactElement } from 'react';
import TournamentBracket from '../../../../components/TournamentBracket/TournamentBracket';
import type { FootballPlayoffBracketDto } from '../../../../types/football/tournamentTypes';

interface FootballTournamentBracketProps {
  bracket: FootballPlayoffBracketDto;
  /** Compact mode for narrow containers such as the admin edit page. */
  compact?: boolean;
  /** 'public' links to the public match page, 'admin' to the admin manage-match view. */
  linkMode?: 'public' | 'admin';
  /** Return path appended as `returnTo` when `linkMode='admin'`. */
  adminReturnTo?: string;
  /** Opens the assign-teams dialog for a scheduled playoff card in admin mode. */
  onAssignTeams?: (matchId: string) => void;
}

/**
 * Football playoff bracket: the shared bracket component with football match routes.
 */
export default function FootballTournamentBracket({
  bracket,
  compact,
  linkMode,
  adminReturnTo,
  onAssignTeams
}: FootballTournamentBracketProps): ReactElement {
  return (
    <TournamentBracket
      bracket={bracket}
      compact={compact}
      linkMode={linkMode}
      adminReturnTo={adminReturnTo}
      onAssignTeams={onAssignTeams}
      adminMatchPath={(matchId) => `/admin/football/matches/manage/${matchId}`}
      publicMatchPath={(matchId) => `/football/match/${matchId}`}
    />
  );
}
