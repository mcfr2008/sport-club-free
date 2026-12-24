# ติดตั้งบน server

ใช้ Docker Compose และ `docker-compose.server.yml` สำหรับ production; ให้วาง reverse proxy/TLS ด้านหน้าบริการ web, admin และ API ตามค่าที่ตั้งในไฟล์ compose

## เตรียมค่า

1. ติดตั้ง Docker Engine และ Compose plugin บนเครื่อง Linux
2. ตั้ง DNS และ firewall สำหรับโดเมนเว็บ/หลังบ้าน/API และ HTTPS
3. คัดลอก `.env.example` เป็น `.env` แล้วกำหนดรหัสผ่านฐานข้อมูล, `JWT_KEY`, ชื่อผู้ใช้และรหัสผ่าน admin เริ่มต้น, origins และโดเมน
4. ใช้ `DEV_SEED=0` และ `ASPNETCORE_ENVIRONMENT=Production`

เก็บ `.env`, backup และกุญแจ signing นอก repository; ใช้ secret ที่สุ่มยาวและไม่ใช้ค่าตัวอย่างใน production

## เปิดระบบ

```bash
docker compose -f docker-compose.yml -f docker-compose.server.yml up -d --build
docker compose -f docker-compose.yml -f docker-compose.server.yml ps
docker compose -f docker-compose.yml -f docker-compose.server.yml logs --tail=100 api
```

ระบบจะรัน `db-migrate` ก่อน API และบันทึกไฟล์โลโก้สาขาใน volume `uploads`. อย่าเปิด port MySQL สู่ public network. เปิดใช้งาน admin แรกด้วย credentials ใน `.env` แล้วเปลี่ยนรหัสผ่านโดยเร็ว

## Backup และอัปเดต

- สำรองฐานข้อมูลและ volume `uploads` เป็นประจำด้วย `sh deploy/backup.sh` (ตั้ง cron ได้) และเก็บสำเนาไว้นอกเครื่อง
- สำเนานอกเครื่อง: ติดตั้ง `rclone`, สร้าง remote ชนิด `crypt` แล้วใส่ชื่อใน `BACKUP_REMOTE` ของ `.env`; สคริปต์ไม่ยอมคัดลอกไป remote ที่ไม่เข้ารหัส เก็บรหัสของ crypt ไว้นอกเครื่องด้วย ไม่เช่นนั้นกู้ข้อมูลไม่ได้
- ตั้ง `BACKUP_PING_URL` เพื่อให้บริการภายนอกเตือนเมื่อการสำรองขาดหาย
- ก่อนอัปเดตให้สำรองข้อมูล จากนั้นดึง release ที่อนุมัติและ build/start ด้วย Compose
- ตรวจ log ของ `db-migrate`, API health readiness และหน้าเว็บหลังอัปเดต
- การ reset ด้วย `docker compose down -v` ลบฐานข้อมูลและโลโก้ทั้งหมด
