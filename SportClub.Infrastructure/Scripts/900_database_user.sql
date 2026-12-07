-- The database user the API connects as (sport_club_app).
-- It reads and writes rows of sportclub_db only: no DDL, no other database. The scripts run as
-- root. The password is not in any script: run_all.sh sets it from APP_DB_PASSWORD and unlocks
-- the account, so a database built from the scripts alone has no user anyone can sign in as.
--
-- MySQL privileges only add up (there is no REVOKE of one table from a database-wide grant), so
-- SELECT and INSERT are given on the database and UPDATE / DELETE table by table: audit_logs is
-- left out, which keeps the log append-only. A NEW TABLE MUST BE ADDED TO THE LIST BELOW.

CREATE USER IF NOT EXISTS 'sport_club_app'@'%' ACCOUNT LOCK;

GRANT SELECT, INSERT ON sportclub_db.* TO 'sport_club_app'@'%';

GRANT UPDATE, DELETE ON sportclub_db.users TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.user_roles TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.user_venues TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.refresh_tokens TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.venues TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.fields TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.field_opening_hours TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.holidays TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.price_rules TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.cancellation_policies TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.slots TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.slot_units TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.bookings TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.booking_price_lines TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.payments TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.payment_webhook_events TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.refunds TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.notifications TO 'sport_club_app'@'%';
GRANT UPDATE, DELETE ON sportclub_db.idempotency_keys TO 'sport_club_app'@'%';
