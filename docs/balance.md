# Balance sheet (step 2.3)

Made on 20 December 2026 from the asset values committed after playtest 6 (`c62065e`). **Nothing here has been changed in the game yet**: these are numbers to look at together after the next playtest. To make the tables again after changing assets: `python3 tools/balance_sheet.py game/Assets/Game`.

## Immune cells: health and time to kill

Health on day 1 and day 8 (health grows 15% per day). Shots = shots to kill one cell with that gun if every virus hits; every virus fired is one from your army. Seconds = time to kill at the gun's fire rate.

| Cell | Health d1 | Health d8 | Rifle shots / s | Shotgun shots (viruses) / s | Sniper shots / s | Speed | Points on kill |
|---|---|---|---|---|---|---|---|
| Neutrophil | 18 | 36.9 | 1 / 0.0s → d8 2 / 0.2s | 1 (4) / 0.0s → d8 1 (4) / 0.0s | 1 / 0.0s → d8 1 / 0.0s | 7.5 | 0.2 |
| Macrophage | 60 | 123 | 3 / 0.4s → d8 7 / 1.3s | 2 (8) / 0.8s → d8 3 (12) / 1.5s | 1 / 0.0s → d8 3 / 2.2s | 3.2 | 0.5 |
| Mast cell | 30 | 61.5 | 2 / 0.2s → d8 4 / 0.7s | 1 (4) / 0.0s → d8 2 (8) / 0.8s | 1 / 0.0s → d8 2 / 1.1s | 3.2 | 0.5 |
| Dendritic cell | 30 | 61.5 | 2 / 0.2s → d8 4 / 0.7s | 1 (4) / 0.0s → d8 2 (8) / 0.8s | 1 / 0.0s → d8 2 / 1.1s | 6 | 1 |
| Killer T cell | 40 | 82 | 2 / 0.2s → d8 5 / 0.9s | 1 (4) / 0.0s → d8 2 (8) / 0.8s | 1 / 0.0s → d8 2 / 1.1s | 5 | 0.75 |
| Plasma cell | 35 | 71.75 | 2 / 0.2s → d8 4 / 0.7s | 1 (4) / 0.0s → d8 2 (8) / 0.8s | 1 / 0.0s → d8 2 / 1.1s | 3.5 | 0.75 |
| Antibodies | 6 | 12.3 | 1 / 0.0s → d8 1 / 0.0s | 1 (4) / 0.0s → d8 1 (4) / 0.0s | 1 / 0.0s → d8 1 / 0.0s | 8 | 0.05 |
| Alveolar macrophage | 120 | 120 | 6 / 1.1s → d8 6 / 1.1s | 3 (12) / 1.5s → d8 3 (12) / 1.5s | 2 / 1.1s → d8 2 / 1.1s | 2.6 | 1 |
| Giant alveolar macrophage | 800 | 800 | 40 / 8.6s → d8 40 / 8.6s | 15 (60) / 10.5s → d8 15 (60) / 10.5s | 14 / 14.3s → d8 14 / 14.3s | 2.4 | 5 |

## Damage to you (commander: 100 health, +4 per second)

| Cell | Attack | Hit | Shots | Cycle (windup + recharge) | Damage per second if every shot hits |
|---|---|---|---|---|---|
| Neutrophil | Granule burst | 4 | 5 | 3.1s | 6.6 |
| Macrophage | Grab | 8 | 1 | 6.6s | 1.2 |
| Mast cell | Histamine blast | 12 | 1 | 5.3s | 2.3 |
| Plasma cell | Antibody sniper | 14 | 1 | 4.3s | 3.3 |
| Alveolar macrophage | Grab | 10 | 1 | 5.6s | 1.8 |
| Giant alveolar macrophage | Grab | 14 | 1 | 5.7s | 2.5 |

## Waves: how many cells come each day

| Day | Neutrophil | Macrophage | Killer T cell | Antibodies | Mast cell | Plasma cell | Cells | Total health |
|---|---|---|---|---|---|---|---|---|
| 1 | 6 | 3 | - | - | - | - | 9 | 288 |
| 2 | 8 | 4 | - | - | 1 | - | 13 | 476 |
| 3 | 11 | 5 | - | - | 1 | - | 17 | 686 |
| 4 | 13 | 6 | - | - | 2 | - | 21 | 948 |
| 5 | 16 | 7 | 3 | - | 2 | - | 28 | 1421 |
| 6 | 18 | 8 | 4 | 8 | 3 | 2 | 43 | 2051 |
| 7 | 21 | 9 | 6 | 11 | 3 | 2 | 52 | 2630 |
| 8 | 23 | 10 | 7 | 14 | 4 | 3 | 61 | 3286 |
| 9 | 26 | 11 | 9 | 17 | 4 | 4 | 71 | 4070 |
| 10 | 28 | 12 | 10 | 20 | 5 | 4 | 79 | 4780 |

## What stands out

1. **The sniper is the best use of your army.** Your army is your ammo, so the real cost of a gun is damage per virus: rifle 20, shotgun 14, sniper 60 (and it goes through 2 more cells). Until about day 4 the sniper kills almost every cell with one virus. Players who notice this may only use gun 3.
2. **The shotgun costs the most viruses.** 4 viruses per shot, 14 damage each. It's the gun for close-range emergencies, which fits, but it burns through your army fastest.
3. **Day 6 is a wall.** Total immune health jumps from 1,421 (day 5) to 2,051 (day 6), and 8 antibodies plus 2 plasma cells arrive on the same day as the extra killer T cells. With the adaptive delay (dendritic cells) this can move to day 7-8, which is good: catching dendritic cells is worth it.
4. **Neutrophils hurt you the most**, about 6.6 damage per second each if every granule hits, against your 4 per second healing. Two neutrophils that keep hitting you beat your healing. That fits the biology (first responders, many of them) and the shooter feel.
5. **The boss takes 40 rifle viruses** (800 health). With the slam (60 per hit, 5 s cooldown) and the sniper it's about 10-15 s of shooting. Probably fine; check in the playtest that it doesn't end too fast.
6. **Macrophages are easy to kill but slow.** 3 rifle viruses on day 1. Their danger is the grab, not damage (1.2 per second).
7. **Points per kill are small** (0.2 for a neutrophil, 1 for a dendritic cell, 5 for the boss). Most points still come from infecting cells (0.2 each) and taking areas (2 each).

## Suggested changes (to decide after the playtest)

| Idea | Why | Where |
|---|---|---|
| Sniper damage 60 → 45, or each sniper shot uses 2 viruses | Keeps the sniper strong per shot without making every other gun a worse deal | Weapon settings → guns[2] |
| Shotgun pellets 4 → 3, damage 14 → 18 | Same close-range punch, one less virus per shot | Weapon settings → guns[1] |
| Antibodies first day 6 → 7, or base count 8 → 5 | Spreads the adaptive wave over two days instead of one wall | Wave settings → entries |
| Neutrophil shot damage 4 → 3 | Two neutrophils at once no longer beat your healing (6.6 → 5 per second each) | Neutrophil.asset |
| Boss health 800 → 1,000 if it dies in under 15 s | Bosses should feel like a fight | Giant alveolar macrophage (boss).asset |

What to watch in the next playtest:
- Which gun people use most (the CSV has `forms_fired`; add the gun later if needed).
- On which day people lose (`day_reached`) and why (`defeat_cause`).
- How long the boss fight takes.
