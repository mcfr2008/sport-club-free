"""What every e2e suite needs: an API client, checks, a venue of its own, and local times.

Each suite builds its own venue (fields, hours, prices) through the API, so suites don't depend
on the dev seed, on an empty database, or on the order they run in.
"""
import http.client
import json
import os
import random
import string
import subprocess
import urllib.error
import urllib.parse
import urllib.request
from datetime import date, datetime, timedelta, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BKK = timezone(timedelta(hours=7))  # Asia/Bangkok has no daylight saving


def _env():
    values = {}
    env_file = ROOT / ".env"
    if env_file.exists():
        for line in env_file.read_text().splitlines():
            if "=" in line and not line.lstrip().startswith("#"):
                key, value = line.split("=", 1)
                values[key.strip()] = value.strip()
    values.update({k: v for k, v in os.environ.items() if k in (
        "API_URL", "WEB_URL", "API_PORT", "WEB_PORT", "ADMIN_USERNAME", "ADMIN_PASSWORD", "DB_ROOT_PASSWORD"
    )})
    return values


ENV = _env()
API = ENV.get("API_URL", f"http://localhost:{ENV.get('API_PORT', '18080')}")
BASE = API + "/api/v1"
# The public web (SportClub.Web).
WEB = ENV.get("WEB_URL", f"http://localhost:{ENV.get('WEB_PORT', '18081')}")


def rand(n=6):
    return "".join(random.choices(string.ascii_lowercase, k=n))


class Response:
    def __init__(self, status, body, headers):
        self.status, self.body, self.headers = status, body, headers

    def __getitem__(self, key):
        return self.body[key]

    def get(self, key, default=None):
        return self.body.get(key, default) if isinstance(self.body, dict) else default

    @property
    def code(self):
        return self.get("code")


def call(method, path, body=None, token=None, headers=None):
    """One request; never raises on an HTTP error status."""
    request = urllib.request.Request(BASE + path, data=json.dumps(body).encode() if body is not None else None, method=method)
    request.add_header("Content-Type", "application/json")
    if token:
        request.add_header("Authorization", "Bearer " + token)
    for key, value in (headers or {}).items():
        request.add_header(key, value)
    try:
        with urllib.request.urlopen(request) as r:
            text = r.read().decode()
            return Response(r.status, json.loads(text) if text else None, dict(r.headers))
    except urllib.error.HTTPError as e:
        text = e.read().decode()
        return Response(e.code, json.loads(text) if text else None, dict(e.headers))


def upload(method, path, field, filename, content, token=None, headers=None):
    """A multipart/form-data request with one file; never raises on an HTTP error status."""
    boundary = "e2e" + rand(16)
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"{field}\"; filename=\"{filename}\"\r\n"
            f"Content-Type: application/octet-stream\r\n\r\n").encode() + content + f"\r\n--{boundary}--\r\n".encode()
    request = urllib.request.Request(BASE + path, data=body, method=method)
    request.add_header("Content-Type", f"multipart/form-data; boundary={boundary}")
    if token:
        request.add_header("Authorization", "Bearer " + token)
    for key, value in (headers or {}).items():
        request.add_header(key, value)
    try:
        with urllib.request.urlopen(request) as r:
            text = r.read().decode()
            return Response(r.status, json.loads(text) if text else None, dict(r.headers))
    except urllib.error.HTTPError as e:
        text = e.read().decode()
        return Response(e.code, json.loads(text) if text else None, dict(e.headers))


def fetch(url):
    """GET of a whole address (a file, a page): (status, bytes, headers)."""
    try:
        with urllib.request.urlopen(url) as r:
            return r.status, r.read(), dict(r.headers)
    except urllib.error.HTTPError as e:
        return e.code, e.read(), dict(e.headers)


class Stream:
    """A server-sent event stream: next() gives the next (event, data), skipping pings, or None once the
    server closes it or nothing comes within `timeout` seconds."""

    def __init__(self, path, token=None, timeout=10):
        url = urllib.parse.urlparse(BASE + path)
        self.conn = http.client.HTTPConnection(url.hostname, url.port, timeout=timeout)
        self.conn.request("GET", url.path + (f"?{url.query}" if url.query else ""), headers={"Authorization": f"Bearer {token}"} if token else {})
        self.response = self.conn.getresponse()
        self.status = self.response.status
        self.content_type = self.response.getheader("Content-Type", "")

    def next(self):
        event, data = None, []
        try:
            while True:
                line = self.response.readline()
                if not line:
                    return None
                line = line.decode().rstrip("\n")
                if line == "":
                    if data:
                        return event, json.loads("\n".join(data))
                    event = None
                elif line.startswith("event: "):
                    event = line[7:]
                elif line.startswith("data: "):
                    data.append(line[6:])
        except (TimeoutError, OSError):
            return None

    def close(self):
        self.conn.close()


def if_match(version):
    return {"If-Match": f'"{version}"'}


def sql(statement):
    """For what the API won't do on purpose (e.g. let a hold run out now). Root, in the compose db."""
    subprocess.run(["docker", "compose", "exec", "-T", "db", "mysql", "-uroot", f"-p{ENV['DB_ROOT_PASSWORD']}",
                    "sportclub_db", "-e", statement], check=True, capture_output=True, cwd=ROOT)


def sql_rows(query):
    """Rows of a SELECT as lists of strings (tab separated by the mysql client), for checks only."""
    out = subprocess.run(["docker", "compose", "exec", "-T", "db", "mysql", "-uroot", f"-p{ENV['DB_ROOT_PASSWORD']}",
                          "sportclub_db", "-N", "-B", "-e", query], check=True, capture_output=True, text=True, cwd=ROOT).stdout
    return [line.split("\t") for line in out.splitlines() if line]


class Suite:
    def __init__(self, name):
        self.name, self.passed, self.failed = name, 0, []

    def check(self, label, condition, detail=""):
        if condition:
            self.passed += 1
            print(f"  PASS {label}")
        else:
            self.failed.append(label)
            print(f"  FAIL {label}\n       -> {str(detail)[:600]}")
        return bool(condition)


def admin_token():
    r = call("POST", "/auth/login", {"login": ENV["ADMIN_USERNAME"], "password": ENV["ADMIN_PASSWORD"]})
    assert r.status == 200, f"admin login failed ({r.status}): set ADMIN_USERNAME / ADMIN_PASSWORD"
    return r["accessToken"]


class User:
    def __init__(self, token, id, name):
        self.token, self.id, self.name = token, id, name


def new_user(prefix="e2e"):
    name = f"{prefix}_{rand()}"
    r = call("POST", "/auth/register", {"username": name, "password": "password123", "displayName": name})
    assert r.status == 201, r.body
    token = call("POST", "/auth/login", {"login": name, "password": "password123"})["accessToken"]
    return User(token, r["id"], name)


class Venue:
    """A venue like the dev seed's: F11 (11-a-side) holding F7A and F7B, and a separate F5.
    Weekdays open 16:00-24:00, weekends 08:00-24:00 (local). Prices per hour:
      F11 2400 / prime 3000, F7A and F7B 1200 / prime 1500, F5 800 / prime 1000
    where prime is weekdays 18:00-22:00 and weekends and holidays are prime all day.
    Policies (made by the API): 48 h -> 100 %, 24 h -> 50 %, 0 h -> 0 %; reschedule up to 24 h."""

    PRICES = {"F11": (2400, 3000), "F7A": (1200, 1500), "F7B": (1200, 1500), "F5": (800, 1000)}

    def __init__(self, admin):
        r = call("POST", "/venues", {"code": "E" + rand(8).upper(), "name": "e2e " + rand(), "timeZone": "Asia/Bangkok",
                                     "minBookingMinutes": 60, "maxAdvanceDays": 30, "customerPayAtVenueLimit": 1}, admin)
        assert r.status == 201, r.body
        self.id, self.version = r["id"], r["version"]
        days = [{"dayOfWeek": d, "openTime": "08:00" if d in (0, 6) else "16:00", "closeTime": "00:00", "isClosed": False} for d in range(7)]
        self.fields = {}
        for code, kind, parent in [("F11", "ELEVEN_A_SIDE", None), ("F7A", "SEVEN_A_SIDE", "F11"), ("F7B", "SEVEN_A_SIDE", "F11"),
                                   ("F5", "FIVE_A_SIDE", None)]:
            f = call("POST", "/fields", {"venueId": self.id, "parentFieldId": self.fields.get(parent), "code": code, "name": f"สนาม {code}",
                                         "fieldType": kind, "surface": "ARTIFICIAL_TURF", "isIndoor": False, "sortOrder": len(self.fields)}, admin)
            assert f.status == 201, f.body
            self.fields[code] = f["id"]
            h = call("PUT", f"/fields/{f['id']}/opening-hours", {"days": days}, admin, if_match(f["version"]))
            assert h.status == 200, h.body
            normal, prime = self.PRICES[code]
            for rule in [("ราคาปกติ", "WEEKDAY", "00:00", "00:00", normal, 0), ("Prime time", "WEEKDAY", "18:00", "22:00", prime, 10),
                         ("วันหยุด", "WEEKEND", "00:00", "00:00", prime, 0), ("นักขัตฤกษ์", "HOLIDAY", "00:00", "00:00", prime, 0)]:
                p = call("POST", f"/fields/{f['id']}/price-rules", {"name": rule[0], "dayType": rule[1], "startTime": rule[2], "endTime": rule[3],
                                                                   "pricePerHour": rule[4], "priority": rule[5], "effectiveFrom": "2026-01-01"}, admin)
                assert p.status == 201, p.body

    def __getitem__(self, code):
        return self.fields[code]


# ----------------------------------------------------------------- local time

def today():
    return datetime.now(BKK).date()


def weekday_ahead(at_least=3, weekday=None):
    """The first Monday-Friday (or the given weekday, 0 = Monday) at least `at_least` days ahead."""
    d = today() + timedelta(days=at_least)
    while d.weekday() >= 5 or (weekday is not None and d.weekday() != weekday):
        d += timedelta(days=1)
    return d


def utc(day, hh, mm=0):
    """Local time on `day` -> ISO UTC ("...Z"). hh 24 = midnight at the end of the day."""
    local = datetime(day.year, day.month, day.day, tzinfo=BKK) + timedelta(hours=hh, minutes=mm)
    return local.astimezone(timezone.utc).isoformat().replace("+00:00", "Z")


def span(day, hh, hours=1, mm=0):
    return utc(day, hh, mm), utc(day, hh + hours, mm)


def book(token, field, day, hh, hours=1, **extra):
    s, e = span(day, hh, hours)
    return call("POST", "/bookings", {"fieldId": field, "startAt": s, "endAt": e, **extra}, token)




def paid_booking(token, field, day, hh, option="FULL"):
    b = book(token, field, day, hh, option)
    assert b.status == 201, b.body
    return pay_online(token, b["id"])


def iso(d: date):
    return d.isoformat()
