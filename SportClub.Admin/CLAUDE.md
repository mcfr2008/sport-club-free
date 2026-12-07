# SportClub.Admin

- หลังบ้านสำหรับ STAFF, ADMIN และ OWNER; การอนุญาตจริงต้องตรวจที่ API เสมอ
- หน้า Razor อยู่ใน `Views/`; page scripts อยู่ใน `wwwroot/js/pages/`; API access อยู่ใน `wwwroot/js/services/`
- ข้อความ UI อยู่ใน `Locales/en.json` และ `Locales/th.json`; ตรวจด้วย `node tools/check-texts.mjs`
- รักษาการเลือกสาขาในหลังบ้านให้สอดคล้องกับ `GET /venues` และสิทธิ์ `user_venues`
- งานหลัก: การจองวันนี้, สร้าง/แก้/ยกเลิก/เลื่อนการจอง, ปฏิทิน, เช็กอิน QR, เงินสด, ผู้ใช้, ตั้งค่าสาขา/สนาม/ราคา และรายงานรายสาขา
- เงินรับ/คืนต้องมาจาก API; ห้ามสร้างเอกสารภาษีหรือทางเลือกชำระออนไลน์ในหน้า
- ใช้ Tabler Icons และ markup ปกติ; ห้ามเพิ่ม Tabler illustration SVG
- ไม่แสดงเมนู/route สำหรับ competition, academy, recurring, membership/promotion, sponsors, waitlist หรือ branch-comparison analytics
