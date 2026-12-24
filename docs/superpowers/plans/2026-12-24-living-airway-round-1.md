# Living airway, round 1: tissue, light and the nose

**Spec:** `docs/superpowers/specs/2026-12-24-living-airway-design.md`

**Constraints:** look numbers in ScriptableObjects; every new asset has a `.meta`; one class per file; new biology in `docs/biology_to_check.md`.

**Review focus**
- The shader fails to compile on some machine: the scene builder falls back to URP Lit, never pink.
- A unit or the commander gets outside the tissue: solid walls = visible walls, plus a safety floor below.
- Gates leave a gap at the side of a curved passage: gates are wider than the passage.
- A cell, spawn or rally point ends up inside a wall after the bend: checked by a geometry test.
- Low graphics: the detail samples are skipped.

**Tasks**
- [x] `Editor/TissueMesh.cs`: pure geometry (tube, slab, roll, strip, hair) + tileable detail map. Check: walls face inward, no holes, points inside.
- [x] `Shaders/Tissue.shader`: wet tissue. Check: compiles against the URP 6000.6 library.
- [x] `Data/LookSettings.cs`, `World/AirwayMood.cs`: colours per act, breathing swell, Low switch.
- [x] `Editor/FluRouteSetup.Look.cs` + act 1 in `FluRouteSetup.V2.cs`: the nose. Check: compiles; picture from inside looks right.
- [x] Biology facts, contract 19, roadmap note.
- [ ] In Unity: create the flu v2 scene, walk the nose, check units' paths, frame rate at Medium.
