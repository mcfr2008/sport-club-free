-- Feature: the back office's own logo (docs/SPEC.md A54), a file in the upload folder as the
-- venue's public logo (026); null = the venue's logo, then the ball. MySQL has no ADD COLUMN IF NOT
-- EXISTS: the change runs only while information_schema doesn't have it, so the script is safe to
-- run again.

USE sportclub_db;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'venues' AND COLUMN_NAME = 'admin_logo_file');
SET @ddl = IF(@missing,
    'ALTER TABLE venues ADD COLUMN admin_logo_file VARCHAR(100) NULL COMMENT ''Back office logo file in the upload folder; null = the venue logo | ไฟล์โลโก้ของหลังบ้านในโฟลเดอร์ upload ว่าง = ใช้โลโก้ของสนาม'' AFTER logo_file',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;
