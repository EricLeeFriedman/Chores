import { readFileSync } from "node:fs";
import { after, before, beforeEach, test } from "node:test";
import { assertFails, assertSucceeds, initializeTestEnvironment } from "@firebase/rules-unit-testing";
import {
  collection, deleteDoc, doc, getDoc, getDocs, query, serverTimestamp, setDoc, Timestamp, updateDoc, where,
} from "firebase/firestore";
import { getBytes, ref, uploadBytes } from "firebase/storage";

const KID = "kid@example.com";
const SIBLING = "sibling@example.com";
const PARENT = "parent@example.com";
const STRANGER = "stranger@example.com";
const HOUR = 60 * 60 * 1000;

let env;

before(async () => {
  env = await initializeTestEnvironment({
    projectId: "family-chores-9da06",
    firestore: { rules: readFileSync("firestore.rules", "utf8") },
    storage: { rules: readFileSync("storage.rules", "utf8") },
  });
});

after(() => env.cleanup());

beforeEach(async () => {
  await env.clearFirestore();
  await env.clearStorage();
  await env.withSecurityRulesDisabled(async (admin) => {
    const db = admin.firestore();
    await setDoc(doc(db, "people", KID), { name: "Kid", role: "kid" });
    await setDoc(doc(db, "people", SIBLING), { name: "Sibling", role: "kid" });
    await setDoc(doc(db, "people", PARENT), { name: "Parent", role: "parent" });
    await setDoc(doc(db, "items/music"), item());
    await setDoc(doc(db, "items/shoes"), item({ needsPhoto: true }));
    await setDoc(doc(db, "items/yesterday"), item({ closesAt: Timestamp.fromMillis(Date.now() - HOUR) }));
    await setDoc(doc(db, "items/waiting"), item({ status: "waiting", sentAt: Timestamp.now() }));
    await setDoc(doc(db, "items/approved"), item({ status: "approved", sentAt: Timestamp.now() }));
  });
});

const item = (more) => ({
  kidId: KID, choreId: "c", date: "2027-01-14", closesAt: Timestamp.fromMillis(Date.now() + HOUR), name: "Chore",
  needsPhoto: false, deadline: null, excused: false, status: "toDo", sentAt: null, photoId: null, decidedAt: null,
  decidedBy: null, note: null, ...more,
});

const as = (email, verified = true) => env.authenticatedContext(email, { email, email_verified: verified });
const dbOf = (email) => as(email).firestore();

const send = (photoId = null) => ({
  status: "waiting", sentAt: serverTimestamp(), photoId, decidedAt: null, decidedBy: null, note: null,
});
const decide = (status, more) => ({ status, decidedAt: serverTimestamp(), decidedBy: PARENT, ...more });

test("a kid can send their own chore", () => assertSucceeds(updateDoc(doc(dbOf(KID), "items/music"), send())));

test("a photo chore needs its photo", async () => {
  await assertFails(updateDoc(doc(dbOf(KID), "items/shoes"), send()));
  await assertSucceeds(updateDoc(doc(dbOf(KID), "items/shoes"), send("photo")));
});

test("a kid cannot approve, excuse, or change what the chore is", async () => {
  const waiting = doc(dbOf(KID), "items/waiting");
  await assertFails(updateDoc(waiting, { status: "approved", decidedAt: serverTimestamp(), decidedBy: KID }));
  await assertFails(updateDoc(waiting, { excused: true }));
  await assertFails(updateDoc(doc(dbOf(KID), "items/shoes"), { ...send(), needsPhoto: false }));
  await assertFails(deleteDoc(waiting));
});

test("a kid cannot send after the day has ended or fake the time", async () => {
  await assertFails(updateDoc(doc(dbOf(KID), "items/yesterday"), send()));
  await assertFails(updateDoc(doc(dbOf(KID), "items/music"), { ...send(), sentAt: Timestamp.fromMillis(Date.now() - HOUR) }));
});

test("kids cannot see or touch each other's chores", async () => {
  const db = dbOf(SIBLING);
  await assertFails(getDoc(doc(db, "items/music")));
  await assertFails(updateDoc(doc(db, "items/music"), send()));
  await assertFails(getDocs(collection(db, "items")));
  await assertSucceeds(getDocs(query(collection(db, "items"), where("kidId", "==", SIBLING))));
  await assertFails(getDoc(doc(db, "people", KID)));
});

test("a parent can approve and send back what is waiting", async () => {
  await assertSucceeds(updateDoc(doc(dbOf(PARENT), "items/waiting"), decide("sentBack", { note: "Again" })));
  await assertFails(updateDoc(doc(dbOf(PARENT), "items/waiting"), decide("sentBack", { note: "Twice" })));
  await assertSucceeds(updateDoc(doc(dbOf(PARENT), "items/waiting"), decide("approved", { note: null })));
});

test("a settled chore stays settled", () =>
  assertFails(updateDoc(doc(dbOf(PARENT), "items/approved"), decide("sentBack", { note: "Changed my mind" }))));

test("a parent can take back marking a chore done, but not an approval", async () => {
  const undo = { status: "toDo", decidedAt: null, decidedBy: null, note: null };
  const db = dbOf(PARENT);
  await assertSucceeds(updateDoc(doc(db, "items/music"), decide("approved")));
  await assertFails(updateDoc(doc(dbOf(KID), "items/music"), undo));
  await assertSucceeds(updateDoc(doc(db, "items/music"), undo));
  await assertFails(updateDoc(doc(db, "items/approved"), undo));
});

test("a parent can mark a chore done, excuse it and edit chores", async () => {
  const db = dbOf(PARENT);
  await assertSucceeds(updateDoc(doc(db, "items/music"), decide("approved")));
  await assertSucceeds(updateDoc(doc(db, "items/shoes"), { excused: true }));
  await assertSucceeds(setDoc(doc(db, "chores/new"), { kidId: KID, name: "Dishes" }));
  await assertFails(setDoc(doc(dbOf(KID), "chores/new"), { kidId: KID, name: "Nothing" }));
});

test("only parents see what a score unlocks", async () => {
  await assertSucceeds(setDoc(doc(dbOf(PARENT), "privileges", KID), { text: "Later bedtime" }));
  await assertSucceeds(getDocs(collection(dbOf(PARENT), "privileges")));
  await assertFails(getDoc(doc(dbOf(KID), "privileges", KID)));
});

test("nobody can add themselves to the family", async () => {
  await assertFails(setDoc(doc(dbOf(STRANGER), "people", STRANGER), { name: "S", role: "parent" }));
  await assertFails(updateDoc(doc(dbOf(KID), "people", KID), { role: "parent" }));
});

test("a parent lets people in, changes them and removes them", async () => {
  const db = dbOf(PARENT);
  const person = doc(db, "people", STRANGER);
  await assertFails(setDoc(person, { name: "S", role: "owner" }));
  await assertFails(setDoc(person, { name: "", role: "kid" }));
  await assertFails(setDoc(doc(db, "people", "Upper@example.com"), { name: "S", role: "kid" }));
  await assertSucceeds(setDoc(person, { name: "S", role: "kid" }));
  await assertSucceeds(getDoc(doc(dbOf(STRANGER), "people", STRANGER)));
  await assertSucceeds(setDoc(person, { name: "S", role: "parent" }));
  await assertSucceeds(deleteDoc(person));
  await assertFails(getDoc(doc(dbOf(STRANGER), "people", STRANGER)));
});

test("kids cannot change the family", async () => {
  await assertFails(setDoc(doc(dbOf(KID), "people", STRANGER), { name: "S", role: "kid" }));
  await assertFails(deleteDoc(doc(dbOf(KID), "people", SIBLING)));
});

test("a parent can rename but not demote or remove themselves", async () => {
  const me = doc(dbOf(PARENT), "people", PARENT);
  await assertSucceeds(setDoc(me, { name: "Mom", role: "parent" }));
  await assertFails(setDoc(me, { name: "Mom", role: "kid" }));
  await assertFails(deleteDoc(me));
});

test("strangers and unverified emails see nothing", async () => {
  for (const context of [as(STRANGER), as(PARENT, false), env.unauthenticatedContext()]) {
    await assertFails(getDoc(doc(context.firestore(), "items/music")));
    await assertFails(getDocs(collection(context.firestore(), "people")));
  }
});

test("phones can only be registered to their own person", async () => {
  const phone = (personId) => ({ personId, seenAt: serverTimestamp() });
  await assertSucceeds(setDoc(doc(dbOf(KID), "devices/token"), phone(KID)));
  await assertFails(setDoc(doc(dbOf(KID), "devices/other"), phone(PARENT)));
});

test("proof photos are private and cannot be replaced", async () => {
  const jpeg = [new Uint8Array([1, 2, 3]), { contentType: "image/jpeg" }];
  const path = `proofs/${KID}/photo`;
  await assertSucceeds(uploadBytes(ref(as(KID).storage(), path), ...jpeg));
  await assertFails(uploadBytes(ref(as(KID).storage(), path), ...jpeg));
  await assertFails(uploadBytes(ref(as(SIBLING).storage(), `proofs/${KID}/other`), ...jpeg));
  await assertSucceeds(getBytes(ref(as(PARENT).storage(), path)));
  await assertFails(getBytes(ref(as(SIBLING).storage(), path)));
  await assertFails(getBytes(ref(as(STRANGER).storage(), path)));
});

test("only parents add example photos, and the family sees them", async () => {
  const jpeg = [new Uint8Array([1, 2, 3]), { contentType: "image/jpeg" }];
  const path = "examples/photo";
  await assertFails(uploadBytes(ref(as(KID).storage(), path), ...jpeg));
  await assertSucceeds(uploadBytes(ref(as(PARENT).storage(), path), ...jpeg));
  await assertSucceeds(getBytes(ref(as(KID).storage(), path)));
  await assertFails(getBytes(ref(as(STRANGER).storage(), path)));
});
