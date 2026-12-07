#!/bin/sh
# Backs up Sport Club on a server (docs/DEPLOY.md): the database (mysqldump) and the files people
# uploaded (the volume "uploads"), into backups/ beside this repository; keeps KEEP_DAYS days.
#   sh deploy/backup.sh               # by hand, from the repository's folder
#   crontab: 30 3 * * * cd /opt/sport-club && sh deploy/backup.sh >> backups/backup.log 2>&1
# Copy backups/ off the server too (another machine or cloud storage): a backup on the same disk
# goes with the disk.
set -eu

cd "$(dirname "$0")/.."
KEEP_DAYS="${KEEP_DAYS:-14}"
STAMP="$(date -u +%Y%m%d-%H%M%S)"
mkdir -p backups

# One consistent snapshot without locking the tables (InnoDB).
docker compose exec -T db sh -c \
  'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysqldump -uroot --single-transaction --set-gtid-purged=OFF --databases sportclub_db' \
  | gzip > "backups/db-$STAMP.sql.gz.part"
mv "backups/db-$STAMP.sql.gz.part" "backups/db-$STAMP.sql.gz"

docker run --rm -v sport-club_uploads:/uploads:ro alpine:3.22 tar czf - -C /uploads . > "backups/uploads-$STAMP.tar.gz.part"
mv "backups/uploads-$STAMP.tar.gz.part" "backups/uploads-$STAMP.tar.gz"

find backups -name 'db-*.sql.gz' -mtime +"$KEEP_DAYS" -delete
find backups -name 'uploads-*.tar.gz' -mtime +"$KEEP_DAYS" -delete
echo "$(date -u +%FT%TZ) backed up db-$STAMP.sql.gz and uploads-$STAMP.tar.gz"
