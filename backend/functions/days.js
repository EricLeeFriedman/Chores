/** The family's time zone. Days start and end by this clock, wherever a phone is. */
export const TIME_ZONE = "America/Los_Angeles";

/** Matches Weekdays in Chores.Core: Monday is 1, Tuesday 2, up to Sunday 64. */
const SUNDAY = 64;

/** The date as yyyy-MM-dd in the family's time zone. */
export function dateOf(instant) {
  // The Swedish format happens to be ISO.
  return new Intl.DateTimeFormat("sv-SE", { timeZone: TIME_ZONE }).format(instant);
}

/** The moment a yyyy-MM-dd date ends in the family's time zone. */
export function endOf(date) {
  const nextMidnightUtc = new Date(`${date}T00:00:00Z`).getTime() + 24 * 60 * 60 * 1000;

  // Pacific midnight is 7 or 8 hours after UTC midnight, depending on daylight saving.
  for (const hours of [7, 8]) {
    const end = new Date(nextMidnightUtc + hours * 60 * 60 * 1000);
    if (dateOf(end) > date && dateOf(new Date(end.getTime() - 1)) === date) {
      return end;
    }
  }
  throw new Error(`No end found for ${date}`);
}

export function isDueOn(chore, date) {
  if (chore.paused) {
    return false;
  }
  if (chore.onlyOn) {
    return chore.onlyOn === date;
  }
  const day = new Date(`${date}T00:00:00Z`).getUTCDay();
  return (chore.days & (day === 0 ? SUNDAY : 1 << (day - 1))) !== 0;
}

export function itemId(date, choreId) {
  return `${date}_${choreId}`;
}

/** A new item. The chore's settings are copied so later edits don't rewrite past days. */
export function newItem(chore, choreId, date) {
  return {
    kidId: chore.kidId,
    choreId,
    date,
    closesAt: endOf(date),
    name: chore.name,
    needsPhoto: chore.needsPhoto,
    deadline: chore.deadline ?? null,
    examples: chore.examples ?? [],
    excused: false,
    status: "toDo",
    sentAt: null,
    photoId: null,
    decidedAt: null,
    decidedBy: null,
    note: null,
  };
}
