# CAN / HIL Torque Limiter

A **simulation-only .NET 8 console application** for studying a CAN-based Hardware-in-the-Loop (HIL) torque-limiting path. It consumes four wheel speeds, computes driven-wheel slip, applies a deterministic limiter state machine, and emits textual Classical CAN frames. A versioned UDP envelope can forward those frames to an ESP32/MCP2515 bench gateway.

> **Safety boundary:** This repository is not production vehicle software, is not ISO 26262 compliant or certified, and must not be connected to a road vehicle or operational powertrain. The fault response and calibration are demonstrator assumptions, not a safety concept.

## What is included

- Mock scenarios: normal grip, low-grip patch, recovery, and stale-sensor fault.
- C# control logic with input plausibility, freshness, low-pass filtering, debounce, hysteresis, rate limiting, and fault recovery.
- Classical CAN 2.0B frames with explicit IDs, scaling, byte order, rolling counter, and application CRC.
- Canonical JSON/UDP telemetry input for future Assetto Corsa/ACC or CARLA adapters.
- Fixed 20-byte UDP-to-CAN gateway protocol and an ESP32/MCP2515 reference sketch.
- Dependency-free deterministic test runner.
- Research, architecture, protocol, integration, HIL test plan, and requirements traceability documents.

## Hardware correction

The **MCP2515 is a stand-alone CAN controller with an SPI interface, not a CAN transceiver**. A bench node also needs a physical-layer transceiver. Many inexpensive MCP2515 modules include a 5 V TJA1050-class transceiver and may not be safe for a 3.3 V ESP32 without level adaptation. Prefer a verified 3.3 V-compatible module/transceiver and validate oscillator frequency, bus voltage, termination, and bit timing before energizing a bench bus.

The ESP32 also has an on-chip TWAI/CAN controller on many variants; that alternative can omit the MCP2515 but still requires an external transceiver.

## Repository map

```text
src/HilTorqueLimiter.Core/       Domain, limiter, validation, CAN codec
src/HilTorqueLimiter.Console/    CLI, mock/UDP sources, text/UDP sinks
tests/HilTorqueLimiter.Tests/    Dependency-free executable tests
firmware/esp32-mcp2515/          Reference gateway sketch
adapters/                        Simulator adapter contracts and examples
docs/                            Research, design, protocol, safety, test plan
```

## Build and run

Prerequisite: .NET SDK 8.x.

```bash
dotnet restore HilTorqueLimiter.sln
dotnet build HilTorqueLimiter.sln -c Release --no-restore
dotnet run --project tests/HilTorqueLimiter.Tests -c Release --no-build
dotnet run --project src/HilTorqueLimiter.Console -c Release --no-build -- \
  --scenario full --samples 170 --realtime false
```

Real-time textual simulation at 20 Hz:

```bash
dotnet run --project src/HilTorqueLimiter.Console -- \
  --scenario low-grip --samples 100 --period-ms 50 --realtime true
```

Receive normalized simulator telemetry:

```bash
dotnet run --project src/HilTorqueLimiter.Console -- \
  --source udp --listen-address 127.0.0.1 --listen-port 15001
```

Forward encoded CAN frames to an ESP32 gateway at `192.168.10.50:15000` while retaining text output:

```bash
dotnet run --project src/HilTorqueLimiter.Console -- \
  --source udp --listen-port 15001 --gateway 192.168.10.50:15000
```

Use `--help` for all options.

## Default control calibration

| Parameter | Default |
|---|---:|
| Enter slip ratio | 0.12 |
| Exit slip ratio | 0.08 |
| Activation debounce | 3 samples |
| Release debounce | 5 samples |
| Slip filter alpha | 0.35 |
| Minimum vehicle speed | 3.0 m/s |
| Base torque reduction | 15 percentage points |
| Maximum torque reduction | 65 percentage points |
| Maximum sample age | 250 ms |

For a rear-driven demonstrator, each driven-wheel ratio is:

```text
slip = (wheel_tread_speed - vehicle_reference_speed)
       / max(abs(vehicle_reference_speed), denominator_floor)
```

The larger of RL/RR is filtered and evaluated. Real systems need a validated reference-speed estimator, wheel-radius compensation, cornering compensation, brake/traction mode separation, powertrain limits, driver-demand arbitration, and a hazard-derived fault response.

## Documentation

1. [Research synthesis](docs/RESEARCH.md)
2. [Architecture and safety design](docs/ARCHITECTURE.md)
3. [CAN and UDP protocol](docs/CAN_PROTOCOL.md)
4. [Simulator and ESP32 integration](docs/INTEGRATION.md)
5. [HIL verification plan](docs/HIL_TEST_PLAN.md)
6. [Requirements traceability](docs/TRACEABILITY.md)
7. [Verification record](docs/VERIFICATION.md)

## Licensing

MIT for this demonstrator. Simulator SDKs, hardware libraries, and standards have their own licenses and terms.
