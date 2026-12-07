# SportClub.Web

- เว็บลูกค้าสำหรับดูสาขา/สนาม/เวลาและจัดการการจองฟุตบอล
- Razor views มี markup และ `<template>`; page scripts อยู่ใน `wwwroot/js/pages/`; เรียก API ผ่านโมดูลใน `wwwroot/js/services/`
- ข้อความ UI อยู่ใน `Locales/en.json` และ `Locales/th.json`; ตรวจด้วย `node tools/check-texts.mjs`
- API base URL มาจาก configuration; อย่า hard-code host/port ในบริการของหน้า
- ข้อมูลในหน้า booking ต้องมาจาก API availability/quote; ห้ามใช้ค่าจาก browser เป็นแหล่งตัดสินราคา/ความว่าง
- รักษา keyboard access, responsive layout และข้อความสถานะ/ข้อผิดพลาดที่อ่านได้
- ใช้ Tabler Icons ที่มีในโปรเจกต์หรือ markup เรียบง่ายเท่านั้น; ห้ามเพิ่ม Tabler illustration SVG
- ขอบเขตหน้า: booking, history/detail, profile, authentication; ไม่มี competition, academy, sponsors, promotions, waitlist หรือ payment UI
