# Sport Club Free

> ระบบจองสนามฟุตบอลสำหรับผู้ให้บริการสนามขนาดเล็ก<br>
> A self-hosted football field booking system for small venue operators.

[![CI](https://github.com/mcfr2008/sport-club-free/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/mcfr2008/sport-club-free/actions/workflows/ci.yml)

[ภาษาไทย](#ภาษาไทย) · [English](#english)

---

## ภาษาไทย

### ภาพรวม

Sport Club Free มีเว็บสำหรับลูกค้าและระบบหลังบ้านสำหรับพนักงาน รองรับหลายสาขาและสนามฟุตบอล 5, 7 และ 11 คน ใช้ .NET 10, MySQL 8.4 และ Docker Compose

**ความสามารถหลัก**

- ดูสาขา สนาม ราคา และช่วงเวลาว่างได้โดยไม่ต้องเข้าสู่ระบบ
- สมัครสมาชิก จองสนาม ดูรายการจอง เลื่อน หรือยกเลิกตามนโยบายของสาขา
- พนักงานจัดการปฏิทิน สร้างการจองแทนลูกค้า รับเงินสด และเช็กอินด้วย QR
- ผู้ดูแลจัดการผู้ใช้ สาขา สนาม เวลาเปิด ราคา วันหยุด และนโยบายยกเลิก
- ดูรายงานรายรับและอัตราการใช้งานสนามของสาขา

รุ่นนี้รองรับ **ฟุตบอลเท่านั้น** และรับชำระ **เงินสดที่สนามเท่านั้น** ไม่รวมระบบแข่งขัน/ลีก/ถ้วย อะคาเดมี สปอนเซอร์ สมาชิก/โปรโมชัน การจองประจำ คิวรอ การชำระออนไลน์/แบ่งจ่าย เอกสารภาษี และรายงานเปรียบเทียบสาขา

### Flow การจอง

```mermaid
flowchart TD
    A["ลูกค้าเลือกสาขาและสนาม"] --> B["ดูช่วงเวลาว่างและราคา"]
    B --> C["เข้าสู่ระบบ"]
    C --> D["ส่งคำขอจอง"]
    D --> E{"API ตรวจสอบช่วงเวลา"}
    E -->|ว่าง| F["บันทึกการจองแบบป้องกันการจองซ้ำ"]
    E -->|ไม่ว่าง| B
    F --> G["ยืนยันการจอง"]
    G --> H["พนักงานรับเงินสดที่สนาม (ถ้ามี)"]
    G --> I["ลูกค้าแสดง QR เมื่อมาถึง"]
    I --> J["พนักงานสแกนและเช็กอิน"]
```

### ภาพรวมระบบ

```mermaid
flowchart LR
    Customer["ลูกค้าในเบราว์เซอร์"] --> Web["SportClub.Web<br/>หน้าเว็บจองสนาม"]
    Customer -.->|JavaScript เรียก REST API| API["SportClub.Api"]
    Staff["พนักงานในเบราว์เซอร์"] --> Admin["SportClub.Admin<br/>ระบบหลังบ้าน"]
    Staff -.->|JavaScript เรียก REST API| API
    API --> Domain["SportClub.Domain<br/>กฎการจองและราคา"]
    API --> Infra["SportClub.Infrastructure<br/>EF Core"]
    Infra --> DB[("MySQL 8.4")]
```

### เริ่มใช้งานด้วย Docker

ต้องมี Docker และ Docker Compose ติดตั้งอยู่ก่อน จากนั้นรันจากโฟลเดอร์โปรเจกต์:

```bash
git clone https://github.com/mcfr2008/sport-club-free.git
cd sport-club-free
cp .env.example .env
```

แก้ค่าใน `.env` ก่อนเริ่ม โดยตั้ง `DB_ROOT_PASSWORD`, `APP_DB_PASSWORD`, `ADMIN_PASSWORD` และ `JWT_KEY` ให้เป็นค่าที่ปลอดภัย (สร้าง key ได้ด้วย `openssl rand -base64 48`) แล้วสั่ง:

```bash
docker compose up -d --build
curl -fsS http://localhost:18080/health/ready
```

เมื่อ API พร้อมใช้งาน:

- เว็บลูกค้า: <http://localhost:18081>
- ระบบหลังบ้าน: <http://localhost:18082>
- API: <http://localhost:18080> — Swagger เปิดเฉพาะ Development
- MySQL: `127.0.0.1:3308`

ระบบสร้างผู้ดูแลเริ่มต้นจาก `ADMIN_USERNAME` และ `ADMIN_PASSWORD` เมื่อฐานข้อมูลยังไม่มีผู้ดูแล หากต้องการข้อมูลสนามตัวอย่าง ให้ตั้ง `DEV_SEED=1` ใน `.env` ก่อนเริ่ม stack ฐานข้อมูลจะยังอยู่เมื่อสั่ง `docker compose down` (อย่าใช้ `-v` หากต้องการเก็บข้อมูล)

### ตรวจสอบและทดสอบ

```bash
dotnet restore SportClub.sln
dotnet build SportClub.sln --no-restore
dotnet test SportClub.sln --no-build
node SportClub.Web/tools/check-texts.mjs
node SportClub.Admin/tools/check-texts.mjs
```

ชุด E2E ต้องมี Docker Compose stack ทำงานก่อน แล้วรัน `python3 tests/e2e/run.py`

### โครงสร้างโปรเจกต์

- `SportClub.Domain` — กฎการจอง ราคา และตารางเวลา
- `SportClub.Infrastructure` — EF Core, MySQL และ SQL scripts
- `SportClub.Api` — REST API, authentication และ authorization
- `SportClub.Web` — เว็บลูกค้า
- `SportClub.Admin` — ระบบหลังบ้านสำหรับพนักงานและผู้ดูแล
- `SportClub.Tests` — unit tests
- `tests/e2e` — API/UI end-to-end tests

อ่านเพิ่มเติม: [ขอบเขตและกติกา](docs/SPEC.md) · [API](docs/API.md) · [โครงสร้างข้อมูล](docs/ERD.md) · [ติดตั้งบน server](docs/DEPLOY.md) · [การใช้งานหลายสาขา](docs/MULTI_VENUE.md)

> **ใบอนุญาต:** Repository นี้เปิดเป็นสาธารณะ แต่ไม่มีไฟล์ LICENSE จึงสงวนสิทธิ์ทั้งหมด การมองเห็นซอร์สโค้ดไม่ได้ให้สิทธิ์ทั่วไปในการนำไปใช้หรือแจกจ่ายต่อ

---

## English

### Overview

Sport Club Free provides a customer-facing booking website and a staff back office. It supports multiple venues and football fields for 5, 7, or 11 players, and is built with .NET 10, MySQL 8.4, and Docker Compose.

**Core features**

- Browse venues, fields, prices, and availability without signing in
- Register, book a field, view bookings, and reschedule or cancel under the venue's policy
- Let staff manage the calendar, create bookings for customers, record cash payments, and check customers in with QR
- Let admins manage users, venues, fields, opening hours, prices, holidays, and cancellation policies
- View revenue and field-utilization reports for a selected venue

This edition supports **football only** and **cash payments at the venue only**. It does not include competitions/leagues/cups, academy, sponsors, memberships/promotions, recurring bookings, waitlists, online/split payments, tax documents, or cross-venue comparison reports.

### Booking flow

```mermaid
flowchart TD
    A["Customer selects a venue and field"] --> B["Checks availability and price"]
    B --> C["Signs in"]
    C --> D["Submits a booking request"]
    D --> E{"API checks the time slot"}
    E -->|Available| F["Saves booking with duplicate protection"]
    E -->|Unavailable| B
    F --> G["Booking is confirmed"]
    G --> H["Staff records cash at the venue, if applicable"]
    G --> I["Customer shows QR on arrival"]
    I --> J["Staff scans QR and checks customer in"]
```

### System overview

```mermaid
flowchart LR
    Customer["Customer browser"] --> Web["SportClub.Web<br/>Booking website"]
    Customer -.->|Browser JavaScript calls REST API| API["SportClub.Api"]
    Staff["Staff browser"] --> Admin["SportClub.Admin<br/>Back office"]
    Staff -.->|Browser JavaScript calls REST API| API
    API --> Domain["SportClub.Domain<br/>Booking and pricing rules"]
    API --> Infra["SportClub.Infrastructure<br/>EF Core"]
    Infra --> DB[("MySQL 8.4")]
```

### Run with Docker

Install Docker and Docker Compose, then run these commands from a terminal:

```bash
git clone https://github.com/mcfr2008/sport-club-free.git
cd sport-club-free
cp .env.example .env
```

Edit `.env` before starting the services. Set secure values for `DB_ROOT_PASSWORD`, `APP_DB_PASSWORD`, `ADMIN_PASSWORD`, and `JWT_KEY` (generate a key with `openssl rand -base64 48`), then run:

```bash
docker compose up -d --build
curl -fsS http://localhost:18080/health/ready
```

Once the API is ready:

- Customer website: <http://localhost:18081>
- Staff back office: <http://localhost:18082>
- API: <http://localhost:18080> — Swagger is available only in Development
- MySQL: `127.0.0.1:3308`

The first admin account is created from `ADMIN_USERNAME` and `ADMIN_PASSWORD` when the database has no admin yet. To load sample fields and prices, set `DEV_SEED=1` in `.env` before starting the stack. `docker compose down` keeps the database volume; do not add `-v` if you want to keep the data.

### Validate and test

```bash
dotnet restore SportClub.sln
dotnet build SportClub.sln --no-restore
dotnet test SportClub.sln --no-build
node SportClub.Web/tools/check-texts.mjs
node SportClub.Admin/tools/check-texts.mjs
```

The E2E suites require the Docker Compose stack to be running first. Then run `python3 tests/e2e/run.py`.

### Project structure

- `SportClub.Domain` — booking, pricing, and scheduling rules
- `SportClub.Infrastructure` — EF Core, MySQL, and SQL scripts
- `SportClub.Api` — REST API, authentication, and authorization
- `SportClub.Web` — customer-facing website
- `SportClub.Admin` — staff and admin back office
- `SportClub.Tests` — unit tests
- `tests/e2e` — API/UI end-to-end tests

More documentation: [Scope and rules](docs/SPEC.md) · [API](docs/API.md) · [Data model](docs/ERD.md) · [Server deployment](docs/DEPLOY.md) · [Multiple venues](docs/MULTI_VENUE.md)

> **License:** This repository is public but has no LICENSE file. All rights are reserved; public visibility does not grant general permission to use or redistribute the source.
