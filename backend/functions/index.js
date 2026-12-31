import { initializeApp } from "firebase-admin/app";
import { getFirestore, Timestamp } from "firebase-admin/firestore";
import { getMessaging } from "firebase-admin/messaging";
import { getStorage } from "firebase-admin/storage";
import { setGlobalOptions } from "firebase-functions";
import { onDocumentUpdated, onDocumentWritten } from "firebase-functions/firestore";
import { onSchedule } from "firebase-functions/scheduler";
import { dateOf, isDueOn, itemId, newItem, TIME_ZONE } from "./days.js";
import { messagesFor } from "./messages.js";

const PHOTO_DAYS = 14;
const ALREADY_EXISTS = 6;

initializeApp();

// A family needs very little. The cap also keeps a bug from running up a bill.
setGlobalOptions({ region: "us-west1", maxInstances: 2 });

/** Just after midnight, writes out the new day's chores for every kid who is still in the family. */
export const startDay = onSchedule({ schedule: "1 0 * * *", timeZone: TIME_ZONE, retryCount: 5 }, async () => {
  const today = dateOf(new Date());
  const [chores, people] = await Promise.all([
    getFirestore().collection("chores").get(),
    getFirestore().collection("people").get(),
  ]);
  const family = people.docs.map((p) => p.id);
  await Promise.all(
    chores.docs.filter((c) => family.includes(c.data().kidId) && isDueOn(c.data(), today)).map((c) => createItem(c.data(), c.id, today)),
  );
});

/** When a parent changes a chore, updates today's list unless the kid has already sent it. */
export const syncChore = onDocumentWritten("chores/{choreId}", async (event) => {
  const { choreId } = event.params;
  const today = dateOf(new Date());
  const db = getFirestore();
  const ref = db.collection("items").doc(itemId(today, choreId));

  await db.runTransaction(async (tx) => {
    // Read the chore again, because these events can arrive out of order.
    const [chore, item] = await tx.getAll(db.collection("chores").doc(choreId), ref);
    const untouched = !item.exists || (item.data().status === "toDo" && item.data().sentAt === null);
    if (!untouched) {
      return;
    }
    if (chore.exists && isDueOn(chore.data(), today)) {
      // A chore added to a day off is part of the day off.
      const day = await tx.get(db.collection("items").where("kidId", "==", chore.data().kidId).where("date", "==", today));
      const excused = day.docs.some((d) => d.data().excused);
      tx.set(ref, { ...newItem(chore.data(), choreId, today), excused });
    } else if (item.exists) {
      tx.delete(ref);
    }
  });
});

/** Tells the parents when something is sent, and the kid when it is decided. */
export const notify = onDocumentUpdated("items/{itemId}", async (event) => {
  const before = event.data.before.data();
  const after = event.data.after.data();
  if (before.status === after.status) {
    return;
  }

  const db = getFirestore();
  const [people, day, devices] = await Promise.all([
    db.collection("people").get(),
    db.collection("items").where("kidId", "==", after.kidId).where("date", "==", after.date).get(),
    db.collection("devices").get(),
  ]);
  const parents = people.docs.filter((p) => p.data().role === "parent").map((p) => p.id);
  const kidName = people.docs.find((p) => p.id === after.kidId)?.data().name ?? "";

  for (const message of messagesFor(before, after, kidName, day.docs.map((d) => d.data()))) {
    const to = message.to === "parents" ? parents : [after.kidId];
    const phones = devices.docs.filter((d) => to.includes(d.data().personId));
    if (phones.length === 0) {
      continue;
    }

    const result = await getMessaging().sendEachForMulticast({
      fids: phones.map((p) => p.id),
      notification: { title: message.title, body: message.body },
      data: { itemId: event.params.itemId },
      android: { priority: "high" },
    });

    // Forget phones that no longer have the app.
    await Promise.all(
      result.responses.map((r, i) =>
        r.error?.code === "messaging/installation-id-not-registered" ? phones[i].ref.delete() : null,
      ),
    );
  }
});

/** Deletes proof photos after two weeks, and join codes nobody used. What was done and when is kept. */
export const deleteOldPhotos = onSchedule({ schedule: "30 3 * * *", timeZone: TIME_ZONE }, async () => {
  const cutoff = Date.now() - PHOTO_DAYS * 24 * 60 * 60 * 1000;
  const [photos] = await getStorage().bucket().getFiles({ prefix: "proofs/" });
  const codes = await getFirestore().collection("codes").where("expiresAt", "<", Timestamp.now()).get();
  await Promise.all([
    ...photos.filter((p) => Date.parse(p.metadata.timeCreated) < cutoff).map((p) => p.delete()),
    ...codes.docs.map((c) => c.ref.delete()),
  ]);
});

async function createItem(chore, choreId, date) {
  try {
    await getFirestore().collection("items").doc(itemId(date, choreId)).create(newItem(chore, choreId, date));
  } catch (error) {
    // A retry, or a parent added the chore right at midnight.
    if (error.code !== ALREADY_EXISTS) {
      throw error;
    }
  }
}
