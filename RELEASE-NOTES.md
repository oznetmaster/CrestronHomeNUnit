# Crestron Home NUnit v3.2.0

The Mac UI testing library adds a reusable full colour-state restoration helper. Tests can independently verify the complete original state, including remembered brightness, colour mode and power. For reviewed HSV lights requiring exact zero saturation, an opt-in recovery sets physical zero, confirms it, and uses a distinct nonzero Home brightness command if feedback remains stale. Device-specific state readers, setters, calibration and UI checks remain in the fixture. Recovery failures preserve the independent full restoration attempt and evidence.

The Mac UI testing guide documents how to use the helper for HSV lights and complete restoration for other colour models. This additive API is compatible with existing Mac fixtures and the established TestAdapter workflow.

## Updating

Update the CrestronHomeNUnit.TestAdapter package to 3.2.0 to use the new helper. Existing fixtures require no configuration migration. See [Mac UI testing](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/MacUiTesting.md).

Copyright (c) 2026 Neil Colvin. Licensed under the MIT License. See LICENSE.
