-- The one timetable of every field.
-- Bookings, event blocks and maintenance all take time through a slot, so they can
-- never overlap. slot_units is what makes that hold at the database: one row per 30 minutes of
-- the booked field and of every field inside it, and a primary key that refuses a second one.

USE sportclub_db;

CREATE TABLE IF NOT EXISTS slots (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    field_id CHAR(36) NOT NULL COMMENT 'Field | สนาม',
    start_at DATETIME(6) NOT NULL COMMENT 'Starts at (UTC), on :00 or :30 | เริ่ม (UTC) ที่ :00 หรือ :30',
    end_at DATETIME(6) NOT NULL COMMENT 'Ends at (UTC) | จบ (UTC)',
    usage_type VARCHAR(30) NOT NULL COMMENT 'What the time is used for | ใช้เวลานี้ทำอะไร',
    priority INT NOT NULL DEFAULT 0 COMMENT 'Shown by the conflict checker; nothing is moved by it | ลำดับความสำคัญ ใช้แสดงตอนตรวจชนกัน ไม่ย้ายการจองเอง',
    status VARCHAR(30) NOT NULL COMMENT 'ACTIVE or RELEASED | สถานะ',
    title VARCHAR(150) NULL COMMENT 'Shown in the calendar | ข้อความในปฏิทิน',
    created_by CHAR(36) NULL COMMENT 'User who took the time | ผู้สร้าง',
    released_at DATETIME(6) NULL COMMENT 'Given back at (UTC) | ปล่อยคืนเมื่อ (UTC)',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match | เวอร์ชันของแถว ใช้กับ If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    KEY ix_slots_field_id_start_at (field_id, start_at),
    KEY ix_slots_created_by (created_by),
    CONSTRAINT fk_slots_field FOREIGN KEY (field_id) REFERENCES fields (id),
    CONSTRAINT fk_slots_created_by FOREIGN KEY (created_by) REFERENCES users (id),
    CONSTRAINT ck_slots_time CHECK (end_at > start_at),
    CONSTRAINT ck_slots_usage_type CHECK (usage_type IN ('BOOKING', 'EVENT_BLOCK', 'MAINTENANCE')),
    CONSTRAINT ck_slots_status CHECK (status IN ('ACTIVE', 'RELEASED'))
) ENGINE = InnoDB COMMENT = 'Time taken on a field | ช่วงเวลาที่ใช้สนาม';

CREATE TABLE IF NOT EXISTS slot_units (
    field_id CHAR(36) NOT NULL COMMENT 'Field (the booked one or one inside it) | สนาม (ที่จอง หรือสนามลูกของมัน)',
    unit_start DATETIME(6) NOT NULL COMMENT 'Start of a 30-minute unit (UTC) | เริ่มของหน่วย 30 นาที (UTC)',
    slot_id CHAR(36) NOT NULL COMMENT 'Slot holding the unit | slot ที่ใช้หน่วยนี้',
    PRIMARY KEY (field_id, unit_start),
    KEY ix_slot_units_slot_id (slot_id),
    CONSTRAINT fk_slot_units_field FOREIGN KEY (field_id) REFERENCES fields (id),
    CONSTRAINT fk_slot_units_slot FOREIGN KEY (slot_id) REFERENCES slots (id) ON DELETE CASCADE
) ENGINE = InnoDB COMMENT = '30-minute units in use; the primary key prevents double booking | หน่วยเวลา 30 นาทีที่ถูกใช้ primary key กันจองซ้ำ';
