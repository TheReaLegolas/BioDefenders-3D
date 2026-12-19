# BioDefenders-3D

*Pathogen Commander* (working title): a 3D, first-person action-strategy game where you command a pathogen army inside a patient's body, or defend it as the immune system. It is a TÜBİTAK 2204-A project. The game teaches microorganisms, transmission routes and the immune system, and an experiment measures what students learn from it.

Built with **Unity 6.6 (6000.6.12f1)** (C#, URP) as a web build that runs in the browser.

## What's here

| Folder | What it is |
|---|---|
| [`docs/design.md`](docs/design.md) | The game design document (v4). Read it first. |
| `game/` | The Unity project. Open this folder in Unity Hub (**Add → Add project from disk**). |
| [`engine-test/`](engine-test/) | Source of the engine test, which checks that a first-person web build with hundreds of units runs smoothly. How to run it: [`engine-test/README.md`](engine-test/README.md). |

The earlier 2D prototype (Godot) is at https://therealegolas.github.io/BioDefenders/.

## Getting started (Kaan / Çağan)

1. Install **Unity Hub** and Unity **6000.6.12f1** with **Web Build Support**.
2. Clone this repo with GitHub Desktop (default location: `~/Documents/GitHub/BioDefenders-3D`).
3. In Unity Hub: **Add → Add project from disk** → choose the `game` folder.

## Moving the Unity project in (one time)

The Unity project was first created outside the repo, at `~/BioDefenders 3D`. To bring it in:

1. Quit Unity. In GitHub Desktop, **Pull**.
2. Move the folder `~/BioDefenders 3D` into `~/Documents/GitHub/BioDefenders-3D/` and rename it to **`game`**.
3. Replace `game/Assets/EngineTest` with the newer `engine-test/Assets/EngineTest` (it has the benchmark fix), then delete the `engine-test/Assets` folder.
4. In Unity Hub, remove the old "BioDefenders 3D" entry (**⋯ → Remove project from list**) and add `game` with **Add → Add project from disk**.
5. In GitHub Desktop, check that `Library/` is **not** in the changes, then commit ("Add Unity project") and push.
