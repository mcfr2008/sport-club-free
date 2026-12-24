#!/bin/sh
# Backs up Sport Club on a server (docs/DEPLOY.md): the database (mysqldump) and the files people
# uploaded (the volume "uploads"), into backups/ beside this repository; keeps KEEP_DAYS days.
#   sh deploy/backup.sh               # by hand, from the repository's folder
#   crontab: 30 3 * * * cd /opt/sport-club && sh deploy/backup.sh >> backups/backup.log 2>&1
# A backup on the same disk goes with the disk, so on a server set in .env (docs/DEPLOY.md):
#   BACKUP_REMOTE    an rclone remote of type crypt, e.g. sport-club-crypt: : both files are copied there,
#                    encrypted (they hold customers' names and phones); any other type is refused
#   BACKUP_PING_URL  opened after everything worked; the service behind it warns when a day is missing
set -eu

cd "$(dirname "$0")/.."
KEEP_DAYS="${KEEP_DAYS:-14}"
STAMP="$(date -u +%Y%m%d-%H%M%S)"
mkdir -p backups

# From the environment, or else from .env (read, not run: a password there may hold any character).
setting() { printenv "$1" || { [ ! -f .env ] || sed -n "s/^$1=//p" .env | tail -n 1; }; }
BACKUP_REMOTE="$(setting BACKUP_REMOTE)"
BACKUP_PING_URL="$(setting BACKUP_PING_URL)"
PROJECT="$(setting COMPOSE_PROJECT_NAME)"
PROJECT="${PROJECT:-sport-club-free}"

# One consistent snapshot without locking the tables (InnoDB).
docker compose exec -T db sh -c \
  'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysqldump -uroot --single-transaction --set-gtid-purged=OFF --databases sportclub_db' \
  | gzip > "backups/db-$STAMP.sql.gz.part"
# mysqldump failing doesn't stop a pipe: only a whole dump ends with this line.
if ! gunzip -c "backups/db-$STAMP.sql.gz.part" | tail -n 1 | grep -q 'Dump completed'; then
  rm -f "backups/db-$STAMP.sql.gz.part"
  echo "$(date -u +%FT%TZ) FAILED: the database dump is not complete" >&2
  exit 1
fi
mv "backups/db-$STAMP.sql.gz.part" "backups/db-$STAMP.sql.gz"

# docker run would make a missing volume, and "back up" nothing.
docker volume inspect "${PROJECT}_uploads" >/dev/null
docker run --rm -v "${PROJECT}_uploads:/uploads:ro" alpine:3.22 tar czf - -C /uploads . > "backups/uploads-$STAMP.tar.gz.part"
mv "backups/uploads-$STAMP.tar.gz.part" "backups/uploads-$STAMP.tar.gz"

# Copied, never synced: files deleted here stay there (the bucket's own rules delete them).
if [ -n "$BACKUP_REMOTE" ]; then
  if ! rclone config show "${BACKUP_REMOTE%%:*}" | grep -q '^type = crypt$'; then
    echo "$(date -u +%FT%TZ) FAILED: BACKUP_REMOTE is not an encrypted (crypt) remote, nothing was copied" >&2
    exit 1
  fi
  rclone copy "backups/db-$STAMP.sql.gz" "$BACKUP_REMOTE"
  rclone copy "backups/uploads-$STAMP.tar.gz" "$BACKUP_REMOTE"
fi

find backups -name 'db-*.sql.gz' -mtime +"$KEEP_DAYS" -delete
find backups -name 'uploads-*.tar.gz' -mtime +"$KEEP_DAYS" -delete
echo "$(date -u +%FT%TZ) backed up db-$STAMP.sql.gz and uploads-$STAMP.tar.gz${BACKUP_REMOTE:+, copied to $BACKUP_REMOTE}"
[ -z "$BACKUP_PING_URL" ] || curl -fsS -m 10 --retry 3 -o /dev/null "$BACKUP_PING_URL"
