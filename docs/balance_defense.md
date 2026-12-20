# Defense balance sheet (start numbers for the first playtest)

These are the numbers the flu setup menu puts in `Defense settings.asset`, worked out so you know what to expect and what to change first. Nothing here has been playtested yet. Every number lives in the asset (or `Match rules` / the unit assets), so tuning needs no code.

## The stake: Ali's airway lining

- The flu map has **96 body cells**: nasal cavity 16, back of the nose 10, throat 12, windpipe 14, and about 13 in the bronchi, 11 in the bronchioles and 20 in the air sacs (the area borders decide the exact split).
- You lose when healthy cells fall **below 40%**, so once about **58 cells** are not healthy (infected, burst, or destroyed and not yet grown back).
- A cell that **bursts** (the virus used it up) stays dead for the rest of the match. A cell a **killer T cell destroys** grows back in about 40 s (32–48 s, `Match rules → cellRegrowTime`).
  - So on days 1–4, before killer T cells, every cell that gets infected is lost for good. That gives you about 58 cells to lose over the whole match.

## One infected cell

| | Normal | With fever (F) |
|---|---|---|
| First new virus | 2.5 s | 4.2 s |
| Then one every | 4 s | 6.7 s |
| Viruses released | 5 | 5 |
| Bursts after | 18.5 s | 29.2 s |

- One virus that gets through turns into 5 in under 20 s. Unchecked, an area of 12–16 cells is gone in about 3 rounds (40–60 s).
- Interferon slows this: cells within 6 m of a newly infected cell can't be infected for 15 s.
- A killer T cell needs 2 hits, 1 s apart, to destroy an infected cell (30 health, 20 damage). If it gets there within ~3 s, the cell releases 0–1 viruses instead of 5.

## Waves

From day 3, about 20% of each wave lands deeper (in a random area from the throat on) instead of at the nose. Settings: `deepLandingFromDay` and `deepLandingShare`.

| Day | Flu | Mutant | Total | Lands deeper (avg) | Coming in over | Virus health | Neutrophil hits to kill |
|---|---|---|---|---|---|---|---|
| 1 | 6 | – | 6 | – | 3 s | 10 | 2 |
| 2 | 9 | – | 9 | – | 4.5 s | 10.5 | 2 |
| 3 | 12 | – | 12 | 2.4 | 6 s | 11 | 2 |
| 4 | 15 | 3 | 18 | 3.6 | 9 s | 11.5 | 2 |
| 5 | 18 | 5 | 23 | 4.6 | 11.5 s | 12 | 2 |
| 6 | 21 | 7 | 28 | 5.6 | 14 s | 12.5 | **3** |
| 7 | 24 | 9 | 33 | 6.6 | 16.5 s | 13 | **3** |

- That's **129 viruses** in all, plus whatever infected cells release.
- Day 6 is a step: virus health crosses 12, so a neutrophil (6 damage) needs 3 hits instead of 2. That's where the shift to killer T cells and antibodies should start to matter.

## Your army

- **Start:** 10 neutrophils and 2 macrophages. The 4 alveolar macrophages in the air sacs guard their home.
- **Free:** +4 neutrophils after every wave.
- **Neutrophils:** live 35 s (±15%), but only age during waves (`ageOnlyInWaves`), so each one lasts about one wave. This was the biggest bug in the review: before, the ones you bought in the calm died before the wave came.
- **Macrophages:** live for the whole match and kill a virus in one bite, but they're slow (3.2 m/s; viruses move at 7). They're good for guarding a spot.

| Shop | Gives | Cost | From |
|---|---|---|---|
| Neutrophil | 3 | 3 | day 1 |
| Macrophage | 2 | 5 | day 1 |
| Killer T cell | 2 | 8 | day 5, and the day after the first carry |
| Antibodies | 6 | 6 | day 6, and the day after the first carry |
| Antibiotic | – | 3 | (does nothing) |

## Energy

- You start with 10 energy and get +8 after each wave, plus 0.25 for each virus destroyed.
- Fever costs 0.4 a second: 20 s of fever ≈ 8 energy, a whole wave's income.

| Calm before day | Energy (if you spent nothing) |
|---|---|
| 1 | 10 |
| 2 | 19 |
| 3 | 29 |
| 4 | 40 |
| 5 | 52 |
| 6 | 65 |
| 7 | 80 |

About **96 energy** comes in over a full match.

## What I expect, and what to change first

1. **Energy is probably too generous.** With 52 energy by day 5, killer T cells feel free. If nobody ever runs short: `energyPerWave` 8 → 5 first, then `startingEnergy` 10 → 6.
2. **Days 1–4 might be too hard** because burst cells never come back. Watch `healthy_lowest_pct` in the CSV. If it's under 50% for most testers by day 4:
   - lower `deepLandingShare` (0.2 → 0.1), or move `deepLandingFromDay` to 4;
   - or give neutrophils more per pack (3 → 4).
   - If it's still too hard, burst cells could regrow slowly in defense too. That's a code change, but the biology is right: the lining replaces any dead cell, fact 110.
3. **If it's too easy** (healthy never under 80%): raise `extraPerDay` for flu (3 → 4), or `deepLandingShare` to 0.3.
4. **Win time:** 25 s first calm, + 6 × 20 s calms, + 7 waves of roughly 20–40 s ≈ **5–7 minutes**. If the experiment session needs it shorter, lower `lastWaveDay`.
5. **The carry:** the lymph node is in the throat, about 100 m from the nose. Look at `carry_day` in the CSV:
   - if most players carry on day 1–2, that's fine (adaptive cells still wait for day 5/6);
   - if they never carry, the radio line or the HUD marker needs to be louder.

## What to look at in the CSV after the first test

`healthy_lowest_pct`, `healthy_end_pct`, `energy_spent` (against about 96 that came in), `carry_day`, `fever_s`, `antibiotic_used`, `viruses_killed` and the result. Two or three testers are enough to see which of the points above it is.
