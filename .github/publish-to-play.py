"""Publishes an app bundle to Google Play's internal testing track.

Usage: TOKEN=... python3 publish-to-play.py <bundle> <version name>
"""
import json
import os
import sys
import urllib.error
import urllib.request

APP = "androidpublisher/v3/applications/com.jooballin.chores/edits"
HOST = "https://androidpublisher.googleapis.com"


def call(method, path, body=b"", content_type="application/json"):
    request = urllib.request.Request(f"{HOST}/{path}", data=body, method=method, headers={
        "Authorization": f"Bearer {os.environ['TOKEN']}",
        "Content-Type": content_type,
    })
    try:
        with urllib.request.urlopen(request, timeout=300) as response:
            return json.load(response)
    except urllib.error.HTTPError as error:
        sys.exit(f"::error::Google Play refused ({error.code}): {' '.join(error.read().decode().split())}")


bundle, name = sys.argv[1:]
edit = call("POST", APP)["id"]
with open(bundle, "rb") as file:
    uploaded = call("POST", f"upload/{APP}/{edit}/bundles?uploadType=media", file.read(), "application/octet-stream")
release = {"name": name, "versionCodes": [str(uploaded["versionCode"])], "status": "completed"}
call("PUT", f"{APP}/{edit}/tracks/internal", json.dumps({"track": "internal", "releases": [release]}).encode())
call("POST", f"{APP}/{edit}:commit")
print(f"Published {name} to internal testing.")
