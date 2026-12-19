# BioDefenders-3D: notes for Claude Code

Read `docs/design.md` at the start of every session, before writing code. Its section 0 holds the mandatory rules (biology must be accurate, no reading tutorial, Open items need the team's answer, new biology goes in `docs/biology_to_check.md`).

## Layout
- `game/`: the Unity project. **Unity 6.6 (6000.6.12f1)**, URP, C#. Open this folder in Unity Hub.
- `game/Assets/Game/`: the game. How the parts fit: `docs/contracts.md`. Test map: menu **Pathogen Commander → Core → Create core test scene**.
- `game/Assets/EngineTest/`: the engine test (passed; see `docs/engine-test.md`). Keep it until the real game has its own benchmark, but don't build the game on top of it.
- `docs/`: design document, `contracts.md` (code contracts), `biology_to_check.md` (every fact the game uses, for the teacher).

## Working with Unity
- Write C# scripts, ScriptableObjects and editor scripts. Scene layout is done in the Unity editor by the team.
- Never edit the same scene as someone else at the same time.
- Numbers (health, damage, timings) go in ScriptableObjects, not in code.
- Always commit `.meta` files together with their assets.
- Unity must be closed before running it in batch mode (`-batchmode -quit -projectPath game ...`).
- The web build is made with the editor menu **Pathogen Commander → 2/3** or `-executeMethod PathogenCommander.EngineTest.Editor.EngineTestSetup.BuildWeb`; output goes to `game/Builds/Web` (not committed).
