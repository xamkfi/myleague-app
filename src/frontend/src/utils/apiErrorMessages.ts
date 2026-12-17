import type { TFunction } from 'i18next';
import { unwrapApiErrorMessage } from '../api/utils/ParseErrorResponse';

/**
 * Business-rule messages the API returns in English, mapped to translation keys under `apiErrors`.
 * A message that is not listed is shown as it is.
 */
const KNOWN_MESSAGES: ReadonlyArray<{ pattern: RegExp; key: string }> = [
  { pattern: /^Match roster requires at least one goalie\.?$/, key: 'goalieRequired' },
  { pattern: /^Roster requires at least one goalie\.?$/, key: 'goalieRequired' },
  { pattern: /^Match roster exceeds max dressed goalies \((?<max>\d+)\)\.?$/, key: 'tooManyGoalies' },
  { pattern: /^Roster exceeds max goalies \((?<max>\d+)\)\.?$/, key: 'tooManyGoalies' },
  { pattern: /^Match roster has fewer than the minimum dressed players \((?<min>\d+)\)\.?$/, key: 'tooFewPlayers' },
  { pattern: /^Match roster exceeds max dressed players \((?<max>\d+)\)\.?$/, key: 'tooManyPlayers' },
  { pattern: /^Jersey number (?<number>\d+) is (?:used more than once in the match roster|assigned to more than one active player)\.?$/, key: 'duplicateJersey' },
  { pattern: /^Cannot confirm an empty match roster\.?$/, key: 'emptyRoster' },
  { pattern: /^Team player is not active on the roster\.?$/, key: 'playerNotActive' },
  { pattern: /^Team player is already in the active match roster\.?$/, key: 'playerAlreadyInRoster' },
  { pattern: /^The goalkeeper must be one of the dressed players\.?$/, key: 'goalieNotDressed' },
  { pattern: /^Guest or loaned players are not allowed by roster rules\.?$/, key: 'loanNotAllowed' },
  { pattern: /^(?:Playoff matches cannot|A playoff match cannot) end in a draw\.?$/, key: 'playoffDraw' },
  { pattern: /^A match decided in overtime or a shootout must end with a one-goal difference\.?$/, key: 'overtimeOneGoal' },
  { pattern: /^Both teams must be set before the result can be entered\.?$/, key: 'teamsMissing' },
  { pattern: /^The match already has events\..*$/, key: 'resultHasEvents' },
  { pattern: /^The result was entered without events\..*$/, key: 'resultWithoutEvents' },
  { pattern: /^Only a match with a 0-0 score can be reverted to not started\.?$/, key: 'revertScore' },
  { pattern: /^A match with recorded events cannot be reverted to not started\..*$/, key: 'revertEvents' },
  { pattern: /^The score must be level without the deciding goal\..*$/, key: 'decidingGoalScore' },
  { pattern: /^Delete the events of the later periods before changing how the match was decided\.?$/, key: 'laterPeriodEvents' },
  { pattern: /^The match has not been started\.?$/, key: 'notStarted' },
  { pattern: /^Official is already assigned to this match\.?$/, key: 'officialAssigned' },
  { pattern: /^Cannot delete a tournament that has matches\..*$/, key: 'tournamentHasMatches' },
  { pattern: /^Team is not participating in this match\.?$/, key: 'teamNotInMatch' },
];

/** Removes the exception type the API prefixes to some messages, such as "InvalidOperationException: ". */
function stripExceptionType(message: string): string {
  return message.replace(/^[A-Za-z.]*Exception:\s*/, '').trim();
}

/** Returns the message in the user's language when it is a known API message. */
export function translateApiMessage(message: string, t: TFunction): string {
  const text = stripExceptionType(message);
  for (const { pattern, key } of KNOWN_MESSAGES) {
    const match = pattern.exec(text);
    if (match) {
      return t(`apiErrors.${key}`, { ...match.groups, defaultValue: text });
    }
  }
  return text;
}

/**
 * Turns a thrown API error into one sentence in the user's language, for pages that show the error
 * as plain text rather than through ErrorPopup.
 */
export function apiErrorToText(err: unknown, fallback: string, t: TFunction): string {
  return translateApiMessage(unwrapApiErrorMessage(err, fallback), t);
}
