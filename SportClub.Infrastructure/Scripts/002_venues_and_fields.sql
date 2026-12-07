-- Venue, fields, opening hours, prices and cancellation policy.

USE sportclub_db;

CREATE TABLE IF NOT EXISTS venues (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    code VARCHAR(20) NOT NULL COMMENT 'Business code, upper-case | รหัส ตัวพิมพ์ใหญ่',
    name VARCHAR(150) NOT NULL COMMENT 'Name | ชื่อ',
    address VARCHAR(500) NULL COMMENT 'Address | ที่อยู่',
    phone VARCHAR(20) NULL COMMENT 'Phone | เบอร์โทร',
    time_zone VARCHAR(50) NOT NULL DEFAULT 'Asia/Bangkok' COMMENT 'IANA time zone of opening hours and prices | เขตเวลาของเวลาเปิดและราคา',
    min_booking_minutes INT NOT NULL DEFAULT 60 COMMENT 'Shortest booking | จองสั้นสุด (นาที)',
    max_advance_days INT NOT NULL DEFAULT 30 COMMENT 'How many days ahead one can book | จองล่วงหน้าได้กี่วัน',
    customer_pay_at_venue_limit INT NOT NULL DEFAULT 1 COMMENT 'Customer bookings still to come which may pay at the venue',
    is_active TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Active flag | สถานะเปิดใช้งาน',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match | เวอร์ชันของแถว ใช้กับ If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_venues_code (code),
    CONSTRAINT ck_venues_min_booking_minutes CHECK (min_booking_minutes >= 30 AND min_booking_minutes % 30 = 0),
    CONSTRAINT ck_venues_pay_at_venue_limit CHECK (customer_pay_at_venue_limit BETWEEN 0 AND 20)
) ENGINE = InnoDB COMMENT = 'Venues | สถานที่ (สนามฟุตบอล)';

CREATE TABLE IF NOT EXISTS fields (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    venue_id CHAR(36) NOT NULL COMMENT 'Venue | สถานที่',
    parent_field_id CHAR(36) NULL COMMENT 'The field this one is part of (an 11-a-side split in two) | สนามแม่ที่สนามนี้เป็นส่วนหนึ่ง',
    code VARCHAR(20) NOT NULL COMMENT 'Code, unique within the venue | รหัส ไม่ซ้ำภายในสถานที่',
    name VARCHAR(100) NOT NULL COMMENT 'Name | ชื่อ',
    field_type VARCHAR(30) NOT NULL COMMENT 'Players a side | ประเภทสนาม (กี่คน)',
    surface VARCHAR(30) NOT NULL COMMENT 'Surface | พื้นผิว',
    is_indoor TINYINT(1) NOT NULL DEFAULT 0 COMMENT 'Indoor | ในร่ม',
    sort_order INT NOT NULL DEFAULT 0 COMMENT 'Order in lists | ลำดับในรายการ',
    is_active TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Active flag | สถานะเปิดใช้งาน',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match | เวอร์ชันของแถว ใช้กับ If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    UNIQUE KEY ux_fields_venue_id_code (venue_id, code),
    KEY ix_fields_parent_field_id (parent_field_id),
    CONSTRAINT fk_fields_venue FOREIGN KEY (venue_id) REFERENCES venues (id),
    CONSTRAINT fk_fields_parent FOREIGN KEY (parent_field_id) REFERENCES fields (id),
    CONSTRAINT ck_fields_field_type CHECK (field_type IN ('FIVE_A_SIDE', 'SEVEN_A_SIDE', 'ELEVEN_A_SIDE')),
    CONSTRAINT ck_fields_surface CHECK (surface IN ('ARTIFICIAL_TURF', 'NATURAL_GRASS', 'FUTSAL_COURT'))
) ENGINE = InnoDB COMMENT = 'Fields; a field can be split into child fields | สนาม แบ่งเป็นสนามลูกได้';

CREATE TABLE IF NOT EXISTS field_opening_hours (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    field_id CHAR(36) NOT NULL COMMENT 'Field | สนาม',
    day_of_week TINYINT NOT NULL COMMENT '0 = Sunday ... 6 = Saturday | 0 = อาทิตย์ ... 6 = เสาร์',
    open_time TIME NOT NULL COMMENT 'Opens at, local time | เวลาเปิด (เวลาท้องถิ่น)',
    close_time TIME NOT NULL COMMENT 'Closes at, local time; 00:00 = midnight | เวลาปิด (เวลาท้องถิ่น) 00:00 = เที่ยงคืน',
    is_closed TINYINT(1) NOT NULL DEFAULT 0 COMMENT 'Closed all day | ปิดทั้งวัน',
    PRIMARY KEY (id),
    UNIQUE KEY ux_field_opening_hours_field_id_day (field_id, day_of_week),
    CONSTRAINT fk_field_opening_hours_field FOREIGN KEY (field_id) REFERENCES fields (id),
    CONSTRAINT ck_field_opening_hours_day CHECK (day_of_week BETWEEN 0 AND 6)
) ENGINE = InnoDB COMMENT = 'Opening hours of a field per day of the week | เวลาเปิดปิดของสนามแต่ละวัน';

CREATE TABLE IF NOT EXISTS holidays (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    venue_id CHAR(36) NOT NULL COMMENT 'Venue | สถานที่',
    holiday_date DATE NOT NULL COMMENT 'Date (local) | วันที่ (เวลาท้องถิ่น)',
    name VARCHAR(100) NOT NULL COMMENT 'Name | ชื่อวันหยุด',
    PRIMARY KEY (id),
    UNIQUE KEY ux_holidays_venue_id_date (venue_id, holiday_date),
    CONSTRAINT fk_holidays_venue FOREIGN KEY (venue_id) REFERENCES venues (id)
) ENGINE = InnoDB COMMENT = 'Holidays, priced as HOLIDAY | วันหยุดที่ใช้ราคาวันหยุด';

CREATE TABLE IF NOT EXISTS price_rules (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    field_id CHAR(36) NOT NULL COMMENT 'Field | สนาม',
    name VARCHAR(100) NOT NULL COMMENT 'Name, e.g. weekday prime time | ชื่อ เช่น Prime time วันธรรมดา',
    day_type VARCHAR(30) NOT NULL COMMENT 'Kind of day | ประเภทวัน',
    start_time TIME NOT NULL COMMENT 'From, local time | ตั้งแต่ (เวลาท้องถิ่น)',
    end_time TIME NOT NULL COMMENT 'Until, local time; 00:00 = midnight | ถึง (เวลาท้องถิ่น) 00:00 = เที่ยงคืน',
    price_per_hour DECIMAL(10,2) NOT NULL COMMENT 'Baht an hour | ราคาต่อชั่วโมง (บาท)',
    priority INT NOT NULL DEFAULT 0 COMMENT 'Higher wins where rules overlap | ช่วงที่ทับกันใช้ค่าที่สูงกว่า',
    effective_from DATE NOT NULL COMMENT 'Valid from (local date) | ใช้ตั้งแต่วันที่',
    effective_to DATE NULL COMMENT 'Valid until; empty = no end | ใช้ถึงวันที่ ว่าง = ไม่มีกำหนด',
    is_active TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'Active flag | สถานะเปิดใช้งาน',
    version INT UNSIGNED NOT NULL DEFAULT 0 COMMENT 'Row version for If-Match | เวอร์ชันของแถว ใช้กับ If-Match',
    created_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Created at (UTC) | วันเวลาที่สร้าง (UTC)',
    updated_at DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6) COMMENT 'Last updated at (UTC) | วันเวลาที่แก้ไขล่าสุด (UTC)',
    PRIMARY KEY (id),
    KEY ix_price_rules_field_id (field_id),
    CONSTRAINT fk_price_rules_field FOREIGN KEY (field_id) REFERENCES fields (id),
    CONSTRAINT ck_price_rules_day_type CHECK (day_type IN ('WEEKDAY', 'WEEKEND', 'HOLIDAY')),
    CONSTRAINT ck_price_rules_price CHECK (price_per_hour >= 0)
) ENGINE = InnoDB COMMENT = 'Prices by kind of day and time | ราคาตามประเภทวันและช่วงเวลา';

CREATE TABLE IF NOT EXISTS cancellation_policies (
    id CHAR(36) NOT NULL COMMENT 'Primary key (uuid v7) | รหัสอ้างอิงหลัก (uuid v7)',
    venue_id CHAR(36) NOT NULL COMMENT 'Venue | สถานที่',
    min_hours_before INT NOT NULL COMMENT 'Applies when at least this many hours are left before the start | ใช้เมื่อเหลือเวลาก่อนเริ่มอย่างน้อยกี่ชั่วโมง',
    refund_percent DECIMAL(5,2) NOT NULL COMMENT 'Percent of the paid amount refunded | ร้อยละของเงินที่คืน',
    allow_reschedule TINYINT(1) NOT NULL DEFAULT 1 COMMENT 'May move to another time instead | เลื่อนเวลาได้',
    PRIMARY KEY (id),
    UNIQUE KEY ux_cancellation_policies_venue_id_hours (venue_id, min_hours_before),
    CONSTRAINT fk_cancellation_policies_venue FOREIGN KEY (venue_id) REFERENCES venues (id),
    CONSTRAINT ck_cancellation_policies_hours CHECK (min_hours_before >= 0),
    CONSTRAINT ck_cancellation_policies_percent CHECK (refund_percent BETWEEN 0 AND 100)
) ENGINE = InnoDB COMMENT = 'Refund by how early a booking is cancelled | เงินคืนตามเวลาที่ยกเลิกล่วงหน้า';
