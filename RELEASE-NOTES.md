# Crestron Home NUnit v3.1.0

The Mac UI testing library adds calibrated slider position control for any driver fixture with a reviewed slider layout. A fixture can specify the increasing direction and inner track endpoints, and scope an anonymous control to an exact named accessibility row. Slider clicks share the existing ownership, foreground, fresh hierarchy and single-input evidence checks.

The new level-control helper verifies a requested normalized level using independent feedback and restores the complete initial fixture-defined state. The fixture supplies the appropriate tolerance for the requested change, its own state decoder and an explicit restoration callback. Full value equality is required for restoration.

The Mac UI testing guide describes calibration, scoped selectors, independent readback and restoration. Existing binary controls and navigation remain compatible.

## Updating

Update the CrestronHomeNUnit.TestAdapter package to 3.1.0. Existing fixtures require no configuration migration. See the [Mac UI test guide](https://github.com/oznetmaster/CrestronHomeNUnit/blob/main/docs/MacUiTesting.md).

Copyright (c) 2026 Neil Colvin. Licensed under the MIT License. See LICENSE.
