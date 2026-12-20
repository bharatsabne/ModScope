# Changelog

All notable changes to the **ModScope** project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.0] - 2026-12-20

### Added
- **Boolean Register Display & Write Mode (`Bool`):** Added `Bool` display format (`1 = ON`, `0 = OFF`) in Data Monitor and `Bool (1=ON, 0=OFF)` write encoding with quick `Force ON (1)` / `Force OFF (0)` buttons.

### Changed
- **2-Character Per-Register ASCII Decoding:** Updated Data Monitor `ASCII` format to strictly render each 16-bit register's own 2 ASCII characters (e.g., `"Bh"`, `"ar"`, `"at"`) with safe dot (`.`) rendering for non-printable bytes instead of concatenating 4 lookahead registers.

## [1.2.0] - 2026-12-17

### Added
- **Data Monitor Inline Quick Write Bar:** Click any row or the per-row `✏️ Write` button in Data Monitor to pre-fill target PLC/Raw address, data type, endianness, and current value, then write & verify without leaving live monitoring.
- **Full Industrial Modbus Write Studio (`Write & Control` Tab):**
  - Supports `FC05` (Write Single Coil), `FC06` (Write Single Register), `FC15` (Write Multiple Coils via CSV), `FC16` (Write Multiple Registers), and `FC22` (Bitwise AND/OR Mask Write Register).
  - Typed multi-register encoding for `UInt16`, `Int16`, `Hex`, `Float32` (2 registers), `Double64` (4 registers), `Int32` (2 registers), `UInt32` (2 registers), `Int64` (4 registers), `ASCII String`, and comma-separated register arrays across all 4 endianness orders (`ABCD`, `DCBA`, `CDAB`, `BADC`).
  - Dedicated `Force Coil ON (1)` and `Force Coil OFF (0)` quick action buttons.
  - Optional operator work-order/audit notes and inline Recent Write & Verification Audit Trail table.
  - Automatic read-back verification with immediate in-place Data Monitor synchronization and safety guard against accidental writes to read-only `1xxxx` / `3xxxx` input tables.
- **Simulator Write Completeness:** Added `FC15` (Write Multiple Coils), `FC22` (Mask Write Register), and `FC23` (Read/Write Multiple Registers) to `ModbusSimulatorServer`.
- **16-bit Signed/Unsigned Encoders:** Added `ModbusDataConverter.FromInt16` and `ModbusDataConverter.FromUInt16` with optional byte swap.

## [1.1.0] - 2026-10-11

### Added
- **Modbus ASCII Protocol:** Complete serial ASCII master transport with ASCII frame framing (`:`, `CR`, `LF`) and Longitudinal Redundancy Check (LRC) computation.
- **64-bit Double Precision (Double64):** Decoding and packing across 4 consecutive 16-bit registers (8 bytes) with IEEE 754 precision and clean industrial formatting.
- **32-bit Float32 Pre-fetching:** Lookahead buffer reading `Count + 3` registers so that all monitored rows up to the range limit have complete adjacent words (`NextWord1..3`).
- **Standard PLC Addressing:** Modbus PLC 5-digit (`00001`, `10001`, `30001`, `40001`) and 6-digit (`000001`..`400001`) address formats alongside 0-based raw protocol addressing.
- **Custom Tag Persistence & File Dialogs:** Per-register custom Tag Name and Description editing with native OS file dialogs (`Load Config...`, `Save As...`) to save and reload workspace profiles.
- **Low-Resolution IPC Ergonomics:** Optimized window layout for 1366x768 industrial displays; application opens maximized by default with scrollable toolbars and no overflowing buttons.
- **Polling Button Reactive State:** Start/Stop Polling button now automatically toggles text ("Start Polling" vs "Stop Polling") and accent color (Blue `#0284C7` vs Red `#DC2626`).
- **Modbus Slave Example:** Integrated example slave in `examples/Modbus-Slave-Example` with dynamic float, double, integer, and string register feeds.
- **Comprehensive Unit Testing:** Expanded test suite to 38 unit tests verifying Single, Double, Int32, Int64, and ASCII roundtrips across Big-Endian, Little-Endian, Word-Swap, and Byte-Swap orders.

## [1.0.0] - 2026-10-10

### Added
- Independent `ModScope.ModbusMaster` NuGet library supporting Modbus RTU and Modbus TCP.
- Complete Modbus function code suite: FC01, FC02, FC03, FC04, FC05, FC06, FC15, FC16, FC22, FC23.
- Fast table-driven CRC-16 computation and validation.
- Industrial data format decoders: Hex, Binary, Int16, UInt16, Int32, UInt32, IEEE Float32, ASCII string with BigEndian, LittleEndian, ByteSwap, and WordSwap orders.
- Microsecond-accurate Raw Frame TX/RX Sniffer and protocol parser.
- Built-in In-Memory Modbus TCP Simulator server (port 5020).
- Automated Device Bus Discovery scanner for Slave IDs.
- Automated Commissioning Sequence test runner with read-back verification.
- Tamper-evident Audit Logging service and export to CSV/JSON/Markdown reports.
- Ergonomic dark industrial Avalonia desktop application interface.
