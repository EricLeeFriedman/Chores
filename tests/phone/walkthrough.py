"""Walks through the installed app on a connected phone or emulator, as a kid and then a parent.

Fails if a screen doesn't show what it should. Saves a screenshot of every screen.
The app must be built for Firebase's emulators, which must be running and freshly seeded.
Usage: python3 walkthrough.py <apk> <screenshot folder>
"""

import re
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path
from zoneinfo import ZoneInfo

APP = "com.jooballin.chores"
TIMEOUT_SECONDS = 60


def adb(*args: str) -> bytes:
    return subprocess.run(["adb", *args], check=True, stdout=subprocess.PIPE).stdout


def nodes():
    dump = adb("exec-out", "uiautomator", "dump", "/dev/tty").decode(errors="replace")
    start, end = dump.find("<?xml"), dump.rfind("</hierarchy>")
    if start < 0 or end < 0:
        return []
    return list(ET.fromstring(dump[start : end + len("</hierarchy>")]).iter("node"))


def texts_on_screen() -> list[str]:
    return [node.get("text") for node in nodes() if node.get("text")]


def find(text: str, enabled: bool = False):
    """The middle of the first thing on screen whose text or description contains `text`, or None.

    Something with exactly that text comes first."""
    for node in sorted(nodes(), key=lambda node: node.get("text") != text):
        if (text in node.get("text", "") or text in node.get("content-desc", "")) and (not enabled or node.get("enabled") == "true"):
            left, top, right, bottom = map(int, re.findall(r"\d+", node.get("bounds")))
            return (left + right) // 2, (top + bottom) // 2
    return None


def wait_for(text: str, enabled: bool = False):
    deadline = time.monotonic() + TIMEOUT_SECONDS
    while time.monotonic() < deadline:
        if spot := find(text, enabled):
            return spot
        time.sleep(0.5)
    screenshot("failed")
    print("On screen:", texts_on_screen())
    print(adb("shell", "dumpsys activity activities | grep -E 'ResumedActivity|topResumed'; true").decode())
    print(adb("logcat", "-d", "-b", "crash").decode(errors="replace"))
    log = adb("logcat", "-d").decode(errors="replace").splitlines()
    print("\n".join(line for line in log if re.search(r"chores|DOTNET|Camera|AndroidRuntime: [^>]*(Exception|Error)", line, re.I)))
    sys.exit(f"Never saw: {text}")


def wait_for_count(text: str, count: int) -> None:
    deadline = time.monotonic() + TIMEOUT_SECONDS
    while sum(text in node.get("content-desc", "") for node in nodes()) != count:
        if time.monotonic() > deadline:
            screenshot("failed")
            sys.exit(f"Never saw {count} of: {text}")
        time.sleep(0.5)


def tap(text: str) -> None:
    # Screens slide and the keyboard pushes things up, so wait until it stops moving.
    before, spot = None, wait_for(text, enabled=True)
    while spot != before:
        before, spot = spot, wait_for(text, enabled=True)
    x, y = spot
    adb("shell", "input", "tap", str(x), str(y))


def tap_tab(text: str) -> None:
    """Taps a tab at the bottom, even when the page above it shows the same text."""
    wait_for(text)
    tab = [node for node in nodes() if node.get("text") == text][-1]
    left, top, right, bottom = map(int, re.findall(r"\d+", tab.get("bounds")))
    adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))


def type_into(text: str, value: str) -> None:
    tap(text)
    deadline = time.monotonic() + TIMEOUT_SECONDS
    while b"mInputShown=true" not in adb("shell", "dumpsys", "input_method"):
        if time.monotonic() > deadline:
            sys.exit("The keyboard never opened")
        time.sleep(0.5)
    adb("shell", "input", "text", value.replace(" ", "%s"))


def screenshot(name: str) -> None:
    (shots / f"{name}.png").write_bytes(adb("exec-out", "screencap", "-p"))


def see(name: str, *texts: str) -> None:
    for text in texts:
        wait_for(text)
    screenshot(name)
    print(f"ok: {name}")


apk, shots = sys.argv[1], Path(sys.argv[2])
shots.mkdir(parents=True, exist_ok=True)

# A new emulator is so busy that its home screen can stop responding, and Android's message about it
# covers the app. If the app itself stops, its screens never show and the walkthrough still fails.
adb("shell", "settings", "put", "global", "hide_error_dialogs", "1")

adb("install", "-r", apk)
activity = adb("shell", "cmd", "package", "resolve-activity", "--brief", APP).decode().split()[-1]
print(adb("shell", "am", "start", "-W", "-n", activity).decode())

see("1-sign-in", "Maya", "Dad")
tap("Stranger")
see("1-stranger", "stranger@example.com isn't a parent in this family")
tap("Maya")
see("2-kid-notifications", "send you notifications")
tap("Allow")
see("2-kid-today", "Not cleared yet", "1 of 4 approved", "Try again: One shoe is on the floor")
tap("Practice musical instrument")
see("3-kid-chore", "I did it")
tap("I did it")
see("4-kid-sent", "Waiting for approval")
tap("Put shoes on the shoe rack")
tap("Take a photo")
tap("While using the app")
see("5-kid-camera", "Snap")
tap("Snap")
see("6-kid-photo", "Does it look right?", "Retake")
tap("Send")
see("7-kid-photo-sent", "1 of 4 approved")
tap("Sign out")
tap("Dad")
see("8-parent-home", "Waiting for you", "Josie,", "Maya,", "1 approved, 2 waiting, 1 to do")
tap("Review")
see("9-parent-review", "What needs fixing?", "Send back")
tap("Approve")
see("10-parent-approved", "Waiting for you", "1 approved, 1 to do")
tap("Review")
tap("Approve")
wait_for("2 approved, 1 waiting, 1 to do")
tap("Review")
see("11-parent-photo", "Put shoes on the shoe rack", "The photo that was sent")
type_into("Write a note", "Shoes are missing")
see("12-parent-typing", "Shoes are missing")
tap("Send back")
see("13-parent-sent-back", "2 approved, 2 to do")

# Someone who is signed in goes straight to their own screen.
adb("shell", "am", "force-stop", APP)
adb("shell", "am", "start", "-W", "-n", activity)
see("13-parent-opened-again", "2 approved, 2 to do")

tap("1 approved, 1 to do")
see("13-parent-day", "Josie's", "Not cleared", "Mark done", "Excuse this day")
tap("Mark done")
see("13-parent-marked-done", "by you", "Undo")
tap("Undo")
wait_for("Not started")
tap("Excuse")
see("13-parent-excused", "This day doesn't count")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
wait_for("Excused today")

tap("Chores")
see("14-parent-chores", "Hang up backpack", "Every day, photo")
tap("Maya")
tap("Finish homework")
see("15-parent-edit", "Edit Maya's chore", "Photo needed", "7:00 PM", "Remove")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Add a chore")
type_into("What needs doing?", "Feed the cat")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("One time")
tap("Add an example photo")
tap("Take a photo")
tap("Snap")
tap("Use photo")
wait_for("Example photo, tap to remove")
adb("push", str(shots / "1-sign-in.png"), "/sdcard/Pictures/example.png")
adb("shell", "content", "call", "--uri", "content://media", "--method", "scan_volume", "--arg", "external_primary")
tap("Add an example photo")
tap("Choose from gallery")
see("16-parent-gallery", "Photo taken on")
tap("Photo taken on")
tap("Add (1)")
wait_for_count("Example photo, tap to remove", 2)
see("16-parent-new-chore", "New chore for Maya")
tap("Save")
see("17-parent-added", "Feed the cat", "only, photo")
tap("History")
wait_for("Last 30 days")
tap("Maya")
see("17-parent-history", "91%", "82%", "On or above the 90% line")
tap("Tap to write")
wait_for("What does it unlock?")
adb("shell", "input", "text", "Later%sbedtime")
tap("Save")
see("17-parent-privileges", "Unlocked", "Later bedtime")
tap("Last week")
see("17-parent-last-week", "approved")
adb("shell", "input", "swipe", "540", "1700", "540", "700")
tap("Sunday")
see("17-parent-past-day", "Maya's Sunday", "Excuse this day")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Home")
wait_for("2 approved, 3 to do")
tap("Sign out")
tap("Maya")
see("18-kid-sent-back", "2 of 5 approved", "Try again: Shoes are missing", "Feed the cat")
tap("Feed the cat")
see("19-kid-example", "What done looks like", "Example photo")
tap("Take a photo")
see("19-kid-example-in-camera", "What done looks like", "Snap")
tap("Snap")
tap("Send")
wait_for("Waiting for approval")
tap("My score")
see("20-kid-score", "91%", "82%", "This week")

# A tapped notification starts the app with the item's id.
tap_tab("Today")
tap("Finish homework")
tap("I did it")
tap("Sign out")
tap("Dad")
wait_for("Finish homework")
tap("Chores")
wait_for("Add a chore")
today = datetime.now(ZoneInfo("America/Los_Angeles")).date()
adb("shell", "am", "start", "-n", activity, "--es", "itemId", f"{today}_maya-homework")
see("21-parent-from-notification", "Finish homework", "What needs fixing?")

# A parent lets another parent in, who can then sign in with Google.
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Family")
see("22-parent-family", "Dad (you)", "Maya")
tap("Add someone")
type_into("First name or nickname", "Robin")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Parent")
type_into("Their Gmail address", "stranger@example.com")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
see("23-parent-new-person", "Robin", "stranger@example.com")
tap("Save")
see("24-parent-invite", "Robin is in the family", "Not now")
tap("Not now")
wait_for("Parent, stranger@example.com")
tap("Robin")
see("25-parent-person", "Get a join code", "Remove from the family")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
wait_for("Add someone")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Sign out")
tap("Stranger")
see("26-invited-parent", "Waiting for you")

# A kid joins with a code, which works once.
tap("Sign out")
tap("Dad")
tap("Family")
tap("Add someone")
type_into("First name or nickname", "Alex")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Save")
wait_for("Alex is in the family")
tap("Get a code")
see("27-parent-code", "Alex types this in the app to join", "Send it")
code = next(text for text in texts_on_screen() if re.fullmatch(r"[A-Z2-9]{4}-[A-Z2-9]{4}", text))
tap("Done")
wait_for("Add someone")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
wait_for("Waiting for you")
adb("shell", "input", "swipe", "540", "1700", "540", "700")
tap("Sign out")
type_into("Your code", "wrong")
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Join")
see("28-wrong-code", "That code didn't work")
tap("wrong")
adb("shell", "input", "keyevent", *["KEYCODE_DEL"] * 5)
adb("shell", "input", "text", code.lower())
adb("shell", "input", "keyevent", "KEYCODE_BACK")
tap("Join")
see("29-joined-kid", "Alex,")
adb("shell", "am", "force-stop", APP)
adb("shell", "am", "start", "-W", "-n", activity)
see("30-joined-kid-opened-again", "Alex,")
tap("Sign out")
see("31-joined-kid-sign-out", "need a new code")
tap("Cancel")
wait_for("Alex,")

# Anyone can look around in a made-up family, as a kid and then a parent.
tap("Sign out")
wait_for("need a new code")
tap("Sign out")
tap("Try it with a sample family")
see("32-sample-choice", "As a parent", "As a kid")
tap("As a kid")
see("33-sample-kid", "Alex,", "0 of 3 approved")
tap("Finish homework")
tap("I did it")
wait_for("Not cleared yet")
tap("Sign out")
tap("Try it with a sample family")
tap("As a parent")
see("34-sample-parent", "Waiting for you", "Finish homework", "1 approved, 1 to do")
