# ADR-0004 — ช่องทาง Microsoft Store (MSIX) เพิ่มจาก Inno Setup

## Status

Accepted — 2026-12-04 (R-030)

## Context

ADR-0003 กำหนดให้แจกจ่ายด้วย Inno Setup แบบ self-contained win-x64 ซึ่งยังไม่เซ็นด้วย code-signing certificate
เจ้าของโปรเจกต์ต้องการเพิ่ม Microsoft Store: Store เป็นผู้เซ็นแพ็กเกจ จึงไม่ต้องมี certificate ของเราเอง
Store ห้ามแอปอัปเดตตัวเองจากนอก Store และกำหนดให้ "เริ่มพร้อม Windows" ของแอปที่ติดตั้งแบบ MSIX ใช้ `StartupTask`

## Decision

1. **เพิ่มช่องทาง ไม่แทนที่**: ADR-0003 ยังใช้กับ Inno Setup และ GitHub release ต่อไปโดยไม่เปลี่ยน
2. **exe ตัวเดียวสองช่องทาง**: ตรวจที่ run time ด้วย `GetCurrentPackageFullName` (`IAppChannel` / `PackageAppChannel`)
   ไม่มี build แยก ตัวที่มี package identity คือช่องทาง Store
3. **MSIX แบบ full trust** (`runFullTrust`, `Windows.FullTrustApplication`) ห่อ exe self-contained เดิม เพราะแอปอ่านไฟล์ login
   ของเครื่องมือ CLI และเปิดโปรเซสลูก/พอร์ต COM ซึ่ง sandbox ของ AppContainer ทำไม่ได้ Store เซ็นให้ ไฟล์ `.msix` ที่เราสร้างไม่เซ็น
4. **ข้อมูลแยกกัน**: ตัว Store ใช้ `%LOCALAPPDATA%\AIUsageMonitor.Store` และเริ่มจาก profile ว่าง ไม่รัน legacy registry migration (ADR-0002)
   เพื่อไม่ให้การ redirect AppData ของแพ็กเกจแตะไฟล์ของตัว Inno และไม่ย้ายข้อมูลข้ามช่องทาง
5. **ไม่มีการอัปเดตเองในตัว Store**: ไม่สร้าง `UpdateCoordinator` ไม่เรียก GitHub เมนู/ปุ่มเช็กอัปเดตถูกซ่อน About แสดง
   "Updates come from Microsoft Store."
6. **เริ่มพร้อม Windows** ผ่าน `StartupTask` `AIMonitorStartup` (`PackagedStartupRegistrar`) หลัง `IStartupRegistrar` เดิม
   เมื่อ Windows หรือผู้ใช้ปิดไว้ `Register` โยน `InvalidOperationException` และ Settings แสดงข้อความ
7. **TFM**: Infrastructure, Presentation.Wpf และโปรเจกต์ test/tool ที่ต้องใช้ WinRT เปลี่ยนเป็น `net10.0-windows10.0.19041.0`
   (`SupportedOSPlatformVersion` 10.0.17763.0 ตรงกับ `MinVersion` ของ manifest) Domain/Application ยังเป็น `net10.0`
8. **Build**: `build_installer.ps1 -Msix` เรียก `scripts/package-msix.ps1` (stage, `makepri`, `makeappx pack`, `.msixupload`)
   ค่า Identity จาก Partner Center อยู่ใน `installer/msix/store-identity.json` (ไม่ใช่ความลับ)

## Consequences

- ผู้ใช้ที่ลงทั้งสองช่องทางมีการตั้งค่า/ประวัติแยกกัน และเปิดพร้อมกันไม่ได้ (single-instance mutex ต่อผู้ใช้ — ยอมรับ)
- ต้องมี Windows SDK (`makeappx`, `makepri`, `appcert`) บนเครื่อง build; Store จะรับรองและเซ็นหลังส่ง
- ต้องมีนโยบายความเป็นส่วนตัว (`Docs/PRIVACY.md`) และขั้นตอนส่งของเจ้าของ (`Docs/STORE_SUBMISSION.md`)
- ต้องทดสอบด้วยมือบนแพ็กเกจที่ลงจริง (`scripts/msix-dev-install.ps1`): tray, refresh, COM ของ ESP32, Start with Windows
