"""Runs the e2e suites against the API in docker compose (docker compose up -d --build first).

    python3 tests/e2e/run.py                # every suite
    python3 tests/e2e/run.py payments       # some of them, by name

Reads API_URL (default http://localhost:<API_PORT>), ADMIN_USERNAME, ADMIN_PASSWORD and
DB_ROOT_PASSWORD from the environment or the repo's .env. Exits 1 when a check fails.
"""
import importlib
import sys
import time
import traceback
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from lib import Suite, admin_token  # noqa: E402

ORDER = ["bookings", "payments", "public", "users", "web"]


def main(names):
    wanted = names or ORDER
    unknown = [n for n in wanted if n not in ORDER]
    if unknown:
        sys.exit(f"unknown suite(s): {', '.join(unknown)}; there are {', '.join(ORDER)}")

    results = []
    for name in [n for n in ORDER if n in wanted]:
        suite = Suite(name)
        print(f"\n== {name}")
        started = time.time()
        try:
            importlib.import_module(f"test_{name}").run(suite, admin_token())
        except Exception:
            suite.failed.append("crashed: " + traceback.format_exc().strip().splitlines()[-1])
            traceback.print_exc()
        results.append((suite, time.time() - started))

    print("\n== summary")
    for suite, seconds in results:
        print(f"  {'ok  ' if not suite.failed else 'FAIL'} {suite.name:<11} {suite.passed} passed, {len(suite.failed)} failed ({seconds:.0f}s)")
        for label in suite.failed:
            print(f"         - {label}")
    sys.exit(1 if any(s.failed for s, _ in results) else 0)


if __name__ == "__main__":
    main(sys.argv[1:])
