-- Feature: branches (docs/MULTI_VENUE.md): staff and admins work at the
-- venues given to them; the OWNER role works at every one and gives them out. Safe to run again:
-- the table IF NOT EXISTS, the CHECK only while it lacks OWNER, and the move below only while no
-- OWNER exists yet (once, on a database from before branches).

USE sportclub_db;

DELETE FROM user_roles WHERE role NOT IN ('CUSTOMER', 'STAFF', 'ADMIN', 'OWNER');

SET @missing = (SELECT COUNT(*) = 0 FROM information_schema.CHECK_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = 'sportclub_db' AND CONSTRAINT_NAME = 'ck_user_roles_role'
      AND CHECK_CLAUSE LIKE '%OWNER%' AND CHECK_CLAUSE NOT LIKE '%TEAM_CAPTAIN%');
SET @ddl = IF(@missing,
    'ALTER TABLE user_roles DROP CHECK ck_user_roles_role, ADD CONSTRAINT ck_user_roles_role CHECK (role IN (''CUSTOMER'', ''STAFF'', ''ADMIN'', ''OWNER''))',
    'DO 0');
PREPARE statement FROM @ddl;
EXECUTE statement;
DEALLOCATE PREPARE statement;

CREATE TABLE IF NOT EXISTS user_venues (
    user_id CHAR(36) NOT NULL COMMENT 'Staff member or admin | พนักงานหรือผู้ดูแล',
    venue_id CHAR(36) NOT NULL COMMENT 'Venue they work at | สาขาที่ทำงาน',
    granted_by CHAR(36) NULL COMMENT 'Who gave it; null = the move to branches | ผู้กำหนด ว่าง = ตอนย้ายมาใช้หลายสาขา',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Given at (UTC) | กำหนดเมื่อ',
    PRIMARY KEY (user_id, venue_id),
    KEY ix_user_venues_venue_id (venue_id),
    KEY ix_user_venues_granted_by (granted_by),
    CONSTRAINT fk_user_venues_user FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT fk_user_venues_venue FOREIGN KEY (venue_id) REFERENCES venues (id),
    CONSTRAINT fk_user_venues_granted_by FOREIGN KEY (granted_by) REFERENCES users (id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_0900_ai_ci
  COMMENT = 'Venues staff and admins work at | สาขาที่พนักงานและผู้ดูแลทำงาน';

-- The move, once (no OWNER yet): everyone who worked for "the venue" keeps every venue there is,
-- and every admin becomes an owner, as they could already do everything everywhere. A new
-- database has no users here: the first admin gets OWNER from AdminBootstrapper.
SET @moving = (SELECT COUNT(*) = 0 FROM user_roles WHERE role = 'OWNER');
INSERT IGNORE INTO user_venues (user_id, venue_id)
    SELECT DISTINCT r.user_id, v.id FROM user_roles r CROSS JOIN venues v
    WHERE @moving AND r.role IN ('STAFF', 'ADMIN');
INSERT IGNORE INTO user_roles (user_id, role, created_at)
    SELECT r.user_id, 'OWNER', CURRENT_TIMESTAMP(6) FROM user_roles r WHERE @moving AND r.role = 'ADMIN';
