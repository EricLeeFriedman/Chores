// Fills the Firebase emulators with a made-up family. Setting up the chores also checks that
// syncChore writes today's list.
import { initializeApp } from "firebase-admin/app";
import { FieldValue, getFirestore, Timestamp } from "firebase-admin/firestore";
import { setTimeout } from "node:timers/promises";
import { dateOf, itemId, newItem } from "../functions/days.js";

const EVERY_DAY = 127;
const DAD = "dad@example.com";
const TIMEOUT_MS = 60_000;

process.env.FIRESTORE_EMULATOR_HOST ??= "127.0.0.1:8080";
initializeApp({ projectId: "demo-chores" });
const db = getFirestore();

const people = { sam: "kid", maya: "kid", josie: "kid", dad: "parent" };
const chores = {
  "sam-lunch": { name: "Unpack lunch", needsPhoto: true },
  "sam-music": { name: "Practice musical instrument" },
  "maya-lunch": { name: "Unpack lunch" },
  "maya-shoes": { name: "Put shoes on the shoe rack", needsPhoto: true },
  "maya-music": { name: "Practice musical instrument" },
  "maya-homework": { name: "Finish homework", deadline: "19:00" },
  "josie-backpack": { name: "Hang up backpack", needsPhoto: true },
  "josie-music": { name: "Practice musical instrument" },
};

for (const [name, role] of Object.entries(people)) {
  await db.doc(`people/${name}@example.com`).set({ name: name[0].toUpperCase() + name.slice(1), role });
}
for (const [id, chore] of Object.entries(chores)) {
  const kidId = `${id.split("-")[0]}@example.com`;
  Object.assign(chore, { needsPhoto: false, deadline: null, onlyOn: null, paused: false, days: EVERY_DAY, ...chore, kidId });
  await db.doc(`chores/${id}`).set(chore);
}

const today = dateOf(new Date());
const deadline = Date.now() + TIMEOUT_MS;
while ((await db.collection("items").where("date", "==", today).count().get()).data().count < Object.keys(chores).length) {
  if (Date.now() > deadline) {
    throw new Error("syncChore didn't write today's list");
  }
  await setTimeout(500);
}

const now = FieldValue.serverTimestamp();
const change = (choreId, fields) => db.doc(`items/${itemId(today, choreId)}`).update(fields);
await change("maya-lunch", { status: "approved", sentAt: now, decidedAt: now, decidedBy: DAD });
await change("maya-shoes", { status: "sentBack", sentAt: now, photoId: "old", decidedAt: now, decidedBy: DAD, note: "One shoe is on the floor" });
await change("josie-music", { status: "waiting", sentAt: now });
// Maya's past: 33 of 36 chores done in the last ten days, one more day excused, and a bad day long ago.
const MISSED = { status: "toDo", sentAt: null, decidedAt: null, decidedBy: null };
const past = db.batch();
for (const daysAgo of [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 40]) {
  const at = Timestamp.fromMillis(Date.now() - daysAgo * 24 * 60 * 60 * 1000);
  const date = dateOf(at.toDate());
  for (const [id, chore] of Object.entries(chores).filter(([id]) => id.startsWith("maya-"))) {
    const excused = daysAgo === 5;
    const missed = excused || daysAgo === 40 || (id === "maya-homework" && [2, 3, 4].includes(daysAgo));
    const done = { status: "approved", sentAt: at, decidedAt: at, decidedBy: DAD };
    past.set(db.doc(`items/${itemId(date, id)}`), { ...newItem(chore, id, date), excused, ...(missed ? MISSED : done) });
  }
}
await past.commit();
console.log(`Ready for ${today}`);
