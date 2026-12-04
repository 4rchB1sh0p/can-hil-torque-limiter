# Simulator and ESP32 integration guide

## 1. Canonical telemetry contract

Simulator adapters publish UTF-8 JSON datagrams to the C# application's UDP port (default `127.0.0.1:15001`):

```json
{
  "sequence": 1234,
  "timestampUnixMs": 1796281200123,
  "vehicleSpeedMps": 21.75,
  "wheelSpeedMps": {
    "frontLeft": 21.70,
    "frontRight": 21.81,
    "rearLeft": 24.96,
    "rearRight": 24.71
  },
  "throttle": 0.68,
  "source": "assetto-acc-1.10"
}
```

Rules:

- use SI units at the boundary;
- order wheels FL, FR, RL, RR;
- timestamp as close as possible to simulator acquisition;
- increment a 32-bit sequence per published sample;
- normalize throttle to 0…1;
- include a source/version string useful for configuration evidence;
- send one complete sample per datagram.

## 2. Assetto Corsa / ACC adapter

A version-pinned Windows adapter should:

1. Open the existing physics shared-memory mapping without creating it.
2. Verify the expected structure size/version and active-session status.
3. Read a coherent snapshot; use any available packet identifier to detect torn or repeated samples.
4. Map `speedKmh / 3.6` to `vehicleSpeedMps`.
5. Map each `wheelAngularSpeed` value from rad/s to m/s using `omega * effectiveRollingRadius`.
6. Publish at a configured fixed rate (for example 100 Hz), not at an uncontrolled loop rate.
7. Monitor shared-memory update age and stop publishing stale values.

Rolling radius is load-, tyre-, pressure-, and speed-dependent. A single nominal value is acceptable only for a labelled simulation approximation. If the chosen simulator version directly exposes wheel linear speed, document its units and prefer that field.

## 3. CARLA adapter

A Python or C++ CARLA client should use synchronous mode when deterministic HIL timing is required:

1. Wait for a world tick with a fixed simulation delta.
2. Read vehicle linear velocity and calculate magnitude in m/s.
3. Obtain per-wheel angular velocity from a version-pinned Unreal/CARLA extension or co-simulation.
4. Convert each wheel state to tread speed with the configured effective radius.
5. Publish the canonical datagram with the simulation timestamp translated to an agreed epoch or with a host acquisition timestamp.

If per-wheel rotation is approximated as `vehicleSpeed / radius`, all four wheels will normally produce near-zero slip and cannot validate a traction limiter. For meaningful tests, use a dynamics model or extension that independently models driven-wheel angular speed.

## 4. Running the C# HIL host

Receive simulator telemetry and print CAN frames:

```bash
dotnet run --project src/HilTorqueLimiter.Console -- \
  --source udp --listen-address 127.0.0.1 --listen-port 15001
```

Add ESP32 forwarding:

```bash
dotnet run --project src/HilTorqueLimiter.Console -- \
  --source udp --listen-address 127.0.0.1 --listen-port 15001 \
  --gateway 192.168.10.50:15000
```

The host still prints frames, so the operator can compare the textual decision and encoded output.

## 5. ESP32 + MCP2515 bench

Minimum chain:

- ESP32 with isolated bench Wi-Fi or Ethernet;
- MCP2515 controller using a verified oscillator and 3.3 V-safe SPI interface;
- 3.3 V-compatible high-speed CAN transceiver (or safe level conversion);
- two 120-ohm terminations at physical bus ends;
- short twisted pair and a second CAN node/analyzer;
- current-limited bench supply and accessible power disconnect.

Reference sketch configuration points:

- copy `secrets.example.h` to ignored `secrets.h`;
- set CS/INT pins to the actual board;
- set `MCP_8MHZ` or `MCP_16MHZ` to the measured crystal;
- set `CAN_500KBPS` to the network plan;
- begin in loopback/listen-only during commissioning where the library supports it;
- verify frame bytes on an analyzer before normal mode.

## 6. Commissioning sequence

1. **Offline:** run test executable and mock textual simulation.
2. **Gateway loopback:** send UDP envelopes to the ESP32 with MCP2515 in loopback.
3. **Passive bus:** enter listen-only and confirm bitrate/error state.
4. **Isolated two-node bench:** transmit to a CAN analyzer; verify IDs, DLC, scaling, counter, and CRC.
5. **Fault tests:** unplug network, corrupt CRC, inject stale telemetry, remove termination, and force bus-off; verify bounded behavior and recovery.
6. **Timing:** measure acquisition-to-CAN latency and jitter with synchronized timestamps/logic analyzer.

Do not progress to any actuator or vehicle network; this repository has no production safety concept.
