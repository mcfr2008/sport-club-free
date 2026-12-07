"""docs/API.md §2 PUT /auth/me (docs/SPEC.md A60): one's own profile with the avatar's seed, which the
login and refresh answers carry for the webs' top bar and sidebar."""
from lib import call, if_match, new_user

NAME = "profile"


def run(s, admin):
    user = new_user("profile")
    me = call("GET", "/auth/me", token=user.token).body
    s.check("a new account has no avatar seed (the webs draw one from the id)", me.get("avatarSeed") is None, me)

    body = {"displayName": "ชื่อใหม่", "phone": None, "email": None, "avatarSeed": "Ab3_x-9"}
    s.check("without If-Match 428", call("PUT", "/auth/me", body, user.token).status == 428)
    s.check("an old version 412", call("PUT", "/auth/me", body, user.token, if_match(me["version"] + 5)).status == 412)
    for bad in ("has space", "x" * 51, "ไทย"):
        r = call("PUT", "/auth/me", {**body, "avatarSeed": bad}, user.token, if_match(me["version"]))
        s.check(f"a seed of {bad[:12]!r} 400", r.status == 400, r.body)
    r = call("PUT", "/auth/me", body, user.token, if_match(me["version"]))
    s.check("saved: the seed and name, the version moves", r.status == 200 and r["avatarSeed"] == "Ab3_x-9" and r["displayName"] == "ชื่อใหม่" and r["version"] > me["version"], r.body)

    login = call("POST", "/auth/login", {"login": user.name, "password": "password123"})
    s.check("the login answer carries it", login["user"].get("avatarSeed") == "Ab3_x-9", login.body)
    refreshed = call("POST", "/auth/refresh", {"refreshToken": login["refreshToken"]})
    s.check("and the refresh answer", refreshed["user"].get("avatarSeed") == "Ab3_x-9", refreshed.body)

    r = call("PUT", "/auth/me", {**body, "avatarSeed": None}, user.token, if_match(r["version"]))
    s.check("null goes back to the face from the id", r.status == 200 and r["avatarSeed"] is None, r.body)
