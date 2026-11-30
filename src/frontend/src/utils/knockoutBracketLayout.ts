/**
 * Bracket positions the backend generator creates for 2–8 qualifiers. Mirrors
 * `KnockoutBracketPlanner` in `Application/Features/Common/CrossCutting/Tournaments`, so a
 * playoff schedule entered ahead of time matches the generated matches by (round, order).
 */

/** Round of a planned slot. */
export type KnockoutRound = 'QuarterFinal' | 'SemiFinal' | 'ThirdPlaceMatch' | 'Final';

/** One planned match position. */
export interface KnockoutSlot {
  round: KnockoutRound;
  order: number;
}

export const MIN_KNOCKOUT_TEAMS: number = 2;
export const MAX_KNOCKOUT_TEAMS: number = 8;

/** True when the generator can build a bracket for this many qualifiers. */
export function isSupportedKnockoutSize(teamCount: number): boolean {
  return teamCount >= MIN_KNOCKOUT_TEAMS && teamCount <= MAX_KNOCKOUT_TEAMS;
}

/**
 * Number of qualifiers: each group sends `teamsAdvancingPerGroup` teams, or all of them when it
 * is smaller.
 */
export function countQualifiers(groupSizes: ReadonlyArray<number>, teamsAdvancingPerGroup: number): number {
  return groupSizes.reduce((sum, size) => sum + Math.min(teamsAdvancingPerGroup, size), 0);
}

/**
 * Match positions for `teamCount` qualifiers, earliest round first. Top seeds get byes, so a
 * round can have gaps in its orders (for example quarterfinals 1 and 3 only). The third-place
 * match is included only when both semifinals are played.
 */
export function planKnockoutSlots(teamCount: number, hasThirdPlace: boolean): KnockoutSlot[] {
  if (!isSupportedKnockoutSize(teamCount)) return [];

  const bracketSize: number = teamCount <= 2 ? 2 : teamCount <= 4 ? 4 : 8;
  const positions: number[] = bracketSize === 2
    ? [1, 2]
    : bracketSize === 4
      ? [1, 4, 2, 3]
      : [1, 8, 4, 5, 2, 7, 3, 6];

  // true = the slot is filled (a team or a winner), false = empty (bye).
  let slots: boolean[] = positions.map((seed) => seed <= teamCount);
  let depth: number = Math.log2(bracketSize) - 1;
  const result: KnockoutSlot[] = [];
  let playedSemifinals: number = 0;

  while (slots.length > 1) {
    const next: boolean[] = [];
    for (let pair = 0; pair < slots.length / 2; pair += 1) {
      const home: boolean = slots[pair * 2];
      const away: boolean = slots[pair * 2 + 1];
      if (home && away) {
        result.push({ round: roundOf(depth), order: pair });
        if (depth === 1) playedSemifinals += 1;
      }
      next.push(home || away);
    }
    slots = next;
    depth -= 1;
  }

  if (hasThirdPlace && playedSemifinals === 2) {
    result.splice(result.length - 1, 0, { round: 'ThirdPlaceMatch', order: 0 });
  }
  return result;
}

function roundOf(depth: number): KnockoutRound {
  if (depth === 0) return 'Final';
  if (depth === 1) return 'SemiFinal';
  return 'QuarterFinal';
}
