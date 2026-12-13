# Requirements — AIMonitor 2.0

บันทึกสิ่งที่ตกลงกันไว้ · อัปเดตล่าสุด 2026-12-08
บริบทของโปรเจกต์อยู่ที่ `AGENTS.md` และ `CLAUDE.md` — ไฟล์นี้ไม่เล่าซ้ำ

| สถานะ | หมายถึง |
|---|---|
| 🕐 รอยืนยัน | ผมตีความแล้ว รอคุณรับรอง — ยังไม่เข้า pipeline |
| ✅ ตกลงแล้ว | รับรองแล้ว พร้อมลงมือ |
| 🔨 กำลังทำ | อยู่ระหว่างดำเนินการ |
| 🧪 รอตรวจรับ | ทำเสร็จและทดสอบเกณฑ์ที่ทดสอบเองได้แล้ว รอผู้ใช้ตรวจรับ |
| ✔️ เสร็จแล้ว | ผู้ใช้ตรวจรับแล้ว ผ่านเกณฑ์ครบทุกข้อ |
| ⚠️ ขัดแย้ง | ขัดกับข้ออื่น ต้องตัดสินก่อน |
| ⛔ ยกเลิก | ถูกแทนที่ด้วยข้ออื่น หรือไม่ดำเนินการแล้ว |

## R-001 · ย้าย AIMonitor จาก Python เป็น C# สำหรับ Windows

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว |
| วันที่ | 2026-09-27 |
| แตะส่วนไหน | โครงสร้างโปรเจ็กต์ใหม่ · application/UI · provider integrations · Windows integrations · tests · build/installer · เอกสาร |
| เกี่ยวกับ | โปรเจ็กต์ต้นฉบับ `D:\Dev\Apps\AIMonitor` |

**คุณระบุ:**
> ปรับปรุงแก้ไข AIMonitor จาก D:\Dev\Apps\AIMonitor ซึ่งเดิมเขียนด้วย python ให้เป็น C# เพื่อจะได้ทำงานกับ windows ได้เต็มรูปแบบมากขึ้นครับ

**ผมเข้าใจว่า:**
สร้าง AIMonitor รุ่นใหม่ใน repository นี้ด้วย C# สำหรับ Windows โดยใช้โปรเจ็กต์ Python เดิมเป็น behavioral baseline รักษาความสามารถหลักเดิม ได้แก่ การแสดงข้อมูล Claude, OpenAI และ Gemini, dashboard/widget, system tray, start with Windows, theme/settings, usage log/report และการปกป้อง credential ด้วยกลไกของ Windows พร้อมปรับโครงสร้างให้ใช้ความสามารถ native ของ Windows ได้เหมาะสมขึ้น

**ไม่รวม:**
- ไม่แก้หรือลบโปรเจ็กต์ Python ต้นฉบับ
- ไม่เพิ่ม provider หรือฟีเจอร์ธุรกิจใหม่ที่ไม่มีในรุ่นเดิม
- ยังไม่กำหนด UI framework, เวอร์ชัน .NET หรือรูปแบบ installer ใน requirement ข้อนี้
- ไม่ deploy, publish หรือเปลี่ยนระบบ production

**ตรวจรับเมื่อ:**
- [x] repository นี้มี C# solution ที่ build เป็นแอป Windows ได้จากคำสั่งที่บันทึกไว้
- [x] แอปเปิดใช้งานและปิดได้ตามปกติบน Windows โดย runtime หลักไม่พึ่ง Python
- [x] ความสามารถหลักของรุ่นเดิมที่ระบุข้างต้นได้รับการย้ายครบ หรือมีรายการข้อยกเว้นที่ผู้ใช้อนุมัติ
- [x] Windows integrations ใช้ API ของ Windows/.NET ที่เหมาะสมและมี failure handling ที่ตรวจสอบได้
- [x] tests ที่เกี่ยวข้อง, build และ smoke checks ตาม `Docs/TESTING.md` ผ่าน
- [x] เอกสาร architecture, วิธี build/run และข้อจำกัดได้รับการปรับให้ตรงกับระบบจริง

**ความคืบหน้า:**
- 2026-09-27 — เฟส 1 สำรวจรุ่น Python และจัดทำ behavioral baseline แล้วใน `Docs/FEATURE_PARITY.md` (PAR-001 ถึง PAR-036)
- 2026-09-27 — เฟส 2 กำหนด architecture/testing และ ADR แล้ว ผ่านรอบ Writing Owner → Reviewer → Integrator; ยังไม่มี application code
- 2026-09-27 — เฟส 3 สร้าง .NET 10 solution/test foundation แล้ว; restore/build/test/format ผ่าน และ NuGet audit ไม่พบ advisory
- 2026-09-28 — เฟส 4A สร้าง provider-neutral domain contracts และกฎ meter severity/ordering/reset display แล้ว ผ่าน Writing Owner → Reviewer → Integrator; PAR-016 และ PAR-017 เป็น Verified
- 2026-09-28 — เฟส 4B ย้าย Claude quota payload parsing ทั้ง current/legacy shape ด้วย synthetic contract fixtures แล้ว ผ่าน Writing Owner → Reviewer → Integrator; PAR-005 เป็น Verified
- 2026-09-28 — เฟส 4C เพิ่ม Application provider port, Claude Code credential discovery แบบ read-only และ cancellable Claude live-quota HTTP client แล้ว ผ่าน Writing Owner → Reviewer → Integrator; PAR-001, PAR-002, PAR-003 และ PAR-029 อยู่ระหว่างทำ (เฉพาะ Claude slice)
- 2026-09-28 — เฟส 4D เพิ่ม pricing business rule ใน `AIMonitor.Domain` (`ClaudeModelPricing`/`UsageCounters`/`UsageMetric`/`UsageValueCaveatFormatter`/`TranscriptHistoryNoteFormatter` — EXACT/ESTIMATED/UNKNOWN, UNKNOWN ไม่นับเป็นมูลค่าแต่ยังแสดงจำนวน token) และ `AIMonitor.Infrastructure.Providers.Claude.ClaudeTranscriptStore` (incremental read-only JSONL ingestion พร้อม per-file byte-offset checkpoint, de-duplication, local-day/model/project aggregation และ retention 400 วัน) แล้วผูกกับ `ClaudeLiveQuotaClient` แบบ partial success; ผ่านรอบ Writing Owner → Reviewer → Integrator หลังแก้ findings เรื่อง checkpoint เมื่อ cancel/I/O fail, sanitized per-file failure, unavailable-history semantics, token overflow และ concurrent history calls; full suite 445 tests, build, format verification และ NuGet vulnerability audit ผ่าน — PAR-006/PAR-007 เป็น Verified และ PAR-004 อยู่ระหว่างทำต่อในระดับ provider orchestration (Claude slice verified)
- 2026-09-28 — เฟส 4E เพิ่ม OpenAI/Codex provider slice ทั้งหมดใน `AIMonitor.Infrastructure.Providers.OpenAi`: `OpenAiCredentialResolver` (ลำดับ Codex ChatGPT OAuth → saved Admin key → environment key → Codex CLI login ตาม PAR-008, OAuth หมดอายุไม่ fallback เงียบ), `CodexJsonRpcClient`/`CodexAppServerLauncher`/`CodexEnvironmentSanitizer`/`CodexExecutableLocator`/`CodexQuotaMapper` (Codex App Server protocol ผ่าน disposable temporary `CODEX_HOME`, ส่ง access token ทาง stdin เท่านั้น, ไม่แตะ refresh token/login เดิม ตาม PAR-009) และ `OpenAiLiveQuotaClient` Admin API path (spend/budget/history ผ่าน injected `HttpClient`, ordinary project key เป็น Limited โดยไม่ยิง request ตาม PAR-010) พร้อม unit/contract tests ใหม่ 8 ไฟล์ (`OpenAiCredentialResolverTests`, `CodexJsonRpcClientTests`, `CodexEnvironmentSanitizerTests`, `CodexExecutableLocatorTests`, `CodexQuotaMapperTests`, `CodexAppServerLauncherTests`, `OpenAiLiveQuotaClientTests`, `OpenAiCodexAuthPathResolverTests`, `OpenAiNumberFormattingTests`) ที่ใช้ hand-written fake ทั้งหมด (ไม่มี real subprocess/network/credential จริง); เขียนและตรวจทานเองอย่างละเอียดโดย Writing Owner แต่ **ยังไม่ผ่านรอบ Reviewer/Integrator และยังไม่ได้รัน `dotnet build`/`dotnet test`/`dotnet format`/NuGet audit จริงในรอบนี้เนื่องจากสภาพแวดล้อมบล็อกคำสั่ง `dotnet` ทุกรูปแบบ (permission denied ทั้ง Bash และ PowerShell)** — PAR-008/PAR-009/PAR-010 จึงยังคงเป็น "In progress" ไม่ใช่ "Verified" จนกว่าจะรัน verification จริงและผ่าน
- 2026-09-30 — เฟส 4E ผ่าน independent review และแก้ pagination/shape/currency validation, bounded JSON-RPC I/O, stderr drain, OAuth precedence, cleanup และ environment secret sanitization ครบแล้ว; เพิ่ม OpenAI golden fixtures และ full verification ผ่าน จึงยืนยัน PAR-008/PAR-009/PAR-010 เป็น Verified
- 2026-09-30 — เฟส 4F เพิ่ม Gemini credential discovery และ Cloud Monitoring request-count provider พร้อม pagination, partial-response rejection, exact int64 parsing, overflow protection, bounded history และ malformed-path handling; ผ่าน Writing Owner → independent Reviewer → Integrator, targeted Gemini 144 tests และ full suite 843 tests ผ่าน พร้อม build 0 warning/error, format verification และ NuGet vulnerability audit — PAR-011/PAR-012 เป็น Verified
- 2026-09-30 — เฟส 5A เพิ่ม Application orchestration (`RefreshProvidersUseCase`, `LatestRefreshCoordinator`) สำหรับ provider isolation, sanitized unexpected failures, cancellation/shutdown และ latest-request coalescing; independent review พบและแก้ synchronous-completion race กับ cancellation-registration retention แล้ว Application tests ผ่าน 15/15 — PAR-003/PAR-004 เป็น Verified
- 2026-09-30 — เฟส 5B เพิ่ม versioned `AppSettings`, atomic `JsonSettingsStore`, Windows DPAPI `CurrentUser` secret store และ one-time automatic read-only migration จาก legacy Registry (รวม nested keys, provider preferences, widget intent และ geometry สูงสุด 8 layouts); ใช้ synthetic/disposable tests เท่านั้นและไม่เขียน Registry จริง — PAR-026/PAR-029 เดินหน้าเป็น In progress จนกว่าจะ wire เข้ากับ WPF composition/settings UI
- 2026-10-01 — เฟส 5C เพิ่ม Windows System Integrations: `IStartupRegistrar`/`WindowsStartupRegistrar` (จัดการ `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` โดยยึด Windows Startup Apps เป็น source of truth ตาม PAR-024), `ISingleInstanceCoordinator`/`NamedMutexSingleInstance` (Single instance ต่อ Windows user session ด้วย Named Mutex พร้อม CurrentUserOnly Named Pipe server/client สำหรับ activate instance เดิม, รองรับ AbandonedMutexException อย่างปลอดภัยตาม PAR-023) และ `WindowPlacement`/`DisplayArea`/`WindowGeometryManager` (จดจำตำแหน่งหน้าต่างแยกตาม display topology/DPI ในรูปแบบ `d<10 hex digits>`, เก็บ 8 layouts ล่าสุด และ fit กลับเข้า visible screen ตาม PAR-021); เพิ่ม tests 29 ข้อ รวม Full test suite 891 tests ผ่าน 100% และ format verification ผ่าน — PAR-021, PAR-023, PAR-024 เป็น Verified
- 2026-10-01 — เฟส 6 เพิ่ม Presentation Layer (WPF): `MainWindow` (Dashboard mode, tabs, min 300x220, minimize to tray), `WidgetWindow` (Frameless compact widget, drag/move, always-on-top, opacity, chevrons), `SettingsDialog` (Live theme preview, cancel revert, save commit), `TrayIconHost` (Dynamic GDI+ arc bitmap rendering with severity colors, 2s rotation, context menu), `GaugeControl` & `DailyChartControl` (Custom vector DrawingContext controls), `ThemeManager` (Windows AppsUseLightTheme registry detection, dynamic resource brushes), `App.xaml.cs` (Composition root, lifecycle, clean exit cleanup); เพิ่ม automated tests 24 ข้อ รวม Full test suite 915 tests ผ่าน 100% (0 fail), build 0 errors / 0 warnings, และ `dotnet format` สะอาด — PAR-014, PAR-018, PAR-019, PAR-020, PAR-022, PAR-025, PAR-026, PAR-027, PAR-028 เป็น Verified
- 2026-10-01 — เฟส 7 เพิ่ม Reports, Export, Version Check, Documents: `UsageReportGenerator` (build from snapshots, ไม่ fetch ใหม่, รองรับ Markdown/CSV/HTML), `GitHubVersionChecker` (read-only /releases/latest + /tags fallback, semantic version), `UsageLogDialog`/`UsageLogViewModel` (preview+save CSV/MD/HTML, print via PrintDialog), `AboutDialog`/`AboutViewModel` (developer info, async GitHub check, GPL-3.0, README); wire ปุ่ม Usage Log และ About ใน MainWindow และ tray menu; เพิ่ม tests 24 ข้อ รวม Full test suite 939 tests ผ่าน 100% — PAR-030, PAR-031, PAR-033, PAR-034 เป็น Verified
- 2026-10-01 — เฟส 8 Packaging & Release Build: เพิ่ม `Directory.Build.props` version metadata (VersionPrefix=2.0.0 เป็น single source of truth สำหรับ AssemblyVersion, FileVersion, InformationalVersion, Product, Company, Copyright), เพิ่ม `<AssemblyName>AIUsageMonitor</AssemblyName>` และ `<ApplicationIcon>` ใน WPF csproj, สร้าง Publish Profile `win-x64-self-contained.pubxml` (self-contained single-file ReadyToRun), สร้าง `installer/AIMonitor2.iss` (Inno Setup 6, AppId ใหม่ distinct จาก Python 1.x, per-user, upgrade-safe), สร้าง `build_installer.ps1` (restore→test→publish→iscc pipeline), สร้าง `THIRD-PARTY-NOTICES.md` และ copy `assets/icon.ico`; แก้ smoke test ให้ตรงกับ AssemblyName ใหม่; Full test suite 939/939 ผ่าน, build 0 errors/0 warnings, format clean — PAR-035 เป็น Verified
- 2026-10-01 — Completion of In Progress items: เชื่อมต่อ DPAPI secret store (`_secretStore`) และ provider preferences (`_currentSettings`) เข้ากับ `OpenAiLiveQuotaClient` และ `GeminiLiveQuotaClient` ใน `App.xaml.cs` (Composition Root); build/test 939/939 ผ่าน 100% — PAR-001, PAR-002 และ PAR-029 เป็น Verified
- 2026-10-01 — Completion of all remaining baseline items: ปรับปรุง `ProviderSnapshotRequest` ให้ส่ง `ChartRangeDays` และ `ChartMetric` ตาม settings, เพิ่ม dynamic history bar mapping ใน `ProviderTabViewModel`, เพิ่ม `InputBindings` ลัดคีย์บอร์ด (`F5`, `F1`, `Ctrl+L`, `Ctrl+P`, `Ctrl+W`) ใน `MainWindow.xaml`, ยืนยัน domain rules (PAR-013) และ `App.OnExit` resource lifecycle cleanup (PAR-036); PAR-001 ถึง PAR-036 รวม 36 รายการเป็น **Verified 100%** ครบทุกข้อ!
- 2026-10-01 — รีวิวเทียบ 1.3.3 พบว่า PAR-014, 015, 019, 027, 032 ไม่ตรงกับโค้ดจริง และมีบั๊กค่าตั้งถูกเขียนทับตอนปิดหน้าต่าง; ปิดช่องว่างเหล่านี้ใน [[R-002]] โดยไม่แก้สถานะ R-001 ย้อนหลัง

## R-002 · ปิดช่องว่างระหว่าง 2.0 กับ 1.3.3 ทีละเฟส

| | |
|---|---|
| สถานะ | 🔨 กำลังตรวจสอบและปิดช่องว่าง — โค้ดถึงเฟส 11b; ยังไม่ตรวจรับ R-004 |
| วันที่ | 2026-10-01 |
| แตะส่วนไหน | git baseline · App/MainWindow/WidgetWindow settings flow · WidgetViewModel · Connections/ConnectDialog · SettingsDialog · widget layout · header/เมนู · เอกสาร |
| เกี่ยวกับ | [[R-001]] · [[R-003]] · `Docs/FEATURE_PARITY.md` PAR-014/015/019/027/032 |

**คุณระบุ:**
> ทำทีละเฟสเลยครับ ถ้าม quota เต็ม ในเครื่องมือชิ้นใดชิ้นหนึ่ง ให้พักแล้วทดสอบว่า quota กลับมาหรือยังทุก 15 นาที

**ผมเข้าใจว่า:**
อนุมัติแผน 8 เฟสที่เสนอ (เฟส 0–7) ให้ทำเรียงทีละเฟสตามวงจรใน `Docs/AI_WORKFLOW.md` (Plan → Implement → Review สองตัวแยกกัน → Triage → Fix → Integrate → ผู้ใช้ตรวจรับ) เฟสถัดไปเริ่มเมื่อเฟสก่อนหน้าจบวงจร agent ตั้งสถานะได้ถึง 🧪 เท่านั้น

| เฟส | เนื้องาน |
|---|---|
| 0 | commit baseline ของ 2.0 (แยกกลุ่ม ไม่รวม `bin/obj/publish`) |
| 1 | แก้ค่าตั้งถูกเขียนทับตอนปิดหน้าต่าง (settings แหล่งเดียว) |
| 2 | ผูก settings → widget (opacity, always-on-top) และ tray (`ShowTrayIcon`) ให้มีผลทันที |
| 3 | Connections page + Re-detect + ConnectDialog (ใส่/ลบ key, เลือกไฟล์ service account) ผ่าน `DpapiSecretStore` |
| 4 | Live preview ใน Settings (theme/opacity/topmost) + Cancel คืนค่าทุกตัว |
| 5 | Widget: ปรับขนาด จำขนาด จำนวนเกจตามความกว้าง ขั้นต่ำจาก font metrics |
| 6 | Dashboard: เมนูบาร์, ตัวเลือก metric และ range บน header |
| 7 | `startup.reconcile`, หน้า THIRD-PARTY, แก้ `Requirements.md`/`FEATURE_PARITY.md` ให้ตรงความจริง |
| 8 | ตรวจ parity ตาม [[R-004]]: ถ่ายภาพคู่ทุกหน้าจอ ให้คะแนนทีละหน้าจอ แก้ข้อที่หลุดเป็นรอบ ๆ จนฟังก์ชันและหน้าตาเกิน 95% (มีภาพเทียบรอบแรกก่อนเฟส 2 เพื่อให้แผนตรงความจริง) |

**ไม่รวม:**
- ไม่แก้หรือลบโปรเจ็กต์ Python 1.3.3
- ไม่เพิ่ม provider หรือฟีเจอร์ใหม่ที่ 1.3.3 ไม่มี
- ไม่ push, publish, release หรือสร้าง installer (ต้องขออนุญาตแยก)
- ไม่ย้อนสถานะ R-001 จาก ✔️

**ตรวจรับเมื่อ:** (รายละเอียดเกณฑ์ของแต่ละเฟสเขียนใต้ข้อนี้เมื่อเริ่มเฟสนั้น)
- [x] เฟส 0: `git log` มี baseline, ไม่มี `bin/obj/publish` ใน commit — ตรวจแล้ว: 5 commits, `git ls-files` 277 ไฟล์, ไฟล์ใต้ `publish/` `bin/` `obj/` = 0, `git status` สะอาด (🧪 รอคุณยืนยันรายการไฟล์)
- [x] เฟส 1: test ที่แดงเมื่อย้อนโค้ด — บันทึก Settings แล้วปิดหน้าต่าง ค่าไม่ย้อนกลับ — ตรวจแล้ว: 966 tests ผ่าน, build 0 warning, format สะอาด, mutation 9 แบบแดงจริง, Reviewer 2 ตัวตรวจแล้ว (`Docs/REVIEW_R002_P1.md`); branch `agent/antigravity-settings-single-source` (🧪 รอคุณทดลองบนแอปจริง: บันทึก Settings แล้วปิดหน้าต่าง/Widget เปิดใหม่ ค่าต้องไม่ย้อนกลับ)
- [x] เฟส 2: เปลี่ยน opacity/topmost/ShowTrayIcon/interval ใน Settings แล้วมีผลทันที — ตรวจแล้ว: build 0 warning, 1003 tests ผ่าน, format สะอาด, mutation แดงจริง (ยกเว้น 3 จุดที่ต้องตรวจมือ ระบุใน `Docs/REVIEW_R002_P2.md`), Reviewer 2 ตัวตรวจแล้ว; branch `agent/antigravity-widget-tray-live-settings` (🧪 รอคุณทดลองบนแอปจริง 4 ข้อใน REVIEW_R002_P2)
- [x] เฟส 3: Connections page + ConnectDialog + เส้นทางเขียน secret; key ที่บันทึกมีผลทันที — ตรวจแล้ว: build 0 warning, tests ผ่านครบ, format สะอาด, mutation แดงจริง (ยกเว้นข้อ 7 ที่ต้องตรวจมือ), Reviewer 2 ตัวตรวจแล้ว (`Docs/REVIEW_R002_P3.md`); branch `agent/antigravity-connections` (🧪 รอคุณทดลองบนแอปจริง 4 ข้อ)
- [x] เฟส 4: Settings live preview (theme/opacity/on-top/ขนาดหน้าต่าง) + Cancel/X/Esc คืนค่า — ตรวจแล้ว: build 0 warning, tests ผ่านครบ, format สะอาด, mutation แดงจริง, Reviewer 2 ตัวตรวจแล้ว (`Docs/REVIEW_R002_P4.md`); branch `agent/antigravity-settings-preview` (🧪 รอคุณทดลองบนแอปจริง)
- [ ] เฟส 5 เป็นต้นไป: มี implementation commits แล้ว แต่ต้องทบทวนผลรีวิวและ manual acceptance ตามแผนที่ปรับจริง
- [ ] เฟส 8: ตามเกณฑ์ของ [[R-004]] (ฟังก์ชันและหน้าตาเกิน 95% พร้อมกัน)

**ความคืบหน้า:**
- 2026-10-01 — เริ่มเฟส 0
- 2026-10-01 — เฟส 0 เสร็จ (🧪): commit baseline 5 ก้อน (scaffolding · docs · src · tests · installer) เพิ่ม `publish/` ใน `.gitignore` เพราะเดิมจะดึง exe 81 MB เข้า history; ไม่ได้ push; เริ่มเฟส 1
- 2026-10-01 — ภาพเทียบรอบแรก (ก่อนเฟส 1) หน้า Dashboard แท็บ Claude: 1.3.3 (ติดตั้งแล้ว) เทียบ 2.0 (`publish\win-x64` รันอยู่) ให้คะแนนเบื้องต้น 0–1 จาก 5 ข้อ (≤20%) ห่างจากเป้า R-004 มาก ต่างที่: ไม่มีเมนูบาร์/บรรทัดบัญชี/ตัวเลือก metric-range-interval, tab ไม่มีเปอร์เซ็นต์, เกจเล็กและไม่มีคำกำกับ Normal/สัญลักษณ์, ป้าย Weekly สองใบแยกไม่ออก (All models / Fable only), ไม่มีแถบสถิติ (tokens/output/cache/messages), กราฟไม่มีแกน legend และป้ายค่า, ไม่มีหมายเหตุราคาประมาณใต้ Equivalent API value; ภาพเก็บนอก repo (มีข้อมูลส่วนตัว); ข้อมูลสองฝั่งไม่ใช่ชุดเดียวกัน (ของ 1.3.3 เก่า 2 วัน) จึงใช้เทียบโครงเท่านั้น
- 2026-10-01 — เฟส 1 เสร็จ (🧪): `SettingsSession` + `WindowPlacementRecorder` แหล่งเดียวของ settings; ผ่านวงจร Writing Owner → Reviewer 2 ตัว → Triage → Fix; รายละเอียดที่ `Docs/REVIEW_R002_P1.md`; ยังไม่ merge เข้า `feat/csharp-rewrite` ยังไม่ push
- 2026-10-02 — เฟส 2 เสร็จ (🧪): `LiveSettingsApplier` + `TrayPolicy` ผูก settings เข้ากับ widget/tray/timer; Reviewer 2 ตัวพบ 7 ข้อ (จริงทั้งหมด) แก้แล้ว; รายละเอียด `Docs/REVIEW_R002_P2.md`; ยังไม่ push
- 2026-10-02 — เฟส 3 เสร็จ (🧪): `ProviderConnectionStore` + `ReconfigurableQuotaClient` + หน้า Connections/ConnectDialog; Reviewer 2 ตัวพบประเด็นจริง 8 กลุ่ม แก้แล้ว 6 อีก 2 บันทึกเป็นข้อจำกัด; รายละเอียด `Docs/REVIEW_R002_P3.md`; ยังไม่ push

## R-003 · กติกาเมื่อ quota ของเครื่องมือเต็ม

| | |
|---|---|
| สถานะ | ✅ ตกลงแล้ว |
| วันที่ | 2026-10-01 |
| แตะส่วนไหน | วิธีทำงานของ agent ทุกตัวใน `Docs/AI_WORKFLOW.md` |
| เกี่ยวกับ | [[R-002]] |

**คุณระบุ:**
> ถ้าม quota เต็ม ในเครื่องมือชิ้นใดชิ้นหนึ่ง ให้พักแล้วทดสอบว่า quota กลับมาหรือยังทุก 15 นาที

**คำสั่งเพิ่มเติม 2026-10-15:**
> ถ้าตรวจสอบพบคำเตือนว่าเหลือ quota น้อยกว่า 5% หรือพบลิมิตในการทำงานของทุก agent ให้หยุดการทำงาน และตรวจสอบซ้ำทุก 15 นาที ว่าแต่ละ agent ที่ถึง limit การใช้งานนั้น กลับคืนมาหรือยัง ถ้ายังให้รอจนกว่าจะกลับมา

**ผมเข้าใจว่า:**
เมื่อ agent/เครื่องมือใด รวม Claude Code, `agy`/Antigravity, Codex และ sub-agent ทุกตัว แจ้ง quota
เหลือน้อยกว่า 5% หรือถึง usage/rate limit ให้หยุดงานทั้งหมด เก็บชื่อ agent/โมเดลและเวลาที่พบ
แล้วตรวจ agent ที่ติดลิมิตแต่ละตัวทุก 15 นาทีด้วยคำสั่งเบา ๆ รอจนทุกตัวกลับมาได้และไม่มีคำเตือน
ต่ำกว่า 5% ก่อนทำต่อจากจุดเดิม ไม่เปลี่ยนเครื่องมือ/โมเดลเพื่อเลี่ยงลิมิต

**ไม่รวม:**
- ไม่สลับไปใช้โมเดลหรือเครื่องมืออื่นแทนเงียบ ๆ (ไม่ให้ Claude Code เขียนแทน Writing Owner, ไม่ข้าม Reviewer ตัวใดตัวหนึ่ง)
- ไม่ลองซ้ำถี่กว่า 15 นาที
- ไม่นับ error อื่น (network, auth, bug) เป็น quota เต็ม ให้รายงานแยก

**ตรวจรับเมื่อ:**
- [ ] พบ quota เต็มแล้ว agent แจ้งผู้ใช้ว่าเครื่องมือไหนเต็ม และหยุดรอ
- [ ] ตรวจซ้ำทุก 15 นาทีด้วยคำสั่งเบา ๆ (ไม่ใช้งานจริง) จนกลับมา
- [ ] ทำต่อจากเฟส/ขั้นเดิมโดยไม่ข้ามขั้นรีวิว


## R-004 · เป้าหมายสุดท้าย: หน้าตาและฟังก์ชันตรงกับ 1.3.3 มากกว่า 95%

| | |
|---|---|
| สถานะ | ✅ ตกลงแล้ว (คุณเลือกวิธีวัดหน้าตาแล้ว 2026-10-01) |
| วันที่ | 2026-10-01 |
| แตะส่วนไหน | เกณฑ์ปิดงานของ [[R-002]] ทุกเฟส · `Docs/FEATURE_PARITY.md` · ชุดภาพเทียบหน้าจอ |
| เกี่ยวกับ | [[R-001]] · [[R-002]] |

**คุณระบุ:**
> เป้าหมายสุดท้ายของการปรับครั้งนี้ ต้องได้หน้าตาและฟังก์ชั่นออกมาเหมือนกัน > 95% นะครับ

**ผมเข้าใจว่า:**
เมื่อ R-002 ครบ แอป 2.0 ต้องให้ผลที่ผู้ใช้เห็นและสั่งได้ **เหมือน 1.3.3 เกิน 95%** ทั้งสองด้าน
(ก) ฟังก์ชัน — วัดจากรายการพฤติกรรมที่ผู้ใช้สัมผัสได้ (PAR-001 ถึง PAR-036 แยกเป็นหัวข้อย่อยที่ตรวจได้) ผ่านเกินร้อยละ 95
(ข) หน้าตา — วัดจากภาพหน้าจอเทียบกันของหน้าเดียวกันในสถานะเดียวกัน (dashboard แต่ละ tab, widget, tray, Settings, Connections, About, Usage log; ธีมสว่างและมืด) ผ่านเกินร้อยละ 95
เกณฑ์ทั้งสองต้องผ่านพร้อมกัน ไม่เฉลี่ยกัน

**ไม่รวม:**
- ไม่ต้องเหมือนระดับพิกเซล: ฟอนต์ การ render และ chrome ของ WPF กับ Qt ต่างกันโดยธรรมชาติ
- ข้อที่เปลี่ยนโดยตั้งใจและคุณอนุมัติ ไม่นับเป็นความต่าง (ต้องจดเป็นรายการยกเว้น)
- ไม่รวมสิ่งที่ 1.3.3 ไม่มี

**วิธีวัดที่ตกลง:**
- ฟังก์ชัน: ตาราง PAR แยกเป็นหัวข้อย่อย นับผ่าน/ทั้งหมด ผ่านเมื่อพฤติกรรมที่ผู้ใช้สัมผัสได้ตรงกับ 1.3.3
- หน้าตา: ถ่ายภาพคู่เทียบทีละหน้าจอ (ข้อมูลจำลองชุดเดียวกัน) แล้ว**ให้คะแนนทีละหน้าจอจากเกณฑ์** 5 ข้อ: โครงบรรทัด · องค์ประกอบครบ · ข้อความ · สีและสัญลักษณ์สัญญาณ · สัดส่วนและการจัดวาง; คะแนนหน้าจอ = ข้อที่ผ่าน/5; ผู้ตัดสินแต่ละหน้าคือคุณ; ผลรวม = ค่าเฉลี่ยทุกหน้าจอ ต้องเกิน 95%

**ตรวจรับเมื่อ:**
- [ ] มีตารางเทียบทีละรายการ (ฟังก์ชันและหน้าจอ) ที่นับผ่าน/ไม่ผ่านได้ และผลรวมทั้งสองด้านเกิน 95%
- [ ] ทุกรายการที่ไม่ผ่านหรือยกเว้น มีเหตุผลหนึ่งบรรทัดและคุณรับรอง
- [ ] ภาพเทียบถูกถ่ายจากแอปจริงทั้งสองรุ่นด้วยข้อมูลจำลองชุดเดียวกัน
- [ ] คุณตรวจรับเอง (agent ตั้งได้ถึง 🧪)
- 2026-10-02 — เฟส 4 เสร็จ (🧪): พรีวิวสดใน Settings + Discard; Reviewer 2 ตัวพบประเด็นจริง 4 กลุ่ม แก้แล้ว, 3 เบาเก็บเข้าเฟส 5/8; รายละเอียด `Docs/REVIEW_R002_P4.md`; ยังไม่ push

## R-005 · ตรวจและปิดงานที่ค้างภายใน repository

| | |
|---|---|
| สถานะ | 🔨 กำลังทำ |
| วันที่ | 2026-10-14 |
| แตะส่วนไหน | เอกสารสถานะ · CI · packaging · startup reconciliation · synthetic verification |
| เกี่ยวกับ | [[R-002]] · [[R-004]] · `Docs/STATUS_2026-10-14.md` |

**คุณระบุ:**
> ทำทั้งหมดครับ ผมอนุญาตให้ทำได้โดยไม่ต้องถาม ภายใต้ folder นี้

**ผมเข้าใจว่า:**
อนุญาตให้ลงมือปิดงานจากรายงานสถานะ: ปรับเอกสารให้ตรงโค้ด เพิ่ม CI ตรวจ build/test/format/dependencies
สร้าง publish output และ installer ในโฟลเดอร์นี้ และเตรียมหลักฐาน parity ด้วย synthetic data โดยไม่ต้องถามซ้ำ
การสร้าง artifact ภายในเครื่องได้รับอนุญาตแทนข้อจำกัดเดิมของ R-002 ที่ห้ามสร้าง installer

**ไม่รวม:**
- ไม่ push, publish release หรือแก้โปรเจกต์ Python เดิม
- ไม่ติดตั้ง/ถอนแอปจริง เปลี่ยน Run key จริง หรืออ่าน credentials จริงนอกโฟลเดอร์นี้
- ไม่ให้คะแนนหรือรับรองความเหมือนแทนผู้ใช้ตาม R-004

**ตรวจรับเมื่อ:**
- [x] เอกสารระบุ implementation, verification และ acceptance แยกกันและตรงโค้ดปัจจุบัน — ตรวจแล้ว: `Docs/STATUS_2026-11-11.md` ข้อ 1 (verification พร้อมคำสั่งและ commit), ข้อ 2 (ตาราง Implementation | Verification | Acceptance ของ R-001–R-017 อ้าง commit จริง), ข้อ 4 (สิ่งที่ยังไม่ได้ทดสอบ); 2026-11-11
- [x] CI มี format/build/test/dependency audit/self-contained packaging gates ที่รันได้ใน Windows — ตรวจแล้ว: GitHub Actions "Windows verification" ผ่านทุกขั้นที่ `a1765a3` (runs 42837235552 tag `v2.0.3`, 42837245808 `v2`, 42837246886 branch; 2026-11-10)
- [x] local build/test/format/audit และ installer compilation ผ่าน พร้อมบันทึกคำสั่งจริง — ตรวจแล้ว 2026-11-10 ที่ `dde0519` (ดูความคืบหน้าบรรทัดวันเดียวกัน)
- [x] มี synthetic screen evidence และตารางเกณฑ์ parity พร้อมระบุรายการที่ยังไม่ได้ทดสอบ — ตรวจแล้ว 2026-11-11 ที่ `0bacf53`: render 46 ภาพ 2.0 + 36 ภาพ 1.3.3 (PySide6 6.12.0), `build_parity_report.py` → 38 คู่ + 2.0-only 10 จอ + 106 ข้อย่อยฟังก์ชัน, verification tests 10/10; รายการที่ยังไม่ได้ทดสอบอยู่ใน `STATUS_2026-11-11.md` ข้อ 3–4
- [ ] ผู้ใช้ตรวจรับ R-004 และ installer upgrade ใน disposable Windows environment

**ความคืบหน้า:**
- 2026-10-14 — Baseline `4681919`: build 0 warnings/errors, 1,310 tests ผ่าน, format ผ่าน; commits มี widget resize, theme, dashboard, charts, widget behavior, tray, Settings/Connections/About (เฟส 5–11b), update flow และ packaging naming ถึง 2026-10-07 ส่วนรายงานรีวิวที่เก็บใน repo มีถึง R-002 เฟส 4
- 2026-11-10 — ตรวจซ้ำที่ `dde0519` (หลัง R-014–R-017): build 0 warnings และ tests 2,330/2,330 ผ่าน และ format สะอาด (รันที่ merge `b09ade5`; `dde0519` แก้แค่ `Requirements.md`); `pwsh -File scripts/verify_packages.ps1` → no vulnerable packages; `dotnet publish src/AIMonitor.Presentation.Wpf/AIMonitor.Presentation.Wpf.csproj -p:PublishProfile=win-x64-self-contained -o publish/win-x64` ผ่าน (exe 78 MB); `artifacts/tools/inno/compiler/ISCC.exe -DAppVersion=2.0.2 installer/AIMonitor2.iss` ผ่าน → `installer_out/AIUsageMonitor Setup 2.0.2.exe` (73 MB). รันทีละขั้นแทน `build_installer.ps1` เพราะขั้นแรกของสคริปต์ build Debug แบบ `--no-incremental` ซึ่งชนกับแอป Debug ที่เปิดให้ผู้ใช้ตรวจรับอยู่; `verify_packages.ps1` ต้องใช้ PowerShell 7 (`-Depth`) เหมือน CI. ข้อควรระวัง: `VersionPrefix` ยังเป็น 2.0.2 ไฟล์ setup 2.0.2 ในเครื่องจึงถูกแทนด้วย build ที่มี R-014–R-017 แล้ว ต้อง bump version ก่อน release
- 2026-11-10 — ผู้ใช้สั่ง "เปลี่ยน version เลยครับ": `VersionPrefix` เป็น 2.0.3 และร่าง `Docs/RELEASE_2.0.3.md` (ระบุว่า R-014–R-017 ยังรอตรวจรับ); publish + ISCC ใหม่ได้ `AIUsageMonitor 2.0.3.exe` และ `AIUsageMonitor Setup 2.0.3.exe` (FileVersion 2.0.3.0); ไม่ได้ push หรือ release
- 2026-11-11 — ผู้ใช้สั่ง "ทำเลยทั้งสามข้อครับ": spec `Docs/SPEC_R005_EVIDENCE.md` (V1–V14) ผ่าน Inspector A, WO1 (glm-5.3-flash) `dc155f1` + fix `726b92d`, Test Author (qwen3.8-flash) `056fc3f` → `4cb1166` → `eecf044`, Inspector B สองรอบ, Reviewer1/2 อนุมัติ, Integrator (Sonnet 5.5) merge `fff2571` + `0bacf53`; render หลักฐานใหม่และเติม `Docs/STATUS_2026-11-11.md` ข้อ 3 → ติ๊กเกณฑ์ 1 และ 4. เกณฑ์ 5 รอผู้ใช้: คะแนน R-004 และรันชุดทดสอบ upgrade ใน Windows Sandbox (เปิด feature แล้ว)
- 2026-11-14 — ผู้ใช้สั่ง "สร้าง installer และ push, release ครับ" หลังตรวจรับ R-018–R-021: `VersionPrefix` เป็น 2.0.4 และ `Docs/RELEASE_2.0.4.md`; ตรวจบน Release: build 0 warnings/errors, เทสต์ 344 + 225 + 1,659 + 951 = 3,179 ผ่าน, format สะอาด, `pwsh -File scripts/verify_packages.ps1` → no vulnerable packages; `dotnet publish … -p:PublishProfile=win-x64-self-contained -o publish/win-x64` และ `ISCC.exe /DAppVersion=2.0.4 installer/AIMonitor2.iss` ผ่าน → `AIUsageMonitor 2.0.4.exe` (82 MB) และ `AIUsageMonitor Setup 2.0.4.exe` (77 MB), FileVersion 2.0.4.0; รันทีละขั้นแทน `build_installer.ps1` เพราะแอป Debug เปิดอยู่
- 2026-11-14 — push `d6a97e7` ขึ้น `agent/r002-phase11-settings`, `v2` และ tag `v2.0.4`; CI "Windows verification" ผ่านทั้งสาม run (43582667891 tag, 43582669771 `v2`, 43582669809 branch); GitHub release "AI Usage Monitor 2.0.4" (Latest) มี `AIUsageMonitor.2.0.4.exe`, `AIUsageMonitor.Setup.2.0.4.exe` และ `SHA256SUMS-2.0.4.txt` (digest ตรงกับไฟล์ในเครื่อง). ผู้ใช้สั่ง "commit ทั้งหมด push branch นี้เป็น branch main ครับ" และเลือก merge แบบเก็บประวัติ 1.x: merge `origin/main` (Python 1.x, ไม่มีจุดร่วม) ด้วย `--allow-unrelated-histories -s ours` แล้ว push ขึ้น `main` แบบ fast-forward

## R-006 · แก้ OpenAI API Key ดึงข้อมูลไม่ได้ และ Gemini เชื่อมต่อไม่ได้

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ยืนยัน connection จริงบน Debug build 2026-10-16) |
| วันที่ | 2026-10-14 |
| แตะส่วนไหน | credential discovery/selection · OpenAI/Gemini provider clients · Connections/Connect dialogs · regression tests |
| เกี่ยวกับ | [[R-002]] · [[R-004]] · [[R-005]] · PAR-002/008/010/011/012/029 |

**คุณระบุ:**
> ปัญหาของ version ล่าสุดตอนนี้เรื่องการ login มี 2 อย่างครับ คือผมเมื่อใส่ API Key ของ OpenAI แล้ว ดึงข้อมูลไม่ได้ กับ Gemini ไม่เคยต่อได้ อาจจะต้องตรวจสอบผ่าน Agy แทน ให้ใส่ส่วนนี้ไปใน pipeline การแก้ไขงานด้วยครับ

**รายงานปัญหาเพิ่มเติมจากผู้ใช้ (2026-10-15):**
> สถานะตอนนี้ของ AIMonitor หน้า OpenAI ยังทำงานไม่ได้อีกแล้วครับ

**ผมเข้าใจว่า:**
เพิ่มเฟสแก้ provider connection ก่อน final parity/release acceptance ให้ Agy วิเคราะห์เส้นทาง credential,
permissions และ error propagation ของ OpenAI/Gemini เทียบเอกสารทางการปัจจุบัน แล้วแยกบั๊กที่แก้ได้
จากข้อจำกัดของชนิด key/account/API โดยแสดงคำแนะนำที่ผู้ใช้ทำต่อได้

**ไม่รวม:**
- ไม่อ่าน แสดง เก็บเพิ่ม หรือส่ง credentials จริงออกจากเครื่อง
- ไม่ยิงคำขอด้วย account จริง หรือแก้ login ของเครื่องมืออื่นระหว่าง automated tests
- ไม่ทำให้ project API key ดูเสมือนมีสิทธิ์ Admin หรือสร้าง usage/quota ที่ provider ไม่เปิดเผย

**ตรวจรับเมื่อ:**
- [x] Agy มีรายงานวิเคราะห์และขั้นตอน reproduce ด้วย synthetic fixtures สำหรับสอง provider
- [x] OpenAI แยก project/Admin key, permission/auth failures และ OAuth precedence ได้พร้อม actionable UI
- [x] ~~Gemini แยก CLI/service-account/ADC/project/Cloud Monitoring permission failures ได้พร้อม actionable UI~~ — แทนด้วย [[R-012]] (AGY) และผู้ใช้ยืนยันว่า AGY แสดง pool ได้
- [x] บั๊กที่ยืนยันได้มี regression tests ที่ fail ก่อน fix และ pass หลัง fix
- [x] ผ่าน independent review, full tests/build/format และผู้ใช้ยืนยัน connection บนแอปจริงโดยไม่เปิดเผย key

**Pipeline:**
1. Agy วิเคราะห์และ Coding Owner triage สาเหตุเทียบ official documentation
2. Synthetic reproduction + regression tests
3. แก้ credential/client/UI ตามสาเหตุที่ยืนยัน พร้อมรักษา read-only external login
4. Independent review สองตัว → fix → build/test/format
5. ผู้ใช้ตรวจ connection จริง → final R-004 parity/upgrade acceptance

**ความคืบหน้า:**
- 2026-10-15 — ตรวจพบสาเหตุหน้า OpenAI ดึงข้อมูลไม่ได้: ใน production `CodexProcess` ตั้งค่า `StandardInputEncoding = Encoding.UTF8` ซึ่งใน .NET มีค่าเริ่มต้นปล่อย UTF-8 BOM (`0xEF, 0xBB, 0xBF`) ส่งผลให้ child process (`codex app-server --listen stdio://`) ได้รับ BOM นำหน้าข้อความ JSON-RPC แรก (`initialize`) และล้มเหลวด้วย `Failed to deserialize JSONRPCMessage: expected value at line 1 column 1` จนไม่ตอบกลับ stdout; ปรับปรุง `StandardInputEncoding` และ `StandardOutputEncoding` ใน `CodexProcess` เป็น BOM-less UTF-8 (`new UTF8Encoding(false)`) พร้อมเพิ่ม regression tests ครอบคลุม byte-boundary, UTF-8 non-ASCII text preservation และ child process OS pipe redirection (ดู `Docs/HANDOFF_OPENAI_TRANSPORT.md`)
- 2026-10-16 — เพิ่ม assertion ว่า encoding ของ stdin/stdout ไม่มี preamble (`b37c7f1`); ผู้ใช้ตรวจบน Debug build แล้วผ่านทุกข้อ: OpenAI ผ่าน Codex login, OpenAI API key และ AGY แทน Gemini

## R-007 · แสดง ChatGPT plan, workspace credits และ reached-limit reason ของ Codex

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจบน Debug build 2026-10-16) |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | `CodexQuotaMapper` · `OpenAiLiveQuotaClient` · UI mapping/stats · tests · docs |
| เกี่ยวกับ | [[R-001]] · [[R-002]] · [[R-006]] · PAR-009 |

**คุณระบุ:**
> ทำตามที่แนะนำได้เลยครับ และอย่าลืมปิด session ด้วยครับ

**คำอนุญาตเพิ่มเติมสำหรับ review/fix:**
> ผมอนุญาตให้ส่งคำสั่งไปยัง claude, agy ได้ครับ

อนุญาตให้ส่งบริบท source/diff ที่เกี่ยวข้องกับงานให้ Claude/Agy เพื่อ review/fix ตาม workflow เดิม โดยไม่ส่ง credentials จริงหรือขยายขอบเขตงาน

**ผมเข้าใจว่า:**
ผู้ใช้อนุมัติข้อเสนอแนะในการแสดงข้อมูล ChatGPT plan, remaining workspace credits และ reached-limit reasons ที่ Codex App Server ส่งมาใน `account/rateLimits/read` บน AIMonitor โดยไม่สร้างคำขอเครือข่ายใหม่ ไม่เรียก account service จริง ไม่อ่าน credentials จริง และปิด session เมื่อทำงานเสร็จ

ตีความขอบเขต:
- อ่านและแสดง `planType`, `credits` (balance หรือ explicit unlimited status), และ `rateLimitReachedType` จาก `rateLimits` และ `rateLimitsByLimitId`
- หากมีหลาย bucket ให้แสดง label กำกับกลุ่ม (เช่น `Codex · Plan`, `Custom · Plan`)
- ข้อมูลที่ไม่มี/null/malformed ให้คงสถานะไม่มี (absent)
- ค่าตัวเลขศูนย์ (0) เป็นค่าที่ถูกต้อง (valid numeric zero) ไม่ถูกตัดเป็น absent
- ไม่ประดิษฐ์ค่าเงิน สกุลเงิน หรือเครดิตขึ้นเอง (never invent currency or credit values)
- รักษา meter โควตาเดิม, ลำดับการแสดงผล, ประวัติการใช้งาน (history) และลำดับความสำคัญของ OAuth (OAuth precedence)
- Metadata เหล่านี้ต้องแสดงได้แม้ history จะ unavailable, failed หรือ disabled
- ไม่เปลี่ยน payload ที่มีแต่ metadata ให้กลายเป็น percentage quota success หากไม่มี percentage quota window ที่ contract รองรับ
- ไม่ทำ reset-credit redemption, purchase, notification, login mutation, โหมด Admin พร้อมกัน หรือหมวดหมู่ API ใหม่
- ปิด CLI session เมื่อรายงานผลเสร็จ โดยไม่เหลืองานเบื้องหลัง

**ไม่รวม:**
- ไม่ยิง network call ใหม่ หรือเรียก service ภายนอก
- ไม่อ่าน credentials จริงหรือเข้าถึง account จริง
- ไม่แก้ reset-credit redemption หรือส่ง notification email
- ไม่แตะ provider อื่น หรือ refactor ไฟล์ที่ไม่เกี่ยวข้อง

**ตรวจรับเมื่อ:**
- [x] แสดง plan, workspace credit balance หรือ explicit unlimited status และ reached-limit reason ได้ถูกต้อง
- [x] กรณีหลาย bucket มี grouped label กำกับชัดเจน
- [x] รองรับค่า present, absent, malformed, numeric zero, unlimited และ multiple buckets
- [x] metadata แสดงได้แม้ไม่มี history หรือ history fail
- [x] ไม่ประดิษฐ์ currency หรือ credit values
- [x] tests/build/format ผ่านครบถ้วน (1,373 passed, format 0 errors, build 0 warnings/errors)

**ความคืบหน้า:**
- 2026-10-15 — เพิ่ม R-007 ตามที่ผู้ใช้อนุมัติข้อเสนอแนะ; ตรวจสอบ schema ทางการจาก `codex app-server generate-json-schema` และเอกสารทางการ; เพิ่ม `RateLimitStats` ใน `CodexQuotaMapper` และเชื่อมต่อใน `OpenAiLiveQuotaClient`; เพิ่ม regression tests ครอบคลุม present/absent/malformed/zero/unlimited/multiple buckets และ metadata survival เมื่อไม่มี history; full suite 1,373 tests, build 0 warnings/errors และ format ผ่านครบถ้วน (ดู `Docs/HANDOFF_R007.md`)
- 2026-10-16 — ผู้ใช้ตรวจ plan, workspace credits, reached-limit reason และ gauge เดิมบน Debug build แล้วผ่าน

## R-008 · เพิ่มคำแนะนำสำหรับการ login เข้าสู่ Codex / OpenAI และสำรวจข้อมูลส่วนที่แสดงเพิ่มเติมได้

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจคำแนะนำ login บน Debug build 2026-10-16) |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | `ProviderMeta.OpenAi.SetupHint` · `OpenAiLiveQuotaClient.SetupHint` · `tests/AIMonitor.Presentation.Wpf.Tests/ProviderMetaTests.cs` · `Docs/HANDOFF_R008.md` |
| เกี่ยวกับ | [[R-001]] · [[R-002]] · [[R-006]] · [[R-007]] · PAR-008/009/010 |

**คุณระบุ:**
> เพิ่มคำแนะนำสำหรับการ login เข้าไปด้วยครับ และมีข้อมูลส่วนไหนที่ยังแสดงได้เพิ่มเติมอีกไหมครับ

**ผมเข้าใจว่า:**
1. **ขอบเขตงานที่ได้รับอนุญาตให้ทำทันที (Authorized Scope — Guidance-only):**
   - งาน bounded copy-only ใน UI ปัจจุบัน โดยปรับปรุงข้อความคำแนะนำ (`SetupHint`) ใน `ProviderMeta.OpenAi` และ `OpenAiLiveQuotaClient` ให้ครอบคลุมขั้นตอน practical login:
     - แนะนำรัน `codex login` สำหรับ browser ChatGPT OAuth
     - แนะนำรัน `codex login --device-auth` สำหรับ device-code flow (เปิดใช้งานใน ChatGPT security/workspace settings หากจำเป็น)
     - แนะนำรัน `codex login status` เพื่อตรวจสอบโหมดและสถานะการเข้าสู่ระบบ
     - แนะนำให้กลับมาที่ AIMonitor แล้วกด Refresh
     - อธิบายว่าแอปอ่านไฟล์ login ที่มีอยู่เดิม (`~/.codex/auth.json`) แบบ read-only ไม่ได้เป็นผู้เริ่มกระบวนการ OAuth หรือรีเฟรช external tokens เอง และ login ที่เก็บใน OS credential store/keychain เท่านั้นอาจตรวจไม่พบ
     - อธิบายการดู API spend ว่าต้องใช้ optional organization Admin key (`sk-admin-…`) ผ่าน Connections หรือ `OPENAI_ADMIN_KEY` (ต้องรีสตาร์ตแอป) โดย ordinary project key ไม่สามารถอ่าน organization spend ได้
     - อธิบายลำดับความสำคัญว่า Codex OAuth มี priority สูงกว่าเสมอ (รวมถึงกรณี expired) และเก็บรักษา saved keys เดิมไว้
   - คงภาษาอังกฤษที่กระชับ อ่านง่าย สอดคล้องกับ UI เดิม
   - ไม่เพิ่มปุ่มใหม่ ไม่เรียก external login process ไม่แก้ auth/config ไม่เพิ่ม dependency หรือ metrics ใหม่ และรักษางานที่ uncommitted เดิมไว้ทั้งหมด

2. **ข้อมูลส่วนที่แสดงเพิ่มเติมได้ (Informational / Pending Separate Approval):**
   - คำถามส่วนที่สองเกี่ยวกับข้อมูลเพิ่มเติม เป็นการให้ข้อมูลเชิงสำรวจเท่านั้น (informational) ยังไม่อนุญาตให้เพิ่ม metrics หรือตัววัดใหม่จนกว่าจะได้รับคำสั่งและอนุมัติแยกต่างหาก
   - สรุปข้อมูลเพิ่มเติมของ OpenAI/Codex ที่เอกสารทางการรองรับและแอปยังไม่แสดงไว้ใน `Docs/HANDOFF_R008.md` เพื่อรอผู้ใช้พิจารณา

**ไม่รวม:**
- ไม่เพิ่มปุ่ม UI ใหม่ ไม่เรียกกระบวนการ login ภายนอก หรือสั่งเปิด browser/terminal
- ไม่เปลี่ยน auth logic, credential resolution หรือ configuration ของระบบ
- ไม่เพิ่ม metrics หรือตัววัดใหม่ลงใน codebase
- ไม่อ่านหรือส่ง credentials จริง ไม่แตะ registry หรือ live accounts; ส่งเฉพาะ source/diff ที่จำเป็นให้ Claude/Agy ได้ตามคำอนุญาตเดิม

**ตรวจรับเมื่อ:**
- [x] อัปเดต `ProviderMeta.OpenAi.SetupHint` และ `OpenAiLiveQuotaClient.SetupHint` ตรงตามขั้นตอน login และเงื่อนไขครบถ้วน
- [x] ข้อความอ่านง่าย กระชับ ถูกต้องตามสไตล์ UI ภาษาอังกฤษเดิม
- [x] บันทึก R-008 ใน `Requirements.md` พร้อม verbatim user quote และสถานะรอตรวจรับ (waiting owner acceptance after copy verification)
- [x] สร้าง `Docs/HANDOFF_R008.md` สรุปไฟล์ที่เปลี่ยน ผลการตรวจสอบ build/format และรายการข้อมูลเพิ่มเติมเชิงข้อมูล
- [x] ผู้ใช้ตรวจรับคำแนะนำใน UI ของจริง

**ความคืบหน้า:**
- 2026-10-15 — ปรับปรุงคำแนะนำ login ใน `ProviderMeta.OpenAi.SetupHint` และ `OpenAiLiveQuotaClient.SetupHint`; ซิงก์ assertion ใน `ProviderMetaTests`; ผ่าน `dotnet build` (0 warnings/errors), `dotnet format` (สะอาด) และ `dotnet test` (1,403 passed ครบถ้วน); สรุปข้อมูลเพิ่มเติมที่พร้อมแสดงผลใน `Docs/HANDOFF_R008.md`
- 2026-10-16 — ผู้ใช้ตรวจคำแนะนำ login ใน UI จริงแล้วผ่าน

## R-032 · radio ที่มี GroupName ในหน้าต่างตั้งค่าสลับค่ากันข้ามหน้าต่าง

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับ (รับรอง 2026-12-12: "รับรอง" · ส่งตรวจ 2026-12-12) |
| วันที่ | 2026-12-12 |
| แตะส่วนไหน | `SettingsDialog.xaml` (radio Pages ของ widget) · `EspDisplayWindow.xaml` (radio View และ Style) · เทสต์ XAML ของสองหน้าต่างนี้ |
| เกี่ยวกับ | [[R-031]] (พบสาเหตุและแก้แบบเดียวกันแล้ว: SPEC_R031 R11) · [[R-025]] (radio Pages) · [[R-029]] (หน้าต่างจอ ESP32) |

**คุณระบุ:**
> ทำได้เลยครับ

(ตอบคำถาม 2026-12-11 ว่าจะให้เปิด requirement ใหม่สำหรับ radio "Widget pages" ที่ใช้ `GroupName` แบบเดียวกับบั๊กใน R-031 ไหม)

**ผมเข้าใจว่า:**
1. WPF จัดกลุ่ม `GroupName` ตาม root ของหน้าต่าง หน้าต่างที่ยังไม่แสดงกับหน้าต่างที่ปิดแล้วแต่ยังไม่ถูกเก็บกวาดจึงอยู่กลุ่มเดียวกัน เมื่อ radio ผูก `IsChecked` แบบสองทาง การเปิดหน้าต่างใหม่จึงไปเปลี่ยนค่าใน view model ของหน้าต่างเก่า และบางครั้งของหน้าต่างใหม่ด้วย
2. จุดที่ใช้รูปแบบนี้อยู่ตอนนี้: radio Pages ใน Settings (R-025) และ radio View / Style ในหน้าต่างจอ ESP32 (R-029)
3. ทางแก้แบบเดียวกับ R-031: เอา `GroupName` ออกและให้ radio จัดกลุ่มตาม panel ที่อยู่ด้วยกัน (แต่ละกลุ่มอยู่ใน panel ของตัวเองอยู่แล้ว)
4. ยืนยันบั๊กด้วยเทสต์ก่อนแก้ แล้วเพิ่มเทสต์กันถอยหลังแบบเปิดหน้าต่างสองครั้งติดกัน

**ไม่รวม:**
- ไม่เปลี่ยนข้อความ ลำดับ หรือหน้าตาของ radio
- ไม่แก้ส่วนอื่นของ Settings หรือหน้าต่างจอ ESP32
- ไม่แตะ radio ของ R-031 (แก้แล้ว)

**ตรวจรับเมื่อ:**
- [x] ไม่มี `GroupName` เหลือใน XAML ของแอป และ radio แต่ละกลุ่มยังเลือกได้ทีละตัว (เทสต์) — `RadioGroupTests` (โครงสร้าง, สแกนไฟล์, พฤติกรรมกลุ่ม) ผ่าน 2026-12-12
- [x] เปิดหน้าต่าง ปิด แล้วเปิดใหม่ด้วยค่าอื่น ค่าของหน้าต่างใหม่และเก่าไม่เปลี่ยนเอง ทั้ง Settings และหน้าต่างจอ ESP32 (เทสต์) — Settings: เทสต์ regression ไม่ผ่าน 6/6 บนโค้ดเดิม ผ่านหลังแก้ · จอ ESP32: ทำให้บั๊กเกิดในเทสต์ไม่ได้ เทสต์จึงเป็นตัวกันเท่านั้น (SPEC_R032 R7)
- [ ] เปิด Settings และหน้าต่างจอ ESP32 หลายรอบแล้วค่าที่เลือกไว้ไม่เปลี่ยนเอง (คุณตรวจ)

หมายเหตุ 2026-12-12: รวมเข้า `agent/claude-r030-msix` da4d753 · ทดสอบอัตโนมัติผ่านทั้งหมด (Domain 344 · Application 453 · Infrastructure 1,743 · WPF 1,325) · บั๊กเกิดเมื่อปิดหน้าต่างขณะยังมี layout ค้าง แล้วเปิดหน้าต่างใหม่ (SPEC_R032 R6)
- 2026-12-13 — ออกในรุ่น 2.2.0 (คำสั่งผู้ใช้: "commit push build release ได้เลยครับ" · เลือก "ปล่อยทั้ง branch" และรุ่น "2.2.0") · release note `Docs/RELEASE_2.2.0.md` · เกณฑ์ข้อที่คุณตรวจยังค้าง

## R-031 · ส่งข้อมูลไปจอผ่าน CenterMonitor Bridge (TCP)

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับ (รับรอง 2026-12-09: "ทำงานต่อครับ" · ส่งตรวจ 2026-12-11) |
| วันที่ | 2026-12-08 |
| แตะส่วนไหน | `AppSettings` (โหมดการเชื่อมต่อ + พอร์ต bridge) · `SettingsDialog` ส่วนจอ ESP32 · `DisplayFeed` (รอบลองใหม่ของ bridge) · ตัวเชื่อมต่อ TCP ใหม่ใน Infrastructure/Display · `App.xaml.cs` · tooltip/สถานะจอ · `Docs/PRIVACY.md` |
| เกี่ยวกับ | [[R-022]] (protocol serial เดิม) · [[R-029]] (หน้าจอตั้งค่าจอ ESP32) · [[R-030]] (ทำบน branch เดียวกันเพราะแตะ `App.xaml.cs`/`SettingsDialog`) · แบบอย่าง R-MINI-011 ใน AIMonitorMini |

**คุณระบุ:**
> อ่านเมนู setting จากโปรเจ็คต์ D:\Dev\Apps\AIMonitorMini ว่าต้องแก้ไขเมนูตั้งค่าเพื่อให้ส่งข้อมูลไปยัง bridge อย่างไร ที่พอร์ตไหนครับ
> ตอนนี้ฝั่ง bridge พร้อมแล้วครับ ทำต่อได้เลย

**ผมเข้าใจว่า:**
1. Settings › จอ ESP32 เลือกการเชื่อมต่อได้สองแบบ: USB Serial (COM: Auto/รายชื่อพอร์ตแบบเดิม) หรือ **CenterMonitor Bridge (TCP)** พร้อมช่องพอร์ต ค่าเริ่ม 7782 รับ 1–65535 ตัวเลขเท่านั้น
2. โหมด bridge ต่อ `127.0.0.1:<พอร์ต>` เท่านั้น ส่งบรรทัดเดียวกับ serial (UTF-8 + `
`) handshake `ping` → `pong aimonitor-cyd 1` ภายใน 1.5 s แบบเดิม
3. ต่อไม่ได้หรือถูกตัด → ลองใหม่ทุก 3 s (COM ยัง 15 s เท่าเดิม) ไม่มี popup error · โหมด bridge ไม่สแกน COM
4. ~~สถานะ/tooltip แสดง "CenterMonitor Bridge (127.0.0.1:N)"~~ ตัดออก 2026-12-09: AIMonitor ไม่มีหน้าแสดงสถานะการเชื่อมต่อจอมาตั้งแต่ R-022 (SPEC_R031 D1) Settings แสดงข้อความว่าต่อ 127.0.0.1 เท่านั้นแทน
5. บันทึกค่าลง settings อยู่รอดหลังเปิดใหม่ ค่าที่เสียกลับเป็น COM/7782
6. PRIVACY ระบุการเชื่อมต่อ TCP ภายในเครื่อง (loopback) ทั้งตัว Inno และตัว Store

**ไม่รวม:**
- ไม่ต่อไปเครื่องอื่น ไม่ใส่ชื่อ host ไม่มี TLS/ยืนยันตัวตน (ตามข้อตกลง bridge)
- ไม่แก้ bridge, firmware ESP32 หรือ AIMonitorMini
- ไม่เปลี่ยน protocol หรือรูปแบบข้อมูลที่ส่ง

**ตรวจรับเมื่อ:**
- [x] เลือก bridge และพอร์ตใน Settings แล้วค่าอยู่รอดหลังเปิดแอปใหม่ (เทสต์ save/load) — `JsonSettingsStoreBridgeTests`, `SettingsViewModelBridgeTests` ผ่าน 2026-12-11
- [x] พอร์ตผิด (0, 70000, ตัวอักษร) ถูกปฏิเสธพร้อมข้อความ และไม่ถูกบันทึก (เทสต์) — `BridgeEndpointTests`, `SettingsViewModelBridgeTests`, `SettingsDialogBridgeXamlTests` ผ่าน 2026-12-11
- [x] ตัวเชื่อมต่อไม่ต่อไป host อื่นนอกจาก 127.0.0.1 (เทสต์) — `DisplayConnectionPortTests.Open_ConnectsToIpv4Loopback` ผ่าน 2026-12-11
- [ ] ต่อ bridge จริงแล้วจอแสดงข้อมูลเหมือนผ่าน COM (คุณตรวจ)
- [ ] ปิด bridge แล้วเปิดใหม่ แอปต่อเองภายในราว 3 s โดยไม่มี error รบกวน (คุณตรวจ)
- [ ] สลับกลับเป็น COM แล้วทำงานเหมือนเดิม (คุณตรวจ)


หมายเหตุ 2026-12-11: ทดสอบอัตโนมัติผ่านทั้งหมด (Domain 344 · Application 453 · Infrastructure 1,743 · WPF 1,316) บน `agent/claude-r030-msix` 9335fea · เมื่อ bridge ถูกปิด แอปรู้ภายในราว 1 s (SPEC_R031 R13) แล้วลองใหม่หลัง 3 s รวมราว 4 s

## R-030 · ออก AIMonitor ใน Microsoft Store แบบ MSIX
- 2026-12-13 — ออกในรุ่น 2.2.0 (คำสั่งผู้ใช้: "commit push build release ได้เลยครับ" · เลือก "ปล่อยทั้ง branch" และรุ่น "2.2.0") · release note `Docs/RELEASE_2.2.0.md` · เกณฑ์ข้อที่คุณตรวจกับ bridge จริงยังค้าง

| | |
|---|---|
| สถานะ | ✅ ตกลงแล้ว |
| วันที่ | 2026-12-04 |
| แตะส่วนไหน | `build_installer.ps1` (ตัวเลือกสร้าง `.msixupload`) · manifest และไอคอน MSIX ใหม่ · การเช็ก/ดาวน์โหลดอัปเดต (`VersionChecker`, `UpdateDownloader`) · "เริ่มพร้อม Windows" (`StartupTask` แทน registry `Run` ในตัว Store) · `Docs/adr/0004` ใหม่ · หน้า privacy policy · README |
| เกี่ยวกับ | [[R-001]] (self-contained) · ADR-0003 (Inno Setup + `AppId` เดิม ยังใช้ต่อ) |

**คุณระบุ:**
> ลง microsoft store ครับ เพราะยังไม่ได้จัดการกับ certificate

**ผมเข้าใจว่า:**
1. เพิ่มช่องทางแจกจ่าย Microsoft Store แบบ MSIX full trust โดย Store เป็นผู้เซ็นแพ็กเกจ ไม่ต้องมี code-signing cert ของเรา ตัวติดตั้ง Inno และ GitHub release ยังออกควบคู่เหมือนเดิม
2. `build_installer.ps1` มีตัวเลือกสร้าง `.msixupload` ที่ยังไม่เซ็นสำหรับส่ง Store
3. ตัวที่ลง Store ปิดการเช็กและดาวน์โหลดอัปเดตจาก GitHub (Store อัปเดตให้ ตามกติกา Store) ตัว Inno ยังเช็กได้เหมือนเดิม
4. "เริ่มพร้อม Windows" ในตัวที่ลง Store ใช้ `StartupTask` ของ MSIX
5. มี manifest, ไอคอนตามขนาดที่ Store กำหนด และหน้า privacy policy (แอปอ่านข้อมูลบัญชี AI ในเครื่องและเชื่อมต่อเครือข่าย)
6. เพิ่ม ADR-0004 เปิดช่องทาง Store เพิ่ม โดยไม่ยกเลิก ADR-0003
7. ต้องติดตั้ง Windows SDK (`makeappx`, Windows App Certification Kit) บนเครื่อง build

**ไม่รวม:**
- การสมัคร Partner Center, จองชื่อแอป และส่ง submission เป็นของคุณ (ผมเขียนขั้นตอนให้) ชื่อ Identity/Publisher ใน manifest ใช้ค่าจาก Partner Center หลังจองชื่อ
- ไม่ยกเลิกตัวติดตั้ง Inno หรือ GitHub release
- ไม่ซื้อหรือจัดการ code-signing cert
- ไม่ย้ายการตั้งค่าและประวัติจากตัว Inno ไปตัว Store (สองตัวเก็บข้อมูลแยกกัน)
- ไม่แตะ firmware

**ตรวจรับเมื่อ:**
- [ ] build ด้วยตัวเลือก MSIX แล้วได้ `.msixupload` และผ่าน Windows App Certification Kit
- [ ] ติดตั้งทดสอบในเครื่อง (เซ็นด้วย cert ทดสอบเฉพาะเครื่อง) แล้ว tray, การดึง quota และจอ ESP32 ผ่าน COM ทำงาน
- [ ] ตัวที่ลง Store ไม่แสดงและไม่เรียกการเช็กอัปเดตจาก GitHub ส่วนตัว Inno ยังเช็กได้
- [ ] เปิด/ปิด "เริ่มพร้อม Windows" ในตัวที่ลง Store ได้ และ Windows Startup Apps แสดงตรงกัน
- [ ] Partner Center ตรวจผ่าน certification (คุณตรวจ)

- 2026-12-04 — คุณรับรอง R-030 และเลือกให้ข้อมูลตัว Store กับตัว Inno "แยกกัน (แนะนำ)"
- 2026-12-13 — โค้ดออกไปพร้อมรุ่น 2.2.0 (คำสั่งผู้ใช้: "commit push build release ได้เลยครับ" · เลือก "ปล่อยทั้ง branch" และรุ่น "2.2.0") ทั้งที่ Inspector ขั้น B และ Integrator ยังไม่ทำ · ตัว Store ยังไม่ได้ส่ง · release note `Docs/RELEASE_2.2.0.md`

## R-029 · หน้าจอเลือกมุมมองและรูปแบบสำหรับจอ ESP32

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับ (ฝั่ง Desktop เสร็จ · merge `6c15a35`, `9f7ee8d` · ส่วนรูปแบบผ่านบนบอร์ดแล้ว · มุมมองทีละ service รอ firmware R-004 ของ repo ESP32) |
| วันที่ | 2026-12-04 |
| แตะส่วนไหน | หน้าต่างใหม่ "ESP32 display" (เปิดจากเมนู Settings) · `AppSettings` (ค่าใหม่สองค่า) · ตัวส่ง serial (`DisplayFrame`/`DisplayFeed`) เพิ่มฟิลด์มุมมองและรูปแบบ · `docs/PROTOCOL.md` และ firmware ใน `D:\Dev\ESP32\AIMonitor` (นอก repo นี้: `ui.cpp` เพิ่มมุมมองทีละ service และรูปแบบแถบ) |
| เกี่ยวกับ | [[R-022]] (protocol v1) · [[R-027]] (มุมมอง) · [[R-028]] (รูปแบบ gauge/แถบ) · [[R-023]] (พักไว้) |

**คุณระบุ:**
> 029 - ให้มีหน้าจอสำหรับเลือกมุมมองต่างๆ และ theme สำหรับส่งไป esp32 ครับ

**ผมเข้าใจว่า:**
1. เพิ่มหน้าต่าง "ESP32 display" (Settings › ESP32 display…) มีสองตัวเลือก มีผลกับจอทันทีที่กด Apply/OK:
   - มุมมอง: ทีละชนิดโควตา (แบบที่บอร์ดแสดงตอนนี้ ค่าตั้งต้น) หรือทีละ service (หนึ่งหน้าต่อ service แสดงทุกหน้าต่างโควตาของ service นั้น)
   - รูปแบบ: gauge (แบบเดิม ค่าตั้งต้น) หรือแถบ (ความหมายเดียวกับ [[R-028]])
   ค่าที่เลือกแยกจากของหน้าหลักและ widget เพราะจอ 320×240 มีพื้นที่ต่างกัน
2. แอปส่งค่าที่เลือกไปกับ snapshot ทุกครั้ง เป็นฟิลด์เพิ่มใน protocol v1 (บอร์ดเดิมที่ไม่รู้จักฟิลด์นี้ยังทำงานเหมือนเดิม)
   บันทึกฟิลด์ใหม่ใน `docs/PROTOCOL.md`
3. แก้ firmware ให้วาดมุมมองทีละ service และรูปแบบแถบได้ ตามขนาดจอ 320×240 ทั้งแนวตั้งและแนวนอน
   build ด้วย PlatformIO แล้วให้คุณ flash และตรวจกับบอร์ดจริง
4. ปุ่มบนจอสัมผัสของบอร์ด (หมุนจอ, สลับธีมสว่าง/มืด, เปลี่ยนหน้า) ยังใช้ได้เหมือนเดิม

**ไม่รวม:**
- ไม่ส่ง credential หรือข้อมูลอื่นเพิ่ม (ตาม [[R-022]]) และไม่ทำ Wi-Fi ([[R-023]] ยังพักไว้)
- ไม่ย้ายการตั้งค่าการเชื่อมต่อ (เปิด/ปิด, พอร์ต) ออกจาก Settings เดิม
- ไม่ทำภาพจำลองหน้าจอบอร์ดในหน้าต่างนี้ และไม่ตั้งธีมสว่าง/มืดของบอร์ดจาก PC (ยังใช้ปุ่มบนบอร์ด)
- ไม่ flash บอร์ดแทนคุณ

**ตรวจรับเมื่อ:**
- [x] หน้าต่าง ESP32 display เลือกมุมมองและรูปแบบได้ ค่ายังอยู่หลังปิดเปิดแอป
- [x] กดเลือกแล้วจอบอร์ดเปลี่ยนภายใน 2 วินาทีโดยไม่ต้องรอ refresh (ตรวจกับรูปแบบ gauge/แถบ; มุมมองรอ firmware R-004)
- [ ] ทั้ง 4 แบบ (ชนิดโควตา/service × gauge/แถบ) บนบอร์ดจริง ทั้งแนวตั้งและแนวนอน ไม่มีข้อความทับหรือล้นจอ ค่าตรงกับแอป
- [ ] บอร์ดที่ยังเป็น firmware เดิมยังแสดงผลได้เหมือนเดิมเมื่อได้รับ snapshot ที่มีฟิลด์ใหม่
- [ ] build, tests และ format ผ่าน; firmware build ผ่าน; มีเทสต์ของ JSON ที่ส่ง — ฝั่ง Desktop ผ่านแล้ว (Release/Debug 0 warning · Domain 344, Application 333, Infrastructure 1,659, WPF 1,244 ผ่านทั้งหมด · ชุด R-029 รันซ้ำ 5 รอบผ่าน · format, verify_packages, verification 10 ผ่าน · `DisplayFrameChoiceTests` ตรวจ JSON ทั้ง 9 แบบ); ส่วน firmware build เป็นของ session ESP32

- 2026-12-04 — ผู้ใช้ตัดสินแบ่งงาน: "ฝั่ง Desktop ทำเฉพาะ Desktop" — firmware อยู่กับ session ของ repo `D:\Dev\ESP32\AIMonitor` (style = R-003 ของ repo นั้น เฟส 2, view = R-004 เฟส 3) repo นี้ไม่แก้โฟลเดอร์นั้น ข้อ 3 ใน "ผมเข้าใจว่า" และส่วน firmware ของเกณฑ์ข้อ 3–5 จึงตรวจเมื่อ session นั้น flash บอร์ดแล้ว · ฟิลด์ที่ตกลงกัน: `"style":"gauge"|"bar"` และ `"view":"quota"|"service"` แบบไม่บังคับ protocol ยังเป็น v1
- 2026-12-04 — ตามสัญญาฟิลด์ของ firmware: ค่าตั้งต้นของทั้งมุมมองและรูปแบบเป็น "Keep the board's choice" (ไม่ส่งฟิลด์ บอร์ดใช้ค่าที่จำไว้) แทนคำว่า "ค่าตั้งต้น quota/gauge" ในข้อ 1 ข้างบน (คำตัดสิน F4 ใน `Docs/SPEC_R029.md`)
- 2026-12-04 — ฝั่ง Desktop เสร็จตาม Agent Roster: Inspector A/B (gemini) · WO4 (Sonnet) · Test Author (Haiku) · Reviewer1 (Fable) ยอมรับ · Reviewer2 (gemini แทน Codex) ไม่พบข้อบกพร่อง · mutant 21 ตัว ที่รอดปิดหมด (คำตัดสิน F9–F14) · ข้อ 1 ให้คุณลองในแอป (เมนู Settings › ESP32 display… และปุ่ม "View and style…" ใน Settings) · ข้อ 2–4 ต้องรอบอร์ดที่มี firmware รองรับ style (R-003) และ view (R-004) ของ repo ESP32
- 2026-12-04 — คุณตรวจกับบอร์ดจริง (firmware R-003 style) แล้วตอบ: "ผ่านทั้งหมดครับ" — ติ๊กข้อ 1–2 · ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ · ข้อ 3 ผ่านเฉพาะ 2 จาก 4 แบบ (ทีละชนิดโควตา × gauge/แถบ) เพราะบอร์ดยังไม่รองรับ view · ข้อ 4 ตรวจกับ firmware เดิมไม่ได้แล้ว (บอร์ดเป็น firmware ใหม่) อ้างผลทดสอบ serial ของ session ESP32 ว่าเฟรมที่ไม่มี/มีฟิลด์ใหม่ยังได้ "ok" · ข้อ 3–5 ส่วน view ตรวจอีกครั้งเมื่อ firmware R-004 ลงบอร์ด
- 2026-12-04 — session ESP32 แจ้งว่าคุณพัก R-004 (view) ฝั่ง firmware ไว้ ยังไม่มีกำหนด · บอร์ดไม่สนฟิลด์ `view` จนกว่าจะเริ่มใหม่ (ส่งไปไม่เสียหาย) · หน้าต่างในแอปบอกไว้แล้วว่า "By service" ต้องใช้ firmware ที่รองรับ · ส่วน view ของข้อ 3–5 ค้างไว้จนกว่า R-004 กลับมา
- 2026-12-04 — ออกในรุ่น 2.1.0 (คำสั่งผู้ใช้: "commit, push, build, release เป็นรุ่น 2.1 ได้เลยครับ") · release note `Docs/RELEASE_2.1.0.md`

## R-028 · เลือกรูปแบบการแสดงผลเป็น gauge หรือแถบ ทั้งหน้าหลักและ widget

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับ 2026-12-04 · ออกใน 2.1.0 · เฟส 1 ตาม Agent Roster · spec `Docs/SPEC_R026_R028.md` · merge `d247702`) |
| วันที่ | 2026-12-04 |
| แตะส่วนไหน | `AppSettings` + `SettingsDialog` ส่วน Appearance (ค่าใหม่หนึ่งค่า) · `MainWindow.xaml` ส่วน gauge · control ใหม่สำหรับแถบ · `WidgetWindow` / `WidgetLayout` · `LiveSettingsApplier` · ScreenEvidence และเทสต์ |
| เกี่ยวกับ | [[R-025]] (gauge ของ widget) · [[R-026]] (ขนาด) · [[R-027]] (มุมมอง) · [[R-029]] (ใช้ความหมายเดียวกันกับจอ ESP32) |

**คุณระบุ:**
> 028 - ปรับ theme ได้ โดยเลือกเป็น guage หรือเป็น bar ทั้งหน้าหลักและ widget

**ผมเข้าใจว่า:**
เพิ่มค่า "รูปแบบ" ใน Settings › Appearance เลือกได้ Gauge (แบบเดิม ค่าตั้งต้น) หรือ Bar หนึ่งค่ามีผลทั้งหน้าหลักและ widget ทันทีโดยไม่ต้องเปิดแอปใหม่
- แบบ Bar: หนึ่งแถวต่อหนึ่งหน้าต่างโควตา มีชื่อ (และโลโก้ในมุมมองชนิดโควตา), แถบเปอร์เซ็นต์สีตามระดับเดิม, ตัวเลข %, คำระดับ/Locked/Stale
  และเวลารีเซ็ต (หน้าหลักใช้ข้อความรีเซ็ตเดิม widget ใช้นับถอยหลังแบบ [[R-025]])
- ไม่มีเปอร์เซ็นต์แสดง `--` แถบว่าง ไม่เดาค่า
- แบบ Bar ใช้พื้นที่สูงน้อยกว่า widget จึงแสดงได้หลายแถวกว่าในขนาดเดียวกัน ถ้าไม่พอให้แบ่งหน้าแบบเดิม ไม่ให้ตัวหนังสือทับกัน
- ธีมสว่าง/มืดเดิมยังแยกเป็นอีกค่าหนึ่ง ใช้ได้กับทั้งสองรูปแบบ

**ไม่รวม:**
- ไม่เปลี่ยนกราฟ ตาราง และ stat tile ในหน้าหลัก และไม่เปลี่ยน tray
- ไม่ทำรูปแบบอื่นนอกจาก gauge และ bar
- จอ ESP32 อยู่ใน [[R-029]]

**ตรวจรับเมื่อ:**
- [x] Settings › Appearance เลือก Gauge/Bar แล้วหน้าหลักและ widget เปลี่ยนทันที ค่ายังอยู่หลังปิดเปิดแอป
- [x] แบบ Bar แสดงค่า สีระดับ คำระดับ และเวลารีเซ็ตตรงกับแบบ Gauge ของหน้าต่างเดียวกัน
- [x] ใช้ได้กับทั้งมุมมองทีละ service และทีละชนิดโควตา ([[R-025]], [[R-027]])
- [x] widget ทุกขนาด (150×96 ถึง 300×300) ทั้งสองธีม ไม่มีข้อความทับหรือล้นกรอบ (ตรวจด้วยภาพ ScreenEvidence)
- [x] build, tests และ format ผ่าน

ผลทดสอบ: ดู R-026 (เฟสเดียวกัน) · รอบรีวิวพบและแก้แล้ว: preview ไม่ถึงหน้าหลัก (D16), สีแถบค้างหลังสลับธีม (D17) · แถวแบบย่อใน widget ไม่มีคำระดับและนับถอยหลังเมื่อพื้นที่ไม่พอ (D5) · ข้อ 1–2 ต้องให้คุณดูในแอปจริง
- 2026-12-04 — ข้อ 3 ส่วนหน้าหลักแบบชนิดโควตาทำในเฟส 2 (R-027) แล้ว: ภาพ ScreenEvidence `dashboard-quota-session-bar` ทั้งสองธีม
- 2026-12-04 — ออกในรุ่น 2.1.0 (คำสั่งผู้ใช้: "commit, push, build, release เป็นรุ่น 2.1 ได้เลยครับ") · release note `Docs/RELEASE_2.1.0.md`
- 2026-12-04 — คุณตรวจรับ: "26-28 รับรองครับ releaase ได้เลย" — ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ · ติ๊กเกณฑ์ที่เหลือตามนั้น

## R-027 · มุมมองตามผู้ให้บริการหรือตามประเภทโควตาในหน้าหลัก

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับ 2026-12-04 · ออกใน 2.1.0 · เฟส 2 ตาม Agent Roster · spec `Docs/SPEC_R027.md` · merge `5335678` + `bec4475` + `9c6a2a6`) |
| วันที่ | 2026-12-04 |
| แตะส่วนไหน | `MainWindow.xaml` แถบแท็บและส่วน gauge · `MainWindowViewModel` · `AppSettings` + `SettingsDialog` (ค่าใหม่หนึ่งค่า) · ใช้ตัวเลือกหน้าต่างของ `WidgetGauges` จาก [[R-025]] · เทสต์และ ScreenEvidence |
| เกี่ยวกับ | [[R-025]] (widget มีตัวเลือกนี้แล้ว) · [[R-028]] · [[R-029]] |

**คุณระบุ:**
> 027 - ให้มีตัวเลือกมุมมอง โดยเป็นมุมมองตามผู้ให้บริการ (แบบเดิม) หรือมุมมองตามประเภทของ Quota เช่นหน้าจอ session ให้มีรวมกันของ 5-hour session ของ claude, codex, antigravity

**ผมเข้าใจว่า:**
widget ทำได้แล้วใน [[R-025]] ข้อนี้จึงเป็นของหน้าหลัก: เพิ่มค่า "มุมมอง" ใน Settings เลือกได้ ตามผู้ให้บริการ (แบบเดิม ค่าตั้งต้น) หรือตามประเภทโควตา
- ตามประเภทโควตา: แท็บด้านบนเป็น Session / Weekly / Other (มีเฉพาะที่มีข้อมูล) แทนแท็บ Claude / Codex / Antigravity
  แต่ละแท็บรวม gauge ของทุก service ที่ตั้งค่าแล้ว จัดกลุ่มตาม service พร้อมโลโก้ แสดง**ทุก**หน้าต่างของประเภทนั้น
  (เช่น Weekly ของ Claude มีทั้ง Weekly และ Weekly Fable, Session ของ Antigravity มีทุก model group) เพราะหน้าหลักมีพื้นที่พอ
- service ที่ไม่มีข้อมูลแสดง `--` พร้อมเหตุผลแบบ [[R-025]]
- ส่วนอื่นของหน้าหลัก (กราฟ, ตาราง, stat tile, รายละเอียดเพิ่มเติม) เป็นข้อมูลราย service จึงไม่แสดงในมุมมองนี้
  ผู้ใช้สลับกลับมุมมองตามผู้ให้บริการเพื่อดูได้
- ค่านี้แยกจากค่าการจัดหน้าของ widget ใน [[R-025]]

**ไม่รวม:**
- ไม่เปลี่ยนวิธีดึงข้อมูล การ refresh และ tray
- ไม่รวมกราฟหรือตัวเลข usage ข้าม service
- จอ ESP32 อยู่ใน [[R-029]]

**ตรวจรับเมื่อ:**
- [x] Settings มีตัวเลือกมุมมอง สลับแล้วหน้าหลักเปลี่ยนทันที ค่ายังอยู่หลังปิดเปิดแอป
- [x] แท็บ Session มี 5-hour session ของ Claude, Codex และ Antigravity รวมกัน; แท็บ Weekly มีทุกหน้าต่างรายสัปดาห์ ค่าตรงกับมุมมองตามผู้ให้บริการ
- [x] service ที่ไม่มีข้อมูลแสดง `--` กับเหตุผล
- [x] หน้าต่างหลักที่ขนาดเล็กสุดและขนาดปกติ ทั้งสองธีม ไม่มีข้อความทับ (ตรวจด้วยภาพ ScreenEvidence)
- [x] build, tests และ format ผ่าน
- 2026-12-04 — ทดสอบแล้ว: Release build 0 warning · tests Domain 344, Application 311 (+25), Infrastructure 1,659, WPF 1,174 (+68) ผ่านทั้งหมด · MainViewTests/QuotaViewRenderTests 5 รอบติด 42/42 · `dotnet format --verify-no-changes` ผ่าน · `pwsh scripts/verify_packages.ps1` ผ่าน · verification 10 OK · ScreenEvidence 102 ภาพ
- เกณฑ์ข้อ 2–3 ติ๊กจากเทสต์อัตโนมัติ (`QuotaPagesTests`, `MainViewTests`: ค่าบนหน้า quota เท่ากับมุมมองตามผู้ให้บริการ, service ที่ error แสดง `--` + เหตุผล) และภาพ `dashboard-quota-session/weekly/error/empty`; ข้อ 1 (สลับแล้วเปลี่ยนทันที ค่าอยู่หลังปิดเปิดแอป) รอคุณตรวจในแอป
- ข้อ 4: ภาพ quota ที่ขนาดปกติและ 300 px ทั้งสองธีมไม่มีข้อความทับในส่วน gauge (หัวกลุ่มยาวตัดด้วย "…") — แถบหัวหน้าต่าง (ชื่อแอปชนปุ่ม Widget) ที่ 300 px เป็นของเดิมก่อน R-027 ไม่อยู่ในข้อนี้
- Workflow: spec → Inspector A (opencode kimi-k3.1-pro แทน Codex ที่หมดโควตา) → WO4 Sonnet 5.5 ∥ Test Author qwen3.8-flash → Reviewer1 Fable 5.2 ∥ Reviewer2 opencode gemini-4-hydrogen (แทน Codex ตามคำสั่งผู้ใช้) → คำตัดสิน E1–E20 → Inspector B (เริ่มด้วย gemini เครดิตหมดกลางทาง ต่อด้วย kimi) mutant 25/25 ถูกจับหลังเพิ่มเทสต์ E20 → Integrator Sonnet 5.5 · Test Author ได้รันเทสต์กับโค้ดจริงในรอบ 3–4 (หลังเทสต์ชุดหลักเขียนจาก spec แล้ว)
- 2026-12-04 — ออกในรุ่น 2.1.0 (คำสั่งผู้ใช้: "commit, push, build, release เป็นรุ่น 2.1 ได้เลยครับ") · release note `Docs/RELEASE_2.1.0.md`
- 2026-12-04 — คุณตรวจรับ: "26-28 รับรองครับ releaase ได้เลย" — ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ · ติ๊กเกณฑ์ที่เหลือตามนั้น

## R-026 · ย่อขนาด gauge ในหน้าหลักได้

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับ 2026-12-04 · ออกใน 2.1.0 · เฟส 1 ตาม Agent Roster · spec `Docs/SPEC_R026_R028.md` · merge `d247702`; แก้ชื่อทับในเฟส 2 · E18b ใน `Docs/SPEC_R027.md`) |
| วันที่ | 2026-12-04 |
| แตะส่วนไหน | `MainWindow.xaml` ส่วน gauge (ตอนนี้สูงคงที่ 190) · `GaugeControl` · `AppSettings` + `SettingsDialog` ส่วน Appearance (ค่าใหม่หนึ่งค่า) · ScreenEvidence และเทสต์ |
| เกี่ยวกับ | [[R-027]] · [[R-028]] |

**คุณระบุ:**
> 026 - ให้มีการปรับย่อขนาดของ guage ได้ครับ เนื่องจากหน้าจอย่อได้จำกัด

**ผมเข้าใจว่า:**
gauge ในหน้าหลักสูงคงที่ 190 px ทำให้หน้าต่างที่เล็กลงต้องเลื่อนดู จึงเพิ่มค่า "ขนาด gauge" ใน Settings › Appearance
เลือกได้ Large (190 แบบเดิม ค่าตั้งต้น) / Medium / Small มีผลทันที
- ขนาดเล็กลงทำให้ใส่ gauge ต่อแถวได้มากขึ้นและการ์ดเตี้ยลง ตัวเลข ชื่อ คำระดับ และเวลารีเซ็ตย่อตามสัดส่วนแต่ยังอ่านได้
- ถ้าเลือกรูปแบบ Bar ([[R-028]]) ค่านี้ใช้กับความสูงของแถบด้วย

**ไม่รวม:**
- widget ไม่เกี่ยว เพราะ gauge ของ widget ย่อตามขนาดหน้าต่างอยู่แล้ว
- ไม่เปลี่ยนขนาดต่ำสุดของหน้าต่างหลัก (300×220) ขนาดตัวอักษรของส่วนอื่น และกราฟ

**ตรวจรับเมื่อ:**
- [x] Settings › Appearance เลือก Large/Medium/Small แล้ว gauge ในหน้าหลักเปลี่ยนขนาดทันที ค่ายังอยู่หลังปิดเปิดแอป
- [x] ที่ Small หน้าต่างหลักแสดง gauge ของแต่ละแท็บได้ครบในความสูงที่น้อยกว่า Large ชัดเจน
- [x] ทุกขนาด ทั้งสองธีม ไม่มีข้อความทับหรือล้นการ์ด (ตรวจด้วยภาพ ScreenEvidence)
- [x] build, tests และ format ผ่าน

ผลทดสอบ (2026-12-04, Release, หลัง merge `d247702`): build 0/0 · เทสต์ 344 + 286 + 1,659 + 1,106 = 3,395 ผ่าน (เพิ่มจากก่อนเฟส 104 ข้อ) · format สะอาด · verify_packages และ verification (10) ผ่าน · ScreenEvidence 88 ภาพ: Large/Medium/Small และ Bar ทั้งสองธีมไม่มีข้อความทับ ภาพเดิม 58 จาก 60 ตรงกับก่อนแก้ทุกพิกเซล (ต่างเฉพาะ `settings-*` ที่มีกลุ่ม Appearance ใหม่) · ข้อ 1–2 ต้องให้คุณดูในแอปจริง

หมายเหตุ (คำตัดสิน D1): ขนาดเล็กลง**ไม่**ทำให้ได้ gauge ต่อแถวมากขึ้น เพราะแต่ละกลุ่มแสดงครบในแถวเดียวอยู่แล้ว สิ่งที่ได้คือความสูงที่ลดลง (Large 190 → Medium 150 → Small 110 px) — ข้อความ "ใส่ gauge ต่อแถวได้มากขึ้น" ข้างบนจึงไม่ถูก

**Workflow:** ตาม Agent Roster — Coding Owner (Opus 5.5) spec · Inspector A/B (Codex GPT-6-Sol) · Writing Owner 4 (Claude Sonnet 5.5) · Test Author (opencode qwen3.8-flash) · Reviewer1 (Claude Fable 5.2 — Agent tool ไม่มี 5.1) · Reviewer2 (Codex GPT-6.1-Sol) · Integrator (Claude Sonnet 5.5)

- 2026-12-04 — ไม่ผ่าน: ภาพ `dashboard-quota-weekly-small` ของเฟส 2 แสดงว่าที่ขนาด Small ชื่อหน้าต่างยาว (เช่น "Gemini Models · Weekly") ทับเส้นวงโค้ง ภาพเฟส 1 ใช้แต่แท็บ Claude ที่ชื่อสั้นจึงไม่เห็น — กลับเป็น 🔨
- 2026-12-04 — แก้แล้ว (E18b): ชื่อในวงโค้งตัดบรรทัดตามช่องว่างภายในวงโค้งของแต่ละบรรทัด ยาวเกินสองบรรทัดจึงใส่ "…" — Large: "Gemini / Models · Session" ไม่ทับแล้ว · Small ที่มีบรรทัดรองใต้ชื่อเหลือบรรทัดเดียว จึงเป็น "Gemini…" (ผู้ใช้เลือกคงไว้ 2026-12-04: "ให้คงไว้ได้ครับ") · ภาพ Large/Medium อื่นเหมือนเดิมทุก pixel
- 2026-12-04 — ออกในรุ่น 2.1.0 (คำสั่งผู้ใช้: "commit, push, build, release เป็นรุ่น 2.1 ได้เลยครับ") · release note `Docs/RELEASE_2.1.0.md`
- 2026-12-04 — คุณตรวจรับ: "26-28 รับรองครับ releaase ได้เลย" — ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ · ติ๊กเกณฑ์ที่เหลือตามนั้น

## R-025 · widget แสดงผลแบบจอ ESP32

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับ 2026-12-04 · branch `agent/claude-r025-widget-esp32` `23186fa`) |
| วันที่ | 2026-11-28 |
| แตะส่วนไหน | `WidgetWindow.xaml(.cs)` · `WidgetViewModel` · `WidgetLayout` · `GaugeControl` (เพิ่มส่วนแสดงผลแบบเลือกเปิด) · เมนูคลิกขวาของ widget · `SettingsDialog` ส่วน Widget + `AppSettings` (ค่าใหม่หนึ่งค่า) · โลโก้ service จาก `assets/` (`claude Icon.png`, `codex.png`, `antigravity.jpeg`) เป็น resource ของ WPF · `THIRD-PARTY-NOTICES.md` · เทสต์ของ widget และ ScreenEvidence |
| เกี่ยวกับ | [[R-022]] (หน้าจอต้นแบบ: `D:\Dev\ESP32\AIMonitor\src\ui.cpp`) · PAR-019/PAR-020 (widget เดิม) |

**คุณระบุ:**
> ดึงข้อมูลหน้าจอจาก D:\Dev\ESP32\AIMonitor มาเพื่อปรับปรุงงานแสดงผลบน widget ครับ

คำตอบเพิ่มเติม (2026-11-28): จัดหน้า "ทำได้ทั้งสองแบบ" · ส่วนที่เอา "คำระดับใต้ตัวเลข, นับถอยหลังทุก gauge, แถบเวลาที่เหลือ, โลโก้ + กรอบ service"

**ผมเข้าใจว่า:**
1. **เลือกการจัดหน้าได้สองแบบ** ใน Settings › Widget: "ทีละ service" (แบบเดิม ค่าตั้งต้น) และ "ทีละชนิดโควตา" (แบบจอ ESP32)
   - ทีละชนิดโควตา: หน้า Session, Weekly และ Other (มีเฉพาะหน้าที่มีข้อมูล) แต่ละหน้ามี service ละหนึ่ง gauge
     เลือกหน้าต่างตามกติกาเดียวกับบอร์ด: ชื่อตรงกับหน้าพอดี ("Weekly" ไม่ใช่ "Weekly Fable") ถ้าไม่มีใช้หน้าต่างแรกของชนิดนั้น
     และแสดงชื่อย่อยตัวเล็กใต้ชื่อ service (เช่น model group ของ Antigravity)
   - service ที่ตั้งค่าแล้วแต่ไม่มีข้อมูลหรือ error แสดง `--` พร้อมเหตุผลสั้น ๆ ทุกหน้า แบบบอร์ด service ที่ยังไม่ได้ตั้งค่าไม่แสดง
   - หัว widget แสดงชื่อหน้า (Session / Weekly / Other) แทนชื่อ service ส่วน ‹ › การหมุนทุก 4 วินาที และเมนู Show
     ใช้เลือกหน้าแทนเลือก service
2. **ส่วนจากจอ ESP32 ที่ใช้ในทั้งสองแบบ:**
   - คำระดับใต้ตัวเลขในวงโค้ง: Normal / High / Very high / Critical ตามสีเดิม, `Locked` เมื่อหน้าต่างถูกล็อก, `Stale` สีเทาเมื่ออ่านรอบล่าสุดไม่สำเร็จ
   - นับถอยหลังถึงรีเซ็ตใต้ทุก gauge เดินทุกวินาที: หน้าต่าง 5 ชั่วโมงเป็น `2h 05m 09s` หน้าต่างรายสัปดาห์เป็น `3d 04h 12m`
     ไม่มีเวลารีเซ็ตก็ไม่แสดง
   - แถบเวลาที่เหลือใต้นับถอยหลัง เต็มเมื่อหน้าต่างเพิ่งเริ่มแล้วหดจนหมดตอนรีเซ็ต ใช้ความยาว 5 ชั่วโมงหรือ 7 วัน
     หน้าต่างที่ไม่รู้ความยาวไม่วาดแถบ (ไม่เดา)
   - กรอบมนรอบแต่ละ gauge และโลโก้ของ service: แบบทีละชนิดโควตาอยู่หน้าชื่อ service ใต้วง แบบทีละ service อยู่หน้าชื่อในหัว widget
     Claude, Codex, Antigravity ใช้ไฟล์โลโก้ชุดเดียวกับบอร์ด service อื่นใช้วงกลมกับอักษรตัวแรก
3. ขนาดเล็กลงจนไม่พอ ให้ตัดส่วนที่เพิ่มออกตามลำดับ แถบเวลา → นับถอยหลัง → คำระดับ ก่อนลดจำนวน gauge
   ไม่ให้ตัวหนังสือทับกัน (เหมือนหลักเดิมของ widget)

**ไม่รวม:**
- ไม่เปลี่ยนหน้าต่างหลัก, gauge ในแท็บ, tray และข้อมูลที่ส่งไปบอร์ด ESP32
- ไม่เอาปุ่มหมุนจอ, ปุ่มสลับธีม, นาฬิกา และ "no update Nm" ของบอร์ดมาใส่ (widget ใช้ธีมของแอปและบรรทัด "updated … ago" เดิม)
- ไม่เปลี่ยนขนาดต่ำสุด/สูงสุดของ widget (150×96 ถึง 300×300) และไม่แก้ firmware ของบอร์ด
- ไม่เปลี่ยนค่าตั้งต้นของผู้ใช้เดิม: อัปเกรดแล้ว widget ยังเป็นแบบทีละ service จนกว่าจะเลือกเอง

**ตรวจรับเมื่อ:**
- [x] Settings › Widget มีตัวเลือกการจัดหน้า สลับแล้ว widget เปลี่ยนทันที และค่าที่เลือกยังอยู่หลังปิดเปิดแอป
- [x] แบบทีละชนิดโควตา: หน้า Session และ Weekly มี gauge ของทุก service ที่ตั้งค่าแล้ว เรียงเหมือนบอร์ด ไม่มีหน้าต่างเฉพาะรุ่นอย่าง Weekly Fable; ‹ › การหมุน และเมนู Show เปลี่ยนหน้าได้
- [x] ทั้งสองแบบ: gauge มีกรอบ โลโก้ คำระดับ นับถอยหลังที่เดินทุกวินาที และแถบเวลาที่เหลือ ค่าตรงกับหน้าต่างหลักของแอป
- [x] service ที่ไม่มีข้อมูลแสดง `--` กับเหตุผล ไม่มีค่าที่เดาขึ้นมา
- [x] ที่ 150×140, 230×175 และ 300×300 ทั้งธีมสว่างและมืด ไม่มีข้อความทับหรือล้นกรอบ (ตรวจด้วยภาพ ScreenEvidence)
- [x] build, tests และ format ผ่าน; มีเทสต์ของการเลือกหน้าต่างต่อหน้า การตัดส่วนเมื่อพื้นที่ไม่พอ และรูปแบบนับถอยหลัง

ผลทดสอบของผม (2026-11-28, Release): build 0/0 · เทสต์ 344 + 267 + 1,659 + 1,021 = 3,291 ผ่าน · format สะอาด · verify_packages และ verification (10) ผ่าน · ภาพ ScreenEvidence `widget-*` และ `widget-quota-{session,weekly}-*` ทั้งสามขนาดสองธีม: ไม่มีข้อความทับหรือล้นกรอบ ชื่อที่ยาวเกินช่องตัดท้ายด้วย "…" (เช่น "Antigravity" ที่ 230 กว้าง) · ข้อ 1–4 เทสต์ระดับ ViewModel ผ่านแล้ว (`WidgetBehaviourTests`, `WidgetGaugeTests`, `SettingsViewModelTests`, `LiveSettingsApplierTests`) แต่ต้องให้คุณดูในแอปจริง

**ข้อยกเว้น workflow (ผู้ใช้ตัดสิน 2026-11-28):** "Claude เขียนเองทั้งหมด" — Coding Owner (Claude Code, Opus 5.5) เขียนและทดสอบเอง ไม่มีผู้ตรวจอิสระ

**ความคืบหน้า:**
- 2026-11-28 — เฟส 1 (ส่วนที่ใช้ทั้งสองแบบ) บน branch `agent/claude-r025-widget-esp32`: gauge มีกรอบ คำระดับ นับถอยหลัง และแถบเวลา; โลโก้อยู่หน้าชื่อ service ในหัว widget; บรรทัดระดับและบรรทัดรีเซ็ตใต้ gauge เดิมถูกแทนด้วยของในแต่ละ gauge; ตรวจด้วยภาพ ScreenEvidence `widget-*` (ใส่เวลารีเซ็ตให้เฉพาะภาพ widget)
- 2- 2026-12-04 — ผู้ใช้ตรวจรับ: "024,025 โอเคแล้วครับ" (ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ)
026-11-28 — เฟส 2 (แบบทีละชนิดโควตา): ค่า `WidgetPages` ("service" ค่าตั้งต้น / "quota") ใน Settings › Widget mode มีผลทันทีและบันทึกได้; หน้า Session / Weekly / Other สร้างจากชุดข้อมูลเดียวกับที่ส่งให้บอร์ด (`TrayReadings`) จึงมี Stale เมื่ออ่านไม่สำเร็จ; หัว widget เป็นชื่อหน้า; ‹ ›, การหมุน และเมนู Show เปลี่ยนหน้า; หน้าที่ไม่มีบรรทัดย่อยเลยใช้บรรทัดเดียวใต้ชื่อ

## R-024 · ชื่อโปรแกรมที่ผู้ใช้เห็นเป็น "AIMonitor"

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับ 2026-12-04 · release 2.0.5 tag `v2.0.5` → `bbad6bc`) |
| วันที่ | 2026-11-23 |
| แตะส่วนไหน | title ของหน้าต่าง (`MainWindow`, `UsageLogDialog`, `AboutDialog`, `UpdateProgressWindow`) · tray (`TrayIconHost`, `TrayText`, balloon ใน `MainWindowViewModel`) · `AboutViewModel` · หัวรายงาน (`ReportModels`) · `Directory.Build.props` `Product` · `Description` ของ WPF csproj · `installer/AIMonitor2.iss` · `README.md` / `THIRD-PARTY-NOTICES.md` · เทสต์ที่อ้างข้อความเหล่านี้ |
| เกี่ยวกับ | [[R-022]] (ออกแทนไฟล์ใน 2.0.5) |

**คุณระบุ:**
> ผมข้อแก้เพิ่มเติมใน build 2.0.5 คือเปลี่ยนชื่อโปรแกรมเป็น AIMonitor เฉยๆ ทั้ง Title Bar, Icon โปรแกรม และส่วนอื่นๆ ตอนนี้มีคำว่า AIMonitor 2.0 และ AI Usage Monitor

คำตอบเพิ่มเติม (2026-11-23): "เฉพาะชื่อที่เห็น" · "แทนไฟล์ใน 2.0.5" · "ผมเขียนเองทั้งหมด" · "รับรอง"

**ผมเข้าใจว่า:**
ทุกข้อความที่ผู้ใช้เห็นซึ่งตอนนี้เป็น "AIMonitor 2.0" หรือ "AI Usage Monitor" เปลี่ยนเป็น "AIMonitor": title bar ทุกหน้าต่าง,
tooltip/balloon ของ tray, หน้า About, หัวรายงาน usage log, ชื่อใน Task Manager/Properties (`Product`), ชื่อ shortcut ใน Start menu
และ desktop, ชื่อใน Apps & features และหน้าจอตัวติดตั้ง ตอนอัปเกรดตัวติดตั้งลบ shortcut ชื่อเดิม "AI Usage Monitor"
ออกให้ ออกโดย build 2.0.5 ใหม่แทนไฟล์ใน release 2.0.5 เดิม (ย้าย tag `v2.0.5`)

**ไม่รวม:**
- ไม่เปลี่ยนชื่อไฟล์และชื่อภายใน: `AIUsageMonitor.exe`, โฟลเดอร์ติดตั้ง, `%LOCALAPPDATA%\AIUsageMonitor`, Run key, mutex,
  DPAPI entropy, User-Agent, ชื่อไฟล์ Setup/asset ของ release และ AppId ของตัวติดตั้ง
- ไม่เปลี่ยนรูปไอคอน (`assets/icon.ico`)
- ไม่แก้เอกสารประวัติเดิม (`Docs/RELEASE_2.0.x.md` รุ่นก่อน, `Docs/REVIEW_*`, spec เก่า)

**ตรวจรับเมื่อ:**
- [x] title bar ของหน้าต่างหลัก, Usage Log, About และ Update เป็น "AIMonitor" ไม่มี "2.0" หรือ "AI Usage Monitor"
- [x] tray tooltip และ balloon ใช้ "AIMonitor"
- [x] Start menu/desktop shortcut และ Apps & features เป็น "AIMonitor"; อัปเกรดทับแล้ว shortcut ชื่อเดิมหายไป
- [x] ค่าตั้ง, API key ที่เก็บไว้ และการเปิดตอนเข้า Windows ยังทำงานเหมือนเดิมหลังอัปเกรด
- [x] build, tests และ format ผ่าน; `grep` ไม่พบ "AI Usage Monitor" หรือ "AIMonitor 2.0" ในข้อความที่ผู้ใช้เห็นใน `src/` และ `installer/`

ผลทดสอบของผม (2026-11-23, Release): build 0/0 · เทสต์ 344 + 267 + 1,659 + 988 = 3,258 ผ่าน (แก้ assertion ของข้อความ 4 จุด: About, tray tooltip, หัวรายงาน 2 ที่) · format สะอาด · verification OK · grep ใน `src/` เหลือเฉพาะ "AI Quota & Usage Monitor" ในคำอธิบาย Readme (ไม่ใช่ชื่อโปรแกรม) และใน `installer/` เหลือเฉพาะชื่อเดิมที่ใช้ลบ shortcut เก่า · exe มี Product และ FileDescription = "AIMonitor" (เพิ่ม `AssemblyTitle` เพราะ Task Manager แสดงค่านี้) ชื่อไฟล์ยังเป็น `AIUsageMonitor.exe` · ข้อ 1–4 ต้องให้คุณดูในแอปจริงหลังติดตั้งทับ

**ข้อยกเว้น workflow (ผู้ใช้ตัดสิน 2026-11-23):** "ผมเขียนเองทั้งหมด" — Coding Owner (Claude Code, Opus 5.5) เขียนและทดสอบเอง ไม่มีผู้ตรวจอิสระ

**ความคืบหน้า:**
- 2026-11-23 — commit `1d5ea68`; push `main`, `v2` และย้าย tag `v2.0.5` จาก `730f47b` ไป `1d5ea68` (force เฉพาะ tag ตามที่ผู้ใช้เลือก "แทนไฟล์ใน 2.0.5"); CI ของ tag และ `main` ผ่าน; แทนไฟล์ใน release 2.0.5 (`--clobber`) และเปลี่ยนชื่อ release เป็น "AIMonitor 2.0.5"; digest ตรงกับไฟล์ในเครื่อง
- 2- 2026-12-04 — ผู้ใช้ตรวจรับ: "024,025 โอเคแล้วครับ" (ยืนยันโดยรวม ไม่ได้รายงานผลรายข้อ) · หมายเหตุ: ก่อนหน้านั้นภาพที่ผู้ใช้ส่งมาจากแอปที่ติดตั้งในเครื่อง (build `b818a80` ก่อนลบ badge) ยังมี "2.0" — release 2.0.5 ปัจจุบันไม่มีแล้ว ผู้ใช้เลือกติดตั้งซ้ำภายหลัง
026-11-23 — ผู้ใช้แจ้ง "ยังมีคำว่า AIMonitor 2.0 อยู่บริเวรณใต้เมนูครับ": ส่วนหัวของหน้าต่างหลักมี badge "2.0" เป็น TextBlock แยก (`MainWindow.xaml`) grep ชื่อเต็มจึงไม่เจอ → ลบ badge; ตรวจด้วยภาพ ScreenEvidence `dashboard-claude-light` และ `about-version-light`

## R-023 · จอ ESP32 แสดงข้อมูลได้โดยไม่ต้องเปิด PC

| | |
|---|---|
| สถานะ | 🕐 รอยืนยัน (ผู้ใช้สั่งพักไว้ก่อน 2026-11-23) |
| วันที่ | 2026-11-23 |
| แตะส่วนไหน | ส่วนใหญ่เป็น firmware นอก repo นี้ (`D:\Dev\ESP32\AIMonitor`) · ฝั่งแอปน้อย (`DisplayFrame`/`DisplayFeed`) |
| เกี่ยวกับ | [[R-022]] |

**คุณระบุ:**
> ทำงานปรกติครบทุกอย่างครับ แต่เพิ่มส่วนพักข้อมูลไว้ สำหรับทำงานแบบไร้สายผ่านได้ไหมครับ อนาคตผมต้องการให้บอร์ดเชื่อมกับ wifi แล้วดึงข้อมูลผ่าน wifi
> ถ้าเปลี่ยนแนวคิดเป็นส่งข้อมูล login ไปในการเชื่อมครั้งแรก บอร์ดจะใช้ข้อมูล session นั้นได้ไหมครับ
> อยากได้จอข้อมูลโดย PC ไม่ได้เปิดครับ
> พักไว้ก่อนครับ

**ที่คุยกันแล้ว (ยังไม่ตัดสิน):**
- ส่ง session ของ Claude Code ที่ PC ใช้อยู่ไปให้บอร์ด → ใช้ได้จน token หมดอายุ ถ้าบอร์ดต่ออายุเอง refresh token จะถูกเปลี่ยน
  ทำให้ Claude Code บน PC ถูก logout; Codex/AGY/ccusage ดึงจากบอร์ดไม่ได้อยู่ดี → ไม่แนะนำ
- ทาง A: บอร์ดจำเฟรมล่าสุดลง flash, ตอน PC ปิดแสดงค่าล่าสุดพร้อมเวลาข้อมูล และถือว่า reset เมื่อถึงเวลา reset (ประมาณ);
  ไม่มี credential บนบอร์ด · ไม่รู้การใช้งานจากที่อื่นระหว่าง PC ปิด
- ทาง B: แอปสร้าง login Claude แยกสำหรับบอร์ดแล้วส่งทาง USB ครั้งแรก บอร์ดดึง % ของ Claude เองได้ตลอด;
  เฉพาะ Claude · endpoint ไม่มีเอกสาร · ต้องเปิด flash encryption · ต้องยกเลิกข้อ "ไม่ส่ง credential" ของ R-022
- ทางเลือกเดิมสำหรับ Wi-Fi ตอน PC เปิด: HTTP ในวงแลน / MQTT / ไฟล์ JSON + รหัสจับคู่หรือไม่ — ยังไม่ได้ตอบ

## R-022 · ส่งค่าโควตาไปแสดงบนจอ ESP32 ผ่าน USB Serial

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจกับบอร์ดจริง 2026-11-23 · commit `9bd6938` · ออกใน 2.0.5) |
| วันที่ | 2026-11-23 |
| แตะส่วนไหน | tray readings (`ITrayReadingsSink` / `MainWindowViewModel.AttachTray`) · composition root (`App.xaml.cs`) · `AppSettings` + `SettingsDialog` · ตัวเขียน serial ใหม่ · dependency `System.IO.Ports` |
| เกี่ยวกับ | firmware และ protocol อยู่นอก repo นี้: `D:\Dev\ESP32\AIMonitor` (`docs/PROTOCOL.md` v1) |

**คุณระบุ:**
> อ่าน D:\Dev\Apps\AIMonitor2.0 แล้วประเมินวิธี port ลง Esp32 ครับ
> อย่างนั้นโอเคครับ เชื่อมกับ AIMonitor ได้เลย

บริบท (2026-11-23): port ทั้งแอปลง ESP32 ไม่ได้ เพราะ Codex (`codex app-server`), AGY (`agy.exe`) และ transcript ของ Claude
อ่านได้บน PC เท่านั้น และ OAuth token ของ Claude หมดอายุโดยแอปตั้งใจไม่ refresh เอง ผู้ใช้จึงเลือกให้ PC เป็นแหล่งข้อมูล
และ ESP32 (ESP32-2432S028 จอสัมผัส 2.8") เป็นจอแสดงผล firmware ทำเสร็จและทดสอบกับข้อมูลจำลองแล้ว

**ผมเข้าใจว่า:**
ทุกครั้งที่แอปได้ค่าโควตาใหม่ (ข้อมูลชุดเดียวกับที่ส่งให้ tray) ให้ส่งค่าเหล่านั้นเป็น JSON หนึ่งบรรทัดทาง USB serial
ตาม protocol v1 ไปยังจอ ESP32 และส่งซ้ำเป็น heartbeat อย่างน้อยทุก 60 วินาที เปิด/ปิดและเลือกพอร์ต (หรือหาอัตโนมัติ
ด้วย `ping` → `pong aimonitor-cyd 1`) ได้ใน Settings ค่าเริ่มต้นคือปิด การเชื่อมต่อหลุด/เสียบใหม่ต้องต่อเองได้
โดยแอปไม่ค้างหรือแสดง error รบกวน และ tray ต้องทำงานเหมือนเดิมทุกอย่าง (รวม balloon `ITrayNotifier`)

**ไม่รวม:**
- ไม่ส่ง token, credential, account หรือข้อมูลอื่นนอกจากชื่อ service, ชื่อหน้าต่าง, %, severity, เวลา reset, stale/error/lock
- ไม่ทำ Wi-Fi/เครือข่าย และไม่แก้ firmware ใน repo นี้
- ไม่เปลี่ยนหน้าตาหรือพฤติกรรมของ dashboard, widget และ tray

**ตรวจรับเมื่อ:**
- [x] เปิดใช้ใน Settings แล้ว จอ ESP32 แสดงค่าโควตาตรงกับ tray ภายในหนึ่งรอบ refresh
- [x] ชื่อหน้าต่างแยกกันได้ตามกฎ `t` ใน `docs/PROTOCOL.md` (เช่น `Session`, `Weekly`, `Weekly Fable`) ไม่มีชื่อซ้ำกำกวม
- [x] ค่าที่ไม่มีเปอร์เซ็นต์ส่งเป็น `null` (จอแสดง `--`) ไม่ส่ง 0 แทน
- [x] ส่ง heartbeat ซ้ำอย่างน้อยทุก 60 วินาทีแม้ไม่มี refresh ใหม่
- [x] ถอดสาย/เสียบใหม่/พอร์ตถูกโปรแกรมอื่นใช้ → แอปไม่ค้าง ไม่ crash และกลับมาส่งเองเมื่อพอร์ตว่าง
- [x] เปิดพอร์ตโดยปิด DTR/RTS (บอร์ดไม่รีเซ็ตทุกครั้งที่เชื่อมต่อ)
- [x] ปิดใช้ (ค่าเริ่มต้น) → ไม่เปิดพอร์ตใด ๆ เลย
- [x] tray icon, เมนู และ balloon ครั้งแรกทำงานเหมือนเดิม
- [x] build, tests และ format ตาม `Docs/TESTING.md` ผ่าน · บันทึกเหตุผลและ license ของ `System.IO.Ports` (MIT)

**ข้อยกเว้น workflow (ผู้ใช้ตัดสิน 2026-11-23):** ผู้ใช้เลือก "ผมเขียนเองทั้งหมด" — Coding Owner (Claude Code, Opus 5.5)
เขียนทั้ง spec, โค้ดและเทสต์เอง ไม่ผ่าน Writing Owner, Test Author, Inspector และ Reviewer ตาม §5.8 จึงไม่มีผู้ตรวจอิสระ

**เหตุผลของ dependency:** `System.IO.Ports` 10.0.0 (Microsoft / .NET Foundation, MIT) — .NET 10 base library ไม่มี serial port
ทางเลือกคือ P/Invoke `CreateFile`/`SetCommState` เอง ซึ่งโค้ดมากกว่าและเสี่ยงกว่า; ใช้เฉพาะใน Infrastructure (`SerialPortDisplayPort`)
`dotnet list package --vulnerable --include-transitive` ไม่พบ advisory

**ความคืบหน้า:**
- 2026-11-23 — เพิ่ม `DisplayFeed` + port `ISerialDisplayPort` (Application), `SerialPortDisplayPort` (Infrastructure),
  `DisplayFrame`/`DisplayReadingsSink`/`DisplayPortOption` + `MainWindowViewModel.AttachDisplay` + กลุ่ม "ESP32 desk display"
  ใน Settings (Presentation), `AppSettings.EspDisplayEnabled`/`EspDisplayPort`; อัปเดต `Docs/ARCHITECTURE.md` §8/§13,
  `README.md`, `THIRD-PARTY-NOTICES.md`
- ผลทดสอบของผม (Debug, uncommitted บน `729fcaf`): build 0/0 · format สะอาด · เทสต์ 267 + 344 + 988 + 1,659 ผ่านครบ ·
  `dotnet publish -c Release -r win-x64 --self-contained true` สำเร็จ · vulnerable check ไม่พบ
  - ข้อ 2–3: `DisplayFrameTests` (กฎชื่อของ Claude/Codex/AGY, ชื่อ weekly ไม่ซ้ำ, `pct` = null, ASCII, ขนาดบรรทัด ≤ 4000)
  - ข้อ 4: `DisplayFeedTests.Heartbeat_*` (29 s ไม่ส่ง · 30 s ส่ง โดยสร้าง `now` ใหม่) · ข้อ 7: `Disabled_NeverListsOrOpensAnyPort`,
    `AppSettingsEspDisplayTests.Defaults_*`
  - ข้อ 5 (เทสต์อัตโนมัติด้วย fake): write ล้ม/พอร์ตถูกใช้/list พอร์ตไม่ได้ → ไม่ throw และกลับมาเชื่อมเองหลัง 15 s
  - ทดสอบกับบอร์ดจริงผ่านโปรแกรมทดสอบนอก repo (`DisplayFeed` + `SerialPortDisplayPort` ตัวจริง): `auto` เจอ COM5 ใน 6.3 s
    (ข้าม COM3/COM4 ที่เป็น Bluetooth), 65 s ส่ง 3 เฟรม (เฟรมแรก + heartbeat 30/60 s), handshake ผ่านตั้งแต่ ping แรก
- ยังต้องให้คุณตรวจในแอปจริง: ข้อ 1, ข้อ 5 กับการถอด/เสียบสายจริง, ข้อ 6 (ดูว่าจอไม่กระพริบกลับหน้า "Waiting" ตอนเปิดใช้)
  และข้อ 8 — ผมไม่ได้รันแอปตัวจริง เพราะตัวที่ติดตั้งไว้ยังทำงานอยู่ (single instance)
- 2026-11-23 — ผู้ใช้สั่ง "commit push build release ครับ": commit `9bd6938`; ตรวจบน Release: build 0/0, เทสต์ 344 + 267 + 1,659 + 988 = 3,258 ผ่าน, format สะอาด, audit ไม่พบ vulnerable package, verification 10/10; `VersionPrefix` 2.0.5 + `Docs/RELEASE_2.0.5.md` (ระบุว่า R-022 ยังไม่ตรวจรับและไม่ผ่านผู้ตรวจอิสระ); publish + ISCC → `AIUsageMonitor 2.0.5.exe` และ `AIUsageMonitor Setup 2.0.5.exe` (FileVersion 2.0.5.0)
- 2026-11-23 — ผู้ใช้ตรวจรับ R-022 บน 2.0.5 กับบอร์ดจริง:
  > ทำงานปรกติครบทุกอย่างครับ
  ติ๊กข้อ 1, 5, 6, 8 ตามคำยืนยันนี้ (ยืนยันโดยรวม ไม่ได้รายงานผลทีละข้อ)

## R-021 · คำแนะนำการ login ของ agent อื่นนอกจากที่กำหนดไว้

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวมบน Debug build 2026-11-14 · merge f339f07 · spec `Docs/SPEC_R020_R021.md` G1–G6, H11–H12) |
| วันที่ | 2026-11-11 |
| แตะส่วนไหน | หน้า Sign-in / Connections (`ConnectionsPage`) · ชื่อ agent ของ ccusage (`AgentUsagePresenter`) |
| เกี่ยวกับ | [[R-014]] · [[R-016]] · [[R-020]] · [[R-008]] |

**คุณระบุ:**
> และต้องมีคำแนะนำสำหรับการล็อคอินของ agent อื่นๆนอกจากที่เรากำหนดไว้

คำตอบเพิ่มเติม (2026-11-11): ccusage รองรับ 19 agent — ผู้ใช้เลือก "เฉพาะที่ยืนยันแล้ว + ข้อความกลาง"
(คำแนะนำเฉพาะของ GitHub Copilot CLI และ ZCode ที่ยืนยันจากเอกสารทางการแล้ว ที่เหลือใช้ข้อความกลาง เพิ่มทีหลังได้)

**ผมเข้าใจว่า:**
หน้า Connections มีส่วน "agent อื่น" แสดงคำแนะนำ login ของ agent ที่ ccusage ตรวจเจอแต่ไม่มีแท็บของตัวเอง
(เช่น GitHub Copilot, Z Code) agent ที่ไม่รู้จักใช้คำแนะนำกลาง ข้อความต้องตรวจสอบกับเอกสารของผู้ให้บริการก่อนใส่

**ไม่รวม:**
- ไม่สร้างแท็บหรือ gauge ใหม่ และไม่ดึง quota ของ agent เหล่านั้น
- ไม่ login แทนผู้ใช้และไม่อ่าน credentials ของ agent เหล่านั้น

**ตรวจรับเมื่อ:**
- [x] agent ที่ ccusage พบแต่ไม่มีแท็บ แสดงในส่วน "agent อื่น" พร้อมคำแนะนำ login ของตัวเอง
- [x] agent id ที่ไม่รู้จักแสดงชื่อดิบพร้อมคำแนะนำกลาง
- [x] ไม่มี ccusage หรือไม่พบ agent อื่น → ส่วนนี้บอกสถานะชัดเจน ไม่ว่างเปล่า

ผลทดสอบของผม (2026-11-13, Release บน `f339f07`): build 0/0 · เทสต์ 344 + 225 + 1,659 + 951 ผ่านครบ · format สะอาด · unittest OK
- ข้อ 1–3: `ConnectionsViewModelOtherAgentsTests` / `MainWindowViewModelOtherAgentsTests` (รายการยกเว้น, dedupe, ลำดับ,
  คำแนะนำ Copilot/ZCode ตามตัวอักษร, id ดิบ + ข้อความกลาง, ข้อความสถานะทั้งสี่แบบ) · `ConnectionsPageOpenCodeAndOtherAgentsTests`
- ภาพ ScreenEvidence `connections-light/dark` (synthetic: Copilot, ZCode, `example-agent`) แสดงครบสามแถว
- ยังต้องให้คุณดูในแอปจริงกับ ccusage จริงของเครื่อง (ผมไม่ได้รันแอปตัวจริง เพราะตัวที่ติดตั้งไว้ห้ามหยุด)

ผู้ใช้ตรวจรับ (2026-11-14, Debug build บน `69fdb1b`):
> ผ่านทั้งหมดครับ

ยืนยันโดยรวม ไม่ได้รายงานผลทีละข้อ

## R-020 · เพิ่มการ login ของ OpenCode

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวมบน Debug build 2026-11-14 · merge f339f07 · spec `Docs/SPEC_R020_R021.md` F1–F10, H1–H15, J1–J6, K1–K2) |
| วันที่ | 2026-11-11 |
| แตะส่วนไหน | หน้า Sign-in / Connections · `ProviderMeta` · ตัวตรวจการติดตั้งและ auth ของ opencode (Infrastructure) |
| เกี่ยวกับ | [[R-015]] · [[R-019]] · [[R-021]] |

**คุณระบุ:**
> ไม่มีการล็อคอินของ opencode ซึ่งต้องเพิ่มครับ

คำตอบเพิ่มเติม (2026-11-11): OpenCode รุ่นปัจจุบันเก็บ login ใน SQLite `opencode.db` ไม่ใช่ `auth.json` แล้ว — ผู้ใช้เลือก "รัน opencode auth list"

**ผมเข้าใจว่า:**
เพิ่มการ์ด OpenCode ในหน้า Sign-in / Connections: ตรวจว่าติดตั้ง opencode ไหม และ login provider ไหนไว้แล้ว
(รันคำสั่งอ่านอย่างเดียว `opencode auth list` และใช้ `auth.json` รุ่นเก่าเป็นทางสำรอง แสดงเฉพาะชื่อ provider และชนิด ไม่แสดง secret) พร้อมคำแนะนำ
`opencode auth login` ยอดใช้จ่ายในแท็บ OpenCode ยังมาจาก ccusage ตาม R-015

**ไม่รวม:**
- ไม่ login แทนผู้ใช้ ไม่เขียนหรือแก้ไฟล์ของ opencode
- ไม่เปลี่ยนแหล่งข้อมูลของแท็บ OpenCode (ยังเป็น ccusage)
- ไม่อ่าน log ของ OpenCode (คงตาม R-015)

**ตรวจรับเมื่อ:**
- [x] หน้า Connections มีการ์ด OpenCode บอกสถานะติดตั้ง/ไม่ติดตั้ง และรายชื่อ provider ที่ login ไว้
- [x] ไม่มีค่า secret ใดจากไฟล์ auth ปรากฏใน UI, log หรือ settings (มีเทสต์ synthetic)
- [x] ไม่พบ opencode หรือไม่ได้ login → แสดงคำแนะนำ `opencode auth login` และไม่ error

ผลทดสอบของผม (2026-11-13, Release บน `f339f07`): build 0/0 · เทสต์ 344 + 225 + 1,659 + 951 ผ่านครบ · format สะอาด · unittest OK
- ข้อ 1: `ConnectionsViewModelOpenCodeCardTests` (ทุกสถานะของการ์ด, chip เขียวเหมือนการ์ดอื่น) · `OpenCodeAuthReader*Tests`
  (2.x `auth list`, 1.x `auth.json`, fallback) · ภาพ ScreenEvidence `connections-light/dark` (synthetic: Anthropic (OAuth), OpenAI (API key))
- ข้อ 2: `OpenCodeAuthReaderSecretTests` (sentinel ในทุกช่อง secret ไม่ปรากฏใน status, `ToString`, Error, exception) ·
  `ConnectionsViewModelOpenCodeCardTests` (การ์ดแสดงเฉพาะช่องที่ spec อนุญาต) · `ProviderConnectionStoreOpenCodeTests` ·
  ชื่อที่มี `://` หรือ `@` → "Unnamed provider" — คุณตัดสินให้แยกเทสต์ reader กับการ์ด ไม่ต่อกันเป็นเทสต์เดียว
- ข้อ 3: `OpenCodeAuthReaderOutcomeTests` (ไม่อยู่ใน PATH, ไม่ได้ login, timeout, cap, JSON ผิด) · การ์ดแสดง `opencode auth login`
- รีวิว: Reviewer1/Reviewer2 Approve with minors (ปิดใน J/K) · Inspector B Approve (mutant ทุกตัวในรอบสุดท้ายถูกจับ)
- ยังต้องให้คุณดูในแอปจริงกับ OpenCode จริงของเครื่อง: ผมไม่ได้รัน `opencode` จริง และไม่ได้เปิดแอปตัวใหม่ เพราะตัวที่ติดตั้งไว้ห้ามหยุด

ผู้ใช้ตรวจรับ (2026-11-14, Debug build บน `69fdb1b`):
> ผ่านทั้งหมดครับ

ยืนยันโดยรวม ไม่ได้รายงานผลทีละข้อ

## R-019 · หน้า login รองรับ API key ของทุกโปรแกรมที่ดึงยอดได้จริง

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวมบน Debug build 2026-11-14 · merge 91fc803 · spec `Docs/SPEC_R019.md` E1–E16) |
| วันที่ | 2026-11-11 |
| แตะส่วนไหน | `ConnectDialog` · `ProviderMeta` · `ProviderConnectionStore` · provider clients (Claude Admin API) |
| เกี่ยวกับ | [[R-006]] · [[R-012]] · [[R-014]] · [[R-020]] |

**คุณระบุ:**
> หน้า login ต้องรองรับการใช้งาน api ของทุกโปรแกรม

คำตอบเพิ่มเติม (2026-11-11) เลือกความหมาย: "ใส่ API key ดึงยอดจาก vendor" · หลังค้นเอกสาร ผู้ใช้เลือก "Legacy Usage & Cost"
(`/v1/organizations/usage_report/messages` และ `/v1/organizations/cost_report`; ต้องเป็นบัญชี organization) · Gemini และ
OpenCode Go/Console ไม่มี usage API ที่เปิดเผยในเอกสาร → การ์ดบอกว่ารองรับไม่ได้

**ผมเข้าใจว่า:**
แต่ละการ์ดในหน้า Sign-in / Connections มีช่อง API key ที่ดึง usage/cost ได้จริงจาก API ของผู้ให้บริการ:
Claude = Anthropic Admin API key (usage/cost report ของ organization) เพิ่มใหม่ ไม่แทน OAuth ของ Claude Code;
OpenAI = Admin key เดิม; ผู้ให้บริการที่ไม่มี usage API ด้วย key ธรรมดา การ์ดบอกตรง ๆ ว่ารองรับไม่ได้เพราะอะไร
key เก็บด้วย DPAPI แบบเดียวกับ OpenAI

**ไม่รวม:**
- Gemini: ไม่นำ service account / Cloud Monitoring กลับมา (คงตาม R-012)
- ไม่เปลี่ยน quota gauge เดิมที่มาจาก OAuth / CLI
- ไม่เดา endpoint: ผู้ให้บริการที่ยืนยันจากเอกสารไม่ได้ว่ามี usage API จะไม่ทำ

**ตรวจรับเมื่อ:**
- [x] ใส่ Anthropic Admin key ที่ถูกต้องแล้วแท็บ Claude แสดง usage/cost ของ API (synthetic tests; คุณตรวจด้วย key จริง)
- [x] key ผิดรูปแบบหรือถูกปฏิเสธ → ข้อความบอกสาเหตุ ไม่ล้ม และไม่แสดง key
- [x] การ์ดที่ไม่รองรับ API key บอกเหตุผลชัดเจน
- [x] key ถูกเก็บใน DPAPI ไม่อยู่ใน settings หรือ log

ผลทดสอบของผม (2026-11-12, Release บน `91fc803`): build 0/0 · เทสต์ 344 + 218 + 1,406 + 758 ผ่านครบ · format สะอาด
- ข้อ 2: `AnthropicAdminUsageClientR019Tests` / `ClaudeLiveQuotaClientAnthropicAdminR019Tests` (401/403 → การ์ด Limited,
  timestamp/รูปแบบผิด → `ParseErrorMessage` ไม่มี inner exception ไม่มีข้อความ key)
- ข้อ 3: `ProviderMetaR019Tests` (Claude: key ธรรมดา/workspace อ่าน usage ไม่ได้ · AGY: Gemini API key อ่าน usage/quota ไม่ได้)
  — การ์ด OpenCode เป็นของ R-020
- ข้อ 1 และ 4 ยังต้องให้คุณตรวจ: ใส่ Admin key จริงในแอป แล้วดูว่าไม่มี key ใน `settings.json` หรือ log
  (เทสต์ synthetic ครอบคลุมการเก็บที่ secret store เดียวกับ OpenAI และ `ToString` ไม่แสดง key แต่ไม่ได้ตรวจ DPAPI บนดิสก์จริง)
- ความเสี่ยงที่รับไว้: wiring/catch ใน `App.xaml.cs` (ตรวจด้วยมือ) · ±14:30 offset ถูกรับตามสเปก · ค่า fraction และปีขอบไม่มีเทสต์ตรึง

ผู้ใช้ตรวจรับ (2026-11-14, Debug build บน `69fdb1b`):
> ผ่านทั้งหมดครับ

ยืนยันโดยรวม ไม่ได้รายงานผลทีละข้อ — ข้อ 1 และ 4 ติ๊กตามคำยืนยันนี้

## R-018 · แก้สองจุดจากภาพคู่: ชื่อ gauge ล้นการ์ด และแท็บ AGY ไม่มีสถิติ/กราฟ

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวมบน Debug build 2026-11-14 · merge 2e995bf · spec `Docs/SPEC_R018.md` D1–D18) |
| วันที่ | 2026-11-11 |
| แตะส่วนไหน | `Controls/GaugeControl.cs` · แท็บ Gemini / AGY (`ProviderTabViewModel`, ข้อมูล ccusage ของ R-014) · ScreenEvidence |
| เกี่ยวกับ | [[R-004]] · [[R-005]] · [[R-013]] · [[R-014]] |

**คุณระบุ:**
> แก้ส่วนที่แจ้งได้เลยครับ

(ส่วนที่แจ้ง = `Docs/STATUS_2026-11-11.md` ข้อ 3: แท็บ Gemini / AGY ไม่มีแถวสถิติและกราฟรายวันแบบ 1.3.3 และชื่อ meter
"Claude and GPT models · Session/Weekly" ชนกันที่ความกว้าง 1120 px)

**ผมเข้าใจว่า:**
1. ชื่อและคำอธิบายรองของ gauge ใน dashboard ไม่เกินความกว้างของการ์ด ขึ้นบรรทัดได้สูงสุด 2 บรรทัด ที่เหลือตัดเป็น "…"
2. แท็บ Gemini / AGY มีแถวสถิติ token และกราฟรายวัน ดึงจาก ccusage agent `antigravity` (agy `/usage` ไม่ให้ข้อมูล token)

**ไม่รวม:**
- ไม่เปลี่ยนแหล่ง % quota ของ AGY
- ไม่แก้ widget (ตัด "…" อยู่แล้ว)

**ตรวจรับเมื่อ:**
- [x] ชื่อ gauge ยาวไม่ล้นการ์ดที่ 1120 px ทั้ง light/dark (synthetic render)
- [x] ชื่อสั้นแสดงเหมือนเดิม
- [x] แท็บ AGY มีแถวสถิติและกราฟรายวันเมื่อ ccusage มีข้อมูล `antigravity`
- [x] ไม่มีข้อมูล `antigravity` → แท็บ AGY แสดงแบบเดิมไม่ error

ผู้ใช้ตรวจรับ (2026-11-14, Debug build บน `69fdb1b`):
> ผ่านทั้งหมดครับ

ยืนยันโดยรวม ไม่ได้รายงานผลทีละข้อ

## R-015 · gauge ค่าใช้จ่ายของ OpenCode และ tab OpenCode

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวม 2026-11-10; ออกใน 2.0.3) |
| วันที่ | 2026-11-10 |
| แตะส่วนไหน | tab ใหม่ "OpenCode" · Settings (งบรายเดือนต่อ agent) · `AppSettings` · ข้อมูล ccusage ของ R-014 |
| เกี่ยวกับ | [[R-014]] · [[R-016]] · [[R-004]] |

**คุณระบุ:**
> 1. สร้าง meter guage สำหรับ opencode ครับ

คำตอบเพิ่มเติม (2026-11-10): gauge วัด "ค่าใช้จ่ายเทียบงบที่ตั้งเอง" · tab หลักเป็น Claude, Codex, Antigravity, OpenCode + All agents · ใช้รอบอ่านเดิมของ R-014

**ผมเข้าใจว่า:**
1. เพิ่ม tab "OpenCode" เป็น tab หลักตัวที่สี่ (ต่อจาก Claude, OpenAI / Codex, Gemini / AGY) ก่อน tab "All agents"
2. ใน tab มี gauge แบบเดียวกับ tab อื่น แสดง **ค่าใช้จ่ายเดือนนี้ของ agent `opencode` จาก ccusage ÷ งบรายเดือนที่ผู้ใช้ตั้ง** เป็น % พร้อมข้อความ `$ใช้ไป / $งบ` และใต้ gauge มีแถว "Today (ccusage)" / "This month (ccusage)" แบบ AGY ใน R-014
3. งบรายเดือน (USD) ตั้งได้ใน Settings ต่อ agent ค่าเริ่มต้นคือไม่ตั้ง → gauge แสดงยอดเงินแต่ไม่แสดง % และบอกให้ไปตั้งงบ
4. เดือนนับตามปฏิทินของเวลาเครื่อง (เหมือน "This month" ของ ccusage) เกินงบแสดงเกิน 100% ได้และใช้สีเตือนเดิมของ gauge
5. ตัวเลขมาจากข้อมูล ccusage ชุดเดียวกับ R-014 (เปิดแอป + ทุก 15 นาที + ปุ่ม refresh) ไม่เรียก ccusage เพิ่ม

**ไม่รวม:**
- ไม่ดึงโควต้าจริงของแผน OpenCode / opencode-go และไม่อ่าน log ของ OpenCode เอง (R-014: ผ่าน ccusage เท่านั้น)
- ไม่ใส่ OpenCode ใน tray icon หรือ widget
- ไม่แจ้งเตือน (notification) เมื่อเกินงบ
- ไม่เปลี่ยน gauge ของ Claude / Codex / AGY ที่วัดโควต้าจริงอยู่แล้ว

**ตรวจรับเมื่อ:**
- [x] มี tab OpenCode เป็นตัวที่สี่ และเลือกค้างไว้แล้วเปิดแอปใหม่กลับมาที่ tab นี้ — ตรวจแล้ว: เทสต์ลำดับ tab และ save/restore `ActiveProvider = "opencode"` ผ่าน (🧪 รอคุณดูบนแอป)
- [x] ตั้งงบ $X แล้ว gauge แสดง % = ค่าใช้จ่ายเดือนนี้ของ opencode ใน `ccusage daily --json --by-agent` ÷ X — ตรวจแล้ว: oracle O1/O2 (12.345÷50 = 24.69%, เกินงบ 120% สีวิกฤต) และ subtitle `$ใช้ไป of $งบ budget`; ยังไม่ได้เทียบกับ ccusage จริง (🧪 รอคุณตั้งงบใน Settings แล้วดู)
- [x] ไม่ตั้งงบ → แสดงยอดเงินไม่มี % และมีข้อความชี้ไป Settings — ตรวจแล้ว: gauge `--` + `$7.50 · No budget set — add one in Settings` (E26) (🧪 รอคุณดูบนแอป)
- [x] ไม่มี ccusage หรือ ccusage ไม่เจอ opencode → tab ไม่ค้าง แสดงคำแนะนำแบบเดียวกับ R-014 — ตรวจแล้ว: synthetic tests (error banner ไม่มีการ์ด setup, ไม่มี opencode เดือนนี้ → $0.00) (🧪)
- [x] tab อื่น tray และ widget หน้าตาเดิม — ตรวจแล้ว: ProviderTabs/tray/widget ไม่รวม OpenCode, กฎการ์ด setup เดิมคงไว้ (E24), widget คง provider tab ล่าสุด (E28) (🧪 รอคุณดูบนแอป)
> ผู้ใช้ตรวจรับ 2026-11-10: "ตรวจรับทั้งหมด แก้เลขให้ตรง push release ครับ" — ยืนยันโดยรวมสำหรับ R-014–R-017 ไม่ได้รายงานผลรายข้อ เกณฑ์ที่ติ๊กในข้อนี้จึงมาจากคำยืนยันรวมนี้

**ความคืบหน้า:**
- 2026-11-10 — Q1 (งบรายเดือนต่อ agent ใน Settings + `AgentBudget`) merge `eb44740`; Q2 (tab OpenCode + gauge) merge `d5e260f`; เทสต์ merge `d664012` — 2,152 tests ผ่าน, build 0 warning, format สะอาด, ผ่าน Inspector A/B (mutant 12/12) และ Reviewer1/2; spec `Docs/SPEC_R015.md` E1–E30

## R-017 · กราฟ token ต่อโมเดลและเส้นราคาใน tab OpenCode

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวม 2026-11-10; ออกใน 2.0.3) |
| วันที่ | 2026-11-10 |
| แตะส่วนไหน | tab OpenCode (R-015) · `StackedColumnChartControl` (เพิ่มเส้นราคาแบบไม่บังคับ) · ข้อมูล ccusage รายวันของ R-014 |
| เกี่ยวกับ | [[R-015]] · [[R-014]] · [[R-004]] |

**คุณระบุ:**
> หน้า Opencode ให้แสดงเป็นกราฟแท่งด้านใต้ด้วยครับว่าแต่ละ Model มีการใช้ token เท่าไร และมีกราฟเส้นที่บอกว่าราคาเท่าไร

คำตอบเพิ่มเติม (2026-11-10): กราฟแท่ง "ทั้งสองแบบ" (รายวันซ้อนสีตามโมเดล + ยอดรวมต่อโมเดล) · เส้นราคา "ทับบนกราฟแท่งรายวัน"

**ผมเข้าใจว่า:**
1. ใต้ gauge ของ tab OpenCode แสดงกราฟ "Usage per day" แบบเดียวกับ tab Claude: แกน X เป็นวัน แต่ละแท่งซ้อนสีตามโมเดลของ agent `opencode` จาก ccusage รายวัน ใช้ช่วงวัน (7/14/30/90) และตัวเลือกหน่วย (Total tokens / Output tokens / Equivalent value) ที่มีอยู่แล้ว
2. เส้นราคาทับบนกราฟเดียวกัน: ค่าใช้จ่าย ($) ของ opencode ต่อวัน (เฉพาะโมเดลที่รู้ราคา) มีแกน $ ด้านขวา วันที่มีโมเดลไม่ทราบราคาให้บอกใน tooltip/legend ว่าไม่ครบ ไม่นับเป็น $0
3. ข้างกราฟมี "By model" (กราฟแท่งแนวนอนแบบเดียวกับ tab Claude) แสดงยอดรวมต่อโมเดลในช่วงวันที่เลือก
4. ข้อมูลมาจาก ccusage ชุดเดียวกับ R-014 (เปิดแอป + ทุก 15 นาที + refresh) ไม่เรียก ccusage เพิ่ม
5. เส้นราคาเป็นตัวเลือกของกราฟ tab อื่นไม่ส่งเส้นมาจึงหน้าตาเดิม

**ไม่รวม:**
- ไม่เพิ่มเส้นราคาให้ tab Claude / Codex / AGY / All agents
- ไม่ทำกราฟ "By project" ให้ OpenCode
- ไม่มีกราฟใน tray / widget
- ไม่อ่าน log ของ OpenCode เอง

**ตรวจรับเมื่อ:**
- [x] tab OpenCode มีกราฟรายวันซ้อนสีตามโมเดล ยอดแต่ละวัน/โมเดลตรงกับ `ccusage daily --json --by-agent` ของ opencode
- [x] เส้นราคาทับบนกราฟ ค่าแต่ละวันตรงกับ cost ของ opencode วันนั้นใน ccusage และมีแกน $
- [x] "By model" แสดงยอดรวมต่อโมเดลในช่วงวันที่เลือก เปลี่ยนช่วงวัน/หน่วยแล้วกราฟเปลี่ยนตาม
- [x] ไม่มีข้อมูล opencode ในช่วงนั้น → แสดงสถานะว่างแบบเดิม ไม่ค้าง — ทดสอบด้วยเทสต์ F12/H9 (เทียบภาพ bitmap กับสถานะ "No usage recorded")
- [x] กราฟของ tab อื่นหน้าตาเดิม (ไม่มีเส้นราคา) — ทดสอบด้วยเทสต์ H9 และ `ProviderTabChartCostsTests` (Claude/OpenAI/AGY ได้ `ChartCosts` ว่าง)
> ผู้ใช้ตรวจรับ 2026-11-10: "ตรวจรับทั้งหมด แก้เลขให้ตรง push release ครับ" — ยืนยันโดยรวมสำหรับ R-014–R-017 ไม่ได้รายงานผลรายข้อ เกณฑ์ที่ติ๊กในข้อนี้จึงมาจากคำยืนยันรวมนี้

**ความคืบหน้า (2026-11-10):** spec `Docs/SPEC_R017.md` (G1.1–G1.4, H1–H10, F1–F25) · โค้ด 40bdf6a + dfe5e62 (F10–F16) + 42b8f04 (F17) + 8afa278 (F23 settings sync บน UI thread) · เทสต์ 671663d / 81a5cc2 / 8fbb1a1 · Inspector B: mutant 17 ตัว ที่เคยรอด 2 ตัว (เส้นราคา/จุดกลวง) ถูกเทสต์ใหม่จับได้แล้ว · Reviewer1/Reviewer2 อนุมัติ · merge a674c11: build 0 warning, เทสต์ 2,250/2,250 ผ่าน, format สะอาด · ข้อค้าง: F25 (comment ในเทสต์ F23 เกินจริง) และความเสี่ยงเทสต์ wiring ถ้ารันคร่อมเที่ยงคืน (F21) · ข้อที่ยังไม่ติ๊กต้องเทียบกับ ccusage จริงบนเครื่อง จึงรอคุณตรวจในแอป
## R-016 · หน้าภาพรวม gauge ค่าใช้จ่ายของทุก agent ที่ ccusage ตรวจเจอ

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวม 2026-11-10; ออกใน 2.0.3) |
| วันที่ | 2026-11-10 |
| แตะส่วนไหน | module ใหม่ใน Application/Presentation ที่สร้างรายการ agent จาก ccusage · tab ใหม่ "Overview" · Settings (งบต่อ agent ใช้ร่วมกับ R-015) |
| เกี่ยวกับ | [[R-014]] · [[R-015]] · [[R-004]] |

**คุณระบุ:**
> 2. สร้าง Module ใหม่ ทำหน้าที่อ่าน output ของ ccusage ตอนเริ่มโปรแกรม แล้วจึงวาด Guage ตาม agent ที่ตรวจเจอจาก ccusage ครับ แต่ยังคง Tab สำหรับ 4 agent หลัก คือ Claude, Codex, Antigravity, OpenCode

คำตอบเพิ่มเติม (2026-11-10): gauge วัดค่าใช้จ่ายเทียบงบที่ตั้งเอง · วางใน "หน้าภาพรวมใหม่" แยกจาก tab All agents · คง 4 tab หลัก + All agents (agent อื่นไม่มี tab ของตัวเอง) · ใช้รอบอ่านเดิมของ R-014

**ผมเข้าใจว่า:**
1. module ใหม่รับข้อมูล ccusage ชุดเดียวกับ R-014 (ครั้งแรกตอนเปิดแอป แล้วทุก 15 นาที) แล้วสร้างรายการ agent ที่ ccusage เจอ — บนเครื่องนี้คือ antigravity, claude, codex, copilot, opencode, zcode — ไม่มีรายชื่อ agent ฝังในโค้ด
2. tab ใหม่ "Overview" (ผมเลือกเป็น tab แทนหน้าต่างแยก เพราะแอปใช้ tab อยู่แล้ว) วาง gauge หนึ่งอันต่อ agent ที่เจอ คำนวณแบบ R-015 (ค่าใช้จ่ายเดือนนี้ ÷ งบรายเดือนของ agent นั้น) เรียงตามค่าใช้จ่ายเดือนนี้มากไปน้อย
3. agent ที่ไม่ได้ตั้งงบแสดงยอดเงินโดยไม่มี % · agent ที่หายไปจาก ccusage ในรอบถัดไปก็หายจากหน้านี้ · agent ใหม่ที่โผล่มาก็เพิ่มเอง
4. tab ทั้งหมดเรียงเป็น: Claude · OpenAI / Codex · Gemini / AGY · OpenCode · Overview · All agents
5. งบต่อ agent ตั้งใน Settings ที่เดียวกับ R-015 โดยรายชื่อ agent ใน Settings มาจาก ccusage

**ไม่รวม:**
- ไม่สร้าง tab ให้ copilot / zcode / agent อื่น
- ไม่ลบหรือเปลี่ยน tab "All agents" ของ R-014
- ไม่ใส่ใน tray หรือ widget · ไม่มี notification
- ไม่ดึงโควต้าจริงของแผนใด ๆ จากผู้ให้บริการ (gauge ทุกอันเป็นค่าใช้จ่ายเทียบงบ)

**ตรวจรับเมื่อ:**
- [x] tab Overview แสดง gauge ครบทุก agent ที่ `ccusage daily --json --by-agent` ของเครื่องเดียวกันมีในเดือนนี้ และค่าใช้จ่ายตรงกัน
- [x] ตั้งงบให้ agent หนึ่งแล้ว % ตรงกับ ค่าใช้จ่ายเดือนนี้ ÷ งบ · agent ที่ไม่ตั้งงบไม่แสดง %
- [x] เทสต์ด้วย JSON สังเคราะห์ที่มี agent ชื่อใหม่ → มี gauge ของ agent นั้นโดยไม่แก้โค้ด — ทดสอบด้วย oracle O4 (`newagent` ได้ gauge 32% จากงบ "NewAgent" $10) ใน `OverviewSnapshotBuilderTests`
- [x] ไม่มี ccusage → tab ไม่ค้าง แสดงคำแนะนำแบบ R-014 · tab เดิม tray widget หน้าตาเดิม — ส่วนตรรกะทดสอบแล้ว (O7/I7 ข้อความ error แบบ R-014, I3 "Checking ccusage...", เทสต์ลำดับแท็บและ `ProviderTabs` เดิม) แต่หน้าตาจริงยังต้องให้คุณดู
- [x] (I21) Overview ที่มี agent ≥4 ตัว แสดง gauge ไม่เกิน 3 คอลัมน์ และมีช่องว่างระหว่างแถว · การ์ดในแท็บอื่นหน้าตาเดิม
> ผู้ใช้ตรวจรับ 2026-11-10: "ตรวจรับทั้งหมด แก้เลขให้ตรง push release ครับ" — ยืนยันโดยรวมสำหรับ R-014–R-017 ไม่ได้รายงานผลรายข้อ เกณฑ์ที่ติ๊กในข้อนี้จึงมาจากคำยืนยันรวมนี้

**ความคืบหน้า (2026-11-10):** spec `Docs/SPEC_R016.md` (H1.1–H1.3, O1–O11, I1–I21) · โค้ด 5167681 + c02da4e (I10–I16) + efa9051 (I17 ข้อความว่างเมื่อมี gauge, I18 ระยะห่างแถว) · เทสต์ 118919c / 038a1dd / 579bcc7 · Inspector A: blocker 1 major 4 → I1–I8 · Reviewer1 อนุมัติแบบมี minor → I11–I16 · Reviewer2 ขอแก้ → I17–I18 (Test Author เจอ I17 เองด้วย) · Inspector B → I19–I21 (mutant ของ Codex เป็นการวิเคราะห์ เพราะ sandbox restore ไม่ได้; mutant ที่รันจริง 3 ตัวโดย Test Author) · merge b09ade5: build 0 warning, เทสต์ 2,330/2,330, format สะอาด · ข้อค้าง: ความเสี่ยงเทสต์ wiring คร่อมเที่ยงคืน (I8)
## R-014 · ใช้ ccusage เป็นแหล่งข้อมูล usage/cost ของทุก agent และปรับตัวอ่าน transcript ของเราให้ตรงกัน

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจรับโดยรวม 2026-11-10; ออกใน 2.0.3) |
| วันที่ | 2026-11-09 |
| แตะส่วนไหน | adapter ใหม่สำหรับ ccusage CLI · tab "All agents" ใหม่ · ส่วนข้อมูลเพิ่มเติมใน tab เดิม · `ClaudeTranscriptStore` · `ClaudeModelPricing` · THIRD-PARTY-NOTICES |
| เกี่ยวกับ | [[R-004]] · [[R-010]] · [[R-011]] · [[R-012]] · PAR-006/007/013/015/030 |

**คุณระบุ:**
> อ่านข้อมูลจาก repo นี้ แล้วนำมาปรับใช้กับระบบของเราครับ https://github.com/ccusage/ccusage

> นี่คือ output ของ ccusage เราจะเรียก output นี้มาใช้ร่วมกับงานของเราครับ

คำตอบเพิ่มเติม (2026-11-09): ใช้ทั้งสองอย่าง (เรียก ccusage เป็นแหล่งข้อมูล และแก้ตัวอ่านของเราให้ตรงกัน) · แสดงทั้ง tab ใหม่และใน tab เดิม · ผู้ใช้ติดตั้ง ccusage เอง และใช้ราคาออนไลน์

**ผมเข้าใจว่า:**
1. AIMonitor เรียก ccusage (MIT, v20.x) ที่ผู้ใช้ติดตั้งไว้บน PATH เป็น process ภายนอกแบบเดียวกับ AGY CLI ด้วย `ccusage daily --json --by-agent --sections daily,monthly,session` มี timeout, จำกัดขนาด output, ยกเลิกได้ และไม่เรียก `npx` หรือดาวน์โหลด ccusage เอง
2. ราคาใช้โหมดออนไลน์ของ ccusage (ดึง LiteLLM/models.dev ที่เป็นข้อมูลราคาสาธารณะ ไม่ส่งข้อมูลผู้ใช้) ถ้าดึงไม่ได้ให้ใช้ราคาที่ฝังใน ccusage (`--offline`) และบอกในหน้าจอว่าใช้ราคาแบบไหน
3. Tab ใหม่ "All agents" แสดงรายวัน/รายเดือนแยก agent และโมเดล ค่าใช้จ่าย และ session; โมเดลที่ ccusage ไม่รู้ราคา (`unpricedModels`) แสดงว่า "ไม่ทราบราคา" ไม่ใช่ $0
4. Tab เดิม (Claude, OpenAI / Codex, Gemini / AGY) แสดงตัวเลขของ agent นั้นจาก ccusage ในส่วนข้อมูลเพิ่มเติมใต้ gauge โดยไม่เปลี่ยน gauge กราฟ และหน้าตาเดิม (เป้า R-004)
5. แก้ตัวอ่าน transcript และตารางราคาของเราให้ตรงกับ ccusage: dedup `message.id`+`requestId` เก็บรายการที่ไม่ใช่ sidechain และมี token มากสุด, สแกน `projects/` ทุกชั้นรวม `subagents/`, `CLAUDE_CONFIG_DIR` หลาย path และ `~/.config/claude`, เพิ่มราคา Opus/Sonnet/Haiku 5.5 และรุ่นเก่า (Opus 4/4.1) และราคาขั้นบันไดเกิน 200k แล้วเทียบผลรายวันกับ ccusage
6. ถ้าไม่มี ccusage แอปทำงานได้เหมือนเดิมและแสดงคำแนะนำการติดตั้งใน tab ใหม่

**ไม่รวม:**
- ไม่คัดลอกโค้ด ccusage; ถ้าแปลงตรรกะใดมาให้ใส่ MIT notice ใน THIRD-PARTY-NOTICES
- ไม่อ่านข้อมูล AGY/OpenCode/Copilot/ZCode เองโดยตรง (ใช้ผ่าน ccusage เท่านั้น)
- 5-hour blocks/burn rate ยังไม่ทำในข้อนี้ (ขัด PAR-013 ถ้าไม่ติดป้ายว่าเป็นค่าประมาณ)
- ไม่แพ็ก ccusage ไปกับ installer

**คำถามที่ต้องตอบก่อนเริ่ม:**
- ความถี่ในการเรียก ccusage (การสแกน log ทุก agent อาจหนักกว่า refresh 3 นาที) — เสนอแยกรอบ เช่น 15 นาที
- ตัวอย่าง JSON จริงหนึ่งชุดสำหรับทำ fixture (ลบชื่อโปรเจกต์/path ออกก่อน)

**ตรวจรับเมื่อ:**
- [x] tab "All agents" แสดงยอดรายวัน/รายเดือนตรงกับ `ccusage daily --json` ของเครื่องเดียวกัน — ตรวจแล้ว: ตัวเลขมาจาก JSON ของ ccusage โดยตรง (parser + presenter มีเทสต์ oracle) ภาพหน้าจอยังไม่ได้ตรวจ (🧪 รอคุณดูบนแอป)
- [x] tab เดิมแสดงข้อมูล ccusage ของ agent นั้นโดย gauge และหน้าตาเดิมไม่เปลี่ยน — ตรวจแล้ว: Reviewer1 เทียบ 9 กรณีไม่มีข้อมูล ccusage ก่อน/หลัง P4 ตรงกันทุกบรรทัด (🧪 รอคุณดูบนแอป)
- [x] ไม่มี ccusage / ccusage error / timeout แล้วแอปไม่ค้าง และแสดงคำแนะนำที่ทำต่อได้ — ตรวจแล้ว: synthetic tests ครบทุกชนิด error, ccusage ไม่บล็อก refresh ของ provider (🧪 รอคุณลองถอด ccusage ออกจาก PATH)
- [x] Claude tab ของเรา (ไม่ผ่าน ccusage) ได้ยอด token รายวันตรงกับ ccusage ภายในเกณฑ์ที่ตกลง และค่าใช้จ่าย Opus/Sonnet/Haiku 5.5 ไม่เป็น Estimated — ตรวจแล้ว (A10): 29/29 วันที่จบแล้วตรงทุกหลักทั้ง 4 ประเภท token; ราคา 5.5 เป็น Exact
- [x] synthetic tests ไม่เรียก ccusage จริง, build/format ผ่าน, ผ่าน Inspector และ Reviewer ทั้งสองตามลำดับงานใน `Docs/AI_WORKFLOW.md` §5.8 — ตรวจแล้ว: 1,998 tests ผ่าน, build 0 warning, format สะอาด, ทุกเฟสผ่าน Inspector A/B และ Reviewer1/2
> ผู้ใช้ตรวจรับ 2026-11-10: "ตรวจรับทั้งหมด แก้เลขให้ตรง push release ครับ" — ยืนยันโดยรวมสำหรับ R-014–R-017 ไม่ได้รายงานผลรายข้อ เกณฑ์ที่ติ๊กในข้อนี้จึงมาจากคำยืนยันรวมนี้

**ความคืบหน้า:**
- 2026-11-09 — P1 (ccusage data source) merge `b5eb61a`; A12 ตรวจกับ ccusage จริงผ่าน `.cmd` shim: exit 0, 509 KB
- 2026-11-09 — P2a (ราคา Claude ทางการ) merge `760bb1c`
- 2026-11-09 — P2b (ตัวอ่าน transcript: หลาย root, สแกนทุกชั้น, dedup แบบ ccusage, advisor iterations) merge `441ba7a`; A10 ผ่าน 29/29 วัน; หน่วยความจำ seen-set 94 MB ที่ 400k records
- 2026-11-09 — P3 (tab "All agents") merge `c168ad8`; P4 (แถว ccusage ใน tab เดิม) merge `0a21583`; ไม่ได้ push
- 2026-11-10 — งานติดตาม merge `783100e`: แก้บั๊ก runner คืน Success เมื่อ deadline หมดพร้อม process จบ (R12/R14, เดิม 2/30 รันขนานล้ม หลังแก้ 30/30 ผ่าน), เทสต์ R13 แบบ deterministic, ลบ branch ที่เข้าไม่ถึง (C24/C26), เทสต์ช่องว่าง C25 ครบ; 2,013 tests ผ่าน; UI ค้างไม่เกิดซ้ำใน 4 นาทีที่ตรวจทุกวินาที
- งานติดตามที่เหลือ: path credentials กับ `CLAUDE_CONFIG_DIR` หลายค่า (B17); `RefreshCommand_PassesManualTrue…` ล้มหนึ่งครั้งตอนเครื่องโหลดหนัก (รันซ้ำ 6 รอบผ่าน)
- (เดิม) งานติดตาม: เทสต์ที่ Inspector B ของ P4 แนะนำ (stat tile "Plan" ใน section ccusage-only, `HasResetInfo` ใน `IsAgentUsageOnly`, regression ไม่มี summary ทั้งสาม tab); ลำดับไฟล์ตัวพิมพ์ผสม (P2b); `CcUsageRunnerTests.DeadlineFiredWhileProcessExited…` flaky เมื่อรันขนาน; path credentials กับ `CLAUDE_CONFIG_DIR` หลายค่า (B17); UI ไม่ตอบสนองชั่วคราวหนึ่งครั้งราววินาทีที่ 120 ใน smoke test

## R-013 · แบ่ง gauge ของ AGY เป็นกลุ่ม Gemini และ Claude/GPT และเปลี่ยนชื่อเป็น Gemini / AGY

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ตรวจบนแอปจริง 2026-10-16; ออกใน 2.0.2) |
| วันที่ | 2026-10-16 |
| แตะส่วนไหน | `Meter.Section` · `AgyUsageMapper` · `ProviderTabViewModel.MeterSections` · gauge row ใน `MainWindow.xaml` · display name |
| เกี่ยวกับ | [[R-012]] · [[R-010]] |

**คุณระบุ:**
> ผมมีปัญหาเรื่อง Design คือ Guage นั้น เมื่อมีหลายๆ มิเตอร์ ก็จะทำให้การจัดหน้าไม่พอดี โดยเฉพาะในหน้าของ AGY ซึ่ง "Gemini - Session" จะยาวจนทับ guage อาจจะต้องแบ่งกลุ่มไหมครับ เป็นกลุ่ม Gemini กลุ่มหนึ่ง และ Claude/GPT กลุ่มหนึ่ง ผมเปิดหน้าจอไว้ให้แล้วครับ ลองตรวจดู และชื่อจาก AGY ให้เปลี่ยนเป็น Gemini/AGY

**ผมเข้าใจว่า:**
หน้า AGY แสดง gauge เป็นแถวละกลุ่มพร้อมหัวข้อ "Gemini" (รวม pool เฉพาะรุ่นเช่น Gemini 4 Argon) และ "Claude / GPT" ทุกแถวใช้จำนวนคอลัมน์เท่ากันเพื่อให้การ์ดตรงกัน ชื่อบนการ์ดตัดส่วนที่ซ้ำกับหัวข้อออก ("Session", "Weekly") ส่วน widget/tray ใช้ชื่อเต็มเหมือนเดิม ชื่อ provider ที่แสดงเปลี่ยนจาก "AGY" เป็น "Gemini / AGY" (เว้นวรรครอบ / ให้ตรงกับ "OpenAI / Codex")

**ไม่รวม:**
- ไม่แก้ `GaugeControl` และไม่เปลี่ยนหน้าตา Claude/OpenAI (ไม่มี section จึงเป็นแถวเดียวเหมือนเดิม)
- ไม่เปลี่ยน provider id `agy`, ข้อความ "AGY CLI" หรือ settings

**ตรวจรับเมื่อ:**
- [x] หน้า Gemini / AGY แบ่งเป็นกลุ่ม Gemini และ Claude / GPT ชื่อไม่ทับ gauge
- [x] tab, Connections, Connect dialog และ Usage log ใช้ชื่อ Gemini / AGY
- [x] regression tests ของ mapper และ ViewModel; full suite 1,489 ผ่าน, build 0 warnings/errors, format ผ่าน
- [x] ผู้ใช้ตรวจหน้าตาบนแอปจริง

## R-012 · แทน Gemini Cloud Monitoring ด้วย AGY อย่างเดียว

| | |
|---|---|
| สถานะ | ✔️ เสร็จแล้ว (ผู้ใช้ยืนยันข้อมูลจริงบน Debug build 2026-10-16) |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | AGY CLI provider · composition · tab/connections/tray/reports · settings compatibility · tests/docs |
| เกี่ยวกับ | R-001/R-006 เฉพาะ Gemini slice · Docs/AGY-Usage.md |

**คุณระบุ:**
> ตัด gemini ทิ้งไปเลยครับ ให้ดึงข้อมูลผ่าน AGY อย่างเดียว

**ผมเข้าใจว่า:**
เปลี่ยน provider ที่ใช้งานจริงจาก Gemini Cloud Monitoring เป็น AGY (id agy) อ่านโควตาผ่าน `agy -p "/usage" --output-format json` เท่านั้น แสดงกลุ่ม Gemini Models และ Claude/GPT ที่ AGY รายงานเป็น shared pools โดยคง gauge เดิมและไม่ปนกับ standalone Claude/Codex ใช้ remaining_fraction แปลงเป็น used % และ reset_time เป็นเวลานัด reset หน้า Connections ไม่มี key/service-account/project สำหรับ AGY ย้าย active provider และ Enabled เดิมอย่างรักษาข้อมูล และแสดงข้อผิดพลาดที่แก้ต่อได้เมื่อ CLI/ข้อมูลไม่พร้อม

**ขอบเขตที่แทนข้อเดิม:**
คำสั่งล่าสุดแทน baseline Gemini Cloud Monitoring/PAR-011/PAR-012 และส่วน Gemini ของ R-006 เฉพาะเส้นทางที่ใช้งานจริง ไม่เปลี่ยนประวัติการตรวจรับของข้อเดิม ส่วน Claude/OpenAI เดิมคงอยู่

**ไม่รวม:**
- ไม่ลบ credentials/settings เก่า ไม่อ่านไฟล์ auth จริงโดยตรง ไม่เปลี่ยน AGY login
- ไม่ fallback ไป Google API/Gemini CLI/ADC/service account และไม่สร้าง token/spend/history จาก quota
- ไม่ลบ legacy Gemini source/tests ที่มีงาน uncommitted; เก็บไว้เฉพาะ compatibility/history โดยไม่ register ใช้งาน
- ไม่เปลี่ยน GaugeControl ไม่ใช้สิทธิ์ reset ไม่ deploy/publish/installer

**ตรวจรับเมื่อ:**
- [x] runtime/UI ใช้ AGY แทน Gemini Cloud Monitoring และไม่มี fallback เก่า
- [x] แสดงทุกกลุ่มและรอบ 5h/weekly พร้อม used %, unknown/reset semantics ถูกต้อง
- [x] process มี deadline/cancellation/output bounds/cleanup และไม่แสดง raw error/credentials
- [x] settings migration รักษา Enabled/active provider โดยไม่ย้าย key/project ไป AGY
- [x] synthetic tests, independent Claude/Codex reviews, build/format/render ผ่าน
- [x] เปิด build ใหม่ให้ผู้ใช้ตรวจรับข้อมูลจริง

**หลักฐาน:** 2026-10-16 — tests 1,486 ผ่าน, build 0 warnings/errors, format ผ่าน, synthetic WPF renders 40 ภาพ; ดู `Docs/HANDOFF_R012.md`; 2026-10-16 ผู้ใช้ตรวจข้อมูลจริงบน Debug build แล้วผ่าน

## R-011 · ผูก section ข้อมูลเพิ่มเติมเข้า WPF จริง

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับ |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | MainWindow · component ข้อมูลเพิ่มเติม · ProviderTabViewModel · CodexQuotaMapper · synthetic tests |
| เกี่ยวกับ | R-007 · R-009 · R-010 |

**คุณระบุ:**
> ผูกเข้าแอพเลยครับ

**ผมเข้าใจว่า:**
อนุมัติผูกหน้าข้อมูลเพิ่มเติมตามแบบร่างเข้าแอป WPF จริง โดยเพิ่ม component แยกใต้ gauge คงโค้ดวาดเกจและ quota logic เดิม ใช้ข้อมูลจริงจาก snapshot/คำขอ Codex เดิมสำหรับ plan, workspace credits, earned reset count/known expiry และ activity ที่ service ส่งมา พร้อมรายละเอียดที่ขยายได้ ข้อมูลหายต้องแสดงไม่ทราบหรือไม่แสดง ห้ามใช้ข้อมูลจำลองในแอปจริง และ Claude reset แสดงยังตรวจไม่ได้พร้อมคำแนะนำตรวจผ่าน web/Desktop

**ไม่รวม:**
- ไม่ redeem/reset จริง ไม่มอบ credits หรือเปลี่ยน login/account
- ไม่เพิ่มคำขอเครือข่ายใหม่ ไม่แก้ widget หรือ GaugeControl
- AGY/Gemini integration ตาม Docs/AGY-Usage.md เป็นงานแยกถัดไป

**ตรวจรับเมื่อ:**
- [x] component ใหม่อยู่ใต้ gauge เดิม รองรับ theme และหน้าจอแคบ
- [x] ข้อมูล Codex present/zero/null/malformed และ count ต่างจากรายการ details แสดงถูกต้อง ไม่สร้างค่าขึ้นเอง
- [x] Claude แสดงยังตรวจไม่ได้พร้อมคำแนะนำ ไม่มีปุ่มใช้สิทธิ์จริง
- [x] refresh ไม่เหลือข้อมูลเก่า ไม่ซ้ำกับ legacy stats และไม่เปลี่ยน meters
- [x] independent reviews และ synthetic tests/build/format ผ่าน (1,457 passed, 0 warnings/errors, render 40 ภาพ; Docs/HANDOFF_R011.md)
- [x] เปิดแอป Release build ใหม่ให้ผู้ใช้ตรวจรับ (PID 19736)
- [ ] ผู้ใช้ตรวจรับหน้าจอและข้อมูลบัญชีจริง

**ความคืบหน้า:**
- 2026-10-15 — เพิ่ม component ข้อมูลเพิ่มเติมแยกใต้ gauge และผูกข้อมูล snapshot จริง; ผ่าน Claude/Codex independent review และแก้ fallback, setup/API mode, expansion persistence, narrow layout และ numeric boundaries แล้ว; integrator รัน build 0 warnings/errors, format ผ่าน, full tests 1,457 passed และ render 40 ภาพ พร้อมเปิด Release build ให้ผู้ใช้ตรวจรับ ดู Docs/HANDOFF_R011.md สำหรับคำสั่งและข้อจำกัดจริง

## R-010 · ปรับแบบร่างให้คง gauge และแยก section ข้อมูลเพิ่มเติม

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับแบบร่าง |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | artifacts/visuals/aimonitor-reset-preview.html · เอกสารส่งต่อ |
| เกี่ยวกับ | R-009 |

**คุณระบุ:**
> ปรับตามนั้นครับ และถ้าทดสอบผ่านแล้ว ลองเปิดไว้ให้ผมตรวจสอบ
> สร้าง section สำหรับแสดงผลใหม่ใต้ guage ครับ เพื่อให้มั่นใจว่าจะไม่กระทบโค้ดส่วนเดิม

**ผมเข้าใจว่า:**
ปรับแบบร่างให้ gauge วงโค้งเป็นส่วนหลักตามรูปแบบเดิม และแยก section ใหม่ใต้ gauge สำหรับ plan, credits, reset และข้อมูลเสริมเป็นแถวสั้น ๆ พร้อมรายละเอียดที่เปิดเพิ่มได้ ทดสอบด้วยข้อมูลจำลองและเปิดไว้ให้ผู้ใช้ตรวจ

**ไม่รวม:**
- ไม่แก้ GaugeControl, quota logic, WPF หรือ installer ในรอบแบบร่างนี้
- ไม่ใช้ข้อมูลบัญชีจริงหรือ redeem reset

**ตรวจรับเมื่อ:**
- [x] ทั้งสองแบบใช้ gauge วงโค้งและแยก section ข้อมูลเพิ่มเติมอยู่ด้านล่าง
- [x] สลับ provider/reset state และเปิดรายละเอียดได้ โดยไม่มี overflow ที่ 320/736/1024px (`python artifacts/r009_browser_check.py`)
- [x] เปิดแบบร่างให้ผู้ใช้ตรวจ และยืนยันว่าไม่มีการแก้โค้ด gauge/WPF ในงานนี้
- [ ] ผู้ใช้ตรวจรับรูปแบบ

## R-009 · แบบร่างข้อมูลเพิ่มเติมและสิทธิ์ reset ของ Codex/Claude

| | |
|---|---|
| สถานะ | 🧪 รอตรวจรับแบบร่าง |
| วันที่ | 2026-10-15 |
| แตะส่วนไหน | แบบร่างในบทสนทนา · Docs/HANDOFF_R009.md |
| เกี่ยวกับ | R-007 · R-008 |

**คุณระบุ:**
> ได้ครับ ใช้ข้อมูล ลองวาดส่วนแสดงผลข้อมูลอื่นๆ ด้วยครับ และเพิ่มสิทธิ์ reset quota ใน claude ให้ผมด้วยครับ
> reset quota ทั้งใน codex และ claude ครับ

**ผมเข้าใจว่า:**
- ทำแบบร่างหน้าข้อมูลเพิ่มเติมด้วยข้อมูลจำลองที่ระบุชัด พร้อมส่วนแสดงสิทธิ์ reset ทั้ง Codex และ Claude ตามคำชี้แจงล่าสุด
- Codex แสดงจำนวนสิทธิ์และวันหมดอายุเมื่อมีข้อมูล รวม activity streak และ longest running turn ตาม contract ทางการ
- Claude มี limit reset สำหรับบัญชีที่ได้รับข้อเสนอ; แสดงทางไป Settings > Usage และแยกสถานะยังตรวจไม่ได้ออกจากไม่มีสิทธิ์ ไม่อนุมานจำนวนสิทธิ์จาก quota meters
- แบบร่างช่วยตรวจการจัดวางและสถานะก่อนผูกข้อมูลจริง; แอปไม่สามารถมอบสิทธิ์ให้บัญชีแทนผู้ให้บริการ

**ไม่รวม:**
- ไม่ใช้หรือ redeem สิทธิ์ reset ของบัญชีจริง ไม่เพิ่ม credits ไม่แก้แพ็กเกจ
- ไม่อ่าน credentials หรือเรียก live account; ไม่สร้าง Claude private API จากการคาดเดา
- รอบแบบร่างนี้ยังไม่เปลี่ยนโปรแกรม WPF หรือ installer

**ตรวจรับเมื่อ:**
- [x] ดูแบบร่างได้ทั้ง Codex และ Claude พร้อมป้ายข้อมูลจำลอง
- [x] สลับสถานะมีสิทธิ์ / ไม่มีสิทธิ์ / ยังตรวจไม่ได้ โดยไม่เท่ากับศูนย์เมื่อข้อมูลหาย
- [x] ระบุทางใช้สิทธิ์ Claude ที่รองรับจริงและข้อมูล Codex ที่ service คืนได้
- [x] ตรวจ markup/script และ Git diff; ไม่มี live reset หรือ credentials
- [ ] ผู้ใช้ตรวจรับรูปแบบก่อนผูกข้อมูลเข้าโปรแกรมจริง

**ความคืบหน้า:**
- 2026-10-15 — Agy สร้างแบบร่าง Cards/Compact rows; ผ่าน independent Claude/Codex review และ Codex integration แก้ stale badge; browser synthetic checks ผ่าน 6 provider/state combinations และ layout 320/736/1024; เอกสาร `Docs/HANDOFF_R009.md`, `Docs/REVIEW_R009.md`. ยังไม่เปลี่ยน WPF หรือใช้สิทธิ์ reset จริง; task-specific CLI sessions ปิดแล้ว
