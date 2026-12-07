# โครงสร้างข้อมูล

ฐานข้อมูล MySQL 8.4 ชื่อ `sportclub_db`; SQL scripts เป็นแหล่ง schema หลักและ EF Core ใช้ `SportClubDbContext` สำหรับการอ่าน/เขียน

## ตารางหลัก

- ผู้ใช้และสิทธิ์: `users`, `user_roles`, `user_venues`, `refresh_tokens`
- สาขาและการตั้งค่า: `venues`, `fields`, `field_opening_hours`, `holidays`, `price_rules`, `cancellation_policies`
- ตารางเวลา: `slots`, `slot_units`
- การจอง: `bookings`, `booking_price_lines`
- การเงิน: `payments`, `refunds`
- ความปลอดภัย/งานระบบ: `audit_logs`, `idempotency_keys`, `notifications`

## การจองซ้ำ

หนึ่ง booking อ้างถึง slot และสร้างแถว `slot_units` สำหรับทุกหน่วยครึ่งชั่วโมงที่ใช้ Primary key `(field_id, unit_start)` ทำให้ MySQL ปฏิเสธคำขอพร้อมกันที่พยายามใช้สนามและเวลาเดียวกัน การจองสนามแม่ล็อกหน่วยของสนามย่อยด้วย จึงกันการทับซ้อนทั้งสองทิศทาง

## เงิน

การรับเงินสดบันทึกเป็น `payments`; การคืนเงินเชื่อมกับ payment ผ่าน `refunds`. ยอดจ่ายของ booking ปรับใน transaction เดียวกับรายการเงิน การเปลี่ยนสถานะสำคัญบันทึกใน audit log

## ข้อมูลผู้ใช้

`user_roles` เก็บเฉพาะ `CUSTOMER`, `STAFF`, `ADMIN`, `OWNER`. `user_venues` จำกัดสาขาที่พนักงานทำงาน; OWNER ไม่ต้องมีรายการสาขาเพราะเข้าถึงทุกสาขาได้

## ข้อกำหนดร่วม

- UUID v7 เป็น `CHAR(36)` และสร้างในแอป
- วันเวลาเก็บ UTC ใน `DATETIME(6)`; เวลาเปิดสนามเก็บเป็น local `TIME`
- Enum ใช้ชื่อ SNAKE_CASE และตรวจด้วย SQL `CHECK`
- API database user ไม่มี DDL; `audit_logs` เป็น append-only
