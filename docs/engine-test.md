# Pathogen Commander: Unity engine test

A small throwaway test (design doc v4, section 19, step 0). It answers one question before
we build the real game: **does a first-person Unity Web build with hundreds of units run
smoothly on an M4 MacBook Air in Safari and Chrome, and is it small enough to load fast?**

**Result: passed.** See the status table in [`design.md`](design.md) (section 23).

The test lives in the Unity project at `game/Assets/EngineTest`.

What's in it:
- A bending **airway tube** you walk around inside, with a **mucus stretch** where the cilia push you back toward the start.
- **First-person commander:** WASD, mouse look, sprint, jump.
- **30 viruses** that follow you. **Left click fires one** at the crosshair. It lands, walks to the nearest healthy cell and infects it. The cell turns purple, swells and releases new viruses (a factory).
- **Hold right click** to call viruses in front of you back. **G** tells the army to hold a spot or follow you.
- **6 macrophages** that wander, chase viruses and swallow them. They pause during the benchmark so the unit counts stay exact.
- A **performance panel** with FPS, unit counts, graphics API, load time and a **benchmark (B)** that adds units in steps up to 1000.

Everything is built by code when the scene starts. The scene holds only one object.

---

## Run it

1. Open `game` in Unity Hub (Unity **6000.6.12f1**).
2. Open `Assets/EngineTest/EngineTest.unity` and press **Play** ▶. Click the Game view to take control of the mouse.

If the scene is ever missing, **Pathogen Commander → Engine test (old) → Create engine test scene** makes it again.

## Build it for the browser

(This is the engine test only. The real game has its own menu: **Pathogen Commander → Web build**, see `CLAUDE.md`.)

- **Pathogen Commander → Engine test (old) → Build engine test and open in browser**: builds and opens it on your Mac right away (Unity runs a small local server).
- **Pathogen Commander → Engine test (old) → Build engine test for the web**: builds into `game/Builds/Web` and shows the folder.
  A `build_size.txt` file inside lists the total download size.

The build settings are set for you: Brotli compression **plus "Decompression Fallback"**, which GitHub Pages needs.

## Put it online (so any computer can open it)

GitHub Pages on a private repo needs a paid plan, so use a separate small **public** repo that holds only the build:

1. Make a new public GitHub repository, e.g. `pathogen-commander-test`.
2. Upload **the contents** of `game/Builds/Web` (`index.html`, `Build/`, `TemplateData/`) to it with GitHub Desktop.
3. On GitHub: **Settings → Pages → Deploy from a branch → main / (root)**.
4. After a minute it's live at `https://<your-username>.github.io/pathogen-commander-test/`.

---

## What to test and write down

On an **M4 MacBook Air**, in **Safari** and in **Chrome**, using the online version:

| Check | How | Pass if |
|---|---|---|
| Load time | "Page opened → first frame" line in the panel (first visit, then a reload) | First visit under ~15 s on school Wi-Fi |
| Download size | `build_size.txt` | Under 100 MB (this test should be much smaller) |
| Smoothness | Walk around, fire, recall, look at the FPS | Feels smooth; FPS near 60 |
| Army limit | Press **B**, wait, screenshot the list | **300+ viruses** at 50+ fps |
| Mouse | Look around, press Esc, click back in | Mouse lock works in both browsers |
| Navigation | Fire viruses at cells, recall them | Units walk on the floor, reach cells, follow you |

Browsers cap the frame rate at the screen's refresh rate (usually 60), so 60 is the top score.
Keep the tab in front while it loads: a background tab loads much more slowly and gives a wrong load time.

## Notes

- This is a test, not the game. The colours, shapes and numbers are placeholders.
- Biology in this test: viruses only multiply inside host cells; macrophages swallow any virus
  (innate immunity); cilia move mucus back out of the airway. These are the same rules as in the design doc.
