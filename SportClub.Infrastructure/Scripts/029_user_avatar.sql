-- Feature: one's own avatar (docs/SPEC.md A60): the seed of a DiceBear Adventurer Neutral picture,
-- drawn by the webs; null = drawn from the user's id. MySQL has no ADD COLUMN IF NOT EXISTS: the
-- change runs only while information_schema doesn't have it, so the script is safe to run again.

USE sportclub_db;

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.COLUMNS
    WHERE TABLE_SCHEMA = 'sportclub_db' AND TABLE_NAME = 'users' AND COLUMN_NAME = 'avatar_seed');
SET @ddl = IF(@missing,
    'ALTER TABLE users ADD COLUMN avatar_seed VARCHAR(50) NULL COMMENT ''Seed of the DiceBear avatar the user picked; null = from the id | ค่าตั้งต้นของรูป avatar (DiceBear) ที่ผู้ใช้เลือก ว่าง = สร้างจากรหัสผู้ใช้'' AFTER display_name',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;
