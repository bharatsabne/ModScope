# ModScope — Cross-Platform Modbus Diagnostic Studio

[![Build and Test](https://github.com/bharatsabne/ModScope/actions/workflows/ci.yml/badge.svg)](https://github.com/bharatsabne/ModScope/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![NuGet](https://img.shields.io/badge/nuget-v1.2.0-blue)](https://www.nuget.org/packages/ModScope.ModbusMaster)
[![Download](https://img.shields.io/badge/download-v1.2.0%20binaries-success)](#download-standalone-executables-v120)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey)](#installation--compilation-guide-per-operating-system)

**ModScope** is a professional, open-source industrial Modbus diagnostic studio and protocol analyzer built with C#, .NET 8 LTS, Avalonia UI, and MVVM.

It provides commissioning engineers, automation technicians, and embedded systems developers with an intuitive suite to monitor, write, analyze, test, and troubleshoot Modbus RTU, ASCII, and TCP communication networks.

---

## Download Standalone Executables (v1.2.0)

Self-contained, single-file executables — **no .NET installation required** on the target PC or industrial IPC.

| Operating System | Architecture | Direct Download | Size | Quick Launch |
| :--- | :--- | :--- | :--- | :--- |
| 🪟 **Windows 10 / 11 / Server** | x64 (`win-x64`) | [**ModScope-v1.2.0-win-x64.zip**](https://github.com/bharatsabne/ModScope/raw/master/releases/ModScope-v1.2.0-win-x64.zip) | ~38.6 MB | Extract & run `ModScope.App.exe` |
| 🐧 **Linux (Ubuntu, Debian, Fedora, Arch)** | x64 (`linux-x64`) | [**ModScope-v1.2.0-linux-x64.tar.gz**](https://github.com/bharatsabne/ModScope/raw/master/releases/ModScope-v1.2.0-linux-x64.tar.gz) | ~36.9 MB | `tar -xzf ModScope-v1.2.0-linux-x64.tar.gz && chmod +x ModScope.App && ./ModScope.App` |
| 🐧 **Linux ARM64 (Raspberry Pi 4/5, Gateways)** | ARM64 (`linux-arm64`) | [**ModScope-v1.2.0-linux-arm64.tar.gz**](https://github.com/bharatsabne/ModScope/raw/master/releases/ModScope-v1.2.0-linux-arm64.tar.gz) | ~35.2 MB | `tar -xzf ModScope-v1.2.0-linux-arm64.tar.gz && chmod +x ModScope.App && ./ModScope.App` |
| 🍎 **macOS (Apple Silicon M1/M2/M3/M4)** | ARM64 (`osx-arm64`) | [**ModScope-v1.2.0-osx-arm64.zip**](https://github.com/bharatsabne/ModScope/raw/master/releases/ModScope-v1.2.0-osx-arm64.zip) | ~30.8 MB | Unzip, then `chmod +x ModScope.App && xattr -c ModScope.App && ./ModScope.App` |
| 🍎 **macOS (Intel)** | x64 (`osx-x64`) | [**ModScope-v1.2.0-osx-x64.zip**](https://github.com/bharatsabne/ModScope/raw/master/releases/ModScope-v1.2.0-osx-x64.zip) | ~32.2 MB | Unzip, then `chmod +x ModScope.App && xattr -c ModScope.App && ./ModScope.App` |

- 🔐 **Checksums:** Verify integrity with [`releases/SHA256SUMS.txt`](releases/SHA256SUMS.txt)
- 📦 **GitHub Releases:** Browse all binaries in [`releases/`](https://github.com/bharatsabne/ModScope/tree/master/releases)

---

## Key Highlights

- **Multi-Protocol Support:** Serial RTU (RS-232, RS-422, RS-485), Serial ASCII (with LRC validation), and Ethernet Modbus TCP.
- **Independent Master Library:** `ModScope.ModbusMaster` is a zero-UI dependency, high-performance library publishable directly to NuGet.
- **Safety-First Modbus Write Studio & Inline Quick Write:** Default **Read-Only Lock** prevents accidental actuation; once unlocked, engineers can write directly from the **Data Monitor Quick Write Bar** (by clicking any row or `✏️ Write`) or use the **Write & Control Studio** supporting `FC05` (Single Coil), `FC06` (Single Register), `FC15` (Multiple Coils), `FC16` (Typed Multi-Register: `Bool (1=ON, 0=OFF)`, `Float32`, `Double64`, `Int16/32/64`, `ASCII`, CSV arrays), and `FC22` (AND/OR Bitwise Mask Write) with automatic read-back verification and before/after audit logging.
- **Rich Industrial Decoders:** 16-bit UInt/Int, **Bool (`1 = ON`, `0 = OFF`)**, 32-bit UInt/Int, **32-bit Float32 (2 registers)**, **64-bit Double64 (4 registers / 8 bytes)**, 64-bit Int64, Hex, Binary, and **2-char per-register ASCII** decoding with configurable byte/word ordering (ABCD, DCBA, CDAB, BADC).
- **PLC Notation & Tag Customization:** Supports standard PLC addressing (`00001` Coils, `10001` Discrete Inputs, `30001` Input Registers, `40001` Holding Registers) or 0-based raw protocol addressing. Customizable tag names and descriptions with persistent JSON workspace configuration.
- **Industrial IPC / Low-Res Screen Ergonomics:** Starts maximized by default with responsive, scrollable toolbars designed for 1366x768 industrial touchscreen panels up to 4K displays.
- **Real-Time Frame Analyzer:** Microsecond-accurate TX/RX packet sniffer displaying raw hex bytes, directional flows, and CRC/LRC checks.
- **Built-in Device Simulator & Example Slave:** Integrated Modbus TCP server (port 5020) and bundled `examples/Modbus-Slave-Example` with dynamic float, double, integer, and string register feeds.
- **Automated Commissioning Sequences:** One-click health validation, endurance loopback, and read-back diagnostics.
- **Device Bus Discovery:** Automated address scan across slave IDs 1–247.
- **Audit History & Reporting:** Complete tamper-evident audit trail with export to CSV, JSON, and professional Markdown/HTML diagnostic reports.
- **Industrial Dark Theme:** High-contrast ergonomic UI designed for factory and control-room environments.

---

## Solution Architecture

```
ModScope.sln
├── src/
│   ├── ModScope.ModbusMaster/     # Reusable, standalone Modbus RTU/TCP/ASCII master library (NuGet ready)
│   ├── ModScope.Core/             # Shared domain entities, models, and contracts
│   ├── ModScope.Diagnostics/      # Polling engine, device discovery, simulator, test sequences
│   ├── ModScope.Infrastructure/   # Settings persistence, CSV/JSON reporting, audit logs
│   └── ModScope.App/              # Cross-platform Avalonia UI desktop application
├── examples/
│   └── Modbus-Slave-Example/      # Sample Modbus TCP Slave application with float/double/string registers
├── releases/                      # Prebuilt standalone executables for Windows, Linux, and macOS
└── tests/
    └── ModScope.Tests/            # Unit tests (CRC, conversions) & integration tests (simulator)
```

---

## Installation & Compilation Guide (Per Operating System)

### 🪟 Windows (Windows 10, Windows 11, Windows Server)

#### 1. System Requirements & Installation
- Install [.NET 8.0 SDK (x64)](https://dotnet.microsoft.com/download/dotnet/8.0) or run via winget:
  ```powershell
  winget install Microsoft.DotNet.SDK.8
  ```
- **Serial Ports (RS-485 / RS-232):** Automatically enumerated as `COM1`, `COM2`, etc. FTDI, CP2102, CH340, and PL2303 USB-to-RS485 adapters work immediately with manufacturer drivers. No special user permission is needed.

#### 2. Build & Run
```powershell
# Clone and enter directory
git clone https://github.com/bharatsabne/ModScope.git
cd ModScope

# Restore packages & compile
dotnet restore ModScope.sln
dotnet build ModScope.sln -c Release

# Run automated tests
dotnet test ModScope.sln

# Launch desktop app
dotnet run --project src/ModScope.App/ModScope.App.csproj -c Release
```

#### 3. Publish Single-File Standalone `.exe` (No .NET installation required on client PC)
```powershell
dotnet publish src/ModScope.App/ModScope.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o ./artifacts/publish/win-x64
```
> Executable generated at: `./artifacts/publish/win-x64/ModScope.App.exe`

---

### 🐧 Linux (Ubuntu, Debian, Fedora, RHEL, Arch Linux, Alpine)

#### 1. System Requirements & Installation
- **Install .NET 8.0 SDK:**
  - **Ubuntu / Debian:**
    ```bash
    sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0
    ```
  - **Fedora / RHEL:**
    ```bash
    sudo dnf install -y dotnet-sdk-8.0
    ```
  - **Arch Linux:**
    ```bash
    sudo pacman -S dotnet-sdk
    ```

- **GUI & Graphics Dependencies:**
  Avalonia uses Skia and X11/Wayland. Ensure the following standard libraries are installed:
  ```bash
  # Ubuntu / Debian
  sudo apt-get install -y libx11-6 libx11-xcb1 libice6 libsm6 libfontconfig1 libice6
  ```

- **Serial Port Permissions (RS-485 / USB-to-UART):**
  Serial ports map to `/dev/ttyUSB*` (USB converters) or `/dev/ttyS*` (hardware UART).
  To read/write serial ports without `sudo`, grant group permissions to your user:
  ```bash
  # Debian/Ubuntu (dialout group)
  sudo usermod -a -G dialout $USER

  # Arch/Fedora/RHEL (uucp group)
  sudo usermod -a -G uucp $USER
  ```
  *(Log out and log back in for group changes to activate).*

#### 2. Build & Run
```bash
git clone https://github.com/bharatsabne/ModScope.git
cd ModScope

dotnet restore ModScope.sln
dotnet build ModScope.sln -c Release
dotnet test ModScope.sln
dotnet run --project src/ModScope.App/ModScope.App.csproj -c Release
```

#### 3. Publish Single-File Executable
- **Linux x64 (Standard PCs / IPCs):**
  ```bash
  dotnet publish src/ModScope.App/ModScope.App.csproj \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o ./artifacts/publish/linux-x64
  ```
  Run with:
  ```bash
  chmod +x ./artifacts/publish/linux-x64/ModScope.App
  ./artifacts/publish/linux-x64/ModScope.App
  ```

- **Linux ARM64 (Raspberry Pi 4/5, Advantech/Moxa Industrial Gateways):**
  ```bash
  dotnet publish src/ModScope.App/ModScope.App.csproj \
    -c Release \
    -r linux-arm64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o ./artifacts/publish/linux-arm64
  ```

---

### 🍎 macOS (Apple Silicon M1/M2/M3/M4 & Intel x64)

#### 1. System Requirements & Installation
- Install [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or use Homebrew:
  ```bash
  brew install --cask dotnet-sdk
  ```
- **Serial Ports:** USB-to-RS485 adapters enumerate as `/dev/cu.usbserial-*` or `/dev/tty.usbserial-*`. Standard FTDI driver permissions apply.

#### 2. Build & Run
```bash
git clone https://github.com/bharatsabne/ModScope.git
cd ModScope

dotnet restore ModScope.sln
dotnet build ModScope.sln -c Release
dotnet test ModScope.sln
dotnet run --project src/ModScope.App/ModScope.App.csproj -c Release
```

#### 3. Publish Standalone macOS App Bundle
- **Apple Silicon (ARM64):**
  ```bash
  dotnet publish src/ModScope.App/ModScope.App.csproj \
    -c Release \
    -r osx-arm64 \
    --self-contained true \
    -o ./artifacts/publish/osx-arm64
  ```
- **Intel Mac (x64):**
  ```bash
  dotnet publish src/ModScope.App/ModScope.App.csproj \
    -c Release \
    -r osx-x64 \
    --self-contained true \
    -o ./artifacts/publish/osx-x64
  ```

---

## NuGet Package Generation (`ModScope.ModbusMaster`)

To compile, version, and produce the standalone, UI-independent `ModScope.ModbusMaster` NuGet package:

```bash
dotnet pack src/ModScope.ModbusMaster/ModScope.ModbusMaster.csproj \
  -c Release \
  -o ./artifacts/packages
```

To consume the compiled package in your own application:
```bash
dotnet add package ModScope.ModbusMaster --source ./artifacts/packages
```

---

## Testing with the Bundled Modbus Slave Example

ModScope includes a complete reference Modbus TCP Slave application located in [`examples/Modbus-Slave-Example/`](examples/Modbus-Slave-Example/README.md) for live end-to-end commissioning without physical hardware.

### Register Mapping

| PLC Address | Protocol Address | Modbus Table | Data Type | Registers | Example Values |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`30001`** | `0` | Input Register | **UInt16** | 1 | Dynamic Transmit Counter (`TransmitCount()`) |
| **`30003`**–**`30005`** | `2`–`4` | Input Register | **ASCII** | 3 | `"Bharat"` / `"Pooja"` (alternating) |
| **`30008`**–**`30010`** | `7`–`9` | Input Register | **ASCII** | 3 | `"INDIA"` / `"MST01"` (alternating) |
| **`30013`**–**`30016`** | `12`–`15` | Input Register | **Double64** | 4 (8 bytes) | `100.890` (64-bit IEEE 754) |
| **`30018`**–**`30019`** | `17`–`18` | Input Register | **Float32** | 2 (4 bytes) | `3.14159` / `9.81` (32-bit IEEE 754) |

### Step-by-Step Testing Procedure

1. **Start the Example Slave:**
   Run the precompiled binary or build from source:
   ```powershell
   & "examples/Modbus-Slave-Example/Modbus Example/bin/Debug/Modbus Example.exe"
   ```

2. **Connect in ModScope Studio:**
   - **Connection Type:** Select `TCP`
   - **Host:** `127.0.0.1`
   - **Port:** `502`
   - Click **Connect** (Status updates to `Connected (TCP: 127.0.0.1:502)`)

3. **Monitor Live Registers:**
   - **Table:** Select `InputRegister`
   - **Start Addr:** Enter `30001` (PLC notation) or `0` (Raw)
   - **Count:** Enter `20`
   - Click **Start Polling** (Button dynamically turns red to display **Stop Polling**)

4. **Verify Industrial Decoding:**
   - Select **Type: `Float32`** to observe the 2-register float at address `30018` (`3.14159` / `9.81`).
   - Select **Type: `Double64`** to observe the 4-register double at address `30013` (`100.890`).
   - Select **Type: `ASCII`** to observe clean 2-character per-register ASCII decoding at addresses `30003`–`30005` (`"Bh"`, `"ar"`, `"at"`) and `30008`–`30010` (`"IN"`, `"DI"`, `"A "`).
   - Select **Type: `Bool`** to observe boolean state decoding (`1 = ON`, `0 = OFF`).

---

## Modbus Write Operations (Quick Write & Write Studio)

ModScope defaults to **Read-Only Lock** enabled to safeguard live plant equipment. To write values to a Modbus slave or simulator:

1. **Authorize Writes:** Uncheck **`Read-Only Lock`** (located in the top header, the Data Monitor Quick Write bar, or the Write & Control banner).
2. **Option A — Inline Quick Write (from Data Monitor):**
   - Click any Holding Register (`40001+`) or Coil (`00001+`) row in the Data Monitor grid to automatically load its PLC address, data type, endianness, and current value into the bottom **Quick Write** bar.
   - Enter the new value (e.g., `125.75` for `Float32`, `0x1234` for `Hex`, `PUMP_1` for `ASCII String`, or `1` / `ON` for Coils) and click **Write & Verify**.
3. **Option B — Full Write & Control Studio (Tab 2):**
   - Click **`✏️ Write`** on any row or open the **Write & Control** tab.
   - Choose Function Code (`Auto`, `FC05 Single Coil`, `FC06 Single Register`, `FC15 Multiple Coils`, `FC16 Multiple Registers`, or `FC22 Mask Write Register`), Data Type (`UInt16`, `Int16`, `Bool (1=ON, 0=OFF)`, `Hex`, `Float32 (2 Regs)`, `Double64 (4 Regs)`, `Int32`, `UInt32`, `Int64`, `ASCII String`, `Register Array (CSV)`, or `Coil`), and Byte/Word Order (`ABCD`, `DCBA`, `CDAB`, `BADC`).
   - Every write records previous value, new value, read-back verification status, and optional operator notes in the **Audit History** table.

---

## Contributing & License

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

- **Author & Maintainer:** Bharat Sabne ([bharatsabne1991@gmail.com](mailto:bharatsabne1991@gmail.com))
- **Security & Support:** [bharatsabne1991@gmail.com](mailto:bharatsabne1991@gmail.com) (see [SECURITY.md](SECURITY.md))
- **NuGet Profile:** [https://www.nuget.org/profiles/bharatsabne](https://www.nuget.org/profiles/bharatsabne)
- **Downloads:** [Standalone Executables](https://github.com/bharatsabne/ModScope#download-standalone-executables-v120) | [GitHub Releases](https://github.com/bharatsabne/ModScope/tree/master/releases)

Licensed under the permissive [MIT License](LICENSE).
