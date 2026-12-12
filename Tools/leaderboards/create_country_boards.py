"""Makes the country leaderboards in Play Games Services and writes their ids into LeaderboardSettings.asset.

usage: python Tools/leaderboards/create_country_boards.py APPLICATION_ID [--dry-run]

APPLICATION_ID is the game's Play Games Services application id (Play Console > Play Games Services > Setup and
management > Configuration, the number under the game's name). The access token comes from the environment, as
PLAY_ACCESS_TOKEN: a Google OAuth token of an account with access to the game in the Play Console, with the
androidpublisher scope, for example from

    gcloud auth application-default login --scopes=https://www.googleapis.com/auth/androidpublisher,https://www.googleapis.com/auth/cloud-platform
    set PLAY_ACCESS_TOKEN=<the output of: gcloud auth application-default print-access-token>

For every country in the asset's _countryBoards without a board id, it looks for a leaderboard of the game named
"<World board's name> (<country>)" and makes one if there is none, copying the World board's (_liveBoardId) score
order, limits and format, so a country board ranks as the World board does. Then it writes each id into the asset.
A country that has an id already is left alone. --dry-run lists what it would make and writes nothing.

Afterwards, publish the game services changes in the Play Console, as for a board made by hand.
"""
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / "Assets" / "Configuration" / "LeaderboardSettings.asset"
API = "https://gamesconfiguration.googleapis.com/games/v1configuration"

COUNTRY_NAMES = {
    "US": "United States", "GB": "United Kingdom", "CA": "Canada", "AU": "Australia", "IE": "Ireland",
    "NZ": "New Zealand", "IN": "India", "PH": "Philippines", "ZA": "South Africa", "NG": "Nigeria", "ES": "Spain",
    "MX": "Mexico", "AR": "Argentina", "CO": "Colombia", "CL": "Chile", "PE": "Peru", "BR": "Brazil",
    "PT": "Portugal", "FR": "France", "BE": "Belgium", "CH": "Switzerland", "DE": "Germany", "AT": "Austria",
    "IT": "Italy", "NL": "Netherlands", "PL": "Poland", "RU": "Russia", "UA": "Ukraine", "TR": "Turkey",
    "FI": "Finland", "ID": "Indonesia", "VN": "Vietnam", "JP": "Japan", "KR": "South Korea", "TW": "Taiwan",
    "HK": "Hong Kong",
}

ENTRY = re.compile(rb"(  - _country: (\w+)\r?\n    _boardId:)[^\r\n]*")


def call(method, url, token, body=None):
    data = json.dumps(body).encode("utf-8") if body is not None else None
    request = urllib.request.Request(url, data=data, method=method, headers={
        "Authorization": "Bearer " + token, "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=60) as response:
            return json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        raise SystemExit(f"{method} {url}: {error.code} {error.read().decode('utf-8', 'replace')}")


def boards(application, token):
    found, page = [], None
    while True:
        url = f"{API}/applications/{application}/leaderboards?maxResults=200"
        answer = call("GET", url + (f"&pageToken={urllib.parse.quote(page)}" if page else ""), token)
        found += answer.get("items", [])
        page = answer.get("nextPageToken")
        if not page:
            return found


def name_of(board):
    detail = board.get("draft") or board.get("published") or {}
    translations = (detail.get("name") or {}).get("translations") or []
    english = [t for t in translations if t.get("locale") == "en-US"]
    return (english or translations)[0]["value"] if translations else ""


def settings():
    text = ASSET.read_bytes()
    live = re.search(rb"_liveBoardId: ([^\r\n]*)", text)
    countries = [(m.group(2).decode(), m.group(0).split(b"_boardId:")[1].strip().decode()) for m in ENTRY.finditer(text)]
    return text, (live.group(1).strip().decode() if live else ""), countries


def write_ids(text, ids):
    def put(match):
        country = match.group(2).decode()
        return match.group(1) + b" " + ids[country].encode() if country in ids else match.group(0)
    ASSET.write_bytes(ENTRY.sub(put, text))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dry = "--dry-run" in sys.argv
    token = os.environ.get("PLAY_ACCESS_TOKEN", "").strip()
    if len(args) != 1 or not token:
        raise SystemExit(__doc__)
    application = args[0]
    text, live, countries = settings()
    if not live:
        raise SystemExit("make the World board first and put its id in _liveBoardId: the country boards copy it")

    world = call("GET", f"{API}/leaderboards/{live}", token)
    world_name = name_of(world) or "Best run"
    detail = world.get("draft") or world.get("published") or {}
    template = {k: world[k] for k in ("scoreOrder", "scoreMin", "scoreMax") if k in world}
    existing = {name_of(b): b["id"] for b in boards(application, token)}

    ids = {}
    for country, board_id in countries:
        if board_id:
            continue
        name = f"{world_name} ({COUNTRY_NAMES.get(country, country)})"
        if name in existing:
            ids[country] = existing[name]
            print(f"{country}: {name} is there already, {existing[name]}")
            continue
        if dry:
            print(f"{country}: would make {name}")
            continue
        body = dict(template, draft={
            "name": {"translations": [{"locale": "en-US", "value": name}]},
            "scoreFormat": detail.get("scoreFormat", {"numberFormatType": "NUMERIC"}),
        })
        made = call("POST", f"{API}/applications/{application}/leaderboards", token, body)
        ids[country] = made["id"]
        # Written at once, so a run stopped by a failure later keeps the boards it made.
        write_ids(text, ids)
        print(f"{country}: made {name}, {made['id']}")

    if ids and not dry:
        write_ids(text, ids)
        print(f"wrote {len(ids)} ids into {ASSET.relative_to(ROOT)}; publish the game services changes in the "
              "Play Console")


if __name__ == "__main__":
    main()
