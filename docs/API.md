# API รุ่น Free

Base path: `/api/v1`. JSON ใช้ camelCase; enum ใช้ `SNAKE_CASE`. Swagger เปิดเฉพาะ Development. API ต้องยืนยันตัวตนเป็นค่าเริ่มต้น ยกเว้น endpoint ที่ประกาศให้เข้าถึงสาธารณะ

## Authentication และผู้ใช้

| Method | Route | สิทธิ์ | ใช้ทำอะไร |
| --- | --- | --- | --- |
| POST | `/auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout` | สาธารณะ | สมัคร/เข้าสู่ระบบ/หมุน refresh token/ออกจากระบบ |
| GET, PUT | `/auth/me` | ผู้ใช้ | ดูหรือแก้โปรไฟล์ |
| PUT | `/auth/me/password` | ผู้ใช้ | เปลี่ยนรหัสผ่าน |
| GET, POST | `/users` | ADMIN | ค้นและสร้างผู้ใช้ |
| GET, PUT | `/users/{id}`, `/users/{id}/roles`, `/users/{id}/venues` | ADMIN/OWNER ตามสิทธิ์ | จัดการผู้ใช้และสาขาที่เข้าถึง |
| PUT | `/users/{id}/password` | ADMIN/OWNER ตามสิทธิ์ | ตั้งรหัสผ่านใหม่ |
| POST, DELETE | `/users/{id}/activate`, `/users/{id}` | ADMIN/OWNER ตามสิทธิ์ | เปิด/ปิดบัญชี |
| GET, POST | `/customers` | STAFF/ADMIN | ค้นหาหรือสร้างบัญชีลูกค้าที่มาจองหน้าเคาน์เตอร์ |

ADMIN ของสาขาตั้งรหัสผ่าน เปลี่ยนบทบาท หรือเปิด/ปิดบัญชีได้เมื่อสาขาทั้งหมดของบัญชีนั้นอยู่ในสาขาที่ตนดูแล (ไม่เช่นนั้น `403 VENUE_NOT_ASSIGNED`); OWNER จัดการได้ทุกบัญชี การจัดการเหล่านี้และการสร้างบัญชีโดยพนักงานบันทึกใน audit log โดยไม่เก็บรหัสผ่านหรือข้อมูลส่วนบุคคล

## สาขา สนาม และราคา

| Method | Route | สิทธิ์ | ใช้ทำอะไร |
| --- | --- | --- | --- |
| GET | `/venues`, `/venues/{id}`, `/venues/{id}/cancellation-policies` | สาธารณะ | รายชื่อและรายละเอียดสาขา |
| POST | `/venues` | OWNER | สร้างสาขา |
| PUT | `/venues/{id}`, `/venues/{id}/logo`, `/venues/{id}/admin-logo` | ADMIN | แก้รายละเอียดและโลโก้ |
| POST | `/venues/{id}/activate`, `/venues/{id}/deactivate` | OWNER | เปิด/ปิดสาขา |
| GET | `/fields`, `/fields/{id}` | สาธารณะ | รายชื่อสนามและรายละเอียด |
| POST, PUT, DELETE | `/fields`, `/fields/{id}`, `/fields/{id}/opening-hours` | ADMIN | จัดการสนามและเวลาเปิด |
| GET, POST | `/fields/{id}/price-rules` | ADMIN | อ่านหรือเพิ่มกฎราคา |
| PUT, DELETE | `/price-rules/{id}` | ADMIN | แก้/ปิดกฎราคา |
| GET, POST, DELETE | `/venues/{id}/holidays`, `/holidays/{id}` | ADMIN | จัดการวันหยุด |

การแก้ไขข้อมูลที่มี version ต้องส่ง `If-Match` จาก `ETag` ล่าสุด

## จองและปฏิทิน

| Method | Route | สิทธิ์ | ใช้ทำอะไร |
| --- | --- | --- | --- |
| GET | `/availability`, `/fields/{id}/quote` | สาธารณะ | ดูช่วงว่างและประเมินราคา |
| POST | `/bookings` | ลูกค้า/STAFF/ADMIN | จองสนาม; ใช้ `Idempotency-Key` |
| GET | `/bookings`, `/bookings/{id}`, `/bookings/by-no/{bookingNo}` | เจ้าของรายการ/พนักงาน | ดูรายการจอง |
| GET, POST | `/bookings/{id}/cancel-preview`, `/bookings/{id}/cancel` | เจ้าของรายการ/พนักงาน | ดูผลและยกเลิก |
| GET, POST | `/bookings/{id}/reschedule-preview`, `/bookings/{id}/reschedule` | เจ้าของรายการ/พนักงาน | ประเมินและเลื่อนการจอง |
| GET | `/bookings/{id}/check-in-qr` | เจ้าของรายการ/พนักงาน | สร้าง QR สำหรับเช็กอิน |
| POST | `/check-ins` | STAFF/ADMIN | บันทึกการเช็กอินด้วยรหัสจาก QR |
| POST | `/bookings/{id}/no-show` | STAFF/ADMIN | บันทึก no-show |
| POST | `/bookings/{id}/undo-no-show` | STAFF/ADMIN | ยกเลิก no-show ที่บันทึกผิด (ใช้ `If-Match`) |
| GET | `/calendar` | STAFF/ADMIN | ปฏิทินการจองและการปิดสนาม |
| POST, DELETE | `/fields/{id}/blocks`, `/blocks/{slotId}` | ADMIN | ปิดช่วงเวลา/ยกเลิกการปิด |

## เงินสดและรายงาน

| Method | Route | สิทธิ์ | ใช้ทำอะไร |
| --- | --- | --- | --- |
| POST | `/bookings/{id}/payments/cash` | STAFF/ADMIN | บันทึกเงินสดที่รับ |
| GET | `/bookings/{id}/payments`, `/payments/{id}` | เจ้าของรายการ/พนักงาน | ดูประวัติการรับเงินและคืนเงิน |
| POST | `/payments/{id}/refunds` | ADMIN | บันทึกการคืนเงินที่อนุมัติ |
| POST | `/refunds/{id}/complete` | STAFF/ADMIN | ยืนยันว่าคืนเงินสดแล้ว (รายการคืนมี `requestedByMe`; ต้องไม่ใช่คนที่ทำรายการคืน ยกเว้น OWNER; `403 REFUND_SELF_COMPLETION`) |
| GET | `/reports/revenue`, `/reports/utilization` | ADMIN | รายรับและอัตราการใช้งานของสาขา |

ไม่มี endpoint ของ payment gateway, split payment, ใบเสร็จ หรือใบกำกับภาษีในรุ่นนี้

## Error และการป้องกันคำขอซ้ำ

ข้อผิดพลาดตอบเป็น Problem Details พร้อม `code`; catalog ที่ API ส่งคืนมีเฉพาะ common errors และกฎของฟีเจอร์ที่ยังรองรับ ดูรหัสจริงจาก `GET /error-codes`. คำสั่งสร้างที่ปลอดภัยต่อการ retry ใช้ `Idempotency-Key`; การแก้ไขข้อมูลแบบ versioned ใช้ `If-Match`.
