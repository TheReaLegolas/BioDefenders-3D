# Step 6, route 2: dirty hands (norovirus)

**Status: grey box built on the `defense` branch (not tested in Unity yet).** Menu **Pathogen Commander → Norovirus → Create norovirus scene** makes `Assets/Game/Scenes/Noro.unity`. It is **not in the web build**: the start screen has no route picker yet, and design 19 says each route is playtested before the next.

Like steps 3.5 and 4, it uses **my picks** for the choices at the end until you tick them. Each one is a number or a switch in the norovirus assets (`Data/... (norovirus).asset`, `Gut settings.asset`) or a few lines in `FluRouteSetup.Noro.cs`.

From design 10: *"Dirty hands · Norovirus · Time your way through hand washing and vomiting · Hand, then the winding gut · Hand washing."*

---

## Part 1: the map (9 areas in 3 acts, going down)

| Act | Area | Kind | What's there |
|---|---|---|---|
| 1. The hand | Door handle | Get through | The match starts on a dirty toilet door handle. Get viruses to where Ali grabs it. |
| | Palm | Get through | Palm creases. **Hand washing** starts here. A fold by the thumb and a gap between the fingers are safe spots. |
| | Fingertips | Get through | Three fingers, each ending under a **nail** (the safest spot). The goal is under the middle nail: Ali picks up his sandwich. |
| 2. Going down | Mouth | Get through | Teeth, the tongue and saliva that carries you back. The goal is where Ali swallows. |
| | Food pipe | Get through | A slope down. **Peristalsis** pushes you down in waves (it helps). |
| | Stomach | Get through | **Acid pools** (they don't hurt norovirus), a **churning** push that swaps side, and the **exit valve** (pyloric sphincter), which opens every 12 s. |
| 3. The small intestine | Duodenum | Infect cells | **Villi** and the first body cells. Waves, fever and vomiting start here. The bile duct opening is on the wall. |
| | Jejunum | Infect cells | Villi, cells and peristalsis. |
| | Ileum | Infect cells | A **Peyer's patch** with resident macrophages. The last area. |

The body map in the corner has a new drawing (`BodyMapStyle.Gut`): Ali's hand up by his mouth, the food pipe, the stomach and the coiled gut.

## Part 2: the mechanics and what each one teaches

| Mechanic | What happens | Teaches (design 12.1) |
|---|---|---|
| **18 viruses to start** | You start with 18 viruses, and nothing copies you until the small intestine. Areas you only cross never ask for more viruses than you have left. Reinforcements only come from areas with infected cells. | A tiny dose is enough (fact 121). Viruses only multiply in host cells (goal 1). |
| **Hand washing** | Every 35-50 s the tap runs (4 s warning), then the water sweeps over the hand. A quick rinse washes off half the viruses it passes, but not those in safe spots. The commander is sent back to the door handle unless hiding. | Washing works, and where people miss (facts 123-124; goal 2). |
| **Start screen box: "Ali washes his hands properly"** | A longer wash with soap that takes 95%. Only under the nails is safe. Logged in the `vaccinated` column. | Prevention makes the infection harder (goal 2). |
| **Stomach acid** | Pools that hurt units that don't survive acid (damage type Acid). Norovirus takes none, and the radio says why. | First lines of defence, and why this microbe gets through (fact 125; goal 3). |
| **Churning and the exit valve** | The stomach pushes you from side to side; the valve opens for 4.5 s every 12 s. | How the stomach empties (fact 137). |
| **Peristalsis** | Push zones in pulses, one way, in the food pipe and the gut. | Fact 136. |
| **Waves start in the gut** | `wavesFromRegion = 6`: no immune cells on the hand, in the mouth or the stomach. Day 1 starts when you reach the duodenum. Gut waves: macrophages, neutrophils, then killer T cells, IgA antibodies and plasma cells. | Innate, then adaptive (goal 4; fact 128). |
| **Vomiting** | From act 3, every 55-85 s: a 3 s warning, then 70% of your viruses in the stomach and food pipe are thrown out, and so are you. | A real symptom, and how it spreads (facts 127, 129). |
| **Diarrhea** | The flu cough, renamed: it flushes out part of your army in the gut. | Facts 129, 140. |
| **Low fever** | 37.9 °C, rising to about 38.6 °C. | Fact 127. |
| **Antibiotics (day 4)** | Nothing happens. The text now uses the route's microbe ("Norovirus is a virus"). | Goal 5. |

## Part 3: your viruses and your guns

- **Norovirus** (teal) and **New norovirus variant** (yellow, from a mutation). Antibiotics and acid don't hurt either of them.
- **Guns:** a copy of the flu guns with norovirus names:
  - Shells;
  - Vesicle cluster;
  - Hard shell;
  - Empty shells.
- **Specials:** the names change through the new `WeaponSettings` name fields:
  - P-domain hook (E);
  - Burst release;
  - Shell slam;
  - Alarm blocker;
  - Mucus slip (no biology claim).

## Part 4: mutations (`Data/Mutations (norovirus)`)

**Viruses:**
- New variant (unlocks the variant form);
- Fast copying;
- Bile boost (+2 viruses per cell). It needs Fast copying, and you can't have both Bile boost and Quiet alarm;
- Sugar grip (the first new virus comes out sooner);
- Quiet alarm (weaker interferon).

**Armour:**
- Tough shell;
- Changing tip.

The doctor's report has a real-world line for each one (facts 131-134).

## Part 5: what changed for every route (flu is unchanged)

- **Route words** in `GameConfig`: the route's text is no longer hard-coded:
  - the microbe's name;
  - the start line, the prevention box and its line;
  - a radio intro;
  - the throw-out event's line and encyclopedia card (cough / diarrhea);
  - the doctor's report endings;
  - the body map drawing.

  The flu config gets flu's old text as defaults.
- **Encyclopedia:** each body event has a route tag. Norovirus has 7 new cards (hand washing, stomach acid, pyloric sphincter, peristalsis, villi, vomiting, diarrhea), and the cough card shows only on the flu route.
- **CSV:** `hand_washes`, `washed_off` and `vomits` at the end of each row.
- **Achievements:** "Shot through" is only for the flu shot.

## Choices for the team (tick one each; ✱ = what's built now)

1. **Starting dose:** ✱ 18 viruses with no copying before the gut · 30 viruses (easier) · 18, but the mouth has a few cells to infect (not accurate: norovirus doesn't infect the mouth).
2. **The prevention box:** ✱ "Ali washes his hands properly" (harder) · no box on this route.
3. **When the wash catches you:** ✱ back to the door handle · stunned where you are · only your viruses are washed off.
4. **A boss for the ileum:** ✱ none yet · a giant macrophage in the Peyer's patch (like the air-sac boss).
5. **Hand gel:** ✱ not in the game, only in the texts · add a gel event that removes fewer viruses than soap (teaches fact 124 by playing).
6. **Defense mode on this route:** ✱ not yet (after the attack route is playtested) · build it next.
7. **The route picker and the web build:** ✱ after the first norovirus playtest · now, so Çağan can try it.
8. **Gun and special names (part 3):** ✱ as listed · your own names.

## Test checklist (in Unity)

1. Run **Pathogen Commander → Flu → Create flu route scene** once (it makes the shared units), then **Norovirus → Create norovirus scene**. Press Play.
2. **Self-test:** with the norovirus scene open, run **Self-test → Attack mode**. It checks:
   - hand washing and the safe spots are there;
   - vomiting and the exit valve are there;
   - body cells are only in the gut;
   - you start with 18 viruses.
3. **Play it:**
   - Wait on the palm for the tap: does the water sweep, and do viruses under the thumb fold survive?
   - Walk into an acid pool: nothing should happen to you.
   - Watch the exit valve open.
   - Reach the duodenum: does day 1 start, and do the villi card and the fever come?
4. **Prevention box on:** a longer wash. Only viruses under the nails should survive.
5. **Look out for:**
   - Can the commander fit under the nails and the thumb fold?
   - Is 8 viruses at each goal too many after a wash?
   - Is the food-pipe slope too steep?

## Not built yet

- real art for the hand and the gut;
- the route picker;
- defense mode;
- norovirus achievements (for example "Clean hands: win with the prevention box on");
- its own sounds (tap, gurgle, vomit);
- a boss.
