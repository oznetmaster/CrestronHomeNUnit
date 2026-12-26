# Crestron Home NUnit v3.0.1

Mac UI navigation now uses the Appium Mac2 `macos: click` command with the center of a uniquely matched visible control. This avoids the XCTest display-resolution failure observed when clicking by element ID on macOS 27.3.1. The helper checks foreground state and control bounds, retains the exact hierarchy and input intent, and never replays an uncertain click. Existing Mac fixture APIs and the processor test protocol remain compatible.

The shared room-navigation sample passed on two Apple Silicon Macs running macOS 27.3.1, Xcode 27.3 and Crestron Home 4.12.11. Both runs inspected a room, restored Home and closed the owned automation session and processor reservation. The 58 offline Mac tests passed on each Mac and on Windows. This is infrastructure validation for the navigation helper.

The desktop single-file publishing regression now invokes `dotnet publish` from the repository directory so `global.json` selects the correct SDK on workstations and CI images with multiple .NET SDKs installed. All 412 workstation workflow regression tests passed.

The build also adopts the pinned common Cake, coverage, NuGet package verification and merge-input tooling. Shared merge metadata handling resolves enum attribute constructors against the actual merge input set. Release validation reuse remains explicit and evidence-bound.

## Updating

Update the Crestron Home NUnit tooling using the normal package distribution. The Mac workflow uses the existing Appium Mac2 and unlocked-console prerequisites described in the [Mac UI test guide](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/MacUiTesting.md). There are no new fixture settings or configuration migrations.

Copyright (c) 2026 Neil Colvin. Licensed under the MIT License. See LICENSE.
