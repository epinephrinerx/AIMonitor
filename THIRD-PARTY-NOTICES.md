# Third-Party Notices — AIMonitor

AIMonitor is built on top of the following open-source components.
Their licences are reproduced below as required by each licence's terms.

---

## .NET Runtime and Libraries

**© Microsoft Corporation**
<https://dotnet.microsoft.com/>

The application is built with .NET 10.0, Windows Presentation Foundation (WPF)
and Windows Forms (WinForms), published as a self-contained executable.

The ESP32 desk display link uses the `System.IO.Ports` NuGet package
(<https://www.nuget.org/packages/System.IO.Ports>), part of the same .NET libraries.

The .NET runtime, WPF, WinForms and `System.IO.Ports` are licenced under the
**MIT Licence** (SPDX: MIT).

```
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## xUnit.net (test-only dependency — not shipped in release binary)

**© .NET Foundation and Contributors**
<https://xunit.net/>

Used exclusively in the automated test suite (`AIMonitor.*.Tests` projects).
`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, and
`coverlet.collector` are not included in the published application binary.

Licensed under the **Apache License 2.0** (SPDX: Apache-2.0).
<https://www.apache.org/licenses/LICENSE-2.0>

---

## ccusage (logic adapted, and optional external tool — not shipped)

**© 2025 ryoppippi**
<https://github.com/ccusage/ccusage>

AIMonitor can run a `ccusage` that the user installed separately (it is not bundled with the
installer). The Claude transcript de-duplication rules (message/request keys, sidechain replay and
survivor choice), the advisor-iteration records and the Claude config-directory resolution in
`ClaudeTranscriptStore` / `ClaudeTranscriptPathResolver` were re-implemented in C# from ccusage's
behaviour; no ccusage source code is included.

Licensed under the **MIT License** (SPDX: MIT):

```
MIT License

Copyright (c) 2025 ryoppippi

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## Microsoft.Windows.SDK.NET and WinRT.Runtime (C#/WinRT)

**© Microsoft Corporation**
<https://github.com/microsoft/CsWinRT>

The Windows SDK .NET projection (`Microsoft.Windows.SDK.NET`) and its runtime (`WinRT.Runtime`) come with the
`net10.0-windows10.0.19041.0` target framework and let the Microsoft Store copy use the Windows start-up task
and package-detection APIs. They are compiled into the single-file executable and are licenced under the
**MIT Licence** (SPDX: MIT), the same text as above with "Copyright (c) Microsoft Corporation".

---

## GDI+ / Windows Graphics Device Interface

The tray icon is rendered using GDI+ drawing routines available through
`System.Drawing` (part of the .NET runtime). GDI+ is a Windows operating
system component licensed by Microsoft under the terms that govern the
Windows operating system.

---

## Service logos

The widget shows the Claude, Codex and Antigravity logos (`assets/`, converted by
`tools/make_widget_logos.py` into `src/AIMonitor.Presentation.Wpf/Assets/Logos/`). They are
trademarks of their respective owners, are used only to identify each service, and are not
covered by this project's licence.

---

*This file was last reviewed: 2026-11-28.*
*If you discover an omission or inaccuracy, please open an issue on the project repository.*
