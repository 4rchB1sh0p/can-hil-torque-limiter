# Requirements traceability

Status: demonstrator baseline. “Verified” means covered by the local executable test source; it does not imply that tests were run on every target environment.

| Requirement | Statement | Implementation | Verification |
|---|---|---|---|
| REQ-IN-001 | Accept canonical SI telemetry with four ordered wheel speeds | `TelemetrySample`, `WheelSpeeds`, `UdpTelemetrySource` | Review; integration test planned |
| REQ-IN-002 | Reject non-finite and implausible telemetry | `TelemetryValidator` | HIL-D-001…003 planned |
| REQ-IN-003 | Reject stale, future-skewed, or duplicate samples | `TelemetryValidator` | `Stale input enters and recovers from fault`; HIL-D-004…006 |
| REQ-CTL-001 | Calculate positive driven-wheel slip against vehicle reference speed | `TorqueLimiter.CalculateDrivenWheelSlip` | Normal/debounce tests |
| REQ-CTL-002 | Inhibit ratio control below minimum speed or throttle | `TorqueLimiter.Evaluate` | `Low speed inhibits intervention` |
| REQ-CTL-003 | Filter slip before state decision | `TorqueLimiter.Evaluate` | Boundary tests planned |
| REQ-CTL-004 | Debounce activation and release with hysteresis | `TorqueLimiter.UpdateLatch` | Debounce and hysteresis tests |
| REQ-CTL-005 | Bound torque reduction and apply asymmetric slew limits | `TorqueLimiter.RateLimit` | HIL-F-009/010 planned |
| REQ-CTL-006 | Latch input fault until consecutive valid recovery samples | `EnterFault`, `ResetAfterFaultRecovery` | Stale-input recovery test |
| REQ-CAN-001 | Encode four wheel speeds in an 8-byte classic frame | `CanProtocol.EncodeWheelSpeeds` | Wheel scaling test |
| REQ-CAN-002 | Encode state, counter, ceiling, reduction, slip, and CRC | `CanProtocol.EncodeTorqueLimit` | CRC test; signal decode tests planned |
| REQ-CAN-003 | Protect the command with CRC-8/SAE-J1850 including CAN ID | `Crc8J1850`, `CanProtocol` | CRC tamper test |
| REQ-GW-001 | Encode a fixed, versioned, integrity-checked UDP/CAN envelope | `UdpCanEnvelope` | Round-trip/tamper test |
| REQ-GW-002 | Reject invalid version, flags, ID, DLC, or CRC on ESP32 | reference sketch | Gateway HIL tests planned |
| REQ-OPS-001 | Default to textual simulation with hardware forwarding opt-in | `Program`, CLI | Manual CLI test |
| REQ-OPS-002 | Support deterministic no-delay and wall-clock mock modes | `MockTelemetrySource` | Manual CLI test |
| REQ-SEC-001 | Bind simulator input to loopback by default | `CommandLineOptions` | Review |
| REQ-DOC-001 | State hardware, safety, and compliance boundaries | README and docs | Review |
