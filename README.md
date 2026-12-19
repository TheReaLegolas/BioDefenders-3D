# BioDefenders-3D

*Pathogen Commander* (working title): a 3D, first-person action-strategy game where you command a pathogen army inside a patient's body, or defend it as the immune system. It is a TÜBİTAK 2204-A project. The game teaches microorganisms, transmission routes and the immune system, and an experiment measures what students learn from it.

Built with **Unity 6.6 (6000.6.12f1)** (C#, URP) as a web build that runs in the browser.

## What's here

| Folder | What it is |
|---|---|
| [`docs/design.md`](docs/design.md) | The game design document (v4). Read it first. |
| [`game/`](game/) | The Unity project. Open this folder in Unity Hub (**Add → Add project from disk**). |
| [`docs/engine-test.md`](docs/engine-test.md) | The engine test (in `game/Assets/EngineTest`), which checked that a first-person web build with hundreds of units runs smoothly. It passed. |

The earlier 2D prototype (Godot) is at https://therealegolas.github.io/BioDefenders/.

## Getting started (Kaan / Çağan)

1. Install **Unity Hub** and Unity **6000.6.12f1** with **Web Build Support**.
2. Clone this repo with GitHub Desktop into **`~/Developer/BioDefenders-3D`**.
   Don't put it in `Documents` or `Desktop` if iCloud syncs them: iCloud offloads files and breaks git and Unity.
3. In Unity Hub: **Add → Add project from disk** → choose the `game` folder.
   The first open takes a few minutes while Unity rebuilds its `Library` folder.

## Rules of thumb

- Never edit the same scene as your teammate at the same time; split work into prefabs instead.
- Quit Unity before pulling changes that touch scenes or project settings.
- Check that `Library/`, `Temp/`, `Logs/` or `Builds/` never show up in GitHub Desktop's changes. The `.gitignore` should keep them out.
