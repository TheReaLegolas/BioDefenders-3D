# Living airway: map and graphics upgrade (design)

Approved by Kaan in chat ("Build it"), December 2026. Applies to the `Flu v2` scene only; the old `Flu` scene stays as it is.

**Why:** the map is flat-coloured boxes. It should look and feel like the inside of a body, so classmates enjoy it and remember the anatomy.

**Goals**
- Curved, bumpy tissue instead of boxes; it looks wet and swells a little as Ali breathes.
- One look per act. Nose: warm pink, daylight from the nostril, hairs, green mucus. Throat and windpipe: deep red, pale cartilage rings, waving cilia. Lungs: darker purple, glowing see-through air sacs, capillaries.
- Gentle bends, changing widths, side pockets, one landmark per area.
- Characters you can tell apart by shape (viruses with spikes, body cells with a nucleus).
- 60 fps target on the M4 MacBook Airs. Low graphics turns the expensive parts off.

**Not goals:** new rules, new routes, downloaded models. **Must not happen:** walls you walk through, or invisible walls.

**Approaches considered**
1. *Visual skin over hidden boxes* (what was pitched): safe, but visible and solid walls differ, and bends are impossible.
2. **Tissue is the level** (chosen while building): the generated mesh is what you see, what you bump into and what the NavMesh is built from.
3. Hand-made Blender models: best look, but nobody on the team has time to model 320 m of airway.

**Three rounds, each looked at in Unity:** 1) tissue, light, the nose; 2) the throat, windpipe and lungs; 3) characters.
