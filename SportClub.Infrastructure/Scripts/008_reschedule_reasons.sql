-- Feature: Reschedule (docs/API.md §5). A moved booking is cancelled with cancel_reason
-- RESCHEDULED, and money back because the new time costs less is a refund with reason RESCHEDULE.
-- MySQL can't change a CHECK in place: each is dropped and added again, only while it still lacks
-- the new value, so the script is safe to run again.

USE sportclub_db;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.CHECK_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = 'sportclub_db' AND CONSTRAINT_NAME = 'ck_bookings_cancel_reason'
      AND CHECK_CLAUSE LIKE '%RESCHEDULED%');
SET @ddl = IF(@missing,
    'ALTER TABLE bookings DROP CHECK ck_bookings_cancel_reason, ADD CONSTRAINT ck_bookings_cancel_reason CHECK (cancel_reason IS NULL OR cancel_reason IN (''CUSTOMER_REQUEST'', ''WEATHER'', ''FIELD_UNAVAILABLE'', ''ADMIN'', ''RESCHEDULED''))',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.CHECK_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = 'sportclub_db' AND CONSTRAINT_NAME = 'ck_refunds_reason'
      AND CHECK_CLAUSE LIKE '%RESCHEDULE%');
SET @ddl = IF(@missing,
    'ALTER TABLE refunds DROP CHECK ck_refunds_reason, ADD CONSTRAINT ck_refunds_reason CHECK (reason IN (''CANCELLATION'', ''WEATHER'', ''LATE_PAYMENT'', ''ADMIN'', ''RESCHEDULE''))',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;
