# Simulator adapters

The core application intentionally avoids direct simulator SDK dependencies. An adapter must normalize its source into the JSON schema in `docs/INTEGRATION.md` and send one UDP datagram per sample to port 15001.

- **Assetto Corsa / ACC / ACEVO:** implement on Windows against the exact shared-memory SDK/version. Convert km/h and rad/s into m/s and verify wheel ordering.
- **CARLA:** implement in Python/C++ against a pinned CARLA release. Use synchronous mode and an extension/co-simulation that exposes independent wheel angular velocities.

`send_sample.py` is a transport smoke-test, not a real simulator reader.
