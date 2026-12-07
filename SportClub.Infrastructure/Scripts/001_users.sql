-- Feature: Accounts, roles and sign-in (docs/ERD.md §3.1, docs/API.md §2)
-- Sport Club signs its own users in: the password hash and refresh tokens live here.

USE sportclub_db;

CREATE TABLE IF NOT EXISTS users (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    username VARCHAR(50) NOT NULL COMMENT 'Sign-in name, lower-case | ชื่อผู้ใช้สำหรับเข้าสู่ระบบ ตัวพิมพ์เล็ก',
    phone VARCHAR(20) NULL COMMENT 'Phone in E.164 (+66...); personal data | เบอร์โทรรูปแบบ E.164 (ข้อมูลส่วนบุคคล)',
    email VARCHAR(255) NULL COMMENT 'Email; personal data | อีเมล (ข้อมูลส่วนบุคคล)',
    display_name VARCHAR(100) NOT NULL COMMENT 'Name shown to staff and on bookings | ชื่อที่แสดง',
    password_hash VARCHAR(255) NOT NULL COMMENT 'ASP.NET Core PasswordHasher (PBKDF2) hash | ค่า hash ของรหัสผ่าน',
    is_active TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Active flag; an inactive user cannot sign in | สถานะเปิดใช้งาน ถ้าปิดจะเข้าสู่ระบบไม่ได้',
    failed_login_count INT NOT NULL DEFAULT 0 COMMENT 'Wrong passwords in a row | จำนวนครั้งที่ใส่รหัสผ่านผิดติดกัน',
    locked_until DATETIME(6) NULL COMMENT 'Sign-in locked until (UTC) | ล็อกการเข้าสู่ระบบจนถึง (UTC)',
    last_login_at DATETIME(6) NULL COMMENT 'Last sign-in (UTC) | เข้าสู่ระบบล่าสุด (UTC)',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match | เวอร์ชันของแถว ใช้กับ If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_users_username (username),
    UNIQUE KEY ux_users_phone (phone),
    UNIQUE KEY ux_users_email (email)
) ENGINE = InnoDB COMMENT = 'Users | ผู้ใช้';

CREATE TABLE IF NOT EXISTS user_roles (
    user_id CHAR(36) NOT NULL COMMENT 'User | ผู้ใช้',
    role VARCHAR(30) NOT NULL COMMENT 'Role | บทบาท',
    granted_by CHAR(36) NULL COMMENT 'Admin who gave the role; empty for sign-up | ผู้ดูแลที่ให้บทบาท ว่างถ้าได้จากการสมัคร',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Given at (UTC) | วันเวลาที่ได้บทบาท (UTC)',
    PRIMARY KEY (user_id, role),
    KEY ix_user_roles_granted_by (granted_by),
    CONSTRAINT fk_user_roles_user FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT fk_user_roles_granted_by FOREIGN KEY (granted_by) REFERENCES users (id),
    CONSTRAINT ck_user_roles_role CHECK (role IN ('CUSTOMER', 'STAFF', 'ADMIN'))
) ENGINE = InnoDB COMMENT = 'Roles of users | บทบาทของผู้ใช้';

CREATE TABLE IF NOT EXISTS refresh_tokens (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    user_id CHAR(36) NOT NULL COMMENT 'User | ผู้ใช้',
    token_hash CHAR(64) NOT NULL COMMENT 'SHA-256 of the token (the token itself is never stored) | SHA-256 ของ token (ไม่เก็บ token จริง)',
    expires_at DATETIME(6) NOT NULL COMMENT 'Expires at (UTC) | หมดอายุ (UTC)',
    revoked_at DATETIME(6) NULL COMMENT 'Revoked at (UTC): used, signed out or reused | ยกเลิกเมื่อ (UTC)',
    replaced_by_id CHAR(36) NULL COMMENT 'The token it was exchanged for | token ใหม่ที่แลกไป',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_refresh_tokens_token_hash (token_hash),
    KEY ix_refresh_tokens_user_id (user_id),
    KEY ix_refresh_tokens_replaced_by_id (replaced_by_id),
    CONSTRAINT fk_refresh_tokens_user FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT fk_refresh_tokens_replaced_by FOREIGN KEY (replaced_by_id) REFERENCES refresh_tokens (id)
) ENGINE = InnoDB COMMENT = 'Refresh tokens (rotated on every use) | refresh token (เปลี่ยนใหม่ทุกครั้งที่ใช้)';
