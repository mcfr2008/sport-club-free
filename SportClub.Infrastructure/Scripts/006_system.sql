-- Feature: Notification outbox, safe retries and the audit log (docs/ERD.md §3.5)

USE sportclub_db;

CREATE TABLE IF NOT EXISTS notifications (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    user_id CHAR(36) NOT NULL COMMENT 'Recipient | ผู้รับ',
    channel VARCHAR(30) NOT NULL COMMENT 'Channel | ช่องทาง',
    template VARCHAR(50) NOT NULL COMMENT 'Message template, e.g. BOOKING_REMINDER | แม่แบบข้อความ',
    payload JSON NOT NULL COMMENT 'Values for the template | ค่าที่เติมในแม่แบบ',
    scheduled_at DATETIME(6) NOT NULL COMMENT 'Send at (UTC) | ส่งเมื่อ (UTC)',
    status VARCHAR(30) NOT NULL DEFAULT 'PENDING' COMMENT 'Status | สถานะ',
    attempts INT NOT NULL DEFAULT 0 COMMENT 'Times tried | จำนวนครั้งที่พยายามส่ง',
    sent_at DATETIME(6) NULL COMMENT 'Sent at (UTC) | ส่งแล้วเมื่อ (UTC)',
    dedupe_key VARCHAR(100) NOT NULL COMMENT 'One message per key, e.g. reminder:<booking id> | กันส่งซ้ำ',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_notifications_dedupe_key (dedupe_key),
    KEY ix_notifications_user_id (user_id),
    KEY ix_notifications_status_scheduled_at (status, scheduled_at),
    CONSTRAINT fk_notifications_user FOREIGN KEY (user_id) REFERENCES users (id),
    CONSTRAINT ck_notifications_channel CHECK (channel IN ('LINE', 'SMS', 'EMAIL', 'PUSH')),
    CONSTRAINT ck_notifications_status CHECK (status IN ('PENDING', 'SENT', 'FAILED', 'CANCELLED'))
) ENGINE = InnoDB COMMENT = 'Messages waiting to be sent (outbox) | ข้อความที่รอส่ง';

CREATE TABLE IF NOT EXISTS idempotency_keys (
    user_id CHAR(36) NOT NULL COMMENT 'Caller | ผู้เรียก',
    idem_key VARCHAR(100) NOT NULL COMMENT 'Idempotency-Key header | ค่า header Idempotency-Key',
    request_hash CHAR(64) NOT NULL COMMENT 'SHA-256 of method, path and body | SHA-256 ของคำขอ',
    response_status INT NULL COMMENT 'Status of the first answer | HTTP status ของคำตอบแรก',
    response_body MEDIUMTEXT NULL COMMENT 'Body of the first answer | เนื้อหาของคำตอบแรก',
    expires_at DATETIME(6) NOT NULL COMMENT 'Kept until (UTC) | เก็บถึง (UTC)',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    PRIMARY KEY (user_id, idem_key),
    KEY ix_idempotency_keys_expires_at (expires_at)
) ENGINE = InnoDB COMMENT = 'Answers kept for repeated requests | คำตอบที่เก็บไว้ตอบคำขอซ้ำ';

CREATE TABLE IF NOT EXISTS audit_logs (
    id BIGINT NOT NULL AUTO_INCREMENT COMMENT 'Primary key | รหัสอ้างอิงหลัก',
    occurred_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'When (UTC) | เวลาที่เกิด (UTC)',
    user_id CHAR(36) NULL COMMENT 'Who; empty for the system (jobs, callbacks) | ผู้ทำ ว่างถ้าเป็นระบบ',
    action VARCHAR(30) NOT NULL COMMENT 'What was done | การกระทำ',
    entity_type VARCHAR(50) NOT NULL COMMENT 'Kind of record | ชนิดข้อมูล',
    entity_id CHAR(36) NOT NULL COMMENT 'Record | รหัสข้อมูล',
    changes JSON NULL COMMENT 'field: [old, new]; personal data written as *** | ค่าก่อนและหลัง ข้อมูลส่วนบุคคลเขียนเป็น ***',
    reason VARCHAR(500) NULL COMMENT 'Why (required for prices and results) | เหตุผล',
    trace_id VARCHAR(64) NULL COMMENT 'Request trace id | รหัสติดตามคำขอ',
    PRIMARY KEY (id),
    KEY ix_audit_logs_entity (entity_type, entity_id),
    KEY ix_audit_logs_occurred_at (occurred_at),
    KEY ix_audit_logs_user_id (user_id),
    CONSTRAINT ck_audit_logs_action CHECK (action IN ('CREATED', 'UPDATED', 'DELETED', 'STATUS_CHANGED'))
) ENGINE = InnoDB COMMENT = 'Who changed what; the app user may only add rows | บันทึกการแก้ไข แอปเพิ่มได้อย่างเดียว';
