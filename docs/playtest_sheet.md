# Playtest sheet (step 3)

One sheet per player. For the person **watching**, not the player. Print it or copy it into a note.
This is for improving the game. It is not the experiment's pre/post test (design section 18), so don't give players a quiz.

---

**Player code:** ______  **Date / time:** ____________  **Computer:** ______  **Vaccinated Ali?** yes / no
**Played a game like this before?** never / a few / often  **Game build (commit in the first line of `build_info.txt`):** ______

## Before they start (1 minute)
- Say only: *"You're a flu virus in someone's airway. Try to make him sick. Please think out loud while you play."*
- **Don't explain the controls.** The game should teach them (design section 0). Only help if they're stuck for more than 2 minutes, and write down that you helped.
- Start a timer.

## While they play: write down times and what happened

| Time | What to watch for | Notes |
|---|---|---|
| | **First 2 minutes:** do they find fire (left click), switch guns (1-4), find E (hook) and R (recall)? Which one did they never find? | |
| | **Stuck:** where, how long, and what finally got them moving | |
| | **Confused:** things they said like "what's that?" or "why did that happen?" | |
| | **Bored:** fast clicking through, looking away, long calms | |
| | **Surprised or laughing:** what caused it (keep those parts!) | |
| | **Reading:** do they read the corner cards, the field notes in the calm, the ticker? Do they open Tab → Encyclopedia? | |
| | **Biology said out loud:** e.g. "oh, antibiotics don't work on viruses" (write the exact words) | |
| | **Deaths and losses:** what killed them; did the defeat line make sense to them? | |
| | **Boss:** how long the fight took; did they understand the slam only hurts it? | |

## After the match (3 minutes, ask and write the answers)
1. What was the most fun part? The most annoying?
2. What did the immune system do to stop you? *(just listen; good answers name a cell or the fever)*
3. Was anything unclear? Did you ever not know what to do next?
4. Which gun did you like most? Did you use the right-click specials?
5. Too easy, too hard, or about right? Where did it change?
6. Would you play again? (1-5): ___

## After each session
1. On the end screen (or pause menu), click **Download CSV**. Save it in one folder, e.g. `playtests/2026-12-22/`. Same computer, same file name? That's fine: the summary counts each match once.
2. When the session is done, make the summary:
   `python3 tools/csv_summary.py playtests/2026-12-22 --out docs/playtest_results.md`
3. Send Claude the summary, these sheets (a photo is fine) and anything surprising. Claude suggests the fixes, including which numbers in `docs/balance.md` to change.

## Defense matches (extra page)

Use the same sheet, with these changes. Say only: *"Now you're the immune system, and the flu is coming in. Keep Ali healthy. Please think out loud."*

| Time | What to watch for | Notes |
|---|---|---|
| | **First wave:** do they throw cells (left click) or only walk around with them? Do they find R (call back) and G (hold)? | |
| | **Shop (Tab):** do they open it in the calm without being told? What do they buy first? | |
| | **The sample:** do they notice the pink ball and the SAMPLE marker? Do they understand why to carry it to the lymph node? | |
| | **Deep landings (day 3 on):** do they notice an area bar further down filling up, and go there? | |
| | **Fever (F):** do they try it? Do they turn it off when energy runs low? | |
| | **Antibiotic:** do they buy it? What do they say when it does nothing? (write the exact words) | |
| | **Healthy-cell bar:** do they watch it? Do they panic near the red 40% line? | |

After the match, also ask:
1. Why couldn't you buy killer T cells at the start? *(good answers: the sample, the lymph node, adaptive cells take days)*
2. What did the antibiotic do? Why?

The summary script now has a **Defense mode** section with a "What to change first" list taken from `docs/balance_defense.md`.

**Privacy:** codes only, never names (design section 16). The list that links codes to names stays in the private team file.
