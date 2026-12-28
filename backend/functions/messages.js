/**
 * What to tell whom after an item changes. `day` is every item the kid has that day, after the
 * change. Returns { to: "parents" or "kid", title, body } for each notification.
 */
export function messagesFor(before, after, kidName, day) {
  if (before.status === after.status || after.excused) {
    return [];
  }

  switch (after.status) {
    case "waiting":
      return [{ to: "parents", title: kidName, body: `${after.name}: ready to check` }];

    case "sentBack":
      return [{ to: "kid", title: `${after.name}: try again`, body: after.note }];

    case "approved":
      return day.every((item) => item.status === "approved")
        ? [
            { to: "kid", title: "Cleared", body: "All done for today" },
            { to: "parents", title: `${kidName} is cleared`, body: "All done for today" },
          ]
        : [{ to: "kid", title: "Approved", body: after.name }];

    default:
      return [];
  }
}
