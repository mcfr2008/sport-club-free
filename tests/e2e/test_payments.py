"""Cash-at-venue collection and manual cash refunds."""
from lib import Venue, book, call, if_match, new_user, rand, weekday_ahead

NAME = "payments"


def run(s, admin):
    venue = Venue(admin)
    customer = new_user()
    day = weekday_ahead(5)
    booking = book(customer.token, venue["F5"], day, 20)
    s.check("booking is created for pay-at-venue", booking.status == 201 and booking["status"] == "CONFIRMED", booking.body)

    denied = call("POST", f"/bookings/{booking['id']}/payments/cash", {"amount": 100}, customer.token)
    s.check("customers cannot record cash payments", denied.status == 403, denied.body)

    over = call("POST", f"/bookings/{booking['id']}/payments/cash",
                {"amount": booking["totalAmount"] + 1}, admin)
    s.check("cash collection cannot exceed the outstanding balance",
            over.status == 400 and over.code == "AMOUNT_EXCEEDS_BALANCE", over.body)

    payment = call("POST", f"/bookings/{booking['id']}/payments/cash",
                   {"amount": booking["totalAmount"], "note": "paid at the counter"}, admin)
    s.check("staff records a successful cash payment",
            payment.status == 201 and payment["status"] == "SUCCEEDED" and payment["method"] == "CASH",
            payment.body)
    updated = call("GET", f"/bookings/{booking['id']}", token=customer.token)
    s.check("payment is reflected in the booking balance",
            updated.status == 200 and updated["paidAmount"] == updated["totalAmount"], updated.body)

    cancelled = call("POST", f"/bookings/{booking['id']}/cancel", {"reason": "CUSTOMER_REQUEST"},
                     customer.token, if_match(updated["version"]))
    s.check("cancelling applies the venue's refund policy",
            cancelled.status == 200 and cancelled["refundAmount"] == updated["paidAmount"], cancelled.body)

    payments = call("GET", f"/bookings/{booking['id']}/payments", token=customer.token)
    refunds = payments[0]["refunds"] if payments.status == 200 and payments.body else []
    pending = refunds[0] if refunds else None
    s.check("cash refund is recorded as pending staff action",
            pending is not None and pending["status"] == "PENDING", payments.body)
    if pending:
        completed = call("POST", f"/refunds/{pending['id']}/complete", token=admin,
                         headers=if_match(pending["version"]))
        s.check("staff records that cash was returned",
                completed.status == 200 and completed["status"] == "SUCCEEDED", completed.body)

    two_people(s, admin, venue, day)


def two_people(s, owner, venue, day):
    """Who asked for a refund can't also say the cash was handed back."""
    def work_token(role):
        name = f"u_{rand()}"
        r = call("POST", "/users", {"username": name, "password": "password123", "displayName": name,
                                    "roles": [role], "venueIds": [venue.id]}, owner)
        assert r.status in (200, 201), r.body
        return call("POST", "/auth/login", {"login": name, "password": "password123"})["accessToken"]

    manager, staff = work_token("ADMIN"), work_token("STAFF")
    booking = book(new_user().token, venue["F5"], day, 22)
    payment = call("POST", f"/bookings/{booking['id']}/payments/cash", {"amount": booking["totalAmount"]}, staff)
    refund = call("POST", f"/payments/{payment['id']}/refunds", {"amount": 100}, manager)
    assert refund.status in (200, 201), refund.body
    path, version = f"/refunds/{refund['id']}/complete", if_match(refund["version"])
    def listed(token):
        return call("GET", f"/bookings/{booking['id']}/payments", token=token)[0]["refunds"][0]["requestedByMe"]
    s.check("the list says who asked: the manager, not the staff", listed(manager) is True and listed(staff) is False)
    r = call("POST", path, token=manager, headers=version)
    s.check("who asked for a refund can't confirm it: 403", r.status == 403 and r.code == "REFUND_SELF_COMPLETION", r.body)
    r = call("POST", path, token=staff, headers=version)
    s.check("someone else confirms it", r.status == 200 and r["status"] == "SUCCEEDED", r.body)

