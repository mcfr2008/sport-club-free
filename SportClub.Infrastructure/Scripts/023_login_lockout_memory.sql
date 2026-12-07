-- Feature: The login lockout counts per account and address in the API's memory (docs/SPEC.md A47),
-- so the columns of the old lock of a whole account go. MySQL has no DROP COLUMN IF EXISTS: each is
-- dropped only while information_schema still has it, so the script is safe to run again.

USE sportclub_db;

SET @exists = (SELECT COUNT(*) > 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'failed_login_count');
SET @ddl = IF(@exists, 'ALTER TABLE users DROP COLUMN failed_login_count', 'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;

SET @exists = (SELECT COUNT(*) > 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'locked_until');
SET @ddl = IF(@exists, 'ALTER TABLE users DROP COLUMN locked_until', 'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;
