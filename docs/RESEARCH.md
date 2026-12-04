# Research synthesis: CAN, HIL, and torque limiting

## 1. Scope and evidence boundary

This repository models a generic educational signal path inspired by motorsport and electric-vehicle control architectures. It **does not reproduce an F1 ECU, an MGU-K controller, a Tesla drive inverter, or proprietary CAN messages**. Public material supports the architectural ideas—networked controllers, controlled torque/power demand, CAN networks, and HIL verification—but not a claim that those implementations use this algorithm, calibration, identifiers, or frame layout.

The current 2026 FIA technical regulations include dedicated sections for power-unit torque/power demand, MGU-K, ERS electrical safety, and control electronics. Tesla public electrical references expose named CAN networks and diagnostic CAN pins. Those sources justify a conceptual comparison, not reverse engineering.

## 2. CAN facts that drive this design

### 2.1 Data link and frame selection

CAN is a multi-master broadcast bus with identifier-based arbitration, error detection, acknowledgements, retransmission, error confinement, and bus-off behavior. ISO 11898-1 specifies the data-link layer and physical coding sublayer. The original Bosch CAN 2.0 specification distinguishes 11-bit base and 29-bit extended frames.

This demonstrator deliberately uses **Classical CAN, standard 11-bit identifiers, and payloads of at most eight bytes** because the MCP2515 implements CAN 2.0B at up to 1 Mbit/s and does not implement CAN FD. The ESP32 TWAI documentation likewise warns that supported classic controllers interpret FD frames as errors.

### 2.2 MCP2515 and ESP32 partitioning

The MCP2515 contains a CAN protocol engine, masks/filters, transmit/receive buffers, and SPI control. Its `TXCAN` and `RXCAN` pins are controller-side logic signals. They must connect to a physical CAN transceiver before CANH/CANL.

A complete bench path is therefore:

```text
ESP32 application -> SPI -> MCP2515 CAN controller -> CAN transceiver -> CANH/CANL
```

For supported ESP32 devices, an alternative is:

```text
ESP32 TWAI controller -> external CAN transceiver -> CANH/CANL
```

The two approaches should not be mixed accidentally. The MCP2515 oscillator (commonly 8 or 16 MHz on modules), controller bit timing, bus nominal bitrate, transceiver voltage, and ESP32 I/O levels must all be verified.

### 2.3 Physical-layer bench controls

For a small high-speed CAN bench:

- use a linear bus, short stubs, twisted CANH/CANL, and two end terminations;
- confirm approximately 60 ohms across an unpowered correctly terminated bus before connection;
- share reference ground where the transceiver design requires it;
- use listen-only mode first when attaching a new node;
- calculate bit timing from the actual MCP2515 crystal, not the seller's listing;
- monitor error counters, error-passive, and bus-off states;
- never connect this demonstrator to an operational vehicle.

These are engineering controls; final physical-layer conformance requires the applicable ISO 11898-2 requirements and measurement.

## 3. HIL relevance

Hardware-in-the-loop connects a real controller or interface hardware to a simulated environment. The plant model closes the loop by turning controller outputs into the next sensor inputs. HIL enables repeatable boundary, timing, and fault tests without the hazards and cost of a full physical vehicle.

The current repository is best described as **software-in-the-loop plus a gateway-HIL option**:

- mock telemetry and the torque limiter execute on the PC;
- an ESP32/MCP2515 can be real hardware in the communication path;
- there is no real-time tyre/vehicle plant and no production device under test.

A production-oriented HIL bench would add a deterministic real-time plant, calibrated I/O, electrical fault insertion, synchronized measurement, bus rest simulation, automated verdicts, and traceability from safety requirements to test evidence.

## 4. Simulator telemetry

### 4.1 Assetto Corsa / ACC family

Community-maintained references to the Assetto Corsa shared-memory structures expose high-rate physics data including ground speed, `wheelSlip`, and `wheelAngularSpeed[4]`, ordered FL/FR/RL/RR. Assetto Corsa EVO references indicate a physics mapping updated around each physics step, typically near 333 Hz. Layouts and names differ across AC, ACC, and ACEVO versions.

Integration consequences:

1. Pin the exact simulator and shared-memory schema version.
2. Validate structure size, packing, character encoding, and wheel order at startup.
3. Convert `speedKmh` to m/s and wheel angular speed (rad/s) to tread speed using a calibrated effective rolling radius.
4. Downsample deterministically to the control rate; do not process an uncontrolled burst at render rate.
5. Treat simulator-provided slip as a diagnostic comparison, not automatically as the controller input.

### 4.2 CARLA

CARLA's documented actor API exposes vehicle linear and angular velocity, physics enablement, and control functions; its stable public API is strongest in Python and C++. Direct per-wheel rotational speed is not a consistently exposed, version-independent Python property. A robust adapter should therefore use one of:

- a version-pinned CARLA/Unreal extension that publishes wheel angular velocities;
- a vehicle-dynamics co-simulation that owns wheel states;
- an explicitly labelled approximation derived from ground velocity and effective wheel radius.

The adapter then publishes the repository's canonical JSON schema. Approximation must never be presented as measured wheel speed in a validation report.

## 5. Torque-limiter control strategy

### 5.1 Signal definition

For positive drive traction on a rear-driven vehicle:

```text
lambda_i = (v_wheel_i - v_ref) / max(|v_ref|, v_floor)
```

where `v_wheel_i = omega_i * R_eff`. The demonstrator uses ground speed as `v_ref` and selects the larger RL/RR ratio. This is intentionally simple. A real estimator may fuse non-driven wheel speeds, IMU, GNSS, vehicle kinematics, tyre radius, steering angle, yaw rate, and road grade.

At very low speed, the ratio becomes ill-conditioned; the limiter is therefore inhibited below 3 m/s. Braking slip has different sign conventions and control objectives and is out of scope.

### 5.2 Stability and determinism mechanisms

The implementation combines:

- plausibility and finite-number checks;
- 250 ms freshness and future-skew checks;
- duplicate sequence detection;
- first-order low-pass filtering;
- entry debounce;
- separate lower exit threshold (hysteresis);
- release debounce;
- bounded torque-reduction gain;
- asymmetric reduction/restoration rate limits;
- a fault latch requiring consecutive valid recovery samples.

The command is a **torque ceiling**, not direct actuator current or inverter PWM. In a real arbitration chain, final torque would also be constrained by driver demand, battery limits, thermal limits, motor speed, stability control, diagnostics, and safety monitors.

### 5.3 Fault response caveat

This sample commands a 0% torque ceiling when input is invalid. That is convenient for demonstrating fail-safe behavior, but sudden zero torque can itself create a hazard. The correct production response—hold-last-safe, controlled ramp-down, degraded fixed ceiling, driver warning, or disable—must come from a hazard analysis and system safety concept.

## 6. Industrial standards alignment

| Topic | Relevant reference | Repository treatment |
|---|---|---|
| CAN data link/coding | ISO 11898-1; Bosch CAN 2.0 | Explicit classic frame size, IDs, byte order, CRC, counters |
| CAN physical layer | ISO 11898-2 | Documented transceiver/termination boundary; no conformance claim |
| Functional safety lifecycle | ISO 26262 series | Safety boundary, validation, fault tests, traceability; no ASIL or compliance claim |
| Cybersecurity lifecycle | ISO/SAE 21434 | Bench isolation, localhost default, versioned/CRC envelope; no authentication |
| Process capability | Automotive SPICE concepts | Requirements/test traceability and separated architecture |
| HIL verification | SAE 2012-01-0035; NI HIL guidance | Repeatable scenarios, faults, timing metrics proposed |
| Coding quality | .NET analyzers, nullable reference types, deterministic build | Central config, no implicit unsafe code, warnings treated as errors |

Compliance requires organizational processes, work products, independence, configuration management, tool qualification where applicable, reviews, and evidence far beyond source code.

## 7. Key conclusions

1. The technically correct hardware description is **ESP32 + MCP2515 CAN controller + external transceiver**.
2. Simulator data must be normalized into SI units and versioned at the boundary.
3. Wheel slip is an estimated control signal, not simply a raw game field.
4. Hysteresis, debounce, freshness, plausibility, counters, and bounded output are minimum robustness mechanisms.
5. The mock console is useful for algorithm and protocol learning; it is not a real-time or safety-certified controller.
6. F1 and Tesla references provide architectural context only; proprietary algorithms and CAN databases remain out of scope.

## 8. Sources consulted

- Bosch, *CAN Specification Version 2.0* — https://www.canlab.cz/sites/default/files/pages/download/Can2spec.pdf
- ISO, *ISO 11898-1:2024* — https://www.iso.org/standard/86384.html
- Microchip, *MCP2515 Family Data Sheet* — https://www.microchip.com/content/dam/mchp/documents/APID/ProductDocuments/DataSheets/MCP2515-Family-Data-Sheet-DS20001801K.pdf
- Espressif, *ESP-IDF TWAI Programming Guide* — https://docs.espressif.com/projects/esp-idf/en/latest/api-reference/peripherals/twai.html
- FIA, *2026 F1 Regulations, Section C Technical, Issue 20* — https://www.fia.com/system/files/documents/fia_2026_f1_regulations_-_section_c_technical_-_iss_20_-_2026-08-05.pdf
- Tesla, *Model 3 Electrical Reference: CAN Port* — https://service.tesla.com/docs/Model3/ElectricalReference/prog-233/interactive/pdf/diagnostics_print.pdf
- SAE, *Hardware-in-the-Loop Testing in the Context of ISO 26262* — https://doi.org/10.4271/2012-01-0035
- NI, *Hardware-in-the-Loop Testing* — https://www.ni.com/en/solutions/hardware-in-the-loop-testing.html
- ISO, *ISO 26262 road vehicles functional safety* — https://www.iso.org/publication/PUB200262.html
- ISO, *ISO/SAE 21434:2021* — https://www.iso.org/standard/70918.html
- CARLA, *Python API 0.9.15* — https://carla.readthedocs.io/en/0.9.15/python_api/
- CARLA, *Sensors and data* — https://carla.readthedocs.io/en/latest/core_sensors/
- Assetto Corsa shared-memory field reference (community implementation) — https://docs.rs/acc_shared_memory_rs/latest/acc_shared_memory_rs/maps/physics_map/struct.PhysicsMap.html
- Assetto Corsa EVO shared-memory notes (community mirror referencing the Kunos guide) — https://github.com/albertowd/live-telemetry-evo/blob/develop/docs/SHARED_MEMORY.md
