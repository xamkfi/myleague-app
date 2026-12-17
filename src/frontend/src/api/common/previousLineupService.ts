import { API_URL } from '../../constants/config';
import { authFetch } from '../utils/authFetch';
import { parseErrorResponse } from '../utils/ParseErrorResponse';
import type { ApiResponse } from '../../types/common/apiResponseType';
import type { SportKind } from '../../utils/sportRoutes';

export interface PreviousLineupPlayer {
  playerId: string;
  name: string;
  position: string;
  isOnField: boolean;
}

export interface PreviousLineup {
  /** Null when the team has no earlier lineup. */
  sourceMatchId: string | null;
  sourceMatchDate: string | null;
  goaliePlayerId: string | null;
  goalieName: string | null;
  players: PreviousLineupPlayer[];
}

const MATCH_PATHS: Record<SportKind, string> = {
  floorball: 'floorball-matches',
  football: 'football-matches',
  hockey: 'HockeyMatch',
};

async function fetchLineup(url: string): Promise<PreviousLineup> {
  const response = await authFetch(url);
  const body: ApiResponse<PreviousLineup> = await response.json();
  if (!response.ok || !body.success) {
    const fallback = 'Failed to load the previous lineup';
    throw new Error((await parseErrorResponse(body, fallback)) || fallback);
  }
  return body.data;
}

export const previousLineupService = {
  /** For admins and match officials. */
  get: (sport: SportKind, matchId: string, teamId: string): Promise<PreviousLineup> =>
    fetchLineup(`${API_URL}/${MATCH_PATHS[sport]}/${matchId}/teams/${teamId}/previous-lineup`),

  /** For club admins, limited to the teams they manage. */
  getForClubAdmin: (sport: SportKind, matchId: string, teamId: string): Promise<PreviousLineup> =>
    fetchLineup(`${API_URL}/club-admin/${sport}/matches/${matchId}/teams/${teamId}/previous-lineup`),
};
