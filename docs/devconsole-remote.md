# GTABridge DevConsole - remote attach design

Status: **implemented in DevConsole 0.6.0 and verified in game (2026-12-17); 0.6.1 fixed the viewer Comandos keyboard focus and 0.7.0 adds Spectre.Console rich output and autocomplete (viewer-only; no protocol or host changes)**. This document
started as the design for the last Phase 6 backlog item, "Remote/Attach across machines
(needs authenticated transport design)", and is kept as the contract; §11 records the
implementation files, tests and in-game evidence. The local named pipe and
`--list`/`--pid`/`--pipe` remain unchanged.

## 1. Goal and non-goals

**Goal:** let the external DevConsole viewer on machine A attach to a running `gta-vc.exe`
with the GTABridge host on machine B, live (logs, events, state, metrics, panels, artifacts,
and policy-limited commands), over a network with an authenticated, encrypted transport.

**Non-goals:**

- No discovery (mDNS/UDP broadcast), no cloud relay, no NAT traversal, no UPnP port mapping.
  The operator passes `host:port` explicitly.
- No web UI, no browser/mobile client, no multi-viewer fan-out: still **one viewer per game
  session** across both transports (see §5).
- No user accounts/RBAC. One shared session token is the credential; policy levels are chosen
  by the host operator through environment variables.
- No file download or remote artifact opening. Artifacts are reported by the game but
  `open`/path links stay local-only in the viewer (see §7).
- `eval` is not made "safe" by remote attach. It remains the opt-in single-expression C# feature
  of 0.5.0, and behind an additional remote policy level (see §6).
- No change to `GTABridge.dll` (net48/x86, C# 7.3, zero new NuGet packages) or to the local
  pipe protocol. Terminal.Gui remains viewer-only (net10.0 x64).

## 2. Summary of decisions

| Topic | Decision |
|---|---|
| Transport | TCP + TLS 1.2 via BCL `TcpListener`/`SslStream` on the host and `TcpClient`/`SslStream` in the viewer. No new NuGet packages. |
| Server certificate | Ephemeral self-signed RSA-2048/SHA-256 certificate generated per host start (`CertificateRequest.CreateSelfSigned`, available in net48), never persisted. |
| Certificate trust | Explicit SHA-256 certificate pinning (`--fingerprint <hex>`) on the viewer; no CA, no hostname validation, no TOFU/`--insecure` mode. |
| Client authentication | Shared-secret session token sent only inside TLS, compared in constant time; `GTABRIDGE_DEVCONSOLE_TOKEN` (or `..._TOKEN_FILE`). |
| Pre-auth exposure | Nothing (no `hello`, logs, state or events) is sent before authentication succeeds. |
| Default state | Listener **disabled** unless `GTABRIDGE_DEVCONSOLE_LISTEN=<ip>:<port>` is set. Missing/short token disables the listener with a WARN. |
| Remote command policy | `GTABRIDGE_DEVCONSOLE_REMOTE=observe|control|full`, default `observe` (read-only commands and observation). `eval` requires `full` **and** `GTABRIDGE_DEVCONSOLE_EVAL=1`. Enforced on the host. |
| Single viewer | Shared slot between local pipe and remote listener; local pipe has priority (waits for the slot), remote connections are rejected while busy. |
| Protocol | Protocol version stays `1`. Remote adds the `auth`/`authOk`/`authFail` handshake lines and additive `hello` fields (`transport`, `remotePolicy`). |

## 3. Host configuration (game machine)

Environment variables read once at `DevConsoleHost.Start` (existing env helper), never from the
game thread after start:

| Variable | Meaning |
|---|---|
| `GTABRIDGE_DEVCONSOLE_LISTEN` | `<address>:<port>` to listen on, e.g. `127.0.0.1:47123`, `192.168.1.20:47123`, `0.0.0.0:47123`, `[::1]:47123`. Unset/empty = no remote listener (default). Invalid value or busy port = WARN and the listener is disabled; the game and local pipe continue unaffected. |
| `GTABRIDGE_DEVCONSOLE_TOKEN` | Shared secret. Recommended: 32 random bytes base64url (the viewer can print one with `--generate-token`). Required unless `..._TOKEN_FILE` is set. Shorter than 16 characters or missing = listener disabled with WARN (**fail closed; never open an unauthenticated listener**). |
| `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` | Alternative to `..._TOKEN`: path to a file whose trimmed first line is the token (read once at start, max 4 KiB). Ignored if `..._TOKEN` is set. |
| `GTABRIDGE_DEVCONSOLE_REMOTE` | `observe` (default), `control` or `full` (case-insensitive). Unknown value = WARN and `observe`. Only meaningful when the listener is enabled. |

The existing variables (`GTABRIDGE_CONSOLE_HOST`, `GTABRIDGE_DEVCONSOLE_EVAL`,
`GTABRIDGE_DEVCONSOLE_STATE`, `GTABRIDGE_DEVCONSOLE_PATH`, `GTABRIDGE_DEVCONSOLE_AUTOTEST`,
`GTABRIDGE_DEVCONSOLE_EVAL`) keep their current meaning. The listener is independent of
`GTABRIDGE_CONSOLE_HOST`: `internal` + `LISTEN` is the recommended headless test setup (no
auto-launched viewer competing for the single slot).

On successful start the host logs one INFO line with the bind address, policy and certificate
fingerprint (the fingerprint is public, not a secret):

```
[DevConsole] remote listener on 0.0.0.0:47123 tls-sha256=<64 lowercase hex> policy=observe
```

On failure (bad address, port busy, missing token) it logs a WARN and does not start the
listener. Starting/stopping the listener happens off the game thread; sockets never block the
game loop.

## 4. Transport and handshake

### 4.1 TLS

- Host creates an ephemeral RSA-2048 self-signed certificate at listener start:
  subject `CN=GTABridge DevConsole <pid> <sessionId>`, SHA-256 signature, 12 h validity,
  `DigitalSignature | KeyEncipherment`, EKU server authentication. The private key stays in
  process memory and is disposed on stop.
- `SslStream` with `SslProtocols.Tls12` on the host (`net48`). The viewer accepts TLS 1.2+.
- The certificate fingerprint is SHA-256 over `X509Certificate2.RawData`, lowercase hex
  (64 chars). The viewer computes the same hash from the server certificate and rejects the
  connection unless it equals `--fingerprint` (case-insensitive, optional `:`/`-` separators
  stripped).
- Because the certificate is ephemeral, the fingerprint changes when the game process
  restarts. The operator reads the new fingerprint from the host log line and restarts the
  viewer. This is intentional: no long-lived private key is stored on disk.

### 4.2 Handshake sequence

```
viewer                                    game host (remote listener)
  | TCP connect ------------------------------>|
  | TLS ClientHello ------------------------->|
  |<------------------------ ServerHello, cert |  (viewer verifies pinned SHA-256 or aborts)
  | {"type":"auth","protocol":1,"token":"..."} |
  |------------------------------------------->|  constant-time compare
  |<---------------------------- {"type":"authOk","protocol":1}
  |<---------------------- hello + ring replay|  existing protocol 1 from here on
  | {"type":"ping"|"command",...} ------------>|  existing commands/results
```

- TLS handshake timeout: 5 s. Auth line timeout: 5 s. The auth line is capped at 8 KiB; a
  malformed, oversized or late line closes the connection. Every failure is logged as
  `[DevConsole] remote auth failed from <ip>` (or `... handshake failed from <ip>: <reason>`)
  without the token or raw TLS error details.
- Auth failure response: `{"type":"authFail","error":"authentication failed"}` then close. The
  response is identical for unknown token, missing token and protocol mismatch (no oracle).
- Rate limit: after 5 failed handshakes/auth attempts within 60 s the listener pauses accepting
  for 30 s and logs one WARN. Accepted auth resets the counter.
- The token is compared by hashing both sides to SHA-256 and comparing fixed-time
  (`FixedTimeEquals` on net10; manual constant-time loop on net48). Token length cap 512
  characters; no token content ever appears in logs, `hello`, state, responses, recordings or
  exports.
- After `authOk`, the stream is handed to the same NDJSON session logic as the pipe: the TLS
  connection writes `hello`, replays the ring (`ringCapacity` log/event items), then streams
  logs/events/state/metrics and accepts `ping`/`command`. Existing 1 MiB max line, seq gap
  detection and timeouts apply unchanged.

### 4.3 Protocol additions (additive in protocol 1)

New message types (remote TLS transport only; the local pipe never sends or expects them):

- viewer -> host: `{"type":"auth","protocol":1,"token":"<secret>"}`
- host -> viewer: `{"type":"authOk","protocol":1}` / `{"type":"authFail","error":"authentication failed"}`

`hello` gains optional fields:

- `"transport":"pipe"|"tls"` (new hosts always emit it; viewers must default a missing value to
  `"pipe"` for compatibility with 0.1.0-0.5.0 hosts).
- `"remotePolicy":"observe"|"control"|"full"` (only on remote/tls connections).

Remote `hello.capabilities` is filtered by policy: `"eval"` is omitted unless policy is `full`
and `GTABRIDGE_DEVCONSOLE_EVAL=1` (the local pipe still advertises it according to the eval
opt-in only). All other capabilities are unchanged. Existing viewers ignore the new fields.

Command rejection due to policy uses the existing `commandResult` shape:
`ok:false`, `error:"remote policy '<policy>' does not allow mutating command '<name>'"` (or
`... does not allow host-write command 'snapshot'`, `... does not allow 'eval'`). This happens
in `DrainOneCommand` before queueing: no game-thread work, no confirmation bypass.

## 5. Connection lifecycle and single-viewer invariant

- `DevConsoleHost` keeps one `Connection` at a time, as today. With two accept paths, a shared
  slot (non-blocking flag or `SemaphoreSlim(1,1)`) guards `ServeConnection`:
  - **Local pipe:** the accept loop waits for the slot (same blocking behavior as today from the
    viewer's point of view; the game thread is never involved).
  - **Remote listener:** accepts TCP/TLS/auth only when it can take the slot; if a viewer is
    already connected (local or remote), it closes the new connection and logs
    `[DevConsole] remote viewer rejected: session busy`. Local viewers are never rejected
    because of a remote connection; they wait.
- The listener thread is a single background thread named `GTABridge.DevConsole.Remote`
  (accept loop), with the connection served on that same thread because only one connection is
  active at a time (same pattern as the pipe writer). `Stop` disposes the `TcpListener`, the
  current socket/TLS stream and the certificate, and joins the thread within the existing
  bounded stop path.
- The remote connection has an explicit `Remote` flag and `RemotePolicy` in the per-connection
  context, passed to the command drainer and `DevConsoleProtocol.EncodeHello`.
- The existing autotest probe and viewer auto-launch keep using the local pipe. Remote is always
  an explicit viewer action (`--connect`), never auto-launched.

## 6. Remote command policy

The host is the enforcement point; the viewer only reflects the policy in its UI (a custom
client or hand-written JSON cannot bypass it). Policy checks, in order, in `DrainOneCommand`:

1. `eval`: allowed only when policy is `full` **and** `GTABRIDGE_DEVCONSOLE_EVAL=1`; otherwise
   reject with the policy/eval error. (Even in `full`, the existing opt-in, confirmation,
   screener, out-of-process compile and game-thread execution rules are unchanged.)
2. Any command with `Mutation=true` (`tp`, `spawn`, plugin mutations): allowed on remote only
   when policy is `control` or `full`; `observe` rejects.
3. Host-write commands: `snapshot` writes a file on the game machine (and accepts an optional
   path), so it is allowed on remote only when policy is `control` or `full`; `observe`
   rejects. Otherwise it keeps its current local behavior. Plugin authors must set
   `Mutation=true` for any plugin command that changes game state or writes files; the help
   text and docs already treat `Mutation` as the confirmation/side-effect flag.
4. Allowed commands proceed exactly as locally, including `confirmed=true` for mutations and
   the 5 s monotonic queue timeout, result cap and audit log lines.

Policy matrix:

| Remote policy | Observation (`log`/`event`/`state`/`metric`/panels/artifacts) | Read-only commands (`help`, `ping`, `plugins [info]`, `player`, `inspect`, `hooks`, `env`, `log tail`, `metrics`, non-mutating plugin commands) | Mutations (`tp`, `spawn`, plugin mutations) | `snapshot` | `eval` |
|---|---|---|---|---|---|
| `observe` (default) | yes | yes | rejected | rejected | rejected |
| `control` | yes | yes | yes, `confirmed=true` | yes | rejected |
| `full` | yes | yes | yes, `confirmed=true` | yes | only with `GTABRIDGE_DEVCONSOLE_EVAL=1`, `confirmed=true` |

Notes:

- `env` keeps listing the relevant `GTABRIDGE_*` switches but **redacts secrets**: the token
  variable prints `<redacted>` and `GTABRIDGE_DEVCONSOLE_TOKEN_FILE` prints `<redacted path>`;
  `GTABRIDGE_DEVCONSOLE_LISTEN` and `GTABRIDGE_DEVCONSOLE_REMOTE` are shown normally. The same
  redaction applies to `snapshot` output if it embeds environment lines.
- Even `observe` exposes the same data as the local viewer: game state, plugin names, log lines,
  local absolute paths (`logDir`, artifact paths) and metrics. This is a trusted development
  tool on a trusted network, not a public service.
- Plugin commands without `Mutation=true` are treated as read-only. Maintainers/plugin authors
  are responsible for correctly flagging side-effecting commands.

## 7. Viewer changes

### 7.1 CLI

```
GTABridge.DevConsole [--connect <host:port>] --token <secret> --fingerprint <sha256-hex>
                     [--record <file>] [--theme dark|light] [--ascii]
GTABridge.DevConsole --generate-token
```

- `--connect <host:port>` requires `--fingerprint` and the token (from `--token` or the
  `GTABRIDGE_DEVCONSOLE_TOKEN` environment variable; the env var is recommended to keep the
  token out of shell history/process lists). Missing values exit with code 2 and a clear usage
  error.
- `--connect` is mutually exclusive with `--pipe`, `--pid`, `--list` and `--replay`
  (`--replay` stays offline/read-only). It may be combined with `--record`, `--theme` and
  `--ascii`.
- `--fingerprint` accepts 64 hex chars with optional `:`/`-`/spaces, case-insensitive.
- `--generate-token` prints one 32-random-byte base64url token (43 chars) to stdout and exits 0
  (no game connection).
- `--list` remains local-pipe only; remote sessions are not discoverable.

### 7.2 Client transport layer

`DevConsoleClient` currently owns `NamedPipeClientStream` directly. Refactor into a small
transport abstraction with two implementations while keeping reconnect/backoff, seq gap
detection, protocol parsing, recording and command/result tracking unchanged:

- `NamedPipeTransport`: current behavior (no pre-auth; server sends `hello` first).
- `TlsTcpTransport`: `TcpClient.ConnectAsync` with 5 s timeout (derived from
  `CancellationToken`/connect timeout), TLS handshake with pinned certificate validation
  (`RemoteCertificateValidationCallback` compares SHA-256 of the presented certificate; abort
  on mismatch), then sends the `auth` line and reads `authOk` before handing the stream to the
  NDJSON reader. `authFail`/TLS pin failure are **fatal**: the viewer stops reconnecting and
  reports the reason; connection refused/timeout keeps the existing retry-with-backoff (the
  game may still be starting).
- The transport consumes `auth`/`authOk`/`authFail` lines privately: they are not emitted as
  protocol messages, not written to `--record` archives and not shown as unknown-message
  warnings. Recorded/exported archives contain only normal protocol lines (with the new `hello`
  fields), so `--replay` remains offline and token-free.

### 7.3 UI and behavior

- Header badge next to the existing `EVAL` badge: `REMOTE` plus the policy (`OBSERVE`,
  `CONTROL`, `FULL`); Dashboard shows transport (`local pipe` or `TLS <host:port>`), pinned
  fingerprint and policy. `--replay` shows the transport/policy stored in the recorded `hello`.
- Command gating driven by `hello` (local rejection with a clear message, mirroring the
  existing `eval` refusal when the capability is absent):
  - `observe`: mutating commands and `snapshot` are refused locally with
    `remote policy 'observe' does not allow ...` (they are not queued or confirmed).
  - `control`: mutations work with the usual `F8` confirmation; `eval` is refused locally
    because the host omits the capability.
  - `full`: behaves like local; `eval` works with `F8` when the capability is present.
- Completion/help mark unavailable commands, and the help overlay explains the policy levels.
- In remote mode (`hello.transport == "tls"`):
  - `hello.logDir` is not used to scan crash folders on the viewer machine (the path belongs to
    the game machine). Plugin artifacts from `state.artifacts` are still listed with a
    `remote` tag, but local `open`/`Ctrl+O` path opening is refused for them because the paths
    refer to the game machine.
  - `--selftest`: runs the same live checks that the policy allows (read-only checks, export
    to a local temp path, ping/state); it runs the `eval` probe only when the capability is
    present (i.e. `full` + eval enabled) and records `eval=none` otherwise.
- Reconnect after game restart requires the new fingerprint (the viewer keeps retrying with
  the old pin otherwise? No: a pin mismatch is fatal, so the viewer stops and tells the user to
  restart it with the new fingerprint from the host log).

## 8. Threat model

- **Assumed:** trusted operator, game machine and viewer on a LAN, VPN or loopback tunnel;
  token distributed out of band (env var/token file) and unguessable (>= 128 bits recommended).
- **Protected:** passive network sniffing (TLS 1.2), token and traffic confidentiality/
  integrity, unauthenticated clients (token + no data before auth), wrong/unknown server
  (certificate pinning), accidental mutation by remote viewers (host policy), token leakage
  into logs/archives/`env` (redaction and transport-level filtering), denial of service from
  bad handshakes (timeouts, per-connection cap, failure rate limit, listener failure is
  isolated from the game thread).
- **Not protected / accepted:** a host with a leaked token is fully compromised for the enabled
  policy; `full` + eval is equivalent to remote code execution with the game user's
  privileges; an attacker who can read the token file can authenticate; traffic metadata (IP,
  port, timing) is visible; `observe` exposes state, logs and local paths; there is no
  protection against a malicious viewer once authenticated within its policy (the game thread
  still validates wrappers and catches managed exceptions, but native AVs are not "caught").
- **Operational guidance:** listen on a specific LAN IP or on `127.0.0.1` and tunnel over SSH
  when crossing untrusted networks; never port-forward the listener to the Internet; keep
  `GTABRIDGE_DEVCONSOLE_REMOTE=observe` unless mutations are needed; use `full` + eval only for
  short, trusted debugging sessions; stop the game or unset `LISTEN` when done. Windows
  Firewall may prompt/allowed rules are the operator's responsibility (the tool never edits
  firewall rules).

## 9. Implementation plan

Files (expected):

- Host: new `GTABridge/Base/DevConsoleRemote.cs` (listen/token/policy parsing, certificate
  generation and fingerprint, `TcpListener` + `SslStream` accept loop, auth read/compare,
  per-connection context); changes in `DevConsoleHost.cs` (options/env reading, listener
  lifecycle in `Start`/`Stop`, shared slot gate with `WriterLoop`, passing remote context into
  `ServeConnection`/`DrainOneCommand`, policy checks, hello encode), `DevConsoleProtocol.cs`
  (auth/authOk/authFail encode helpers, hello optional fields, capability filtering),
  `DevConsoleCommands.cs` (`env` keys and redaction, `snapshot` host-write note).
- Viewer: `Client/DevConsoleClient.cs` (transport abstraction, fatal vs retryable errors),
  new `Client/TlsTcpTransport.cs` (connect/TLS/pin/auth), `Protocol/DevConsoleProtocol.cs`
  (`hello.transport`/`remotePolicy` parsing), `Program.cs` (`--connect`, `--token`,
  `--fingerprint`, `--generate-token`, validation), `SessionModel.cs` (remote/policy state),
  `MainWindow*.cs` (badges, policy gating, remote artifacts, help), `ViewerSettings.cs` if
  needed (no token persistence).
- Tests: `GTABridge.Tests/DevConsoleTests.cs` (config/token/policy/hello/auth/cert/loopback
  integration) and `tools/DevConsole/GTABridge.DevConsole.Tests/CoreTests.cs` (CLI parsing,
  fingerprint normalization, hello fields, fake transport auth/authFail/pin mismatch, policy
  gating, archive excludes auth lines).
- Packaging/docs: bump viewer/host DevConsole version to `0.6.0` (viewer `ViewerVersion`, Core/
  viewer csproj versions, `pack-console.ps1`), update `docs/devconsole.md` (replace "Not
  included yet" with the remote section and configuration table), `tools/DevConsole/README.md`,
  `TASKS.md` (close the backlog item), `AGENTS.md`, `CHANGELOG.md`; refresh
  `artifacts/GTABridge.DevConsole-0.6.0.zip` and `Documents\GTABridge-Setup` (replace 0.5.0,
  verify `FileVersion` and SHA-256, update `README.txt`).

No changes are planned in `GTABridgeLoader/`, `GTABridge.Managed.slnf`, Studio or Designer; the
Studio "DevConsole" button keeps launching the viewer locally.

## 10. Verification plan

1. **Pure/unit tests:** listen address parsing (IPv4, IPv6, invalid, port range), token policy
   (missing/short/token file/trimming), policy parsing and matrix, host-write `snapshot`
   classification, hello JSON with/without transport/remotePolicy/eval filtering, auth line
   encode/parse, fingerprint normalization and constant-time compare, env redaction, no token
   in `env`/snapshot/hello/archives.
2. **Loopback integration tests:** real TCP + TLS between host listener and viewer transport on
   `127.0.0.1` with an ephemeral port: successful TLS/auth/hello/replay/command; wrong
   fingerprint rejected before auth; wrong token gets `authFail` and closes (no logs/hello
   delivered); malformed/oversize/slow auth line closes; 5 failures trigger the pause; session
   busy rejects a remote viewer while allowing a waiting local pipe; `observe` rejects `tp`,
   `spawn`, `snapshot`, `eval`; `control` accepts confirmed mutations and rejects `eval`;
   `full` + eval opt-in accepts a screened eval; host `Stop` disposes the listener and
   certificate without leaking threads; local pipe and existing tests unchanged.
3. **In-game evidence (required):** clean game folder, no plugins, `GTABRIDGE_CONSOLE_HOST=internal`
   and `GTABRIDGE_DEVCONSOLE_LISTEN=127.0.0.1:<port>` with a generated token:
   - `GTABRIDGE_DEVCONSOLE_REMOTE=observe`: viewer `--connect 127.0.0.1:<port> --token
     <env> --fingerprint <host log hex> --record <archive>`; selftest/read-only commands work;
     `tp` rejected locally and by the host; `eval` absent; archive has `hello.transport=tls`,
     `remotePolicy=observe`, no auth lines, no token.
   - `control`: confirmed mutation works, `eval` rejected.
   - `full` with `GTABRIDGE_DEVCONSOLE_EVAL=1`: confirmed `Player.Local.Health` eval returns
     `= 100` and selftest logs `eval=ok`.
   - wrong token and wrong fingerprint: viewer reports the failure and stops; host logs
     `remote auth failed` / handshake failure without leaking the token; game keeps running.
   - local pipe viewer still works and wins the slot over a remote attempt.
   Cite `gtabridge-YYYY-MM-DD_HHMMSS.log` lines and archive paths; confirm no AV/exceptions and
   `hooks: 11 | plugins: 0`. A two-machine LAN check is desirable when a second host is
   available; loopback exercises the complete TCP/TLS/auth stack but does not test firewall or
   LAN routing (state that explicitly in the evidence if not performed).
4. **Regression:** `dotnet build GTABridge.Managed.slnf -c Release -warnaserror`, SDK tests,
   DevConsole Core tests, viewer build `-warnaserror`, Studio tests unchanged,
   `dotnet run --project tools/Generator -- --check`, packaging `pack-console.ps1` and
   deliverables verification (zip `FileVersion`, SHA-256, Setup `README.txt`).
5. **No-go checks:** no new NuGet package in `GTABridge.dll`, no Terminal.Gui in the game
   process, no blocking network call on the game thread, no token in logs/hello/records/
   exports, no unauthenticated remote listener, no remote command bypassing policy or
   confirmation, no protocol break for local 0.5.0 viewers/hosts other than additive fields.

## 11. Implementation notes and verification (DevConsole 0.6.0, 2026-12-17)

Implemented as designed, with these concrete choices:

- Host: `GTABridge/Base/DevConsoleRemote.cs` adds `DevConsoleRemotePolicy`,
  `DevConsoleRemoteConfig`, env parsing (`GTABRIDGE_DEVCONSOLE_LISTEN`,
  `_TOKEN`/`_TOKEN_FILE`, `_REMOTE`), SHA-256 token hashing with a constant-time comparison,
  listen address parsing (IPv4, `[IPv6]`, port `0` allowed for tests), `CheckCommandPolicy`,
  ephemeral RSA-2048 certificate creation with a SHA-256 fingerprint and the `GTABridge.DevConsole.Remote`
  TCP/TLS accept loop with synchronous TLS/auth timeouts, auth-failure rate limit (5 failures
  per 60 s pauses accepts for 30 s) and one shared viewer slot with the pipe loop. The
  certificate is re-imported through PKCS#12 so SChannel owns a self-contained private key
  independent of the temporary RSA object. `DevConsoleProtocol.cs` adds the auth/authOk/authFail
  lines, `transport`/`remotePolicy` in `hello` and remote capability filtering.
  `DevConsoleQueue.cs` tags queued requests with `IsRemote`/`RemotePolicy`; `DevConsoleHost.cs`
  applies the policy in `DrainOneCommand` before the normal handler; `DevConsoleCommands.cs`
  redacts the token/token-file values in `env`.
- Viewer Core: `Client/DevConsoleTransports.cs` (`IDevConsoleTransport`,
  `PipeDevConsoleTransport`, `TlsConnectionOptions`, `TlsTcpTransport`) performs TCP connect,
  TLS 1.2/1.3 with SHA-256 certificate pinning and the auth exchange before the NDJSON reader
  starts (auth/authOk/authFail lines never reach recordings or protocol warnings);
  `DevConsoleClient` consumes the transport and treats fingerprint mismatch/authFail as fatal
  (`ConnectionState.AuthFailed`) while connection failures keep reconnecting;
  `Protocol/RemotePolicy.cs` mirrors the refusal messages; `HelloMessage` parses
  `transport`/`remotePolicy`.
- Viewer: `--connect`, `--token` (or `GTABRIDGE_DEVCONSOLE_TOKEN`), `--fingerprint`,
  `--generate-token`; remote `REMOTE <POLICY>` header badge, Dashboard/Inspector/help policy
  text, local command refusal for disallowed mutations/`snapshot`/`eval`, remote artifacts skip
  local crash scanning and refuse local `open`/`Ctrl+O`, selftest runs eval only when the
  capability is advertised (full + opt-in) and logs `eval=none` otherwise. Version bumped to
  0.6.0 (Core + viewer + packaging).
- Tests: **432 SDK tests** green (26 `DevConsoleTests`: 7 new for remote hello/auth golden
  lines, config/token/policy parsing and fail-closed behaviour, ephemeral certificate and
  fingerprint, policy matrix and host enforcement, `env` redaction, TLS loopback
  connect/auth/hello/replay/command + policy rejection + bad-token authFail, and local-pipe/
  remote slot priority); **24 DevConsole Core tests** green (4 new for remote hello parsing,
  endpoint/fingerprint/policy validation, and `TlsTcpTransport` pinning/token/authOk/authFail/
  retryable refused port against a loopback TLS server); 181 Studio tests unchanged; Release
  builds `-warnaserror` clean for SDK, viewer and Studio; `tools/Generator --check` up to date.
- In-game evidence (loopback `127.0.0.1`, clean game folder `hooks: 11 | plugins: 0`, token
  generated for this verification, final 0.6.0 zip):
  - **observe** (`gtabridge-2026-12-17_104828.log`, listener `127.0.0.1:47123`,
    `tls-sha256=8a63ef2688d0b31303849cbe1c4f4b5cbd5ac881259b22c2072f99675089f9ce`,
    `policy=observe`): Python wire probe got `authOk`, `hello` with `transport:"tls"`,
    `remotePolicy:"observe"`, capabilities without `eval`, `state:Running`; `ping` and
    `player` succeeded; `tp`, `snapshot` and `eval` were rejected by the host (logged as
    `remote command rejected (observe) ...`); viewer `--selftest --record` exited 0 with
    `viewer selftest PASS sections=9 ... mode=live events=14 state=Running panels=0
    artifacts=0 export=ok ping=ok eval=none`; archive
    `devconsole-session-0.6.0-observe.ndjson` (76,171 bytes, 61 lines) has
    `hello.transport=tls`, `remotePolicy=observe`, no `eval` capability, no auth/authOk line
    and no token.
  - **control** (`gtabridge-2026-12-17_105434.log`, listener `127.0.0.1:47126`,
    `tls-sha256=71f65a9d189e25bee853bc11b1e0220c92f86daa40a7ddfefb8a0e76c3f6bb83`,
    `policy=control`): wire probe confirmed `tp` and `snapshot` executed (teleport/snapshot
    results, snapshot file written) and `eval` rejected with
    `remote policy 'control' does not allow 'eval'` (host WARN logged); viewer selftest
    `PASS ... events=12 state=Running panels=0 artifacts=0 export=ok ping=ok eval=none`
    (archive `devconsole-session-0.6.0-control.ndjson`, 75,641 bytes). The selftest passed
    while the game process stayed alive (`alive=14324`).
  - **full + eval** (`gtabridge-2026-12-17_105738.log`, listener `127.0.0.1:47127`,
    `tls-sha256=a7e4f258a4a5e36d54fef519756bb7c7ddcc4f89e00517b62a61db171cd5aa5e`,
    `policy=full`, `GTABRIDGE_DEVCONSOLE_EVAL=1`): opt-in WARN logged; wire probe got
    `hello` with capability `eval`, `tp`/`snapshot` executed and `eval Player.Local.Health`
    returned `lines:["= 100"]` (compiled in 763 ms, run 0 ms); wrong token got the identical
    `{"type":"authFail","error":"authentication failed"}` and closed (host logged
    `remote auth failed from 127.0.0.1` without the token); viewer `--selftest --record`
    logged `viewer selftest eval ok lines== 100` and `viewer selftest PASS sections=9 ...
    events=19 state=Running panels=0 artifacts=0 export=ok ping=ok eval=ok`; archive
    `devconsole-session-0.6.0-full-eval.ndjson` (76,830 bytes, 67 lines) has `hello`
    capability `eval`, eval `commandResult` `["= 100"]`, and `env ... TOKEN=<redacted>`;
    no token appears in logs or archives. Game process stayed alive (`alive=8856`).
  - Wrong fingerprint is covered by the Core `TlsTcpTransport` test (fatal error before auth,
    error contains `fingerprint mismatch`). All in-game runs used loopback on one machine;
    **a two-machine LAN/VPN transfer was not physically exercised** (the same TCP/TLS/auth
    stack is used, but firewall/LAN routing is untested).
- Current deliverable: `artifacts/GTABridge.DevConsole-0.7.0.zip` (36.4 MB, `FileVersion
  0.7.0.0`, SHA-256 `5ADB3FBA188E8D2FD2A979E3A3AAB4E7B1C4DB080FDD5CE146A3906664B49FB3`), copied to `Documents\GTABridge-Setup`
  with 0.6.1 removed. The remote evidence above was collected with 0.6.0 (same host/protocol
  code; 0.6.1 fixed the viewer Comandos focus and 0.7.0 adds Spectre.Console output and live
  suggestions). 0.7.0 live/replay selftest evidence is recorded in `docs/devconsole.md`
  (`gtabridge-2026-12-17_115127.log`, archive `devconsole-session-0.7.0-live.ndjson`).

## 12. Alternatives rejected

- **Plain TCP + token:** token and game data travel in clear; rejected.
- **Reusing the named pipe over SMB (`\\host\pipe\...`):** not remote-accessible by default,
  no encryption/authentication, and exposes the same unauthenticated pipe semantics; rejected.
- **Persisted server certificate:** easier reconnects but requires key storage/ACLs and a
  provisioning flow; ephemeral per-process certificates with a logged fingerprint are simpler
  and leave no key on disk.
- **TOFU (trust on first use) or `--insecure`:** exposes the token to an active MITM on first
  connect; pinning is explicit and cheap.
- **Mutual TLS / per-user accounts:** overkill for a single-developer local tool; token +
  pinning covers the threat model.
- **Discovery/mDNS:** not needed; explicit `host:port` avoids accidental exposure and
  multicast/firewall complexity.
- **Separate remote protocol version:** additive fields and pre-auth lines on a new transport
  keep protocol 1 and preserve local compatibility; no version bump needed.
