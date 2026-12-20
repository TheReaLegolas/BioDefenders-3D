# Step 2.3 work plan (cards, news, report, encyclopedia, balance)

**Status: all 7 tasks done on the `step-2.3` branch. Not tested in Unity yet. The test checklist is at the end.**

Written 20 December 2026, for Claude Code to follow while Kaan is away. Kaan reviews everything when back.

## Ground rules while Kaan is away
- Work on the branch **`step-2.3`**, not `main`, so the version Çağan plays stays as it is. Kaan merges after testing.
- After every task: compile check (Runtime + EditorCheck), then one commit and a push to `step-2.3`.
- No changes on the Mac, no Unity runs. Unity compiles it when Kaan is back.
- Section 0 of `design.md` still applies:
  - Biology must be accurate. Every new fact goes in `biology_to_check.md`.
  - No reading tutorial: text appears in the corner or during the calm, never as a wall before playing.
  - Anything **Open** is not decided here. It goes in "Questions for the team" below and gets skipped.
  - My own choices are marked *Builder's choice* in the design doc, so they're easy to change.
- Text the player sees: short, funny, suitable for school. Plain ASCII in `GameUI` (the IMGUI font).
- Numbers go in ScriptableObjects. New assets are made by the setup menus ("add what's missing"), never by hand.

## Tasks, in order

### 1. Longer unit cards during the calm (design 13: "Longer ones show during the calm")
- `UnitDefinition.longCardText` (2-4 sentences: what it is, what it does in the body, how to beat it).
- Every unit met during a wave goes in a queue. At the next calm, its long card shows, one at a time; any key or a few seconds moves on.
- Write the texts for all flu-route units in the setup menus (filled only where empty).

### 2. Patient log (news ticker), data-driven (design 13)
- A `NewsSettings` asset: lists of lines per event (day starts, area taken or lost, cough, fever, mutation bought, boss, win, loss, a quiet day). Picks a random line it hasn't used yet.
- Ali's grumpy, funny voice ("Ali cancelled football. Again."), but every line true to the illness.
- Shown in the existing ticker; it never pauses.

### 3. Defeat line (design 13: "a one-sentence reason")
- Count what killed your units and cells (damage type and immune cell). At a loss, the reason names the main cause and the biology behind it, e.g. "Killer T cells destroyed your factories: infected cells are their targets."

### 4. Doctor's report after the match (design 13: "What really happened in this match?" in 3 lines)
- 3 lines on the end screen, built from the match record: how the infection went, what the body did, one real flu fact tied to how you played (e.g. you bought NS1 → "Real flu uses NS1 to block interferon too").

### 5. Encyclopedia (design 13: "a card for everything met, optional, collectible")
- A tab in the Tab screen: every unit, mutation and body event you met gets a card; unmet ones are "???".
- Saved on this computer (PlayerPrefs), so it fills up over several matches.
- Log `encyclopedia_cards_opened` in the match record and CSV (design 16 lists it).

### 6. Balance sheet (not a blind rebalance)
- Without a playtest, changing numbers would be guessing. Instead, `docs/balance.md`: a table from the current asset values (health, damage, time to kill each immune cell with each gun, wave sizes per day), with the outliers marked and suggested changes.
- Kaan and Çağan decide after the next playtest.

### 7. Wrap-up
- Design doc status (section 23), contracts, biology facts.
- A test checklist for Kaan: what to press and what should happen.
- The summary in the chat, with "Extras I added".

## Questions for the team (filled in while working)
- Balance: which of the suggested changes in `docs/balance.md` to try (after the next playtest).
- The budding burst (rifle special) is my pick: keep it or swap it for another idea?

## Test checklist (when Kaan is back)
1. Bring `step-2.3` to the Mac and click into Unity (it should compile with no errors).
2. Run **Pathogen Commander → Flu → Create flu route scene**. It fills in the field-notes texts and makes `News settings`, without touching your tuning.
3. Play the flu scene. Use fn+F11 to skip ahead and fn+F9 to move on.
   - **Field notes:** meet a neutrophil in wave 1. When the calm starts, a "FIELD NOTES" card appears top right, then the next one after 14 s. It waits while Tab or Esc is open.
   - **Patient log:** new days, a quiet calm, buying a mutation, losing an area and infecting 25 cells all give ticker lines. They shouldn't repeat back to back.
   - **Encyclopedia:** Tab, then the "Encyclopedia" button at the top left. Cells you've met have names, the rest show ???. Click one to read it. A cough or fever gives the radio line "New encyclopedia card". Start a new match: the cards are still there.
   - **Defeat line:** lose on purpose (fire away your whole army). The reason ends with one biology sentence.
   - **Doctor's report:** on the end screen, under the numbers, 3 lines.
   - **CSV:** download it. The last 3 columns are `calm_cards_shown`, `defeat_cause` and `encyclopedia_cards_opened`.
4. If it all works, merge `step-2.3` into `main` and push, so Çağan gets it.
5. Read `docs/balance.md` together and pick changes for the next playtest.
