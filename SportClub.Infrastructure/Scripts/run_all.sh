#!/bin/sh
# Applies every numbered script in order, then sets the API user's password.
# Safe to run again (every script is IF NOT EXISTS / INSERT IGNORE); docker compose's db-migrate
# runs it on every start. MySQL DDL is not transactional, so a script that fails halfway leaves
# what it created: fix the script and run the set again.
#
#   MYSQL_HOST=localhost MYSQL_PORT=3308 MYSQL_ROOT_PASSWORD=... APP_DB_PASSWORD=... ./run_all.sh
#   DEV_SEED=1 also loads dev/*.sql (a venue with fields and prices to try things on).
set -eu

dir=$(cd "$(dirname "$0")" && pwd)
host=${MYSQL_HOST:-localhost}
port=${MYSQL_PORT:-3306}
: "${MYSQL_ROOT_PASSWORD:?set MYSQL_ROOT_PASSWORD}"
: "${APP_DB_PASSWORD:?set APP_DB_PASSWORD}"

run() {
    MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql --host="$host" --port="$port" --user=root \
        --default-character-set=utf8mb4 --batch "$@"
}

for script in "$dir"/[0-9][0-9][0-9]_*.sql; do
    echo "applying $(basename "$script")"
    run < "$script"
done

# The password comes from the environment, never from a script (900_database_user.sql).
# Doubled single quotes keep a quote in the password from ending the string.
escaped=$(printf '%s' "$APP_DB_PASSWORD" | sed "s/'/''/g")
run --execute="ALTER USER 'sport_club_app'@'%' IDENTIFIED BY '$escaped' ACCOUNT UNLOCK;"
echo "sport_club_app password set"

if [ "${DEV_SEED:-0}" = "1" ]; then
    for script in "$dir"/dev/*.sql; do
        echo "applying dev/$(basename "$script")"
        run < "$script"
    done
fi
