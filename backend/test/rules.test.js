import { readFileSync } from "node:fs";
import { after, before, beforeEach, test } from "node:test";
import { assertFails, assertSucceeds, initializeTestEnvironment } from "@firebase/rules-unit-testing";
import {
  collection, deleteDoc, doc, getDoc, getDocs, query, serverTimestamp, setDoc, Timestamp, updateDoc, where, writeBatch,
} from "firebase/firestore";
import { getBytes, ref, uploadBytes } from "firebase/storage";

// Kids have random ids, never an email address.
const KID = "a".repeat(32);
const SIBLING = "b".repeat(32);
const NEW_KID = "c".repeat(32);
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
    for (const kid of [KID, SIBLING, NEW_KID]) {
      await setDoc(doc(db, "members", kid), { personId: kid, code: "used" });
    }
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

const CODE = "ABCD2345";
const phone = (login) => env.authenticatedContext(login, { firebase: { sign_in_provider: "anonymous" } });
// Kids are on a phone that joined with a code, and everyone else signs in with Google.
const as = (person, verified = true) =>
  person.includes("@") ? env.authenticatedContext(person, { email: person, email_verified: verified }) : phone(person);
const dbOf = (person) => as(person).firestore();
const codeFor = (personId, hours = 24) => ({ personId, expiresAt: Timestamp.fromMillis(Date.now() + hours * HOUR) });
const join = (login, personId, code = CODE) => {
  const db = phone(login).firestore();
  return writeBatch(db).set(doc(db, "members", login), { personId, code }).delete(doc(db, "codes", code)).commit();
};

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
  const person = doc(db, "people", NEW_KID);
  await assertFails(setDoc(person, { name: "S", role: "owner" }));
  await assertFails(setDoc(person, { name: "", role: "kid" }));
  await assertSucceeds(setDoc(person, { name: "S", role: "kid" }));
  await assertSucceeds(getDoc(doc(dbOf(NEW_KID), "people", NEW_KID)));
  await assertSucceeds(setDoc(person, { name: "S", role: "parent" }));
  await assertSucceeds(deleteDoc(person));
  await assertFails(getDoc(doc(dbOf(NEW_KID), "people", NEW_KID)));
});

test("a parent can be known by an email address, but a kid can't", async () => {
  const db = dbOf(PARENT);
  const person = doc(db, "people", STRANGER);
  await assertFails(setDoc(person, { name: "S", role: "kid" }));
  await assertFails(setDoc(doc(db, "people", "Upper@example.com"), { name: "S", role: "parent" }));
  await assertSucceeds(setDoc(person, { name: "S", role: "parent" }));
  await assertSucceeds(getDoc(doc(dbOf(STRANGER), "people", STRANGER)));
  await assertFails(setDoc(person, { name: "S", role: "kid" }));
});

test("kids cannot change the family", async () => {
  await assertFails(setDoc(doc(dbOf(KID), "people", NEW_KID), { name: "S", role: "kid" }));
  await assertFails(deleteDoc(doc(dbOf(KID), "people", SIBLING)));
});

test("a parent can rename but not demote or remove themselves", async () => {
  const me = doc(dbOf(PARENT), "people", PARENT);
  await assertSucceeds(setDoc(me, { name: "Mom", role: "parent" }));
  await assertFails(setDoc(me, { name: "Mom", role: "kid" }));
  await assertFails(deleteDoc(me));
});

test("a phone that joins with a parent's code can do what that person can", async () => {
  await assertFails(getDoc(doc(phone("new").firestore(), "items/music")));
  await assertSucceeds(setDoc(doc(dbOf(PARENT), "codes", CODE), codeFor(KID)));
  await assertSucceeds(getDoc(doc(phone("new").firestore(), "codes", CODE)));
  await assertSucceeds(join("new", KID));

  const db = phone("new").firestore();
  await assertSucceeds(getDoc(doc(db, "people", KID)));
  await assertSucceeds(updateDoc(doc(db, "items/music"), send()));
  await assertSucceeds(setDoc(doc(db, "devices/token"), { personId: KID, seenAt: serverTimestamp() }));
  await assertFails(getDocs(collection(db, "people")));
  await assertFails(setDoc(doc(db, "codes", "PARENT22"), codeFor(PARENT)));

  // Not the path another test uploads to, because clearStorage leaves folders alone.
  const jpeg = [new Uint8Array([1, 2, 3]), { contentType: "image/jpeg" }];
  await assertSucceeds(uploadBytes(ref(phone("new").storage(), `proofs/${KID}/joined`), ...jpeg));
  await assertFails(uploadBytes(ref(phone("new").storage(), `proofs/${SIBLING}/joined`), ...jpeg));
  await assertFails(getBytes(ref(phone("other").storage(), `proofs/${KID}/joined`)));

  await deleteDoc(doc(dbOf(PARENT), "people", KID));
  await assertFails(getDoc(doc(db, "people", KID)));
});

test("a code works once, for its own person, and not after it expires", async () => {
  await assertFails(join("new", KID));
  await assertSucceeds(setDoc(doc(dbOf(PARENT), "codes", CODE), codeFor(KID)));
  await assertFails(join("new", PARENT));
  const db = phone("new").firestore();
  await assertFails(setDoc(doc(db, "members/new"), { personId: KID, code: CODE }));
  await assertFails(deleteDoc(doc(db, "codes", CODE)));
  await assertFails(getDocs(collection(db, "codes")));
  await assertSucceeds(join("new", KID));
  await assertFails(join("another", KID));

  await assertSucceeds(setDoc(doc(dbOf(PARENT), "codes", CODE), codeFor(KID, -1)));
  await assertFails(join("another", KID));
  await assertFails(setDoc(doc(dbOf(PARENT), "codes", "TWWDAYS2"), codeFor(KID, 48)));
});

test("someone without a Gmail address can be added", async () => {
  const id = "0123456789abcdef0123456789abcdef";
  await assertSucceeds(setDoc(doc(dbOf(PARENT), "people", id), { name: "New", role: "kid" }));
  await assertFails(setDoc(doc(dbOf(PARENT), "people", "short"), { name: "New", role: "kid" }));
  await assertSucceeds(setDoc(doc(dbOf(PARENT), "codes", CODE), codeFor(id)));
  await assertSucceeds(join("new", id));
  await assertSucceeds(getDoc(doc(phone("new").firestore(), "people", id)));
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
