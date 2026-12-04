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

## Not completed in the packaging environment

The container did not contain a .NET SDK, and external SDK/package downloads were denied by the environment. Therefore `dotnet build` and the C# executable tests were **not executed here**. This is an explicit verification gap, not a successful build claim.

Run `scripts/verify.sh` on a machine with .NET SDK 8.x. It restores, builds with warnings as errors, runs all dependency-free C# tests, executes the full mock scenario, and checks that both limiting and fault paths appear.

The ESP32 sketch also requires target-board compilation with the selected ESP32 core and MCP2515 library, followed by the gateway HIL tests in `HIL_TEST_PLAN.md`.
