#!/usr/bin/env python3
"""Send one canonical telemetry sample for UDP integration smoke testing."""

import json
import socket
import time

sample = {
    "sequence": 1,
    "timestampUnixMs": int(time.time() * 1000),
    "vehicleSpeedMps": 20.0,
    "wheelSpeedMps": {
        "frontLeft": 20.0,
        "frontRight": 20.0,
        "rearLeft": 24.0,
        "rearRight": 23.8,
    },
    "throttle": 0.70,
    "source": "adapter-smoke-test-v1",
}

payload = json.dumps(sample, separators=(",", ":")).encode("utf-8")
with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sender:
    sender.sendto(payload, ("127.0.0.1", 15001))
print(payload.decode("utf-8"))
