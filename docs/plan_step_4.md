# Step 4 work plan: flu defense mode (design 14)

**Status: parts 1-5 and the vaccine half of part 6 built on the `defense` branch (not tested in Unity yet).** Kaan said to go on, so they use *my picks* for the choices at the end until you tick them; each is easy to change. Part 7 is built too: defense cards (short texts from the immune system's side, in `TeachingTexts.cs`), field notes in the calm, Ali's daily news line, the defense doctor's report. Still to do: memory across matches (waits for choice 5). Test checklist is at the end.

The order in design 19 is: playtests (3), then the map (3.5), then defense (4). This plan doesn't change that. It's ready for when you get there, and if you'd rather build defense on today's airway first, choice 1 at the end lets you say so.

---

## What defense mode is (from design 12.2 and 14, already approved)

- You're the **commander of the immune system**: same controls and the same first-person view.
- Flu viruses come in **waves** through the route's entry (the nose). Between waves you spend **energy** on units and upgrades.
- **The stake:** Ali's healthy cells, shown as a glowing pile that shrinks.
- **Win:** no virus left after the last wave. **Lose:** the virus takes the last region, or the healthy-cell pile runs out.
- **Your army:** macrophages and neutrophils from the start. Killer T and B cells come after the **lymph-node carry** and a few days. Reinforcements come from the blood.
- **Teaching (decided):**
  - Viruses hide inside cells, so you need killer T cells to remove infected cells, which means sacrificing your own.
  - The antibiotic does nothing to flu.
  - Fever slows the virus but costs energy.
  - The vaccine is a pre-match option.
  - Memory across matches: beat a strain and the next match starts with memory cells. Then the flu comes back mutated and memory only half works.

## How it fits the code we have

Most of the attack mode can be reused:

| Needed in defense | What exists | Change |
|---|---|---|
| Viruses that act on their own | `PathogenUnit.Seek()` already finds healthy cells and infects them; infected cells already release new viruses (`HostCell.Factory`) | Waves spawn viruses in Seek mode at the entry. No commander needed |
| Immune cells that fight viruses | `ImmuneCell` (macrophage swallows, neutrophil shoots, killer T kills infected cells, antibodies lock on) | Add a **Follow / Hold** state, so they follow you like your viruses do in attack mode |
| Army orders (fire, recall R, hold G) | `Army` (red only) | `Army` works for either team: `Army.Of(Team.Blue)` |
| Waves and calm | `WaveDirector` (spawns immune cells) | A `DefenseWaves` that spawns viruses, using the same `WaveSettings` shape |
| Regions and front line | `Region` control goes up as cells are infected | The same numbers, read the other way: you **lose** a region when its control reaches the top |
| Healthy-cell pile | `HostCell.All` | Count healthy cells; a glowing pile in the HUD and in the world near the lungs |
| Fever | `HostCell.FactorySpeed` | Toggle with F; drains energy per second while on |
| Antibiotic | `BodyEvents` antibiotic rain (0 damage to viruses) | On a key; it does nothing to flu, kills the good bacteria and costs energy |
| Logging | `MatchLogger` | New columns: `mode`, `energy_spent`, `fever_seconds`, `antibiotic_used`, `carry_done_day`, `healthy_cells_left` |

**New code:**
- **`GameSession` mode switch.** `GameConfig.mode` = Attack or Defense. The attack-only parts of `GameSession` (front line, reinforcements, mutation points) move into an `AttackMode` component, and a new `DefenseMode` component does the rest. Shared parts stay in `GameSession`: phase, start and end, logging, the commander.
- **`DefenseMode`:** energy, the healthy-cell pile, win and lose, the shop between waves, fever and antibiotic.
- **`LymphNodeCarry`:** a sample (a piece of a dead virus or of an infected cell) is dropped. You pick it up and carry it to the lymph node while viruses chase you. That unlocks the adaptive cells for **that** form, after a day or two.
- **`ImmuneMemory`:** saved per participant code, like achievements. It remembers which flu forms you beat.
- **Setup menu:** "Pathogen Commander → Flu route → Create defense scene". It copies the airway, adds the lymph node, the entry and the healthy-cell pile marker, and makes `Defense config` and `Defense waves` assets.

## Build order (each part is a commit; each is playable on its own)

1. **Mode switch and immune army:** `GameConfig.mode`, `AttackMode`/`DefenseMode` split (attack must work exactly as before), immune cells follow you. Fire throws your immune cells, the same as viruses in attack (your army is your ammo). Test: attack mode unchanged; in the defense scene you can walk around with neutrophils and macrophages.
2. **Virus waves:** `DefenseWaves`, viruses seek cells, infected cells release more, regions fall as they're infected. Test: do nothing → the virus spreads and you lose.
3. **Energy and the shop:** energy from waves survived and viruses killed; shop in the calm (Tab): more neutrophils, macrophages, upgrades. Test: a full match is winnable with innate cells on easy days.
4. **Lymph-node carry and adaptive cells:** sample → lymph node → killer T and B cells for that form, a day later. Killer T cells remove infected cells (your healthy pile drops a little: the sacrifice). Test: without the carry, later days are too hard.
5. **Fever and antibiotic:** F fever (slows virus factories, drains energy), the antibiotic key (no effect on flu, kills good bacteria, radio line), plus news lines and cards.
6. **Vaccine, memory and mutation:** vaccine pre-match option (antibodies for the normal form ready from day 1). Memory across matches; the mutated strain comes back and memory half works.
7. **Teaching texts, defeat line, doctor's report and logging** for defense; achievement "Antibody hero" (win a defense match) and "Doctor's orders" (stop the flu without giving antibiotics).
8. **Unlock after the first win** (design 14: "Unlock: after the first win. Optional."), a mode choice on the start screen, and a test checklist.

Rough size: L (about a week of sessions), like step 2.2.

## New biology this needs (goes on `biology_to_check.md` when built)

- Dendritic cells carry pieces of the virus to the lymph node, where T and B cells that fit it are activated (already on the list for attack mode; defense uses the same fact from the other side).
- Killer T cells kill the body's own infected cells, which stops new viruses being made there.
- Memory B and T cells make a second infection with the same strain faster to fight. A changed strain (antigenic drift) is recognised less well.
- The nose and throat have their own good bacteria; antibiotics kill them too (needs a check: how much of a role they play against flu).
- The healthy-cell pile is a game picture of "how much of the airway lining is still working", not a real organ.

---

## Choices for you two (tick one per line)

1. **When:**
   - [ ] Wait until the map redesign is done (design 19 order).
   - [ ] Build parts 1–3 on today's airway now, on a `defense` branch (the map change later only moves markers).
2. **What the commander fires in defense:**
   - [ ] Your immune cells, like attack mode (army = ammo; neutrophil rifle, macrophage lob...).
   - [ ] Body defenses only (cough cannon, mucus net...), and the cells fight on their own.
3. **The lymph-node carry key** (E is the HA hook in attack; in defense there is no hook):
   - [ ] E picks up and drops the sample.
   - [ ] Walk over the sample to pick it up automatically.
4. **What the antibiotic is on:** R is recall in attack.
   - [ ] Antibiotic on R; recall moves to middle mouse.
   - [ ] Antibiotic is a shop item in the calm (a choice, not a key).
5. **Memory across matches** (12.2 goal 6) in the experiment: students play more than one match, so it changes later matches.
   - [ ] Keep it (it teaches why there's a new flu shot every year).
   - [ ] Only after the experiment / only in free play.

**My picks:**
- Choice 1: build parts 1–3 now on a branch. The airway markers are all that change with the new map.
- Choice 2: your immune cells as ammo. It mirrors attack mode and shows that the cells are the weapons.
- Choice 3: walk over the sample. No new key to teach.
- Choice 4: the antibiotic as a shop item, so giving it is a real decision, with a radio line when it does nothing.
- Choice 5: keep it, and log `memory_used` so you can separate it in the analysis.

---

## Test checklist for parts 1-3 (defense branch)

0. Quick check first: **Pathogen Commander → Self-test → Defense mode**. It plays about 30 s by itself, writes PASS/FAIL lines to the Console, then stops. Tell Claude the result (or just say "ran the self-test": Claude can read it in Editor.log).
1. Run **Pathogen Commander → Flu → Create flu route scene** (it adds `Defense settings` and links it; nothing you tuned is changed).
2. Play attack mode once as before: nothing should be different.
3. Start screen → **Defense**, Start. You have 10 neutrophils and 2 macrophages following you.
4. 1-4 select a kind; left click throws one and it stays to guard; R brings them back; G holds.
5. Day 1 wave: flu comes in at the nose and goes for cells. Watch the healthy-cell bar (top left) and the area bars.
6. Tab in the calm: the shop. Killer T cells unlock on day 5, antibodies on day 6.
7. Lose on purpose (stand still): the match ends when the bar falls under 40%. Win: clear everything after day 7.
8. Test keys in defense: **F8** +10 viruses ahead, **F10** +20 energy, **F11** skip the calm / end the wave.
9. CSV: `mode` = defense, and the new columns `viruses_killed, energy_spent, healthy_end_pct, healthy_lowest_pct`.

Parts 4-5:
10. Destroy a virus: a pink sample drops (the first one always). Walk over it; the HUD shows where the lymph node (green ball, in the throat) is. Bring it there: banner and radio.
11. Shop: killer T cells and antibodies say what they wait for (the carry, then the next day, then day 5 / 6).
12. F: fever on (bottom left), energy drops every second, F again turns it off. It turns off by itself at 0 energy.
13. Shop: give the antibiotic. It costs energy and does nothing, and the radio says why. Win without it: "Doctor's orders".
14. Tick "flu shot" on the start screen: you start with 8 antibodies.
15. CSV: `carry_day, samples_carried, fever_s, antibiotic_used`.
16. Run **Pathogen Commander → Teaching → Fill in empty teaching texts** (or the flu setup menu): defense cards appear top right the first time you meet each virus and each of your cells; field notes show in the calm.
17. Buy neutrophils in the calm: they stay alive until about the end of the next wave (short-lived cells only age during waves).
18. From day 3, part of each wave lands deeper (radio line the first time, and an area bar further down starts to fill). Camping at the nose isn't enough any more.
19. Shop cards read from the immune system's side (the defense texts), not the attack cards.
20. Start numbers and what to change first: `docs/balance_defense.md`.

**Things I expect to need tuning after the first try:** how fast viruses run from your cells, how many viruses a wave brings, and the 40% line.
