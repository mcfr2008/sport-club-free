"""Managing accounts across branches, and what of it the audit log keeps."""
from lib import Venue, call, if_match, rand, sql_rows

NAME = "users"
PASSWORD = "password123"


def make(admin, roles, venues):
    name = f"u_{rand()}"
    r = call("POST", "/users", {"username": name, "password": PASSWORD, "displayName": name, "roles": roles, "venueIds": venues}, admin)
    assert r.status in (200, 201), r.body
    return r.body


def login(name, password=PASSWORD):
    return call("POST", "/auth/login", {"login": name, "password": password})


def run(s, admin):
    a, b = Venue(admin), Venue(admin)
    branch_admin = make(admin, ["ADMIN"], [a.id])
    token = login(branch_admin["username"])["accessToken"]
    shared = make(admin, ["STAFF"], [a.id, b.id])
    own = make(admin, ["STAFF"], [a.id])
    path = f"/users/{shared['id']}"

    s.check("a branch admin still reads a colleague of two branches", call("GET", path, token=token).status == 200)
    for label, r in [
        ("set the password", call("PUT", path + "/password", {"newPassword": "taken-over-123"}, token, if_match(shared["version"]))),
        ("change the roles", call("PUT", path + "/roles", {"roles": ["CUSTOMER"]}, token, if_match(shared["version"]))),
        ("close the account", call("DELETE", path, token=token)),
        ("open the account", call("POST", path + "/activate", token=token)),
    ]:
        s.check(f"but can't {label}: 403 VENUE_NOT_ASSIGNED", r.status == 403 and r.code == "VENUE_NOT_ASSIGNED", (r.status, r.body))
    s.check("the colleague's password is unchanged", login(shared["username"]).status == 200)

    mine = f"/users/{own['id']}"
    r = call("PUT", mine + "/password", {"newPassword": "new-password-123"}, token, if_match(own["version"]))
    s.check("staff of the admin's branch only: password set", r.status == 200, r.body)
    r = call("PUT", mine + "/roles", {"roles": ["STAFF", "CUSTOMER"]}, token, if_match(r["version"]))
    s.check("roles changed", r.status == 200, r.body)
    r = call("PUT", mine + "/venues", {"venueIds": []}, token, if_match(r["version"]))
    s.check("branches changed", r.status == 200, r.body)
    s.check("closed", call("DELETE", mine, token=token).status in (200, 204))
    s.check("opened", call("POST", mine + "/activate", token=token).status == 200)
    r = call("PUT", path + "/password", {"newPassword": "owner-set-1234"}, admin, if_match(shared["version"]))
    s.check("the owner still manages everyone", r.status == 200, r.body)

    rows = sql_rows("SELECT action, IFNULL(reason, ''), IFNULL(changes, ''), IFNULL(user_id, '') FROM audit_logs "
                    f"WHERE entity_type = 'User' AND entity_id = '{own['id']}' ORDER BY id")
    reasons = [row[1] for row in rows]
    s.check("created, password, roles, branches, closed and opened are logged", len(rows) == 6
            and rows[0][0] == "CREATED" and "password set" in reasons
            and any(x.startswith("roles: STAFF -> ") for x in reasons) and any(x.startswith("venues: ") for x in reasons)
            and [row[0] for row in rows].count("STATUS_CHANGED") == 2, rows)
    s.check("with who did it", [row[3] for row in rows[1:]] == [branch_admin["id"]] * 5, rows)
    text = " ".join(row[2] for row in rows).lower()
    s.check("and no password hash or personal data", not any(x in text for x in ("password", "username", "displayname", own["username"])), text)
