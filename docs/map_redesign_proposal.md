# Map redesign proposal (step 3.5)

Written while Kaan was away, 20 December 2026. **Built as a grey box (`Flu v2` scene) with Claude's picks** (the last line of this file), because Kaan asked for it before the choices were ticked: change any pick and Claude rebuilds it. Not tested in Unity yet. Section 19 says we decide the layout together (roadmap task 8). This sheet makes that quick: tick one option per row in "Choices" at the end, and Claude builds it.

## What the redesign is for (design 19, step 3.5)

- High on Life style levels: **height**, **side paths**, **moving and breathing walls**, **shortcuts**, **grapple points** for the HA hook.
- Keep what already works: 9 areas in 3 acts, going downhill, with the same goals (infect cells, get viruses through), retreat, waves and the boss.
- **Every new feature comes from real anatomy**, so moving through the level teaches the airway too. The new facts are listed at the end, for `biology_to_check.md`.

## Today's map in one picture

```
side view (it goes downhill)
 Nostril ─ Nasal cavity ─ Back of nose ╮
                                       ╰─ Throat ─ Voice box ─ Windpipe ╮
                                                                        ╰─ Bronchi ═╦═ Bronchioles ─ Air sacs
 z: 0                                94                                226                          322 m
```
It's one long corridor with rooms, plus the split into two bronchi. It's easy to follow, but flat inside each act, and there's only one way forward.

---

## One idea for the whole map: Ali breathes

A **breathing cycle** runs through the whole airway, about 4 s in and 4 s out (Builder's choice: slower than real breathing, so it's playable).
- **Breathing in:** air flows toward the lungs. You and your viruses get pushed a little deeper, which works like a free speed boost going forward, and droplet clouds drift in.
- **Breathing out:** air flows back toward the nose and slows you down. Mucus strands sway.
- A soft whoosh sound and the swaying strands show the rhythm, with no text. Players learn to move on the in-breath.
- **Fever later (act 3):** Ali breathes faster, so the rhythm speeds up.

## Act 1: the nose

**Real anatomy we can use:** three bony ridges (turbinates) split the nasal cavity into three stacked passages (the upper, middle and lower meatus). The air is warmed and wetted there, and the lining is full of mucus.

| | Option A: three floors | Option B: one big cave |
|---|---|---|
| Layout | The nasal cavity becomes three passages, one above the other, one per turbinate. You can drop down through gaps, and the hook takes you up onto the ridges. | One tall cave with the three turbinates as huge curved shelves along the wall, which you climb with the hook. |
| Side paths | Yes: upper passage = quiet but long, lower = short but full of mucus | Some: shelves to go around the mucus floor |
| Teaching | You *see* why the nose has a big surface | Less clear |
| Work | M | S |

```
Option A (cross-section of the nasal cavity)
   ┌──────────────── upper passage (long, few cells) ────┐
   │▓▓▓▓▓▓▓▓ turbinate ▓▓▓▓▓▓▓▓   ← hook points on edges │
   ├──────────────── middle passage (main) ──────────────┤
   │▓▓▓▓▓▓▓▓ turbinate ▓▓▓▓▓▓▓▓                          │
   ├──────────────── lower passage (short, mucus river) ─┤
   └─────────────────────────────────────────────────────┘
```

## Act 2: the throat

**Real anatomy:** the throat is where the food pipe and the windpipe start. A flap (the **epiglottis**) closes the windpipe every time Ali swallows. The **vocal folds** in the voice box open wide when he breathes and close when he talks or coughs. The windpipe is held open by **C-shaped rings of cartilage**, open at the back.

- **Epiglottis gate (moving wall):** every 20-30 s Ali swallows. The flap shuts the way to the voice box for 2 s, and anything standing on it slides toward the food pipe. A sound and a shadow warn you first.
- **Food pipe side path:** a dead end that throws you back to the start of the throat. It teaches that swallowed flu isn't where flu infects. *(This needs a fact check.)*
- **Voice box (timed gate):** the vocal folds open and close with the breathing cycle. When Ali talks (a news line: *"Ali tries to say something"*), they snap shut. It already is a "Cross" area, so this makes the crossing a timing challenge.
- **Windpipe rings:** the rings stick out a little and make **grapple points and ledges** along the whole windpipe. The soft back wall narrows during a cough.

```
side view of act 2
 Throat ──┬── epiglottis (shuts when Ali swallows) ── Voice box (folds open/close) ── Windpipe
          └── food pipe (dead end, slides you back)                              ═ rings = hook points ═
```

## Act 3: the lungs

**Real anatomy:** the windpipe splits at the carina into two bronchi; the **right one is wider and steeper**. The left one passes close to the **heart**. The bronchi keep splitting into thinner **bronchioles**, which end in clusters of tiny **air sacs**, like bunches of grapes. Air sacs swell and shrink with every breath.

| | Option A: a real tree | Option B: two big branches |
|---|---|---|
| Layout | The bronchi split 2 → 4 → 8 into bronchioles (a branching maze with clear signs). Dead ends are short, and every branch ends in air sacs. | Like today (right and left), but taller, with height: the right one is a steep slide, the left one has a wall that beats with the heart. |
| Shortcut | The right bronchus is a fast slide down (it's steeper) | Same |
| Moving walls | Bronchiole walls squeeze tighter when the body gets inflamed (act 3, fever) | The heartbeat wall on the left |
| Work | L | M |

**Air sacs (both options):** clusters of round rooms that **swell and shrink with the breathing cycle**, so the floor rises and falls like a bouncy castle. The boss fight happens in the biggest cluster.

## Grapple points (HA hook)

The hook can already grab any wall. The new map adds **marked** points (a pink glow on the receptor-rich spots), placed so they open shortcuts:
- turbinate edges (act 1), windpipe rings (act 2), and the carina ridge above the split (act 3);
- a hook path over the epiglottis that works even while it's closed. A skilled player's reward.

## How it would be built

- A **new scene, `Flu v2`**, from a new setup menu item. The old `Flu` scene stays until v2 is playtested and better.
- Same parts as now: regions, cells, mucus, spawns, rallies, the boss. Only the geometry and the new moving parts change.
- New pieces in code: `BreathingCycle` (global, events for in/out), `SwallowGate` (epiglottis), `VocalFolds` (timed gate), `PulsingWall` (heart), `InflatingRoom` (air sacs), `GrapplePoint` (marker).
- Performance: everything stays low-poly; moving walls are a few big objects, not many small ones. The engine test showed 60 fps with 1000 units on the M4 Macs, so there is room.
- Grey box first, art later (roadmap task 10).

## New biology this would add (for `biology_to_check.md`)

1. The turbinates split the nasal cavity into three passages (meatuses) and give the nose a big surface to warm and wet the air.
2. The epiglottis closes the windpipe when you swallow, so food goes down the food pipe.
3. The vocal folds open when you breathe and close to make sounds and before a cough.
4. The windpipe's cartilage rings are C-shaped, open at the back, where a softer wall lies against the food pipe.
5. The left main bronchus passes close to the heart.
6. The air sacs grow and shrink as you breathe in and out.
7. Air flows into the lungs when you breathe in and out of them when you breathe out *(obvious, but it's the rule behind the breathing push)*.
8. *(Check needed)* Flu viruses that get swallowed don't infect you through the stomach: flu infects the cells of the airway.

## Choices (tick one per row)

| Question | Options |
|---|---|
| Breathing cycle for the whole map? | ☐ yes ☐ no ☐ only in act 3 |
| Act 1 | ☐ A three floors ☐ B one big cave |
| Act 2 epiglottis gate + food pipe side path? | ☐ both ☐ gate only ☐ neither |
| Act 2 vocal folds as a timed gate? | ☐ yes ☐ no |
| Act 3 | ☐ A real tree ☐ B two big branches |
| Air sacs swell and shrink? | ☐ yes ☐ no |
| Marked grapple points? | ☐ yes ☐ no (the hook grabs any wall, like now) |
| Build v2 as a new scene and keep the old one until it's better? | ☐ yes ☐ replace the old one directly |

My pick: breathing yes, act 1 A, both in act 2, vocal folds yes, act 3 B first (A later if there's time), air sacs yes, marked grapple points yes, new scene yes.

**Built with these picks** (menu **Pathogen Commander → Flu → Create flu v2 scene (new map)**; the old `Flu` scene is unchanged and stays the one the web build uses):
- breathing for the whole map;
- act 1 option A (three floors);
- act 2: the epiglottis gate, the food pipe and the vocal folds;
- act 3 option B, where the right bronchus is a slide and the heart beats next to the left one;
- breathing air sacs;
- marked grapple points.

The numbers are in `Data/Airway settings.asset`.

**Not built (yet):**
- **The air-sac floor doesn't rise and fall.** The NavMesh needs a fixed floor, so only the walls breathe.
- **No hook path over the epiglottis.** It would also let players hook over closed area gates.
