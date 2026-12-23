<p align="center">
  English · <a href="./README.es.md">Español</a>
</p>

<p align="center">
  <a href="https://cybergems.org/apps/cyberwall/">
    <img src="https://cybergems.org/banners/cyberwall.png" alt="Control which apps can connect" />
  </a>
</p>

<p align="center">
  <a href="https://github.com/CyberGems/CyberWall/releases/latest"><img src="https://img.shields.io/badge/Download-latest-0891B2?style=for-the-badge" alt="Download latest release" /><img src="https://img.shields.io/badge/Windows_10%2F11_(64--bit)-2563EB?style=for-the-badge" alt="Windows 10/11 (64-bit)" /></a>
  &nbsp;<a href="https://github.com/CyberGems/CyberWall/releases"><img src="https://img.shields.io/badge/All_releases-30363D?style=for-the-badge&logo=github&logoColor=white" alt="All Releases" /></a>&nbsp;<a href="https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/License-GPL--3.0-1F2428.svg?style=flat-square&color=334155" alt="License" />&nbsp;
  <img src="https://img.shields.io/badge/Platform-Windows_10%2F11-1F2428.svg?style=flat-square&color=334155" alt="Platform" />&nbsp;
  <img src="https://img.shields.io/badge/.NET-10.0-1F2428.svg?style=flat-square&logo=dotnet&logoColor=white&color=334155" alt=".NET" />&nbsp;
  <a href="https://github.com/CyberGems/CyberWall/wiki"><img src="https://img.shields.io/badge/Wiki-Documentation-1F2428?style=flat-square&logo=gitbook&logoColor=white&color=334155" alt="Wiki" /></a>&nbsp;
  <a href="https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md"><img src="https://img.shields.io/badge/Changelog-475569?style=flat-square" alt="Changelog" /></a>
</p>

---

<div align="center">

### Choose which apps can connect, review new connections and keep rules you trust.

</div>

<p align="center">
  <a href="https://cybergems.org/apps/cyberwall/">
    <img src="https://cybergems.org/featured/cyberwall-en.webp" alt="CyberWall featured desktop preview" width="840" />
  </a>
</p>

---

## 📑 Table of Contents

- [👋 Introduction](#-introduction)
- [🖼️ Screenshots](#️-screenshots)
- [🛡️ Why CyberWall?](#️-why-cyberwall)
- [✨ Key Features](#-key-features)
- [⬇️ Installation](#️-installation)
- [🧭 Using the App](#-using-the-app)
- [🛠️ Tech Stack & Architecture](#️-tech-stack--architecture)
- [⌨️ Keyboard Shortcuts](#️-keyboard-shortcuts)
- [⭐ Give CyberWall a Star](#-give-cyberwall-a-star)
- [❤️ Donate](#️-donate)
- [📄 License](#-license)
- [❓ FAQ](#-faq)
- [🔗 See also](#-see-also)

<details>
<summary><strong>🔗 Related links (outside this README)</strong></summary>

- 🌐 [CyberWall on the web](https://cybergems.org/apps/cyberwall/) — overview, download and SmartScreen guide
- 📚 [Documentation & FAQ — Wiki](https://github.com/CyberGems/CyberWall/wiki) — troubleshooting and deep-dives
- 💾 [Releases](https://github.com/CyberGems/CyberWall/releases) — installers, portable builds and changelog
- 🟣 [CyberGems suite](https://github.com/CyberGems) — all open-source apps

</details>

---

## 👋 Introduction

Unknown connection attempts are blocked by Windows Firewall under CyberWall's default-deny policy. CyberWall detects the block, shows a prompt and applies the decision as a Windows Firewall rule. Core service rules for DNS, DHCP, NTP and loopback stay allowed while protection is on. It uses the Windows Filtering Platform and the built-in Advanced Firewall, with no third-party kernel driver. The same window shows live connections, traffic statistics, rule management and a clear identity for each app. Built with **.NET 10** and **WPF**.

*Free and open source (GPL-3.0-only): no ads, no tracking, no analytics SDK and no data sent off your PC. The traffic graphs and activity indicators are local metrics read from your PC. Just enjoy it.*

- **Privacy:** see [PRIVACY.md](PRIVACY.md). CyberWall does not send your rules or connection history anywhere. The connections it starts are listed there, including those started after you ask for an action, and none of them carries personal data.

> 🌐 The interface supports multiple languages. See [Languages and localization](https://github.com/CyberGems/CyberWall/wiki/Languages-and-Localization) for the current list and how to switch.

---

## 🖼️ Screenshots

<p align="center">
  <img src="./docs/screenshots/main-en.png" alt="CyberWall main window with live 60s network traffic graph, Allowed and Blocked rule groups, country flags and active throughput pills" />
</p>
<p align="center"><em>Real-time Windows Filtering Platform dashboard with live upload/download traffic chart, rule toggles, destination country indicators and bandwidth activity badges.</em></p>

<p align="center">
  <img src="./docs/screenshots/traffic-en.png" alt="CyberWall Traffic Monitor tab showing live download and upload speed cards, a 60s live traffic graph and top bandwidth-consuming apps" />
</p>
<p align="center"><em>Traffic Monitor tab tracking real-time download and upload throughput, session transfer totals, and the top bandwidth-consuming applications.</em></p>

See the full screenshot gallery on [cybergems.org](https://cybergems.org/apps/cyberwall#screenshots).

---

## 🛡️ Why CyberWall?

Most traditional firewalls either let everything out silently or bombard you with complex IP/port questions. CyberWall takes a simpler approach: **unknown connection attempts are blocked until you explicitly allow that specific program.** Core service rules for DNS, DHCP, NTP and loopback stay available while protection is on.

Here is how CyberWall protects your computer against real-world threats in plain terms:

| Threat Category | What CyberWall does |
| :--- | :--- |
| **Spyware & keyloggers** | Outbound attempts from an unapproved executable are blocked and raise a prompt, so malware needs your decision before it can reach a remote server. |
| **Ransomware & C2 beacons** | Unapproved background scripts and payloads are blocked under default-deny and recorded for review. |
| **Silent CLI & script attacks** | Block events from short-lived tools such as `curl`, `powershell`, `ssh` and `git` are detected through Windows Filtering Platform audit events. |
| **Unsolicited inbound probes** | The default-deny profile blocks unsolicited inbound connections. |
| **Reverse shells & remote access** | An unknown outbound attempt is blocked and presented for a decision instead of passing silently. |

> [!TIP]
> CyberWall installs no kernel driver. It uses the filtering and firewall engines built into Windows and changes the machine-wide policy and audit subcategory only while protection is on. Startup provisions the allow rules before default-deny, and a recovery task restores a usable policy if the engine stops. As with any tool that changes firewall configuration, keep the recovery path in mind and report a failed restore.

---

## ✨ Key Features

- **Floating Network Traffic Widget**: Lightweight companion desktop window with real-time spline throughput graphs, session statistics, Full, Compact and Mini views selectable from the widget menu, and always-on-top pinning.
- **Executive Hero Dashboard**: Compact single-row layout uniting master protection switch, mode selector, live traffic wave, dynamic scale indicator, and throughput pills with 1m, 5m, and 10m time ranges.
- **Quick Country Filtering**: Destination country flags in rule rows with one-click filtering, active filter chips, and multi-country badges.
- **Animated Expandable Search**: Real-time keyword highlighting, match counters, and recent search history in the rules header.
- **Real-Time WFP Drop Detection**: Event-driven kernel drop detection through the Windows Filtering Platform audit events (`Event ID 5157`). Accurately intercepts short-lived CLI processes (`git`, `curl`, `dotnet`, `ssh`) within milliseconds.
- **Native Firewall Enforcement**: Decisions are applied as per-application rules in the Windows Advanced Firewall (`HNetCfg.FwPolicy2`), with `netsh` and PowerShell as fallbacks. No custom filter or driver is ever installed.
- **Crash Recovery**: While protection is on, an armed scheduled task checks a heartbeat file every two minutes. If the engine stops, the task restores a usable policy (block inbound, allow outbound), removes CyberWall's leftover Block and Killswitch rules and turns off the audit subcategory CyberWall enabled. A clean shutdown restores the inbound action captured at activation and verifies outbound access before disarming the task.
- **Integrity-verified updates**: A floating notice previews the release notes, shows download progress, and lets you decide when to restart. CyberWall verifies the package against its published SHA-256 checksum before installation.
- **Smart Toolchain & Suite Rules**: Automatically resolves and authorizes companion helper executables for developer suites like Git (`git.exe`, `git-remote-https.exe`, `git-remote-http.exe`, `ssh.exe`, etc.).
- **Default-Deny / Whitelist Architecture**: Enforces a strict inbound and outbound block-by-default policy, allowing only user-authorized applications.
- **GlassWire-Style Toast Alerts**: Sleek "First Network Activity" notification toasts with graphic direction badges (`↑ Outbound` / `↓ Inbound`).
- **Dedicated Connection Log Viewer**: Real-time event log with instant filtering (by program, IP, port, or PID), one-click clipboard copying, and direct log file access.
- **Visual Theme Engine (`ThemeCard`)**: Interactive theme cards show a miniature of the window painted with each theme's own surfaces and the live accent tint; theme and tint share one card in Settings and the welcome guide, with instant switching without restarting. **CyberWall** keeps the deep obsidian and navy surfaces with its electric neon cyan signature, **Gray** uses refined charcoal and neutral slate, and **Light** uses crisp slate and light surfaces.
- **Ten Accent Tints**: Cyan (default), Blue, Violet, Pink, Rose, Red, Coral, Amber, Green and Silver recolor highlights and accents across all three themes. Silver turns the accent to monochrome gray.
- **First-Run Welcome Guide**: A three-step assistant chooses the interface language, theme and accent tint, initial firewall mode, and tray or prompt-sound preferences, then summarizes the active mode and global shortcut. Reopen it anytime from **Settings → General & Appearance → Show welcome guide**.
- **Searchable Settings**: A pinned search field filters all six Settings sections as you type, matching labels, descriptions, section titles, theme and tint names, and option labels while ignoring case and accents. Every word must appear in the same setting, and current values, file paths, secrets and backup contents are never searched. `Ctrl+F` focuses the field and `Escape` clears the query before leaving Settings.
- **Network Adapter Selection**: Monitor **Automatic** active traffic or pin a specific network interface across Settings, the Firewall header graph, Traffic Monitor, and the Floating Traffic Widget.
- **Native Windows 11 Chrome**: Pure DWM-rounded corners with subpixel anti-aliasing buffers, custom title bar, redesigned navigation icons, and multi-monitor positioning grid.
- **Notification Center & About Dialog**: Integrated Notification Center with Date/Type/App sorting, hover card dismiss, and timed floating-alert pauses (1, 6, 12 or 24 hours, or until you turn them back on), alongside a compact About dialog that checks for updates, highlights the result, and displays the CyberGems suite bar. Click its backdrop to close it without leaving your current view.
- **Six UI Languages**: English, Spanish, German, French, Italian and Portuguese (Brazil), with one JSON catalog per language, automatic system-language detection on first run, and instant switching without restarting. The catalog key set is checked in CI; German, French, Italian and Brazilian Portuguese have no native reviewer on record yet.
- **Persistent Rule Store & Verified Backups**: Rules are stored atomically in `%ProgramData%\CyberWall\rules.json`. Built-in automatic and manual `.cwbackup` snapshots (with SHA-256 integrity checks) back up both rules and preferences on a Daily, Weekly, or On-change schedule, keep between 1 and 7 automatic copies (default 3) in a customizable folder, and create pre-clear / pre-restore safety copies before restoring.
- **System Tray & Background Daemon**: System tray integration, minimize-to-tray, and optional support for running as a background Windows Service (SYSTEM). Only one host owns the firewall engine at a time: the open window takes precedence and the service resumes protection when it closes.

---

## ⬇️ Installation

### Install (Recommended)

1. Download the latest installer from [Releases](https://github.com/CyberGems/CyberWall/releases/latest)
2. Run the `.exe` installer and follow the setup wizard
3. Launch CyberWall. No .NET SDK needed to run it.

> **Note**: Real kernel-level network filtering and firewall rule enforcement require Administrator privileges.

### 🛡️ Windows SmartScreen and antivirus warnings

Windows may show a SmartScreen warning the first time you run the CyberWall installer: this is an unsigned open-source app, so Windows has not built reputation for the file yet. This is expected; the source is public so you can inspect exactly what it does.

Some antivirus engines also flag the installer from time to time. This is a known false positive of the heuristics applied to unsigned installers: the application executable and the portable archive are not flagged, and the file you download has to match the SHA256 published in the release notes. You can verify it yourself by comparing the hash, checking the VirusTotal report linked in the release, or building from source.

To continue:

<details>
<summary><strong>See how to run the installer (step by step)</strong></summary>

Windows shows this warning for any installer without a paid code-signing certificate; it does not mean the file is unsafe. Do <strong>not</strong> click "Don't run":

1. Run the `CyberWall-Setup.exe` installer. Windows may show the blue "Windows protected your PC" dialog.

![Windows SmartScreen warning](https://cybergems.org/branding/smartscreen-warning.svg)

2. Click the small **More info** link. The expanded dialog shows your installer: `CyberWall-Setup.exe`.

![SmartScreen dialog after More info](https://cybergems.org/branding/smartscreen-runanyway.svg)

3. Click **Run anyway**. The installer starts normally.

You can verify the file independently: compare the SHA with the GitHub release, scan it on VirusTotal, or build from source. More details: [SmartScreen guide on the website](https://cybergems.org/download#smartscreen).

</details>

#### If the browser or Defender blocks the download

- **Microsoft Edge**: open Downloads with `Ctrl+J`, click the `…` menu next to the blocked file, choose **Keep**, then **Show more → Keep anyway**.
- **Google Chrome**: open Downloads with `Ctrl+J`, click the arrow next to the blocked file and choose **Keep**.
- **Windows Defender**: if the file is quarantined after you keep it, open **Windows Security → Virus & threat protection → Protection history**, select the CyberWall entry and choose **Allow on device**.

If the installer is still blocked, the portable archive from the same release contains the same application and is not flagged. False positives can also be reported to Microsoft through the [submission form](https://www.microsoft.com/en-us/wdsi/filesubmission).

### 🔏 Code signing policy

CyberWall is not signed yet. No app in the CyberGems suite currently qualifies for free open-source signing and no code-signing certificate has been obtained. If the project receives donations, they would go toward acquiring one.

CyberWall is maintained by [CyberGems](https://github.com/CyberGems), who is also the committer, reviewer and approver of every release. Builds are produced by GitHub Actions from tagged commits. Every release published so far is unsigned and is identified by the SHA256 in its release notes. The wiki explains the current state: [Code signing policy](https://github.com/CyberGems/CyberWall/wiki/Code-signing-policy).

---

## 🧭 Using the App

CyberWall runs in the tray and asks before an unknown program reaches the internet; real filtering requires Administrator privileges.

1. Keep the default **Ask to Connect** mode and approve the elevation prompt.
2. When a connection prompt appears, check the app name, path and destination.
3. Choose **Allow always** for apps you trust, **Block** for the rest, or **Allow once** to test for about ten minutes.

Decisions become Windows Firewall rules stored in `%ProgramData%\CyberWall\rules.json`. A scheduled task restores the original policy if CyberWall stops unexpectedly, so the machine never stays locked down. You can also configure automatic `.cwbackup` snapshots (1 to 7 copies, custom destination folder) or restore rules and preferences from **Settings → Backups**.

See [How Do You Use CyberWall?](https://github.com/CyberGems/CyberWall/wiki/How-Do-You-Use) for everyday examples and the full guides.

---

## 🛠️ Tech Stack & Architecture


### System Requirements

| Requirement | Minimum |
|---|---|
| **Operating system** | Windows 10 (64-bit) or later |
| **Architecture** | x64 |
| **Processor** | Dual-core 1 GHz or equivalent |
| **Memory** | 2 GB |
| **Disk space** | ~100 MB |
| **Runtime** | .NET 10 Desktop Runtime included |
| **Privileges** | Administrator (required for WFP filtering) |

- **Platform**: Windows 10 / 11 (x64)
- **Framework**: .NET 10 + WPF (Native UI)
- **Filtering Core**: `fwpuclnt.dll` (WFP User-Mode API), Windows Advanced Firewall (`HNetCfg.FwPolicy2`), and Security Audit Event Log (`EventLogWatcher`).

```
CyberWall.slnx
├── src/CyberWall.Common/   -> Core models (AppRule, ConnectionEvent), I18n catalogs and settings
├── src/CyberWall.Service/  -> WfpEngine, WfpBlockWatcher, RealFirewall, ConnectionMonitor, RuleStore
├── src/CyberWall.UI/       -> Frameless WPF UI, ThemeCard controls, ConnectionPopup, TrayService, Dialogs
└── tests/CyberWall.Tests/  -> Unit tests for rules, packages, settings, translations and rule names
```

#### Translations

The interface ships in English, Spanish, German, French, Italian and Portuguese (Brazil). Each language is a JSON catalog in `src/CyberWall.Common/I18n/Locales/` holding the same key set, and the language list lives only in `src/CyberWall.Common/I18n/Languages.cs`; the runtime, the settings selector, the first-run wizard and the installer all read it from there. Before committing a text change, run:

```powershell
pwsh -File scripts/check-i18n.ps1
```

It fails on a missing key, an empty value, a mismatched `{0}` placeholder, a dead key, a hardcoded XAML literal or an installer language without its messages. English is the reference locale and the fallback.

### Building from Source (Developers)

Only needed if you want to work on CyberWall or build it yourself; regular users can skip this section.

#### Prerequisites
- Windows 10/11 (x64)
- .NET 10 SDK

#### Building & Running

```powershell
# Build solution
dotnet build

# Run the tests
dotnet test

# Run the desktop end-to-end test (elevated PowerShell)
.\scripts\Test-DesktopE2E.ps1

# Run with Administrator privileges (Real WFP filtering)
.\dev-admin.ps1

# Run standard dev session (Simulated filtering if non-elevated)
.\dev.ps1
```

> **Note**: Real kernel-level network filtering and firewall rule enforcement require Administrator privileges.

> **Desktop end-to-end test**: `scripts/Test-DesktopE2E.ps1` launches the real app over an isolated profile, walks the onboarding flow, checks theme persistence across a relaunch, picks the Rose accent tint and checks it reloads in Settings, moves and resizes the main window, opens and closes the floating traffic widget, the About dialog and the tray menu, drags the widget and proves the main window bounds and dragged widget position are restored after another relaunch, checks the restored widget graph and session visibility preferences and their menu entries are disabled in compact mode, maximizes the main window over the work area, turns off the widget always-on-top pin, turns on widget compact mode, double-clicks the widget to toggle compact mode off and on, then switches the interface to Spanish and proves the translated UI, language setting, maximized window over the work area and restored normal bounds when unmaximized, floating widget labels, tray menu labels, About dialog text, always-on-top pin state, compact mode preference and disabled graph and session menu entries persist after a further relaunch. It needs an elevated PowerShell session because `CyberWall.exe` requires Administrator; the isolated profile leaves the real ProgramData profile untouched.

> **Signing setup**: the maintainer notes in [`.github/SIGNING.md`](.github/SIGNING.md) describe a possible SignPath setup. It is not active because the project does not currently meet the requirements.

### 🔍 How It Works

1. **Default-deny enforcement**: While protection is on, the machine-wide firewall policy blocks inbound and outbound traffic. CyberWall keeps its core-service and saved allow rules in place, so allowed apps and essential services keep working.
2. **Block detection**: Windows Firewall drops the attempt. `WfpBlockWatcher` reads Security event 5157, resolves the NT device path (e.g. `\device\harddiskvolume3\...`) to a standard Win32 path (`C:\...`) and debounces duplicate triggers. CyberWall then applies a temporary block rule while the prompt is open. The audit policy it enables is restored when CyberWall stops.
3. **Interactive Prompt**: A non-intrusive frameless popup appears in your chosen monitor corner showing the application icon, name, protocol, destination endpoint, and graphic direction badge (`↑ Outbound` / `↓ Inbound`).
4. **Rule Enforcement**: CyberWall applies the selected decision to the pending process as a Windows Firewall rule. **Allow always** and **Block** save a persistent rule to `rules.json` and update the firewall engine, while **Allow once** keeps the decision for the current session only.
5. **Policy Recovery**: While protection is on, a scheduled task watches a heartbeat file. If the engine stops, the task restores a usable policy (block inbound, allow outbound), removes CyberWall's leftover Block and Killswitch rules and turns off the audit subcategory CyberWall enabled.

### 🌍 Help translate

Found a wording issue or a better translation? Open a pull request against one language catalog in this repository. Change only the translated value, keep one language per pull request, and run the localization check before submitting. See the [translation guide](https://cybergems.org/translations/) or the [catalog path and check command](https://github.com/CyberGems/CyberWall/wiki/Languages-and-Localization).

---

## ⌨️ Keyboard Shortcuts

CyberWall is driven by connection prompts and the tray menu. The global shortcuts work from any application; the rest act on the main window's title bar.

| Shortcut | Action |
|---|---|
| `Alt+Shift+W` | Show or hide CyberWall from any application (configurable) |
| `Alt+Shift+F2` | Show or hide the floating traffic widget from any application (configurable) |
| `F1` | Toggle About |
| `Alt+M` / `Alt+N` | Open the More menu / notifications |
| `Alt+U` / `Alt+W` | Check or apply an update / toggle the floating traffic widget |
| `Ctrl+1` ... `Ctrl+4` | Switch to Firewall, Traffic, Connections or Statistics |
| `Ctrl+5` or `Ctrl+,` | Open Settings |
| `Ctrl+F` | Focus the Settings search field |
| `Ctrl+/` | Open the keyboard shortcuts sheet |
| `Win+Up` / `Win+Down` | Maximize / restore or minimize (Windows gestures) |
| `Alt+F4` | Close the app, even when the X is set to minimize to the tray |

Full reference: [Settings](https://github.com/CyberGems/CyberWall/wiki/Settings) and [Keyboard Shortcuts](https://github.com/CyberGems/CyberWall/wiki/Keyboard-Shortcuts).

---

## ⭐ Give CyberWall a Star

Enjoying **CyberWall**? Leave a ⭐ on GitHub to support development and help others find it.

<p align="center">
  <a href="https://github.com/CyberGems/CyberWall">
    <img src="https://cybergems.org/media/star/cyberwall-star-en.gif" alt="Give CyberWall a Star on GitHub" width="680" />
  </a>
</p>

---

## ❤️ Donate

**CyberWall** is 100% free and open source. If it helps you, please consider [donating](https://cybergems.org/donate) or [starring the repo on GitHub](https://github.com/CyberGems/CyberWall) to support continued development. [Read the full story](https://cybergems.org/about/) behind the project. Thank you! 🙏

<p align="center">
  <a href="https://github.com/sponsors/CyberGems"><img src="https://img.shields.io/badge/Sponsor-GitHub-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white" alt="Sponsor CyberGems on GitHub" /></a>
</p>

<p align="center">
  <a href="https://www.paypal.com/donate/?hosted_button_id=M4PY3UPJA5Y6Q"><img src="https://img.shields.io/badge/Donate-PayPal-0070BA?style=for-the-badge&logo=paypal" alt="Donate via PayPal" /></a>
</p>

<p align="center">
  <a href="https://ko-fi.com/cybergems"><img src="https://img.shields.io/badge/Support_me_on_Ko--fi-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white" alt="Support me on Ko-fi" /></a>
</p>

<p align="center">
  <a href="https://buymeacoffee.com/cybergems"><img src="https://img.shields.io/badge/Buy%20Me%20a%20Coffee-FFDD00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black" alt="Buy Me a Coffee" /></a>
</p>

<div align="center">

<details>
<summary><b>Crypto donations (BTC, ETH, USDT, LTC, DOGE): click to view addresses</b></summary>

| Asset | Address | QR |
|---|---|---|
| **<img src="src/CyberWall.UI/Assets/donate/btc.svg" width="18" height="18" alt="" />&nbsp;&nbsp;BTC** | <pre><code>bc1q5mxzz05nmvsheqzx7970euswta3fksxzcfzag4</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-btc.png" width="90" height="90" alt="BTC QR" /> |
| **<img src="src/CyberWall.UI/Assets/donate/eth.svg" width="18" height="18" alt="" />&nbsp;&nbsp;ETH** | <pre><code>0x79b703Ec0f77493679Fcd280aF3b983E20c580B8</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-eth.png" width="90" height="90" alt="ETH QR" /> |
| **<img src="src/CyberWall.UI/Assets/donate/usdt.svg" width="18" height="18" alt="" />&nbsp;&nbsp;USDT (ERC20 / BEP20)** | <pre><code>0x79b703Ec0f77493679Fcd280aF3b983E20c580B8</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-eth.png" width="90" height="90" alt="USDT QR" /> |
| **<img src="src/CyberWall.UI/Assets/donate/usdt.svg" width="18" height="18" alt="" />&nbsp;&nbsp;USDT (TRC20)** | <pre><code>TSVbSk1HSyZ1NprCnAYiw56ECwXgH887mD</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-usdt-tron.png" width="90" height="90" alt="USDT TRC20 QR" /> |
| **<img src="src/CyberWall.UI/Assets/donate/ltc.svg" width="18" height="18" alt="" />&nbsp;&nbsp;LTC** | <pre><code>LWGnEHgcFCE2BRkzLnsdPDD8Y8ZeDK577X</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-ltc.png" width="90" height="90" alt="LTC QR" /> |
| **<img src="src/CyberWall.UI/Assets/donate/doge.svg" width="18" height="18" alt="" />&nbsp;&nbsp;DOGE** | <pre><code>DRJ8XKP6PiSZ2amMWDeBawkfD2Sy2WTBsy</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-doge.png" width="90" height="90" alt="DOGE QR" /> |

> ⚠️ Send only the selected asset on the indicated network. Using the wrong network will result in permanent loss of funds.

</details>

</div>

---

## 📄 License

CyberWall is distributed under the terms of the GNU General Public License v3.0 (`GPL-3.0-only`). See [LICENSE](LICENSE) for the full license text.

This project uses AI coding assistants. See [AI disclosure](AI-DISCLOSURE.md).

Copyright (C) 2026 CyberGems

---

## ❓ FAQ

For frequently asked questions, troubleshooting guides, and detailed configuration instructions, visit the [FAQ](https://github.com/CyberGems/CyberWall/wiki/FAQ) or the [online documentation](https://cybergems.org/docs/cyberwall/FAQ).

---

<p align="center">
  <strong>Thanks for using CyberWall! 🎉</strong><br><br>
  Made by <a href="https://cybergems.org">CyberGems</a>
</p>

<p align="center">
  <a href="https://www.reddit.com/submit?url=https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F&title=CyberWall%3A%20free%20%26%20open-source%20desktop%20tool%20for%20Windows"><img src="https://img.shields.io/badge/Share_on_Reddit-FF4500?style=for-the-badge&logo=reddit&logoColor=white" alt="Share on Reddit" /></a>
  &nbsp;<a href="https://twitter.com/intent/tweet?text=CyberWall%3A%20free%20%26%20open-source%20desktop%20tool%20for%20Windows&url=https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Share_on_X-1DA1F2?style=for-the-badge&logo=x&logoColor=white" alt="Share on X" /></a>
  &nbsp;<a href="https://www.facebook.com/sharer/sharer.php?u=https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Share_on_Facebook-1877F2?style=for-the-badge&logo=facebook&logoColor=white" alt="Share on Facebook" /></a>
  &nbsp;<a href="mailto:?subject=CyberWall%3A%20free%20%26%20open-source%20desktop%20tool%20for%20Windows&body=CyberWall%3A%20free%20%26%20open-source%20desktop%20tool%20for%20Windows%20https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Share_by_Email-EA4335?style=for-the-badge&logo=gmail&logoColor=white" alt="Share by Email" /></a>
  &nbsp;<a href="https://t.me/share/url?url=https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F&text=CyberWall%3A%20free%20%26%20open-source%20desktop%20tool%20for%20Windows"><img src="https://img.shields.io/badge/Share_on_Telegram-26A5E4?style=for-the-badge&logo=telegram&logoColor=white" alt="Share on Telegram" /></a>
  &nbsp;<a href="https://www.linkedin.com/sharing/share-offsite/?url=https%3A%2F%2Fcybergems.org%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Share_on_LinkedIn-0A66C2?style=for-the-badge&logo=linkedin&logoColor=white" alt="Share on LinkedIn" /></a>
</p>

---

## 🔗 See also

More free, open-source, privacy-first apps from [**CyberGems**](https://github.com/CyberGems):

| App | Description |
|:---:|---|
| 🕐&nbsp;[**CyberClock**](https://github.com/CyberGems/CyberClock#readme) | Desktop clock with analog & digital display, calendar, timer, stopwatch and relaxation module. |
| 📢&nbsp;[**CyberFeeds**](https://github.com/CyberGems/CyberFeeds#readme) | High-performance, local-first RSS and Atom reader built for speed, privacy and clean reading. |
| 🚀&nbsp;[**CyberLauncher**](https://github.com/CyberGems/CyberLauncher#readme) | Windows application launcher with hot corners, scheduler, system monitor and integrated terminal. |
| 💻&nbsp;[**CyberManager**](https://github.com/CyberGems/CyberManager#readme) | Lightweight, high-performance task manager, virtualized and NT-native, a powerful Task Manager alternative. |
| 📝&nbsp;[**CyberNotes**](https://github.com/CyberGems/CyberNotes#readme) | Privacy-focused note-taking app with rich text, folders, tabs and bcrypt-protected local storage. |
| ⚡&nbsp;[**CyberPaste**](https://github.com/CyberGems/CyberPaste#readme) | Privacy-first clipboard manager for text, code, images, HTML and files. |
| 📸&nbsp;[**CyberSnap**](https://github.com/CyberGems/CyberSnap#readme) | Screen capture and annotation suite with vector tools, high-speed OCR, screen recording and color picker. |
| ⭐&nbsp;[**CyberTray**](https://github.com/CyberGems/CyberTray#readme) | High-performance tray launcher with hotspots, system monitoring, process manager and a searchable shelf for apps, files and links. |
| 💫&nbsp;[**CyberViewer**](https://github.com/CyberGems/CyberViewer#readme) | Full-featured image viewer and editor engineered for casual and power users. |

➡️ **[Browse all apps at cybergems.org](https://cybergems.org)**
