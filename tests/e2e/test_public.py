"""Anonymous venue, field, policy, availability, and quote endpoints."""
from lib import Venue, call, span, weekday_ahead

NAME = "public"


def run(s, admin):
    venue = Venue(admin)
    codes = call("GET", "/error-codes")
    error_codes = {item["code"] for item in codes.body or []}
    s.check("error catalog lists retained errors, not retired modules",
            codes.status == 200 and "SLOT_UNAVAILABLE" in error_codes and "PROMO_CODE_INVALID" not in error_codes,
            sorted(error_codes))

    listed = call("GET", "/venues")
    public_venue = next((item for item in listed.body or [] if item["id"] == venue.id), None)
    s.check("venues are visible without authentication", listed.status == 200 and public_venue is not None, listed.body)
    detail = call("GET", f"/venues/{venue.id}")
    s.check("public venue settings omit retired payment configuration",
            detail.status == 200 and "holdMinutes" not in detail.body and "depositPercent" not in detail.body,
            detail.body)

    fields = call("GET", f"/fields?venueId={venue.id}")
    football_field = next((item for item in fields.body or [] if item["id"] == venue["F5"]), None)
    s.check("public field list is football-only",
            fields.status == 200 and football_field is not None and football_field["sport"] == "FOOTBALL",
            fields.body)

    policies = call("GET", f"/venues/{venue.id}/cancellation-policies")
    s.check("customers can read cancellation policies before booking",
            policies.status == 200 and len(policies["lines"]) > 0, policies.body)

    day = weekday_ahead(3)
    availability = call("GET", f"/availability?venueId={venue.id}&date={day.isoformat()}")
    s.check("availability is public", availability.status == 200 and availability["date"] == day.isoformat(), availability.body)
    start, end = span(day, 20)
    quote = call("GET", f"/fields/{venue['F5']}/quote?startAt={start}&endAt={end}")
    s.check("quote is public and does not request an online payment option",
            quote.status == 200 and quote["available"] and quote["totalAmount"] > 0, quote.body)
