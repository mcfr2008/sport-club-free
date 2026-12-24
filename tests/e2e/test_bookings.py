"""Core customer and staff booking flow, including conflict protection and QR check-in."""
from urllib.parse import urlencode

from lib import Venue, book, call, if_match, new_user, rand, span, weekday_ahead, sql

NAME = "bookings"


def undo_no_show(s, admin):
    """A no-show can only be recorded once the time has started, so the booking is put there directly."""
    venue = Venue(admin)
    customer = new_user()
    booking = book(customer.token, venue["F5"], weekday_ahead(6), 20)
    assert booking.status == 201, booking.body
    path = f"/bookings/{booking['id']}"
    r = call("POST", path + "/undo-no-show", token=admin, headers=if_match(booking["version"]))
    s.check("only a no-show can be undone: 409", r.status == 409, r.body)
    sql(f"UPDATE bookings SET status = 'NO_SHOW' WHERE id = '{booking['id']}'")
    version = call("GET", path, token=admin)["version"]
    s.check("a customer can't undo it: 403",
            call("POST", path + "/undo-no-show", token=customer.token, headers=if_match(version)).status == 403)
    r = call("POST", path + "/undo-no-show", token=admin, headers=if_match(version))
    s.check("staff undo it: confirmed again", r.status == 200 and r["status"] == "CONFIRMED", r.body)


def run(s, admin):
    undo_no_show(s, admin)
    venue = Venue(admin)
    alice, bob = new_user(), new_user()
    day = weekday_ahead(3)

    availability = call("GET", f"/availability?venueId={venue.id}&date={day.isoformat()}")
    field = next((f for f in availability.get("fields", []) if f["fieldId"] == venue["F7A"]), None)
    s.check("public availability lists the football field", availability.status == 200 and field is not None, availability.body)
    s.check("booking history requires authentication", call("GET", "/bookings").status == 401)

    start, end = span(day, 20)
    quote = call("GET", f"/fields/{venue['F7A']}/quote?{urlencode({'startAt': start, 'endAt': end})}")
    s.check("quote uses configured field prices", quote.status == 200 and quote["available"] and quote["totalAmount"] == 1500, quote.body)

    body = {"fieldId": venue["F7A"], "startAt": start, "endAt": end}
    key = {"Idempotency-Key": "e2e-" + rand(12)}
    booking = call("POST", "/bookings", body, alice.token, key)
    s.check("customer booking is confirmed immediately and payable at venue",
            booking.status == 201 and booking["status"] == "CONFIRMED" and booking["paidAmount"] == 0
            and booking["totalAmount"] == 1500, booking.body)
    replay = call("POST", "/bookings", body, alice.token, key)
    s.check("idempotent retry returns the same booking",
            replay.status == 201 and replay["id"] == booking["id"] and replay.headers.get("Idempotency-Replayed") == "true",
            replay.body)

    conflict = book(bob.token, venue["F7A"], day, 20)
    parent_conflict = book(bob.token, venue["F11"], day, 20)
    s.check("the same field and time cannot be booked twice", conflict.status == 409 and conflict.code == "SLOT_UNAVAILABLE", conflict.body)
    s.check("parent/child fields cannot overlap", parent_conflict.status == 409 and parent_conflict.code == "SLOT_UNAVAILABLE", parent_conflict.body)
    sibling = book(bob.token, venue["F7B"], day, 20)
    s.check("a separate child field remains bookable", sibling.status == 201, sibling.body)
    s.check("customers cannot read another customer's booking",
            call("GET", f"/bookings/{booking['id']}", token=bob.token).status == 404)

    preview = call("GET", f"/bookings/{booking['id']}/cancel-preview", token=alice.token)
    s.check("cancellation preview follows the venue policy", preview.status == 200 and preview["allowed"], preview.body)
    cancelled = call("POST", f"/bookings/{booking['id']}/cancel", {"reason": "CUSTOMER_REQUEST"},
                     alice.token, if_match(booking["version"]))
    s.check("customer cancellation releases the slot",
            cancelled.status == 200 and cancelled["booking"]["status"] == "CANCELLED", cancelled.body)
    reopened = book(new_user("carol").token, venue["F7A"], day, 20)
    s.check("a cancelled booking's slot can be booked again", reopened.status == 201, reopened.body)

    moved_source = book(alice.token, venue["F7B"], day, 22)
    new_start, new_end = span(day, 23)
    query = urlencode({"fieldId": venue["F7B"], "startAt": new_start, "endAt": new_end})
    reschedule_preview = call("GET", f"/bookings/{moved_source['id']}/reschedule-preview?{query}", token=alice.token)
    s.check("reschedule preview reports the new price", reschedule_preview.status == 200 and reschedule_preview["allowed"],
            reschedule_preview.body)
    moved = call("POST", f"/bookings/{moved_source['id']}/reschedule",
                 {"fieldId": venue["F7B"], "startAt": new_start, "endAt": new_end},
                 alice.token, if_match(moved_source["version"]))
    s.check("reschedule creates a confirmed replacement", moved.status == 201
            and moved["booking"]["status"] == "CONFIRMED"
            and moved["booking"]["rescheduledFromId"] == moved_source["id"], moved.body)

    qr = call("GET", f"/bookings/{moved['booking']['id']}/check-in-qr", token=alice.token)
    s.check("confirmed booking exposes a check-in QR code", qr.status == 200 and qr["checkInCode"], qr.body)
    early = call("POST", "/check-ins", {"checkInCode": qr["checkInCode"]}, admin)
    s.check("staff check-in rejects a booking too early", early.status == 409 and early.code == "CHECK_IN_TOO_EARLY", early.body)

    mine = call("GET", "/bookings", token=alice.token)
    s.check("booking history contains the customer's confirmed booking",
            mine.status == 200 and any(item["id"] == moved["booking"]["id"] for item in mine["items"]), mine.body)
