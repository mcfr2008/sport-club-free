# Sport Club Free

ระบบจองสนามฟุตบอลสำหรับผู้ให้บริการสนามขนาดเล็ก มีเว็บลูกค้าและหลังบ้านสำหรับพนักงาน ใช้ .NET 10, MySQL 8.4 และ Docker Compose

## ขอบเขต

- ลูกค้าดูสนามและช่วงเวลาว่าง สมัคร/เข้าสู่ระบบ จอง เลื่อน และยกเลิกการจอง
- พนักงานดูปฏิทิน สร้างการจองแทนลูกค้า รับเงินสด บันทึกการคืนเงิน และเช็กอินด้วย QR
- ผู้ดูแลตั้งค่าสนาม เวลาเปิด ราคา วันหยุด และนโยบายยกเลิก ดูรายงานรายรับและการใช้งาน
- มีหลายสาขาและกำหนดสาขาที่พนักงานเข้าถึงได้
- รองรับฟุตบอลเท่านั้น และรับชำระที่สนามด้วยเงินสดเท่านั้น

ไม่รวมการแข่งขัน/ลีก/ถ้วย อะคาเดมี สปอนเซอร์ สมาชิกและโปรโมชัน การจองประจำ คิวรอ การชำระออนไลน์/แบ่งจ่าย เอกสารภาษี และรายงานเปรียบเทียบสาขา

## โปรเจกต์

| โปรเจกต์ | หน้าที่ |
| --- | --- |
| `SportClub.Domain` | กฎการจอง ราคา ตารางเวลา ผู้ใช้ และการชำระเงิน |
| `SportClub.Infrastructure` | EF Core, MySQL และ SQL scripts ใน `Scripts/` |
| `SportClub.Api` | API, authentication, authorization และบริการ |
| `SportClub.Web` | เว็บลูกค้า |
| `SportClub.Admin` | หลังบ้านสำหรับพนักงานและผู้ดูแล |
| `SportClub.Tests` | unit tests ของกฎใน Domain |
| `tests/e2e` | API/UI end-to-end tests ที่ใช้ Docker Compose |

## เริ่มใช้งานด้วย Docker

```bash
cp .env.example .env
# ตั้ง DB_ROOT_PASSWORD, APP_DB_PASSWORD และ JWT_KEY ใน .env
docker compose up -d --build
curl http://localhost:18080/health/ready
```

- API: `http://localhost:18080` (Swagger เฉพาะ Development)
- เว็บลูกค้า: `http://localhost:18081`
- หลังบ้าน: `http://localhost:18082`
- MySQL: `127.0.0.1:3308`

บัญชีผู้ดูแลแรกถูกสร้างจาก `ADMIN_USERNAME` และ `ADMIN_PASSWORD` ใน `.env` เมื่อฐานข้อมูลยังไม่มีผู้ดูแล ระบบย้าย schema ด้วย `SportClub.Infrastructure/Scripts/run_all.sh`; `DEV_SEED=1` จะเพิ่มข้อมูลสนามตัวอย่าง

## ตรวจสอบ

```bash
dotnet restore SportClub.sln
dotnet build SportClub.sln --no-restore
dotnet test SportClub.sln --no-build
node SportClub.Web/tools/check-texts.mjs
node SportClub.Admin/tools/check-texts.mjs
```

E2E ต้องมี stack ทำงานก่อน: `python3 tests/e2e/run.py`.

## เอกสาร

- [ขอบเขตและกติกา](docs/SPEC.md)
- [API](docs/API.md)
- [โครงสร้างข้อมูล](docs/ERD.md)
- [ติดตั้งบน server](docs/DEPLOY.md)
- [แนวทางหลายสาขา](docs/MULTI_VENUE.md)
- แนวทางการทำงาน: [CLAUDE.md](CLAUDE.md), [Web](SportClub.Web/CLAUDE.md), [Admin](SportClub.Admin/CLAUDE.md)
