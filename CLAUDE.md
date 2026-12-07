# แนวทางการพัฒนา Sport Club Free

- ทำงานตามขอบเขตใน `docs/SPEC.md`; อย่านำโมดูลการแข่งขัน, academy, promotions, recurring booking, waitlist, online/split payments หรือเอกสารภาษีกลับเข้ามาโดยไม่ได้เปลี่ยนข้อกำหนด
- ชั้น API: Controllers → Interfaces/Services → `SportClubDbContext`; ส่ง DTO ไม่ส่ง entity
- กฎที่ทดสอบได้โดยไม่ใช้ฐานข้อมูลอยู่ใน `SportClub.Domain` และมี unit tests ใน `SportClub.Tests`
- ใช้ SQL scripts ใน `SportClub.Infrastructure/Scripts/`; ทุก script ต้องรันซ้ำได้ และสิทธิ์ตารางต้องตรงกับ `900_database_user.sql`
- ใช้เวลา UTC ใน API/DB; ตารางเปิดสนามและราคาใช้เวลาท้องถิ่นของสาขา
- ทุกการเขียนที่ retry ได้ใช้ idempotency ตามความเหมาะสม; ใช้ `If-Match`/ETag กับข้อมูล versioned
- รักษา `slot_units` และ transaction/unique constraints ที่ป้องกันการจองซ้ำ ห้ามแก้เพื่อให้การจองผ่านโดยข้าม conflict check
- ทุก endpoint ต้องมี authorization; ใช้ `[AllowAnonymous]` เฉพาะ endpoint สาธารณะ และตรวจสาขาด้วย `VenueAccess`
- เพิ่ม error codes ใน `SportClub.Api/Exceptions/Errors.cs` และปรับ catalog/docs ให้ตรงกัน
- UI เป็น Razor markup, JavaScript modules และ locale ไทย/อังกฤษ
- ทดสอบด้วย `dotnet test SportClub.sln`, build solution และ `node tools/check-texts.mjs` ในแต่ละเว็บเมื่อเกี่ยวข้อง

พอร์ตสำหรับ Docker Compose ในเครื่อง: API 18080, Web 18081, Admin 18082, MySQL 3308
