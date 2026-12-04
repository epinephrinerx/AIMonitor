# AIMonitor 2.1.0

- **Meter style** in Settings: show each quota as a **Gauge** (default, as before) or as a horizontal **Bar**. The setting applies to the main window and the widget (R-028).
- **Gauge size** in Settings: **Large** (default, as before), **Medium** or **Small** for the main window's gauges. The widget keeps fitting its meters to its own size. Long names are wrapped inside the ring and trimmed with "…" only when they still do not fit (R-026).
- **Main window view** in Settings: **By service** (default, as before) or **By quota type**, which shows **Session**, **Weekly** and **Other** tabs with each service's windows of that kind, every meter headed by its service logo and name (R-027).
- New **ESP32 display** window (Settings › ESP32 display…, or **View and style…** in the ESP32 group of Settings) to choose how the desk display shows quota:
  - Style: Gauge or Bar. Needs ESP32 firmware with bar support.
  - View: by quota type or by service. Firmware support for the service view is still being written; until then the board keeps showing quota pages.
  - "Keep the board's choice" (default) sends nothing, so the board keeps what it remembers. The choices are sent as optional fields of protocol v1, so older firmware keeps working (R-029).

Windows x64 downloads: use **AIUsageMonitor Setup 2.1.0.exe** to install, or **AIUsageMonitor 2.1.0.exe** for the self-contained portable app. Settings carry over from 2.0.5; the new settings start at the values above. Keep the previous installer for rollback.

Validation: Release and Debug builds with 0 warnings/errors; all 3,580 synthetic .NET tests pass (Domain 344, Application 333, Infrastructure 1,659, WPF 1,244), format verification, the NuGet vulnerability audit and the verification tests pass; synthetic screen renders were inspected. Each change went through spec inspection, separate code and test authors, two code reviews and mutation checks of the tests. Codex was unavailable, so other models stood in for the Inspector and the second reviewer. The owner checked R-029's style on a real board with firmware that supports it; the service view cannot be checked on a board yet. R-026, R-027 and R-028 are not yet accepted by the owner in the real app. Real-desktop DPI/tray and clean-machine upgrade smoke matrices were not repeated. Executables are unsigned.
