# Verification record

Packaging date: 2026-12-03

## Completed in the packaging environment

- 46-file source tree inventory and referenced-project path check: **pass**
- all project/property XML parsing: **pass**
- C# token-level delimiter balance across 24 source files: **pass**
- JSON example parsing and placeholder-secret scan: **pass**
- CRC-8/SAE-J1850 independent known-vector check: **pass**
  - encoded example: CAN `0x200`, data `17 EE 02 FA 00 B4 00 5E`
- wheel-speed scaling independent vector check: **pass**
- independent 170-sample control-model mirror: **pass**
  - observed normal, limiting, releasing, fault, and validated recovery paths
- local UDP canonical-telemetry smoke test: **pass**
- ESP32 sketch delimiter/static hygiene check: **pass**

## .NET 10 build and execution — 2026-12-04

Executed on .NET SDK 10.0.115 (Ubuntu 24.04, x64) after retargeting the solution to `net10.0` / C# 14:

- `dotnet restore` + `dotnet build -c Release` with warnings as errors: **pass** (0 warnings, 0 errors)
  - fixed CS0221 in `CanProtocol` (low byte of CAN ID `0x200` is now masked explicitly; encoded bytes unchanged)
  - fixed CA1512 in `MockTelemetrySource` and CA1859 in `Program` raised by the .NET 10 analyzers
- dependency-free C# tests: **pass** (8/8)
- full 170-sample mock scenario: **pass** (`limited/releasing=83, fault=3, minimum simulated torque=0.0%`)
- UDP canonical-telemetry input with a local adapter stream: **pass**
- `scripts/verify.sh`: **pass**

Screenshots of these runs are in `docs/screenshots/` and the README.

## ASCII animation view — 2026-12-17

- New `--view animation` / `--animate` mode, built with warnings as errors: **pass** (0 warnings, 0 errors)
- dependency-free C# tests: **pass** (12/12, including 4 ASCII renderer tests for frame size and width, state highlighting, wheel-spin smoke, the fault banner and the CAN bytes)
- full 170-sample scenario in a pseudo-terminal at 80 × 36: **pass**, 170 frames, summary identical to the table view
- Ctrl+C during the animation: **pass** (cursor restored, `Simulation cancelled.`)
- `NO_COLOR=1`: **pass** (no colour escape sequences); redirected output: **pass** (last frame and summary only)
- UDP telemetry input with `--animate`: **pass**
- `scripts/verify.sh` (now also runs the animation view): **pass**

`docs/screenshots/ascii-animation.gif` was recorded from that pseudo-terminal run. Every frame is the program's own output.

The ESP32 sketch also requires target-board compilation with the selected ESP32 core and MCP2515 library, followed by the gateway HIL tests in `HIL_TEST_PLAN.md`.
