# CAN and UDP protocol specification

All CAN frames are Classical CAN 2.0B with **11-bit identifiers**, little-endian multibyte application signals, and DLC 8.

## 1. Wheel speeds — CAN ID `0x180`

Cycle recommendation: 10–20 ms in a real HIL bench; mock default 50 ms.

| Byte(s) | Signal | Type | Scale | Range |
|---|---|---|---:|---:|
| 0–1 | Front-left tread speed | `uint16 LE` | 0.01 m/s/bit | 0…655.35 m/s |
| 2–3 | Front-right tread speed | `uint16 LE` | 0.01 m/s/bit | 0…655.35 m/s |
| 4–5 | Rear-left tread speed | `uint16 LE` | 0.01 m/s/bit | 0…655.35 m/s |
| 6–7 | Rear-right tread speed | `uint16 LE` | 0.01 m/s/bit | 0…655.35 m/s |

Invalid input is rejected before encoding. Encoder conversion is saturating as a final defensive boundary.

## 2. Torque-limit command — CAN ID `0x200`

| Byte(s) | Signal | Encoding |
|---|---|---|
| 0 bits 7:4 | State | 0 normal, 1 limiting, 2 releasing, 15 fault |
| 0 bits 3:0 | Rolling counter | telemetry sequence modulo 16 |
| 1–2 | Torque ceiling | `uint16 LE`, 0.1%/bit, valid 0…1000 |
| 3–4 | Torque reduction | `uint16 LE`, 0.1 percentage-point/bit |
| 5–6 | Filtered slip ratio | `int16 LE`, 0.001/bit |
| 7 | Application CRC | CRC-8/SAE-J1850 over ID-high, ID-low, bytes 0–6 |

CRC parameters: polynomial `0x1D`, init `0xFF`, xor-out `0xFF`, no reflection. CAN already has a link-layer CRC; this extra byte provides application-level protection across the host/gateway serialization path. It is not claimed to implement an AUTOSAR E2E profile.

Receiver behavior should include:

1. reject wrong DLC, state, range, counter progression, or CRC;
2. maintain a command timeout independent of bus activity;
3. apply a hazard-derived fallback after timeout;
4. log counter gaps and bus/controller error state;
5. never interpret a stale valid frame as a fresh command.

## 3. Host-to-ESP32 UDP envelope

Each datagram is exactly 20 bytes, network byte order where stated.

| Offset | Length | Field |
|---:|---:|---|
| 0 | 4 | ASCII magic `HIL1` |
| 4 | 1 | Version = 1 |
| 5 | 1 | Flags = 0 (standard ID only) |
| 6 | 4 | CAN identifier, `uint32 BE` |
| 10 | 1 | DLC, 0…8 |
| 11 | 8 | CAN data, zero-padded |
| 19 | 1 | CRC-8/SAE-J1850 over bytes 0…18 |

The fixed-length envelope is intentionally simple for embedded parsing. UDP delivery is not guaranteed; freshness, counters, and command timeout remain mandatory.

## 4. Versioning

Any incompatible signal change requires a new CAN identifier or an explicitly managed network release. Any incompatible UDP envelope change increments byte 4. Do not silently repurpose reserved bits or alter scaling.
