# HIL verification plan

## 1. Objective

Verify the demonstrator's functional behavior, protocol encoding, fault handling, and timing assumptions with repeatable evidence. This is a project test plan, not an ISO 26262 safety case.

## 2. Test levels

| Level | Configuration | Purpose |
|---|---|---|
| Unit | Core library only | Formula, states, bounds, codec, CRC |
| SIL | Mock/UDP source + console | End-to-end software behavior |
| Gateway HIL | C# host + real ESP32/MCP2515 + analyzer | UDP decode, SPI/CAN transmission, timing |
| Plant HIL | Real-time vehicle/tyre model + DUT | Closed-loop behavior; future scope |

## 3. Functional test matrix

| ID | Stimulus | Expected result |
|---|---|---|
| HIL-F-001 | Slip below exit threshold | Normal, 100% ceiling |
| HIL-F-002 | One sample above enter | No activation before debounce count |
| HIL-F-003 | N consecutive samples above enter | Limiting state and bounded reduction |
| HIL-F-004 | Slip between exit and enter while limiting | Remains latched; no chatter |
| HIL-F-005 | M samples below exit | Releases, then controlled torque restoration |
| HIL-F-006 | High slip below minimum speed | Intervention inhibited |
| HIL-F-007 | Throttle below enable threshold | Intervention inhibited |
| HIL-F-008 | Left-only driven-wheel slip | Maximum-driven-wheel logic activates |
| HIL-F-009 | Reduction gain exceeds bound | Saturates at maximum reduction |
| HIL-F-010 | Positive and negative rate steps | Rise/fall slew limits observed |

## 4. Fault-injection matrix

| ID | Fault | Expected result |
|---|---|---|
| HIL-D-001 | NaN/Infinity field | Fault state, zero demonstrator torque ceiling |
| HIL-D-002 | Wheel or vehicle speed out of range | Fault |
| HIL-D-003 | Throttle outside 0…1 | Fault |
| HIL-D-004 | Timestamp older than 250 ms | Fault |
| HIL-D-005 | Timestamp too far in future | Fault |
| HIL-D-006 | Duplicate sequence | Fault |
| HIL-D-007 | Corrupted command byte | Application CRC fails |
| HIL-D-008 | Corrupted UDP envelope | ESP32 rejects datagram |
| HIL-D-009 | Invalid DLC or CAN ID | ESP32 rejects datagram |
| HIL-D-010 | Valid input after fault | Remains faulted until K valid samples |
| HIL-D-011 | UDP loss/reordering | Gateway/receiver timeout and counter-gap evidence |
| HIL-D-012 | CAN bus-off | No uncontrolled retry storm; diagnostic evidence |

## 5. Boundary analysis

Test immediately below, equal to, and immediately above:

- enter and exit slip ratios;
- minimum vehicle speed and throttle;
- all plausibility limits;
- maximum sample age/future skew;
- reduction saturation and slew steps;
- `uint16`, `int16`, counter-wrap, and sequence-wrap boundaries.

Use exact binary-representable inputs where possible and record tolerance for floating-point comparisons.

## 6. Timing and load

Measure at 20, 50, 100, and 200 Hz:

- source acquisition age;
- host processing duration and jitter;
- UDP host-to-gateway latency/loss;
- SPI transaction duration;
- CAN queue-to-wire delay;
- CAN utilization and arbitration delay;
- total acquisition-to-wire age.

Acceptance limits must be derived from the control/safety requirements. The architecture document's budget is a starting hypothesis only.

## 7. Evidence

For each run retain:

- software commit and configuration hash;
- simulator/firmware/hardware versions;
- CAN bitrate, sample point, oscillator, and termination measurement;
- source stimulus and expected result;
- timestamped host log and analyzer capture;
- automated verdict and reviewer;
- deviations and issue links.

## 8. Current automated coverage

The dependency-free executable tests cover normal torque, activation debounce, hysteresis/release, low-speed inhibit, stale-input fault/recovery, wheel-frame scaling, command CRC tampering, and UDP envelope integrity. The remaining matrix is planned bench coverage.
