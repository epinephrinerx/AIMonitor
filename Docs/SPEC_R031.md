# SPEC R-031 — ESP32 display through CenterMonitor Bridge (TCP)

Requirement: `Requirements.md` R-031. Coding Owner: Claude Opus 5.5. Read the "Inspector A resolutions" section at the end: it overrides S1–S8. Branch base: `agent/claude-r030-msix`
(R-030 touches the same `App.xaml.cs` / `SettingsDialog`).

The CenterMonitor Bridge is a separate program on the same PC that listens on a local TCP port (default 7782) and
forwards lines to the ESP32 display. To AIMonitor it behaves exactly like the serial port: same lines, same
`ping` → `pong aimonitor-cyd 1` handshake, same `ok` replies. Nothing in the wire format changes.

## S1 — Settings model (`AIMonitor.Application/Settings/AppSettings.cs`)

New properties, next to `EspDisplayPort`:

```csharp
public const string EspDisplayConnectionCom = "com";
public const string EspDisplayConnectionBridge = "bridge";

/// "com" (USB serial, EspDisplayPort) or "bridge" (CenterMonitor Bridge over TCP on 127.0.0.1). R-031.
public string EspDisplayConnection { get; init; } = EspDisplayConnectionCom;

/// TCP port of the CenterMonitor Bridge on 127.0.0.1. R-031.
public int EspBridgePort { get; init; } = BridgeEndpoint.DefaultPort;   // 7782

public bool EspDisplayUsesBridge() => EspDisplayConnection == EspDisplayConnectionBridge;

/// The port name handed to DisplayFeed.Configure: "tcp:<EspBridgePort>" in bridge mode, otherwise EspDisplayPort.
public string EspDisplayFeedPort() => ...;
```

- `Normalize()`: `EspDisplayConnection` is kept only when it is exactly `"com"` or `"bridge"` (ordinal,
  case-sensitive, no trimming); anything else, including null, becomes `"com"`. `EspBridgePort` outside 1–65535
  becomes 7782. `EspDisplayPort` normalisation is unchanged, so a bridge choice never alters the saved COM port.
- `EspDisplayFeedPort()` must not throw: in bridge mode an invalid `EspBridgePort` (an un-normalised instance) uses 7782.
- Old `settings.json` files without the two fields load as `"com"` / 7782 (no migration code).
- JSON names follow whatever naming the existing properties already get; no attributes added.

## S2 — `BridgeEndpoint` (new, `AIMonitor.Application/Display/BridgeEndpoint.cs`)

```csharp
public static class BridgeEndpoint
{
    public const string Prefix = "tcp:";
    public const int DefaultPort = 7782;
    public const int MinPort = 1;
    public const int MaxPort = 65535;
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(3);

    public static bool IsValidPort(int port);              // 1..65535
    public static int? ParsePortText(string? text);        // see below
    public static string PortName(int port);               // "tcp:7782"; ArgumentOutOfRangeException when invalid
    public static bool TryParse(string? portName, out int port);
    public static string DisplayName(int port);            // "CenterMonitor Bridge (127.0.0.1:7782)"
}
```

- `ParsePortText`: trims surrounding white space; then 1–5 ASCII digits only (no sign, no spaces inside, no
  non-ASCII digits) whose value is 1–65535; otherwise `null`. `"07782"` → 7782. `""`, `null`, `"0"`, `"65536"`,
  `"+80"`, `"80a"`, `"8 0"`, `"١٢"` → `null`.
- `TryParse`: `Prefix` matched case-insensitively, followed by 1–5 ASCII digits and nothing else, value 1–65535.
  `"tcp:7782"`, `"TCP:80"` → true. `"tcp:"`, `"tcp:0"`, `"tcp:65536"`, `"tcp: 80"`, `"tcp:80 "`, `"tcp:+80"`,
  `"tcp:localhost:80"`, `"COM5"`, `null` → false with `port = 0`.
- There is no host anywhere in the type: the bridge is always 127.0.0.1.

## S3 — `DisplayFeed` (`AIMonitor.Application/Display/DisplayFeed.cs`)

- New `public static TimeSpan RetryDelay(string? portSetting)`: `BridgeEndpoint.RetryInterval` (3 s) when
  `BridgeEndpoint.TryParse(portSetting, out _)`, otherwise `RetryInterval` (15 s, unchanged).
- Both places that set `_nextAttempt = now + RetryInterval` (failed connect, failed write) use
  `RetryDelay(portSetting)` instead.
- No other change: a `"tcp:N"` setting is not `auto`, so it is tried as the only candidate through
  `ISerialDisplayPort.Open`, and `GetPortNames` is not called in bridge mode. Probe, heartbeat and frame logic stay.
- Update the `Searching` doc comment so it no longer claims a fixed 15 s.

## S4 — `DisplayConnectionPort` (new, `AIMonitor.Infrastructure/Display/DisplayConnectionPort.cs`)

`public sealed class DisplayConnectionPort : ISerialDisplayPort`

- Constructors: `DisplayConnectionPort(ISerialDisplayPort serial)` (null → `ArgumentNullException`) and a
  parameterless one that wraps `new SerialPortDisplayPort()`.
- `GetPortNames()` returns the serial list only; the bridge is never listed, so Auto stays serial-only.
- `Open(name)`: when `BridgeEndpoint.TryParse(name, out var port)` → TCP connection to
  `new IPEndPoint(IPAddress.Loopback, port)` only (never DNS, never `localhost`, never another address);
  otherwise delegate to the serial port unchanged.
  - Connect timeout 2 s → `IOException("CenterMonitor Bridge did not accept a connection on 127.0.0.1:<port>.")`;
    a refused connection may surface as the `SocketException` itself (the feed catches every exception).
    The socket is disposed on every failure path.
  - `NoDelay = true`; send timeout 1 s.
- The returned connection (`internal sealed class BridgeConnection : ISerialDisplayConnection`):
  - `PortName` = the name passed to `Open` (e.g. `"tcp:7782"`).
  - `WriteLine(line)`: first discards input that arrived since the last read (as the serial port does, so stale
    `ok` replies never answer the next ping); if the peer has closed the socket, throws `IOException`; then sends
    UTF-8 (no BOM) `line + "\n"`.
  - `ReadLine(timeout)`: returns the next line split at `\n`, with a trailing `\r` removed, decoded as UTF-8;
    lines may arrive split across several TCP segments or several in one segment; returns `null` when no full line
    arrives within `timeout`; throws `IOException("CenterMonitor Bridge closed the connection.")` when the peer
    closes.
  - `Dispose()` shuts down and closes the socket and never throws, even after the peer closed.

## S5 — Settings dialog (`SettingsViewModel`, `SettingsDialog.xaml`)

ESP32 group, in this order:

1. CheckBox `EspDisplayCheckBox`, text **"Send quota to an ESP32 display"** (was "... over USB").
2. Label "Connection", then two RadioButtons bound to `EspDisplayUsesBridge`:
   `EspConnectionComRadio` **"USB serial port"** and `EspConnectionBridgeRadio`
   **"CenterMonitor Bridge (TCP on this PC)"**. Both enabled only when `EspDisplayEnabled`.
3. Existing "Port" ComboBox `EspDisplayPortComboBox`, now `IsEnabled="{Binding IsComPortEnabled}"`.
4. Label "Bridge port", TextBox `EspBridgePortTextBox` (MaxLength 5, width like the interval box) bound
   `EspBridgePortText` (UpdateSourceTrigger=PropertyChanged), `IsEnabled="{Binding IsBridgePortEnabled}"`;
   under it TextBlock `EspBridgePortError` bound `EspBridgePortError`, visible only when non-empty.
5. "View and style…" link and the existing hint, unchanged; then a second hint `EspBridgeHint`, visible only
   when `EspDisplayUsesBridge`: **"AIMonitor connects only to 127.0.0.1 (this PC). Start CenterMonitor Bridge
   first; AIMonitor retries every 3 seconds."**

ViewModel (all raise `PropertyChanged` for every dependent property when an input changes):

- `bool EspDisplayUsesBridge` — initial value `entry.EspDisplayUsesBridge()`.
- `string EspBridgePortText` — initial `entry.EspBridgePort` as invariant text; validated on every change.
- `string EspBridgePortError` — `""` when `BridgeEndpoint.ParsePortText` accepts the text, otherwise
  **"Enter a number from 1 to 65535."** `bool HasBridgePortError` = error is non-empty **and**
  `IsBridgePortEnabled`.
- `bool IsComPortEnabled` = `EspDisplayEnabled && !EspDisplayUsesBridge`;
  `bool IsBridgePortEnabled` = `EspDisplayEnabled && EspDisplayUsesBridge`.
- `SaveCommand` cannot execute while `HasBridgePortError` (added to the existing interval/budget condition, and
  re-evaluated when `EspDisplayEnabled`, `EspDisplayUsesBridge` or `EspBridgePortText` change).
- `SaveAsync` writes `EspDisplayConnection` (`"bridge"` / `"com"`) and `EspBridgePort` = the parsed text, or the
  entry value when the text is invalid (only reachable while the box is disabled). `EspDisplayPort` is saved
  exactly as today in both modes.
- Cancel restores nothing new (these are not live previews).

## S6 — Composition (`App.xaml.cs`)

- `_displayPort` becomes `DisplayConnectionPort` (or `ISerialDisplayPort`) created with
  `new DisplayConnectionPort()`; `ListSerialPorts()` keeps returning `GetPortNames()` (serial only).
- Both `Configure` calls pass `settings.EspDisplayFeedPort()` instead of `settings.EspDisplayPort`.
- Nothing else: AIMonitor shows no display connection status today (R-022) and R-031 adds none, so there is no
  tooltip text to change. (This replaces item 4 of R-031 "ผมเข้าใจว่า"; recorded under R-031.)

## S7 — Documents

- `Docs/PRIVACY.md`, section "ESP32 desk display": add that, if the CenterMonitor Bridge connection is chosen,
  the same lines go over a TCP connection to 127.0.0.1 on the chosen port (this PC only, not the network, no
  encryption or login because it never leaves the PC). Keep the "Never your account…" sentence.
- `Docs/STORE_SUBMISSION.md`: if its privacy/description text mentions the ESP32 display, add the same one-line
  note; otherwise unchanged.
- `README.md`: one line under the ESP32 display section, if there is one.

## S8 — Tests the Test Author writes (spec is the oracle)

- `AppSettings`: defaults `"com"`/7782; `Normalize` cases from S1; `EspDisplayFeedPort()` both modes, including
  an invalid port in bridge mode → `"tcp:7782"`; bridge mode leaves `EspDisplayPort` as saved; JSON round trip
  through the real settings store keeps both fields; a JSON file without them loads `"com"`/7782.
- `BridgeEndpoint`: every case listed in S2, `PortName` throws for 0 and 65536, `DisplayName(7782)`.
- `DisplayFeed`: with a fake `ISerialDisplayPort` and fake clock — a failed `"tcp:7782"` connect retries after
  3 s, not before; `"COM5"` still waits 15 s; `GetPortNames` is not called in bridge mode; switching from
  `"COM5"` to `"tcp:7782"` drops the COM connection and searches at once; a write failure on the bridge retries
  after 3 s.
- `DisplayConnectionPort` with a real `TcpListener` on `IPAddress.Loopback`, port 0 (ephemeral): ping/pong through
  `DisplayFeed`-style use; `\r\n` trimmed; two lines in one segment and one line split in two segments; read
  timeout → `null`; peer close → `IOException` on read and on the next write; nothing listening → throws;
  non-`tcp:` names reach the wrapped serial fake and `GetPortNames` comes from it; `PortName` echoes the name;
  `Dispose` twice and after peer close does not throw; the accepted client's remote endpoint is 127.0.0.1.
- `SettingsViewModel`: initial values from entry settings; enable rules of S5; error text and Save blocked
  only while the bridge box is enabled; Save writes the two fields; COM port unchanged by a bridge save.
- XAML: the named elements and texts in S5 exist with the stated bindings.
- Tests must not depend on a real bridge or a real COM port, and must use only loopback sockets.

## S9 — Owner checks (not automated)

With the real bridge: the display shows the same data as over COM; closing and reopening the bridge reconnects
within about 3 s with no error dialog; switching back to COM works. Repeat the first check in the MSIX dev install
(full trust apps are not in an AppContainer, so loopback should work; this confirms it).

## Decisions

- D1: Status/tooltip text from the requirement is dropped — AIMonitor has no display status UI (S6).
- D2: The bridge is chosen by a radio button in Settings, not a ComboBox entry, because its port is typed, not
  discovered.
- D3: An invalid bridge port blocks Save only while its box is enabled; otherwise the previous value is kept.

## Inspector A resolutions (2026-12-11) — these override S1–S8 wherever they differ

Inspector stage A (agy gemini-4-carbon-high, report `.worktrees/logs/r031-inspA.md`) found A-01…A-10; the Coding
Owner accepts all of them as worded below.

- **R1 (A-01) radio binding.** Add `bool EspDisplayUsesCom { get => !EspDisplayUsesBridge; set => EspDisplayUsesBridge = !value; }`
  (raising `PropertyChanged` for both names), like `WidgetPagesByService` / `WidgetPagesByQuota`. Both RadioButtons have
  `GroupName="EspDisplayConnection"`; `EspConnectionComRadio.IsChecked="{Binding EspDisplayUsesCom}"`,
  `EspConnectionBridgeRadio.IsChecked="{Binding EspDisplayUsesBridge}"`. No converter.
- **R2 (A-02) peer close and exception types.** `BridgeConnection.WriteLine`: clear the internal unread byte buffer, then
  while `socket.Poll(0, SelectMode.SelectRead)` receive into a scratch buffer; `Receive` returning 0 marks the connection
  closed and throws `IOException("CenterMonitor Bridge closed the connection.")`; then send all bytes of `line + "\n"`.
  Every `SocketException` raised by `ReadLine` or `WriteLine` (drain, receive or send) is wrapped in an `IOException`
  (inner exception kept). Once marked closed, later `ReadLine`/`WriteLine` throw the same `IOException`.
  Tests: (a) peer closes → `ReadLine` throws `IOException`, then `WriteLine` on the same connection throws `IOException`;
  (b) peer closes an idle connection, the test waits 200 ms, then the first `WriteLine` throws `IOException` with no
  `ReadLine` before it.
- **R3 (A-03) error visibility.** `EspBridgePortError` depends only on `EspBridgePortText` (stays non-empty for invalid
  text even while the box is disabled). `HasBridgePortError` = error non-empty **and** `IsBridgePortEnabled`; it drives
  both the TextBlock `EspBridgePortError` (`Visible` when true, `Collapsed` otherwise, like `IntervalErrorText`) and
  `SaveCommand`.
- **R4 (A-04) malformed tcp names.** In `Open(name)`: a name starting with `"tcp:"` (ordinal, case-insensitive) that
  `BridgeEndpoint.TryParse` rejects throws `ArgumentException` without calling the wrapped serial port. Only names
  that do not start with `"tcp:"` go to the serial port. Test: `"tcp:localhost:7782"`, `"tcp:0"`, `"tcp:"` throw
  `ArgumentException` and the serial fake records no `Open`.
- **R5 (A-05) socket details.**
  - Socket created with `AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp`; endpoint
    `new IPEndPoint(IPAddress.Loopback, port)`.
  - Connect failure throws `IOException` (2 s timeout) or `SocketException` (refused), never `AggregateException`.
    Test: nothing listening → `ex is IOException or SocketException`.
  - `ReadLine(timeout)` buffers raw bytes (no `StreamReader`); `timeout` is one total deadline across receives (never
    pass 0 or a negative value to a blocking call; `timeout <= TimeSpan.Zero` only takes what is already available and
    returns `null` when no full line is buffered); partial bytes are kept across a timeout; complete lines already
    buffered are returned before EOF is reported; EOF (including after an unterminated partial line) throws the
    `IOException` of R2; one trailing `\r` (0x0D) before `\n` is removed; the line is decoded as UTF-8 only once
    complete (multi-byte characters split across segments decode correctly); an unterminated line longer than
    65,536 bytes throws `IOException`.
- **R6 (A-06) UI details.** "Connection" and "Bridge port" are `TextBlock`s with `Style="{StaticResource FieldLabel}"`.
  `EspBridgePortTextBox` has `MaxLength="5"` and `Width="90"`. Hidden means `Visibility.Collapsed`; `EspBridgeHint` is
  `Visible` exactly when `EspDisplayUsesBridge`. `SettingsViewModel` constructor signature unchanged.
  `EspBridgePortText` setter treats `null` as `""`. `PropertyChanged` is raised for a dependent property when its value
  changes (tests assert only transitions where the value changes). None of the ESP32 properties call the live preview.
  "Save blocked" means `SaveCommand.CanExecute(null) == false`.
- **R7 (A-07) JSON and missing tests.** `JsonSettingsStore` uses web (camelCase) names: the keys are
  `"espDisplayConnection"` and `"espBridgePort"`; a file without `"schemaVersion": 1` is treated as corrupt. Legacy test:
  valid v1 JSON with `"schemaVersion": 1` and `"espDisplayPort": "COM5"` but without the two new keys loads
  `EspDisplayPort == "COM5"`, `"com"`, 7782, and creates no `.bak`. Extra tests: `new DisplayConnectionPort(null!)`
  throws `ArgumentNullException`; `WriteLine` discards stale input (a second line from an earlier segment, and a line
  the peer sent before `WriteLine`) so the next `ReadLine` returns the reply to the new line; `DisplayFeed.RetryDelay`
  for `"tcp:7782"`, `"TCP:1"` (3 s) and `"tcp:0"`, `"COM5"`, `"auto"`, `null` (15 s).
- **R8 (A-08) normalisation.** In COM mode `EspDisplayFeedPort()` returns `NormalizeDisplayPort(EspDisplayPort)` (never
  null, never `"tcp:…"`). `BridgeEndpoint.DisplayName(port)` throws `ArgumentOutOfRangeException` for an invalid port,
  invariant culture.
- **R9 (A-09) concurrent Configure.** When `TryConnect` or `WriteLine` fails in `Step()`, set
  `_nextAttempt = now + RetryDelay(portSetting)` inside `lock (_gate)` only if `_enabled` is still true and `_portSetting`
  still equals `portSetting` (ordinal ignore-case); otherwise leave the `DateTimeOffset.MinValue` that `Configure` set.
  Test: with a fake whose `Open` calls `Configure(true, "tcp:7782")` before throwing for `"COM5"`, the next `Step()` at
  the same fake time tries `"tcp:7782"` at once.
- **R10 (A-10) documents.** `Docs/PRIVACY.md`: new `Last updated` date; the ESP32 section says that in both the
  installer and Microsoft Store copies, choosing CenterMonitor Bridge sends the same lines over TCP to 127.0.0.1 on the
  chosen port (this PC only, never the network, no TLS or login). `Docs/STORE_SUBMISSION.md` §7 (`runFullTrust`
  justification): "a user-selected USB serial (COM) port or a local TCP port on 127.0.0.1 (CenterMonitor Bridge)"; §6
  unchanged. `Docs/ARCHITECTURE.md` external dependencies row for the ESP32 display: add the optional `127.0.0.1:<port>`
  TCP transport (connect timeout 2 s, send timeout 1 s, retry 3 s).

## Roster for this phase (Docs/AI_WORKFLOW.md §1, 2026-12-11)

Writing Owner 2 = Codex GPT-6-Luna (Medium) writes S1–S7 · Test Author = Claude Sonnet 5.5 (Medium) writes S8 + R-tests ·
Inspector stage B = agy Gemini-4-Neon (Medium) · Reviewer1 = Codex GPT-6-Sol (High) · Reviewer2 = Claude Fable 5.2 (High) ·
Integrator = Claude Opus 5.5.

## Integration decisions (2026-12-11) — override R1 where they differ

- **R11 (radio grouping, replaces the GroupName part of R1).** The two connection RadioButtons have **no `GroupName`**;
  they are grouped by sharing the same parent panel. Reason (found at integration): WPF scopes a `GroupName` group by
  the element's PresentationSource root, which is null both for a dialog not yet shown and for a closed dialog. With
  TwoWay `IsChecked` bindings, opening a new SettingsDialog while an earlier one is closed but not yet collected
  unchecks radios across the two and flips the earlier and the new view model (`RadiosAndTextBox_FollowTheViewModel`
  failed 9/10 runs of its class; 0/5 without `GroupName`). Bindings stay as in R1.
  Tests: assert both radios have an empty `GroupName` and share one parent; regression test: create, show and close a
  dialog whose view model is in bridge mode, then (without forcing GC) create and show a second dialog in COM mode —
  the second dialog shows COM checked and its view model stays COM, and the first view model stays bridge.
- **R12.** `BridgeEndpoint.TryParse` must leave `port = 0` whenever it returns false, including in-range-length digits
  out of range (`"tcp:65536"`) — already required by S2; the code returned false with `port = 65536`.

## Review decisions (2026-12-11) — Reviewer1 (Codex GPT-6-Sol), Reviewer2 (Fable 5.2), Inspector B (agy Gemini-4-Neon)

- **R13 (Reviewer2 F1, major) bridge liveness.** Requirement R-031 says a dropped bridge is retried every 3 s and the
  owner check expects reconnect within about 3 s; S3 only noticed a close at the next write (up to 30 s heartbeat).
  In `DisplayFeed.Step()`, when connected, the port setting is a bridge name (`BridgeEndpoint.TryParse`) and no send is
  due in this step, call `_connection.ReadLine(TimeSpan.Zero)` once (any line read is ignored). If it throws, close the
  connection (state `Searching`) and schedule the retry with `RetryDelay` through the R9 guard. Serial ports are never
  polled this way. With the 1 s loop tick, a closed bridge is noticed within about 1 s and retried 3 s later.
  Tests: fake connection in bridge mode whose `ReadLine(TimeSpan.Zero)` throws after the handshake → next `Step()`
  without a due frame gives `Searching`, `Open` again at +3 s not before; COM mode never calls `ReadLine` after the
  handshake; a line returned by the poll is ignored (state stays `Connected`, no extra write); loopback end-to-end:
  feed connected through `DisplayConnectionPort`, server closes the accepted socket, within 2 s of `Step()` calls
  (fake clock advanced 1 s per call) the state is `Searching`.
- **R14 (Reviewer1 REV1).** `DisplayConnectionPort.Open(null)` passes `null` to the wrapped serial port unchanged (no
  `NullReferenceException` from the wrapper). Test with the serial fake.
- **R15 (Reviewer2 F5).** In `BridgeConnection.ReadLine`, `Socket.Poll` is inside the same `SocketException` → `IOException`
  wrapping as `Receive`.
- **R16 (documents).** `README.md` ESP32 section: one line saying the readings can also go to the CenterMonitor Bridge on
  127.0.0.1 (Settings › ESP32 desk display › Connection), default port 7782 (S7, both reviewers). `Docs/ARCHITECTURE.md`:
  keep the serial write timeout 1 s next to the new bridge figures (F4). Update comments that still say the feed is
  serial-only (`DisplayFeed.cs` class summary and `Configure`, `AppSettings.EspDisplayEnabled`, `App.xaml.cs` 5b).
- **Accepted risk (Reviewer2 F3).** With no bridge listening, a connect attempt can take the full 2 s on Windows, and
  quitting during that attempt can delay exit by up to about 2 s. Not a hang; kept as is.
- **Tests (Inspector B):** add or fix as in the stage B report items 1–7: R9 on the write-failure path; forced RST
  (`LingerOption(true, 0)`) → `IOException` with inner `SocketException` for `ReadLine` and `WriteLine`; one total
  `ReadLine` deadline with bytes trickling in; a valid 60,000-byte line is read; isolate each `CanExecuteChanged`
  check; `HasBridgePortError` raised and error hidden when `EspDisplayEnabled` toggles; no `IsComPortEnabled` assert on a
  false→false transition; `GC.KeepAlive(first)` in the R11 regression test; `Stopwatch` instead of `DateTime.UtcNow`;
  `NoDelay` on test sockets. The vacuous culture test may stay but must not be counted as proof. Connect timeout,
  `NoDelay` and `SendTimeout` stay untested (accepted).
