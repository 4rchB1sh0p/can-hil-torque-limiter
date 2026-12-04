# ESP32/MCP2515 reference gateway

This illustrative Arduino sketch receives the fixed 20-byte `HIL1` UDP envelope, checks magic/version/flags/DLC/ID/CRC, and requests a standard Classical CAN transmission through `MCP_CAN`.

## Before compiling

1. Install an ESP32 Arduino core and a compatible `MCP_CAN` library.
2. Copy `secrets.example.h` to `secrets.h`; never commit real credentials.
3. Set CS/INT pins to the board wiring.
4. Match `MCP_8MHZ`/`MCP_16MHZ` to the physical module crystal.
5. Match `CAN_500KBPS` to the isolated bench.
6. Verify that all SPI and transceiver logic levels are safe for ESP32 3.3 V I/O.

## Safety and production gaps

The sketch has no command timeout output, watchdog integration, authentication, replay prevention, persistent diagnostics, secure provisioning, OTA policy, or functional-safety architecture. Wi-Fi and UDP are appropriate only for an isolated learning bench. A production HIL interface would normally use deterministic wired networking or a dedicated CAN interface and independently monitor deadlines/error state.
