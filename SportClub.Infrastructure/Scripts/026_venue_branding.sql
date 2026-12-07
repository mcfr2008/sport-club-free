-- Feature: a venue's logo and colour for the public web (docs/SPEC.md A52). The logo is a file in
-- the upload folder as a team's (020); the colour is #RRGGBB, null = the web's own green. MySQL has
-- no ADD COLUMN IF NOT EXISTS: each change runs only while information_schema doesn't have it, so
-- the script is safe to run again.

USE sportclub_db;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'venues' AND COLUMN_NAME = 'logo_file');
SET @ddl = IF(@missing,
    'ALTER TABLE venues ADD COLUMN logo_file VARCHAR(100) NULL COMMENT ''Logo file in the upload folder | ไฟล์โลโก้ในโฟลเดอร์ upload'' AFTER customer_pay_at_venue_limit',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'venues' AND COLUMN_NAME = 'brand_color');
SET @ddl = IF(@missing,
    'ALTER TABLE venues
        ADD COLUMN brand_color CHAR(7) NULL COMMENT ''Primary colour of the public web, #RRGGBB; null = the default green | สีหลักของเว็บสาธารณะ #RRGGBB ว่าง = สีเขียวตั้งต้น'' AFTER logo_file,
        ADD CONSTRAINT ck_venues_brand_color CHECK (brand_color IS NULL OR REGEXP_LIKE(brand_color, ''^#[0-9A-F]{6}$'', ''c''))',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;
