import assert from "node:assert/strict";
import { test } from "node:test";
import { dateOf, endOf, isDueOn } from "../functions/days.js";
import { messagesFor } from "../functions/messages.js";

test("the day follows the family's clock, not UTC", () => {
  assert.equal(dateOf(new Date("2027-01-15T07:59:00Z")), "2027-01-14");
  assert.equal(dateOf(new Date("2027-01-15T08:00:00Z")), "2027-01-15");
});

test("days end at local midnight, daylight saving changes included", () => {
  assert.equal(endOf("2027-01-14").toISOString(), "2027-01-15T08:00:00.000Z");
  assert.equal(endOf("2027-07-14").toISOString(), "2027-07-15T07:00:00.000Z");
  assert.equal(endOf("2027-03-13").toISOString(), "2027-03-14T08:00:00.000Z");
  assert.equal(endOf("2027-03-14").toISOString(), "2027-03-15T07:00:00.000Z");
  assert.equal(endOf("2027-11-06").toISOString(), "2027-11-07T07:00:00.000Z");
  assert.equal(endOf("2027-11-07").toISOString(), "2027-11-08T08:00:00.000Z");
});

test("every weekday matches the app's numbering", () => {
  // 2027-01-11 is a Monday.
  for (let chore = 0; chore < 7; chore++) {
    for (let day = 0; day < 7; day++) {
      assert.equal(isDueOn({ days: 1 << chore }, `2027-01-${11 + day}`), chore === day);
    }
  }
});

test("one-time and paused chores", () => {
  assert.equal(isDueOn({ onlyOn: "2027-01-14", days: 127 }, "2027-01-14"), true);
  assert.equal(isDueOn({ onlyOn: "2027-01-14", days: 127 }, "2027-01-15"), false);
  assert.equal(isDueOn({ days: 127, paused: true }, "2027-01-14"), false);
});

const item = (status, more) => ({ name: "Shoes", status, excused: false, note: null, ...more });

test("sending tells the parents", () => {
  const messages = messagesFor(item("toDo"), item("waiting"), "Maya", [item("waiting")]);
  assert.deepEqual(messages.map((m) => m.to), ["parents"]);
});

test("sending back tells the kid why", () => {
  const messages = messagesFor(item("waiting"), item("sentBack", { note: "One is missing" }), "Maya", []);
  assert.deepEqual(messages, [{ to: "kid", title: "Shoes: try again", body: "One is missing" }]);
});

test("everyone hears once the last chore is approved", () => {
  const approve = (day) => messagesFor(item("waiting"), item("approved"), "Maya", day).map((m) => m.to);
  assert.deepEqual(approve([item("approved"), item("toDo")]), ["kid"]);
  assert.deepEqual(approve([item("approved"), item("approved")]), ["kid", "parents"]);
});
