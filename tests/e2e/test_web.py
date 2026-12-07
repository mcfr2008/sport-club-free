"""The public MVC shell exposes booking pages and no retired module routes."""
import urllib.error
import urllib.request
import uuid

from lib import WEB

NAME = "web"


def get(path):
    try:
        with urllib.request.urlopen(WEB + path) as response:
            return response.status, response.read().decode()
    except urllib.error.HTTPError as error:
        return error.code, error.read().decode()


def run(s, admin):
    status, page = get("/")
    s.check("the public home route opens the booking flow",
            status == 200 and "/js/pages/book.js" in page and 'name="api-base-url"' in page, page[:500])
    status, history = get("/Bookings")
    s.check("customers have a bookings history page",
            status == 200 and "/js/pages/bookings.js" in history, history[:500])
    status, detail = get(f"/Bookings/Details/{uuid.uuid4()}")
    s.check("booking details remain available",
            status == 200 and "/js/pages/booking.js" in detail, detail[:500])

    for path in ("/Competitions", "/Academy", "/Games", f"/Split/{uuid.uuid4().hex}"):
        status, _ = get(path)
        s.check(f"retired route is unavailable: {path}", status == 404, status)
    s.check("booking pages do not reference illustrations",
            'data-illustration="' not in page and 'data-illustration="' not in history)
