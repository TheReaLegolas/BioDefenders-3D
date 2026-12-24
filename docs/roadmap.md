# What's left: the roadmap

Written 20 December 2026, after step 2.3. It follows the development order in `design.md` section 19.

**Who does what:**
- **You** = Kaan and Çağan: testing in Unity, playtests, decisions, uploads.
- **Claude** = code, docs and texts. Claude can do these while you're away; you then bring them to the Mac and test them.

Sizes are rough: **S** = one sitting, **M** = a few sittings, **L** = a week or more.

---

## Now: finish step 2.3 and share it

| # | Task | Who | Size |
|---|---|---|---|
| 1 | Run the test checklist at the end of `plan_step_2_3.md` | You | S |
| 2 | If it works: push `main` from the Mac (it already has step 2.3), so Çağan gets it | You | S |
| 3 | Web build (**Pathogen Commander → Web build**) and upload the zip to itch.io as Restricted; send Çağan the link | You | S |
| 4 | Answer the open questions at the end of this file | You | S |

## Step 3: playtest flu with real people (design 19.3)

| # | Task | Who | Size |
|---|---|---|---|
| 5 | Playtests with classmates: time real runs, watch where they get stuck or bored, download the CSV after each one | You | M |
| 6 | Send Claude the notes and CSVs; Claude reads them and suggests fixes, including the balance changes in `balance.md` | Both | S |
| 7 | Fix what the playtests show, then test again. Repeat until it's good | Both | M |

**Claude can do these while you're away, before the playtests:**
- **Done (achievements branch): achievements and records** (design 13.5): the approved list that fits flu (Never look back, One of a kind, Shot through, Fast and furious, Caught red-handed), the fastest-time record, and an achievements page next to the encyclopedia. **M**
- **Done (defense branch): weapon unlocks through achievements** (8.6): built, switched off (`Weapon settings → Guns From Achievements`). Claude's pick for which achievement opens which gun is in design 8.6 for you to change. Not tested in Unity yet. **S**
- **Done (away-work branch): a playtest helper:** a one-page sheet for the person watching (what to note), plus a small script that summarises a folder of CSVs. **S**
- **Done (away-work branch): teacher document:** `biology_to_check.md` (99 facts) turned into a clean document for the biology teacher, grouped by topic, with a column to tick. **S**

## Step 3.5: map redesign, High on Life style (design 19.3.5)

| # | Task | Who | Size |
|---|---|---|---|
| 8 | Decide the layout together: height, side paths, breathing walls, shortcuts, grapple points for the HA hook. *Proposal: `docs/map_redesign_proposal.md`. Built with Claude's picks until you tick the choices.* | Both | S |
| 9 | Build the new airway in the setup menu (grey box first). *Done on the `defense` branch: menu **Flu → Create flu v2 scene (new map)**. Not tested in Unity yet.* | Claude | L |
| 10 | Art pass: wet tissue look, real low-poly models instead of spheres, lighting. *Round 1 of 3 built (living airway: tissue shader, light per act, the nose as curved tissue). Not tested in Unity yet. Next: throat and lungs, then characters.* | Both (models from you or free packs, Claude wires them in) | L |
| 11 | Playtest the new map | You | M |

## Step 4: flu defense mode (design 14)

| # | Task | Who | Size |
|---|---|---|---|
| 12 | Defense mode in the same airway: you command immune cells, flu viruses come in waves, energy for upgrades between waves, the healthy-cell pile, win and lose rules. *Parts 1-3 built on the `defense` branch (mode switch, your immune army, flu waves, energy and shop), using Claude's picks for the 5 choices in `docs/plan_step_4.md` until you tick them. Reviewed once; start numbers and what to tune first in `docs/balance_defense.md`. Not tested in Unity yet.* | Claude | L |
| 13 | Defense teaching: antibiotics (R) do nothing to flu, fever (F) slows pathogens but drains energy, vaccine as a pre-match option, the lymph-node carry for killer T and B cells. *Built on the `defense` branch (antibiotic is a shop item, per Claude's pick). Not tested in Unity yet.* | Claude | M |
| 14 | Unlocks after the first win; logging for defense matches | Claude | S |
| 15 | Playtest defense | You | M |

## Step 5: polish (design 19.5)

| # | Task | Who | Size |
|---|---|---|---|
| 16 | Sound: guns, hits, immune cells, cough, ambience. Free sounds or made by you; Claude wires them in. *Placeholders made in code are done (away-work); real clips replace them by name.* | Both | M |
| 17 | Effects and game feel: particles, screen effects, better animations. *First pass done (away-work): recoil, head bob, FOV, sparks, damage direction, floating points, shake slider. Step 5 pass done: screen effects (glow, red edge on hits and low health, warm fever tint, grey when down), specks in the air that drift with the breath, particle puffs on kills (`ScreenEffects`, `AirMotes`, `ParticleKit`). Animations come with the art pass.* | Claude | M |
| 18 | Performance check of the full game on the M4 MacBook Airs (web build, Safari and Chrome, school Wi-Fi). *Tools ready: F3 shows the frame rate in any build, the Graphics button (Low/Medium/High) in settings, and every match logs `fps_avg`, `fps_low`, `graphics` to the CSV. Aim: 1% low above 30 at Medium.* | You | S |

## Step 6: the other routes, one at a time (design 10, 19.6)

Each route is built, playtested and finished before the next one starts.

| # | Route | Microbe | Size |
|---|---|---|---|
| 19 | Fecal-oral | Norovirus. *Grey box built (December 2026, `defense` branch, `Noro.unity`, not in the web build): hand washing with safe spots, 18-virus start, acid, churning, exit valve, peristalsis, vomiting, diarrhea, gut waves. Claude's picks until the team ticks `docs/plan_step_6_norovirus.md`.* | L |
| 20 | Food | Salmonella (first bacterium: ammo doubles, biofilm on R) | L |
| 21 | Wound | Staphylococcus, with the secret sepsis route (design 11) | L |
| 22 | Mosquito | Malaria (switch between life-cycle stages) | L |
| 23 | Secret routes | Tuberculosis, rabies, MRSA (unlock rules in 13.5) | L each |

## Step 7: co-op bonus mode (design 14.1)

| # | Task | Who | Size |
|---|---|---|---|
| 24 | Pick the network method (Open question 3) | You | S |
| 25 | Build co-op. It's for fun only and logged with `coop` so it's left out of the analysis | Claude | L |

## Step 8: teacher's review and the experiment

| # | Task | Who | Size |
|---|---|---|---|
| 26 | The biology teacher checks `biology_to_check.md` and all text in the game | You + teacher | M |
| 27 | Fix what the teacher marks | Claude | S |
| 28 | Pre/post test from the learning goals (design 17), the experiment (design 18) | You | M |
| 29 | Final web build for the experiment computers, data download checked | Both | S |

---

## Open questions (your answers are needed)

From `design.md` section 21:
1. **Experiment time:** how long the game group plays, and which modes.
2. **Unlock conditions:** move tuberculosis to 2 wins?
3. **Co-op network method** (relay or server).
4. **Biology check** of `biology_to_check.md` by the teacher.
5. **Thematic area and permits**, with the advisor teacher.
6. **Working title.**

New since step 2.3:

7. **Balance:** which changes in `balance.md` to try (best after the first playtest).
8. **Budding burst:** keep it as the rifle's special, or swap in another idea?
9. **Gun unlocks:** which achievement opens which gun, or should all four stay open?

## Suggested next session (while you're away)

My pick: **achievements and records**, then the **teacher document** and the **playtest helper**. None of them needs a playtest first. All of them go on a new branch, so `main` stays as it is.
