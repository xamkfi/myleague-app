import { API_URL } from '../../constants/config';
import { authFetch } from '../utils/authFetch';
import { parseErrorResponse } from '../utils/ParseErrorResponse';
import type { MatchDecision } from '../../types/common/matchDecision';

/** Sport whose tournament API is called. */
export type TournamentSport = 'floorball' | 'football' | 'hockey';

/** Body of the "enter final result" call. */
export interface MatchFinalResultRequest {
  homeGoals: number;
  awayGoals: number;
  decision: MatchDecision;
}

/** What a tournament match needs before it can start. */
export interface TournamentStartRequirementsRequest {
  requireOfficials: boolean;
  requireLineup: boolean;
}

/**
 * A playoff or placement match an admin adds by hand. Round and slot are the sport's enum
 * names, for example `SemiFinal`, `PlacementGame`, `Home`.
 */
export interface TournamentPlayoffMatchRequest {
  round: string;
  order: number;
  homeTeamId: string | null;
  awayTeamId: string | null;
  scheduledDateTime: string;
  venue: string | null;
  nextMatchId: string | null;
  nextMatchSlot: 'Home' | 'Away' | null;
  placementPosition: number | null;
  label: string | null;
}

/** Round, order, placing and label for turning a group match into a playoff or placement match. */
export interface ConvertToPlayoffMatchRequest {
  round: string;
  order: number;
  placementPosition: number | null;
  label: string | null;
}

const MATCH_PATHS: Record<TournamentSport, string> = {
  floorball: 'floorball-matches',
  football: 'football-matches',
  hockey: 'HockeyMatch',
};

const TOURNAMENT_PATHS: Record<TournamentSport, string> = {
  floorball: 'FloorballTournament',
  football: 'FootballTournament',
  hockey: 'HockeyTournament',
};

interface ApiEnvelope<T> {
  success: boolean;
  data?: T;
  errors?: string[];
  message?: string;
}

async function send<T>(url: string, method: string, body: unknown, fallback: string): Promise<T> {
  const response: Response = await authFetch(url, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (!response.ok) {
    throw new Error(await parseErrorResponse(response, fallback));
  }
  const envelope: ApiEnvelope<T> = await response.json();
  if (!envelope.success || envelope.data === undefined) {
    throw new Error(envelope.errors?.join(', ') || envelope.message || fallback);
  }
  return envelope.data;
}

/**
 * Tournament format calls shared by floorball, football and hockey: result-only entry, match
 * start requirements, manual playoff matches and starting playoffs without a generated bracket.
 */
export const tournamentFormatService = {
  /** Finishes a match with only its final score, without events. */
  enterFinalResult: <TMatch>(sport: TournamentSport, matchId: string, request: MatchFinalResultRequest): Promise<TMatch> =>
    send<TMatch>(
      `${API_URL}/${MATCH_PATHS[sport]}/${matchId}/final-result`,
      'PUT',
      request,
      'Failed to enter final result',
    ),

  /** Sets what a tournament match needs before it can start. */
  setStartRequirements: <TTournament>(
    sport: TournamentSport,
    tournamentId: string,
    request: TournamentStartRequirementsRequest,
  ): Promise<TTournament> =>
    send<TTournament>(
      `${API_URL}/${TOURNAMENT_PATHS[sport]}/${tournamentId}/start-requirements`,
      'PUT',
      request,
      'Failed to update match start requirements',
    ),

  /** Adds a playoff or placement match by hand. */
  createPlayoffMatch: <TMatch>(sport: TournamentSport, tournamentId: string, request: TournamentPlayoffMatchRequest): Promise<TMatch> =>
    send<TMatch>(
      `${API_URL}/${TOURNAMENT_PATHS[sport]}/${tournamentId}/playoff-matches`,
      'POST',
      request,
      'Failed to create playoff match',
    ),

  /** Changes a playoff or placement match that has not started. */
  updatePlayoffMatch: <TMatch>(
    sport: TournamentSport,
    tournamentId: string,
    matchId: string,
    request: TournamentPlayoffMatchRequest,
  ): Promise<TMatch> =>
    send<TMatch>(
      `${API_URL}/${TOURNAMENT_PATHS[sport]}/${tournamentId}/playoff-matches/${matchId}`,
      'PUT',
      request,
      'Failed to update playoff match',
    ),

  /**
   * Turns a group match into a playoff or placement match. The match leaves its group and the
   * group standings; a played match keeps its result.
   */
  convertToPlayoffMatch: <TMatch>(
    sport: TournamentSport,
    tournamentId: string,
    matchId: string,
    request: ConvertToPlayoffMatchRequest,
  ): Promise<TMatch> =>
    send<TMatch>(
      `${API_URL}/${TOURNAMENT_PATHS[sport]}/${tournamentId}/playoff-matches/${matchId}/convert`,
      'POST',
      request,
      'Failed to convert the match',
    ),

  /** Starts the playoff stage without generating a bracket; the admin adds the matches by hand. */
  startPlayoffsWithoutBracket: <TTournament>(sport: TournamentSport, tournamentId: string): Promise<TTournament> =>
    send<TTournament>(
      `${API_URL}/${TOURNAMENT_PATHS[sport]}/${tournamentId}/start-playoff-stage?generateBracket=false`,
      'POST',
      undefined,
      'Failed to start playoff stage',
    ),
};
