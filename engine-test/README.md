# Pathogen Commander: Unity engine test

A small throwaway test (design doc v4, section 19, step 0). It answers one question before
we build the real game: **does a first-person Unity Web build with hundreds of units run
smoothly on an M4 MacBook Air in Safari and Chrome, and is it small enough to load fast?**

What's in it:
- A bending **airway tube** you walk around inside, with a **mucus stretch** where the cilia push you back toward the start.
- **First-person commander:** WASD, mouse look, sprint, jump.
- **30 viruses** that follow you. **Left click fires one** at the crosshair. It lands, walks to the nearest healthy cell and infects it. The cell turns purple, swells and releases new viruses (a factory).
- **Hold right click** to call viruses in front of you back. **G** tells the army to hold a spot or follow you.
- **6 macrophages** that wander, chase viruses and swallow them.
- A **performance panel** with FPS, unit counts, graphics API, load time and a **benchmark (B)** that adds units in steps up to 1000.

Everything is built by code when the scene starts. The scene holds only one object.

---

## Set it up (once, on your Mac)

1. Install **Unity Hub**, then a **Unity 6 LTS** version. While installing, tick **"Web Build Support"**.
   Both of you should use exactly the same version.
2. In Unity Hub: **New project**, choose the **"Universal 3D"** template (URP), and name it `PathogenCommander-EngineTest`.
3. Copy the `engine-test/Assets/EngineTest` folder from this repo into the new project's `Assets` folder.
4. Back in Unity, wait for it to finish compiling, then use the top menu:
   **Pathogen Commander → 1. Create engine test scene**
5. Press **Play** ▶. Click the Game view to take control of the mouse.

## Build it for the browser

- **Pathogen Commander → 3. Build web version and open in browser**: builds and opens it on your Mac right away (Unity runs a small local server).
- **Pathogen Commander → 2. Build web version (for hosting)**: builds into `Builds/Web` and shows the folder.
  A `build_size.txt` file inside lists the total download size.

The build settings are set for you: Brotli compression **plus "Decompression Fallback"**, which GitHub Pages needs.

## Put it online (so any computer can open it)

1. Make a new GitHub repository, e.g. `pathogen-commander-test`.
2. Upload **the contents** of `Builds/Web` (`index.html`, `Build/`, `TemplateData/`) to it with GitHub Desktop.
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

**If it passes:** we go with Unity, and the real benchmark number sets the army limit.
**If it doesn't:** we know before building anything big, and can tune it or try another engine.

## Notes

- This is a test, not the game. The colours, shapes and numbers are placeholders.
- The scripts were compile-checked against Unity's libraries, but not run inside Unity yet.
  If Unity shows an error in the Console, send it to Claude.
- Biology in this test: viruses only multiply inside host cells; macrophages swallow any virus
  (innate immunity); cilia move mucus back out of the airway. These are the same rules as in the design doc.
