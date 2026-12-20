# Pathogen Commander — Game Design Document (v4)

*Working title. Team: **Kaan Koçak** + **Çağan**. Last updated: 18 December 2026.*
*v1 (the immune-system survivor-like idea) is cancelled. v2 and v3 were a 2D top-down game in Godot. **v4 restarts the game in 3D, first-person, in Unity, from scratch.** Everything about the biology, teaching and experiment carries over from v3.*

**What changed from v3**
- **3D, first-person**, built in **Unity** from scratch. The 2D Godot version stays online as an old prototype only.
- Gameplay inspired by the **wave-defense feel of *Hold the Wall*** (patch.gg): waves, breaks between waves, a shop, bosses, defenses you operate, a visible thing to protect (section 6.2).
- The player is **still a commander**, now in first person.
- **Both modes stay**, and each one has its own way to teach every learning goal (section 12).
- **One great route first:** flu is built, playtested and polished before any other route starts (section 19).
- **Co-op** for up to several players is a planned bonus, **not part of the experiment** (section 14.1).
- **No fixed deadline.** A run does not have to fit one class period.
- "Fast and furious" is now **under 20 minutes**. Rabies now unlocks after **3 routes**.

**Labels used below**
- **Decided:** chosen or approved by the team.
- **Builder's choice:** Claude Code picked it (section 20 allows this). The team can change it.
- **Planned:** agreed direction, not built yet.
- **Open:** still needs an answer from the team (all listed in section 21).

---

## 0. Reading notes for Claude Code

Keep this file in the repo as `docs/design.md`. Read it at the start of every session, before writing code.

**Mandatory rules:**
1. **Biological accuracy.** Visuals can be invented (cartoon microbes, weapons, a castle-like body), but **rules must match real biology**: what affects what, what reproduces where, what recognizes what. If a mechanic would be biologically wrong, ask the team before implementing it. Never invent your own biological rule.
2. **No reading tutorial.** The game must not teach through text screens that explain the lesson. Teaching happens through game rules and short texts that never pause the action (section 13).
3. **Ownership.** Claude Code builds both halves and stops only for real decisions (section 15).
4. Anything marked **Open** is not settled. Confirm it with the team before implementing it.
5. All in-game text is in **English**. Our school teaches biology in English, and testers know the terms in English.
6. **New biology goes on the check list.** Every new fact is added to `docs/biology_to_check.md`, and the team marks it.
7. **Unity workflow.** Claude Code writes C# scripts, ScriptableObject data and editor scripts. Scene layout happens in the Unity editor. Two people never edit the same scene at the same time.

---

## 1. Game summary

The player is the **commander of a pathogen army** (🔴 red team), seen in **first person**. They enter a person's body (Ali) through a chosen **transmission route** (sneeze, dirty hands, spoiled food, wound, mosquito bite). They fight the body's **immune system** (🔵 blue team) **region by region**, holding out against its **waves** of counterattacks. If they capture every region, Ali gets sick and the player wins.

- **Genre:** first-person action-strategy with wave defense. The commander fights personally, fires their own units at targets like ammunition, recalls them, and gives the army simple orders.
- **Look:** **3D, stylized low-poly**, bright and a bit funny. The inside of the body is the level: you walk through a real airway tube with mucus on the walls.
- **One run:** about **30–35 minutes**. One run is one body and one transmission route. This is a design target, not a class-period limit.
- **Every run is different:** each route has its own map, main mechanic, enemies and mutations (section 10).
- **Replayability:** 5 transmission routes, unlockable secret diseases, time records, a secret sepsis route, defense mode and a co-op bonus mode.
- **Defense mode:** unlocks after the first win. You defend the same body as the immune system, in the style of *Hold the Wall*.

**Main goal:** players learn about microorganisms, transmission routes and the immune system without feeling like they're studying. A day later they should think "that was really fun yesterday, let me play another round."

---

## 2. Project context (TÜBİTAK 2204-A)

- **Main area:** Software (Yazılım). **Thematic area:** Digital Game Design (Dijital Oyun Tasarımı); backup: Epidemics and Fighting Epidemics (Salgın Hastalıklar ve Salgınla Mücadele). To be confirmed with the advisor teacher.
- The project is not just the game. **The game is the tool; the experiment is the project.** What the game teaches will be measured (section 18).
- **Research question (draft):** *"Is a transmission-route-based strategy game more effective than traditional teaching at correcting 9th-grade students' misconceptions about microorganisms, transmission routes and the immune system?"*
- **AI use:** TÜBİTAK requires declaring significant AI use. The idea, design and experiment belong to the team, but Claude is used to write code. The team must be able to explain every part of the code to the jury. The declaration will be written with the advisor teacher.

---

## 3. Core design principles

1. **"Visuals can be imaginary; rules must be real."**
2. **Lesson = rule.** Everything we want to teach enters the game as a unit ability, an enemy behavior, a weapon or a map obstacle. The player can't win without learning the rule, and the rule itself is biology.
3. **Know your enemy.** In attack mode the player is on the bad side. They learn the immune system *in order to beat it*. In defense mode they learn that their choices (antibiotics, vaccines, prevention) matter.
4. **Game feel matters.** Hit effects, particles, screen shake, sound, smooth first-person movement. This must feel like a video game, not educational software.
5. **Every route is its own game.** Two routes must never feel like the same level with a new skin. Each has one main mechanic the others don't have.
6. **Maps mean something.** A map is the shape of the real body part. Its ridges, narrow places and branches are real anatomy.
7. **Long, not padded.** A run is long because there is a lot to do, not because the numbers are slow.
8. **Choices must be noticeable.** If a mutation, upgrade or ability has no effect the player can see, it doesn't count as working.
9. **Always show what's at stake.** Like the gold pile in *Hold the Wall*, the player can always see how close they are to losing.

---

## 4. Technical

| Topic | Decision |
|---|---|
| Engine | **Unity 6.6 (6000.6.12f1)** (Decided, 19 December 2026). Both team members install exactly this version through Unity Hub, with Web Build Support. |
| Language | **C#** |
| Render pipeline | **URP** (Universal Render Pipeline) *(Builder's choice: the pipeline that works best for web builds)* |
| Dimension | **3D, first person** |
| Graphics | Stylized low-poly. Free assets are OK (Kenney.nl 3D packs (CC0), Unity Asset Store free assets, OpenGameArt, models made in Blender; check licenses). **Every asset is credited in the report's References section.** |
| Platform | **Unity Web build** (runs in a browser; nothing to install on 20+ computers). Target: Safari and Chrome on **M4 MacBook Air** (the test computers). A desktop build is a bonus. |
| Hosting | GitHub Pages. Builds use **Brotli compression with "Decompression Fallback"** on, because GitHub Pages doesn't send the headers Unity expects. Every file must stay under GitHub's 100 MB limit. |
| Download size | Target **under ~100 MB** total *(Builder's choice)*. Textures, music and sound are most of it; keep them small. The browser caches the game after the first load. On class day, open the game on every computer before starting, so 20 laptops aren't downloading at once. |
| In-game language | English |
| Input | Keyboard + mouse (pointer lock in the browser) |
| Version control | Shared GitHub repo, GitHub Desktop. Unity `.gitignore`, **Force Text** asset serialization and **Visible Meta Files**. Git LFS only if large models or audio need it. |
| Performance | Hundreds of units may be on screen. Use GPU instancing, simple shaders, low-poly models. Army cap is a Builder's choice, tuned after the engine test (section 19, step 0). |
| Config | Numbers live in **ScriptableObjects** (section 15, contract 5). |

---

## 5. Controls (Planned, to be tested)

| Key | Action |
|---|---|
| **WASD** | Move |
| **Mouse** | Look / aim |
| **Shift** | Sprint |
| **Space** | Jump |
| **Left click** | **Fire** one unit of the selected form at the crosshair. Defense mode: fire your current weapon. |
| **Right click (hold)** | **Recall:** a beam/cone in front of you pulls units back to you |
| **1 / 2 / 3 / 4** | Select unit form (attack) or weapon (defense) |
| **Q** | Melee attack |
| **E** | Attack: the **HA hook** item (flu; decided after playtest 6). Defense: use / pick up / carry (operate a defense, carry a sample, open a door) |
| **R** | Attack: **recall** everyone nearby (flu, since viruses have no ability); for bacteria later the microbe ability (biofilm for salmonella, staph, MRSA). Defense: give antibiotics. |
| **F** | Defense only: fever on/off |
| **G** | Order: the army **holds this spot** / **follows me** (toggle) |
| **Tab** | Mutations / shop and front-line status |
| **Esc** | Pause (also frees the mouse) |

**Feedback rules (kept from v3):**
- The screen always shows the current goal, e.g. "Goal: infect cells here 0 / 10".
- A status line shows whether the R ability is ready, recharging or locked. If it can't be used, the radio says why.
- A locked mutation says why it's locked.
- **First-person addition:** since the army is often behind you, a small HUD shows army size (with me / in the field / total) and an arrow points to units under attack.

---

## 6. Core game loop

```
Choose a transmission route
   ↓
Enter the entry region (e.g. nose)
   ↓
Push into the next region → infect cells / settle, build factories, fight immune units
   ↓
The body answers in WAVES; between waves there is a short calm. Mutations (Tab) can be chosen any time, and the game freezes while the panel is open (changed after playtest 2)
   ↓
Region captured → the front line advances
   ↓
The body grows stronger every "day" (wave) and counterattacks
   ↓
Region lost → AUTOMATIC retreat to the previous region; hold it, get stronger, attack again
   ↓
Final region captured → YOU WIN (Ali is sick)
Entry region lost, or the whole army gone → YOU LOSE
(Secret: sepsis route → instant finish, section 11)
```

### 6.1 Three acts per run (Decided)

| Act | What happens |
|---|---|
| **1. Getting in** | Enter the body, learn the controls in real situations, meet the first enemies one at a time |
| **2. Spreading** | Spread through the main organ, where the route's main mechanic is strongest |
| **3. The body fights back** | Fever, adaptive immunity and medicine arrive; a boss; the win comes at the end |

A banner announces each act, and a news line says how Ali is doing.

### 6.2 Taken from *Hold the Wall* (Decided direction, details Planned)

*Hold the Wall* (by @chris on patch.gg) is a 3D co-op browser game where a town attacks a castle in waves to take back stolen gold. We take its **structure and feel**, not its setting, characters or art. Pathogen Commander keeps its own identity.

| In *Hold the Wall* | In Pathogen Commander |
|---|---|
| Waves with breaks between them | Waves = **days**. The calm between waves is the natural moment for mutations and short info cards; Tab freezes the game so mutations can also be chosen mid-wave (playtest 2). |
| Bosses (ogre, giant) | One boss per route, based on real biology: e.g. a swarm of antibodies on a vaccinated Ali, a giant macrophage, an encapsulated bacterium that is hard to swallow. |
| Wall defenses you operate (machine gun, cannon, boulder, boiling oil) | **Defense:** cough cannon, acid gate, fever switch, mucus treadmill. **Attack:** siege tools from real traits (toxins weaken cells, biofilm as a bunker). |
| The gold pile shrinks as thieves take it | **The stake is always visible.** Defense: Ali's healthy cells as a glowing pile. Attack: your factories / colony. |
| A thief grabs gold and runs; you chase | **The carry mechanic** (section 12.3): a dendritic cell grabs a piece of the pathogen and runs to the lymph node. |
| Smith (permanent) + merchant (one-time items) | **Permanent:** mutation tree (attack) / immune unlocks (defense). **One-time:** e.g. an antibiotic dose, a fever burst. |
| Revive by carrying a friend's head to an altar | Commander respawn; in co-op a teammate can speed it up. |
| Physical comedy (fart, puke, toilet) | **Body comedy that is also real biology:** sneezing, coughing, vomiting (a real norovirus spread route), Ali's grumpy news ticker. Funny, but suitable for school. |
| Short control list | Keep ours just as short (section 5). |
| Co-op rooms shared by link | The co-op bonus mode (section 14.1). |

---

## 7. Region and front-line system

### 7.1 Structure
- Each route is a chain of **sequential areas**, grouped into three acts.
- **Areas are 3D spaces in the shape of the real body part**, joined by narrow passages. An area can branch and have side areas worth exploring.
- Units find their own way using Unity's NavMesh.
- Region states: **Enemy**, **Contested**, **Captured**.

### 7.2 Capturing a region
- Each region has a **control bar** (0–100%).
- Control rises by **infecting body cells** (viruses, malaria) or **settling and multiplying** (bacteria).
- Control falls as immune units destroy infected cells or the colony.
- **At 100%**, the region is captured and the passage to the next region opens.
- **Three kinds of area:** infect cells, settle and divide, or **cross** (lead a set number of units to the far side).
- Thresholds (e.g. 70% of cells infected) are Builder's choice and get re-tuned for 3D.

### 7.3 Automatic retreat (Decided: automatic)
- If the player had a foothold in the front region (at least 10%) and it falls to 0%, the region is lost. A captured region is lost below 30%. *(Builder's choice.)*
- Areas you only cross can't be lost once taken. *(Builder's choice.)*
- When lost, **the army and the commander automatically retreat** to the previous region, with a short "Retreat!" effect.
- The body then attacks the previous region too. The player holds it, grows stronger and counterattacks.
- **Losing the entry region = game over.** So is losing the whole army (no units and no infected cells).

### 7.4 Preventing ping-pong
- **The body grows stronger every day (wave).** Early days: only innate defense (macrophages, neutrophils). **Killer T and helper T cells from day 5, antibodies from day 6.** *(Accurate: adaptive immunity develops over several days.)*
- **The player also gains while holding:** factories keep producing, and holding out earns **mutation points**.

---

## 8. Red team: commander and units (attack mode)

### 8.1 First-person commander mechanics (shared by all microbes)
- **Follow:** units follow the commander as a swarm. The HUD shows them when they're behind you.
- **Fire (left click, playtest 6):** shoot with the gun in your hand (keys **1-4**, section 8.6). Every shot is a virus of the strain you chose with **F** (flu, mutant, drifted). A virus that hits an immune cell infects and damages it; a miss lands and heads for the nearest body cell to infect. If none of that strain is with you, the gun fires another strain and the radio says so.
- **Your army is your ammo.** You can only fire units you have. Losses are permanent; new units must be produced.
- **Recall (R, was E until the HA hook took E):** calls back every unit nearby, in any direction (playtest 3). The right-click recall cone was removed in playtest 6: right click is now the gun's special.
- **Knife (Q):** a quick slash in front of you; 3 in a row is a heavy hit that knocks cells back (playtest 2).
- **Hold / follow order (G):** park the army at a spot (e.g. to guard factories) or bring it with you.
- **Army limit:** Builder's choice, set after the engine test.

### 8.2 Production
- **Viruses:** can't reproduce on their own. **They must infect a body cell.** An infected cell swells and releases new virus units at regular intervals (a **factory**). Your ammo runs out unless you keep infecting cells. *(Accurate: viruses only replicate inside a host cell.)*
- **Reinforcements from areas you hold (playtest 4):** the infection keeps going behind the front, so every few seconds a few new viruses (one per captured area) walk up to you. Only while your army is small, so it's a safety net, not an endless army. *(Accurate: released viruses keep infecting neighbouring cells until the immune system clears the area.)*
- **Bacteria:** multiply on their own by **dividing in two**. A settled colony grows over time, and your ammo refills by itself, doubling. No factory needed, but vulnerable to antibiotics.
- **Parasites (malaria):** multiply through life-cycle stages (section 10.5).

### 8.3 Unit forms (each microbe has its own set)

**Virus forms (flu, norovirus):**
| Form | Role | Biological basis |
|---|---|---|
| Normal virus | Infects cells, builds factories | Entering and replicating in a host cell |
| Mutant virus | Antibodies made for the old shape can't recognize it | Antigenic change / mutation |

Latent virus: **dropped** (flu doesn't cause latent infections).

**Bacteria forms (salmonella, staphylococcus):**
| Form | Role | Biological basis |
|---|---|---|
| Flagellated bacterium | Fast scout, long range | Movement by flagellum |
| Encapsulated bacterium | Tank. Hard for macrophages to swallow | Capsule hinders phagocytosis |
| Toxin-producing bacterium | Area damage, weakens body cells | Bacterial toxins |
| Biofilm (R ability) | A fixed bunker. Bacteria inside take much less damage from phagocytes and antibiotics | Biofilm formation |

Staphylococci have **no flagella**, so they have no long-range form.

### 8.4 Mutations
- Points come from **what you do** (playtest 6): infecting cells (0.2 each) and killing immune cells (set per cell type), plus a bonus for capturing an area. Surviving a wave no longer gives points. A thin bar under the points shows progress to the next one. Spent any time with Tab; the game freezes while the screen is open (playtest 2).
- The screen groups them Hold the Wall style, one column per kind: **Copying · Getting through · Hiding · Fighting back** · **Armour** (playtest 6; the Weapons column was removed because the guns are open from the start).
- **Armour (flu):** **M1 matrix** (+40 health for you, +25% for your viruses; M1 forms a sturdy layer under the envelope) · **Glycan shield** (antibodies and plasma cell shots hurt 40% less; sugar chains on HA cover the spots antibodies grab) · **PA-X shutoff** (immune cells notice you from 30% closer; PA-X shuts down the cell's own genes, so fewer alarms get out). Each card has a picture, one short line, and the full text on mouse-over (playtest 3).
- Every microbe gets a **mutation tree of about 8–10 choices** (Decided): some need another one first, some rule each other out.
- Effects must be noticeable, and upgrades also reach units already alive.
- The flu tree from v3 is kept as the starting point (mutant virus, faster copying, neuraminidase boost, NS1 blocker, PB1-F2, quick release, second drift, deep-lung grip, burst copying). Numbers get re-tuned for 3D.

### 8.5 Commander
- The "leader" version of the microbe. In first person you see its weapon arm or launcher.
- Melee attack (Q).
- **R ability:** salmonella, staph and MRSA build a biofilm. **Viruses have none** (Decided): mutation isn't something a virus does on command.
- If the commander dies, they return after a few seconds in the nearest captured area.

### 8.6 Guns and specials (Decided after playtest 6, first version built in step 2.2a)
High on Life style shooting, with heavy area hits in the spirit of *Hold the Wall*'s warhammer. **Every gun fires your own viruses** (your army is your ammo), and **each gun fires a different kind of flu particle**. Right click is the gun's **special**: a real flu protein on its own cooldown that never uses up your army. So using them teaches what they do.

| Key | Gun | Shoots | Special (right click) | Biology |
|---|---|---|---|---|
| 1 | Round virions (rifle) | One fast virus, rapid fire | **Budding burst:** for 1.5 s the rifle fires 3 times faster (every shot still uses a virus) | Most flu particles are small and round. New flu viruses leave an infected cell by budding out of its membrane, one after another, many from each cell |
| 2 | Virus clump (shotgun) | 4 viruses in a spread, short range | **PB1-F2 slam:** leap (or from the air, drop) and ground pound; **every immune cell around you dies in one hit**, bosses only get hurt | Flu particles can stick together in clumps. PB1-F2 harms immune cells |
| 3 | Filament virions (sniper) | One very fast virus, long range, goes through 2 more cells | **NS1 silencer:** warned (blue) cells near where it hits forget the interferon alarm and ignore new ones for 10 s | Flu also makes long thread-shaped particles. NS1 blocks interferon |
| 4 | Decoy particles (lobber) | A lobbed particle that can't infect; immune cells nearby go for it first for 10 s | **NA spray:** a spot in front of you stops pushing (mucus dissolved for 8 s), and infected cells there release their next virus at once | Flu makes broken (defective) particles that can't infect a cell but look the same from outside. Neuraminidase (NA) cuts through mucus and frees new viruses |

- **E: HA hook (an item, not a gun).** Like a traversal item in High on Life, it works whatever gun you hold: grapple onto any cell or the airway wall and pull yourself to it; Space lets go with a jump. Hemagglutinin (HA) grabs the cell's sialic acid receptors. It was gun 1's special until playtest 6b (Decided by the team: "the grappling hook is fine, but as an item"). Gun 1's new special, the budding burst, is *Builder's choice*, open to change.
- **F** switches the strain you shoot. **Q** is the knife. **R** calls everyone back.
- A virus that hits an immune cell does *Infection* damage (cells can resist it per type later). Killer T cells ignore decoys: they look for infected cells, not particles.
- All four guns are **open from the start**. Earning them through achievements is built but switched off: tick **Guns From Achievements** in `Weapon settings`. Then gun 1 is always open and the others open with an achievement. A banner and the radio say so the moment you earn it, the gun bar says "locked", and the achievements page shows what each one opens. The CSV logs `guns_open`.
  - *Open (Claude's pick, change it in `Weapon settings`):*
    - **2 Virus clump** ← Caught red-handed (it can be earned during a match);
    - **3 Filament virions** ← Fast and furious;
    - **4 Decoy particles** ← One of a kind (a first win is often with one form).
  - *Suggestion:* keep the switch **off** in the experiment sessions. Each special teaches a flu protein (PB1-F2, NS1, NA), so locking guns means some players never see that biology, and players would no longer all play the same game.
- Numbers live in `Weapon settings` (guns list and specials). The gun bar at the bottom shows the 4 guns, the selected one framed, and each special's cooldown as a thin line.
- Other microbes get their own sets later (e.g. bacterial toxins, flagellum dash).

Since playtest 6 the immune cells fight back like enemies in a shooter (section 9.2a), and the mutation screen has an **Armour** column (section 8.4). The knife (Q) hits harder (35, the third hit 70).

---

## 9. Blue team: immune system

### 9.1 Innate immunity: from day one
| Unit / barrier | Behavior | Biological basis |
|---|---|---|
| **Macrophage** | Big, slow; **swallows** any pathogen it reaches | Phagocytosis |
| **Neutrophil** | Fast, short-lived, first to arrive | Neutrophils are first responders |
| **Dendritic cell** | Grabs a piece of a pathogen and runs to the lymph node (section 12.3). From day 2, one per wave | Antigen presentation starts adaptive immunity |
| **Mucus + cilia** | A moving floor that pushes you back out. Sticky **strands** hang from the roof and slow you (NA spray cuts them), and **droplet clouds** float in the air and blur your view (playtest 6) | Mucociliary clearance; mucus is sticky and gel-like; moving air breaks the wet lining into droplets |
| **Stomach acid** | Pools that destroy units | Stomach acid barrier |
| **Good gut bacteria** | Already occupy space; hard to settle | Microbiota competition |
| **Clotting** | Closes passages in the wound | Blood clotting |
| **Fever** (global) | From act 3 (built in 2.2b): infected cells make viruses at 60% speed; the temperature rises every day (38.3 °C up to 40 °C) | A higher body temperature slows how fast the virus copies itself |
| **Cough / sneeze** (global, airways) | Throws out part of the army. The more the airway is infected, the more often | Reflex clearance |
| **Interferon** (flu) | A newly infected cell warns its neighbors, which resist infection for a while | Interferon response |

### 9.2 Adaptive immunity: from day 5–6
| Unit | Behavior | Biological basis |
|---|---|---|
| **B cell / antibodies** | **Lock onto** one specific form: hit it very hard, others weakly. **Can't recognize the mutant form.** | Antibodies are specific |
| **Killer T cell** | Ignores free units and **destroys infected cells**, i.e. your factories | Cytotoxic T cells. Can't do this to infected red blood cells (no MHC I) |
| **Helper T cell** | Doesn't attack; boosts nearby immune units | Helper T cells coordinate |

### 9.2a How each cell fights you (playtest 6, built in step 2.2a)
Shooter-style enemies, each based on what the real cell does. Every attack is telegraphed (the cell swells, the plasma cell shows an aim line) so you can dodge, and a knife hit interrupts it.

| Cell | Role | Attack | Biology |
|---|---|---|---|
| **Neutrophil** | Shotgun | Bursts out 5 granules at close range; sometimes throws a **NET** that slows you and traps and damages viruses for 6 s | Neutrophils release granules full of killing proteins, and throw out sticky DNA webs (neutrophil extracellular traps) |
| **Plasma cell** (from day 6) | Sniper | Keeps its distance, aims (yellow line) and fires a fast antibody shot | Plasma cells are B cells that became antibody factories |
| **Mast cell** (from day 2) | Grenade | Lobs histamine that bursts where it lands and throws you back | Mast cells in the airway lining release histamine, which makes the tissue swell |
| **Macrophage** (and alveolar macrophage) | Tank / grabber | Grabs you and tries to swallow you (damage while held); a knife hit or the HA hook gets you free | Phagocytosis |
| **Killer T cell** | Assassin | Ignores you and free viruses; dashes to infected cells (your factories) and kills them fast | Cytotoxic T cells kill infected cells |

Immune cells give mutation points when they die: antibodies 0.05, neutrophils 0.2, macrophages and mast cells 0.5, plasma and killer T cells 0.75, alveolar macrophages 1.

### 9.3 AI behavior
- **Waves:** one wave per day, growing with the day counter.
- Antibodies lock onto the form you use most, pushing players toward variety.

### 9.4 Vaccine (a starting condition, not a mid-match event)
- Difficulty option: *"Ali got his flu shot this year."* Antibodies are **ready from day one** and recognize the normal form. The counter is the **mutant form**.
- ❌ "Block the vaccine on its way" stays **removed** (biologically wrong; could read as anti-vaccine).

### 9.5 Medication events
- **Antibiotic:** heavy damage to bacteria, good gut bacteria included. **No effect on viruses**; on virus routes the event happens, nothing changes, and the ticker jokes about it. *Built for flu in 2.2b:* at the start of day 4's calm, pills rain down, the antibiotic hits every unit through the shared damage rules (0 damage to viruses), and the radio says why.
- **Not used:** the message "stopping antibiotics early causes resistance." Current medical advice on this is changing, so the game doesn't teach it.

---

## 10. Transmission routes

| # | Route | Microbe | Main mechanic | Map | Prevention lesson |
|---|---|---|---|---|---|
| 1 | **Droplet** | Flu virus | Hijack cells and stay ahead of the cough | The airway: nose → throat → lungs | Masks, covering your mouth |
| 2 | **Dirty hands** | Norovirus | Time your way through hand washing and vomiting | Hand, then the winding gut | Hand washing |
| 3 | **Food** | Salmonella | Turf war with the good gut bacteria | The gut with villi | Food hygiene, proper cooking |
| 4 | **Wound** | Staphylococcus | Race the blood clot; sepsis shortcut | Skin layers → vessels → lymph node | Cleaning wounds |
| 5 | **Mosquito** | Malaria parasite | Switch between life-cycle stages | Blood vessels → liver → red blood cells | Protection from mosquitoes |

**Only flu is built first** (section 19). The others keep their v3 designs as plans.

### 10.1 Droplet: flu (first route)
| Act | Areas | Details |
|---|---|---|
| 1. The nose | Nostril → Nasal cavity → Back of the nose | Nose hairs; three ridges (turbinates); mucus floor sweeping you out |
| 2. The throat | Throat → Voice box → Windpipe | Lead 14 viruses through the narrow voice box while it coughs; the mucus escalator carries you back up |
| 3. The lungs | Bronchi → Bronchioles → Air sacs | Left and right branches, the right one wider; more macrophages in the air sacs; **boss:** a giant alveolar macrophage appears when you reach the air sacs, grabs you, calls neutrophils every 14 s, and the air sacs can't be taken while it lives (built in 2.2b) |

- Each area has a symptom line for Ali: sneezing, stuffy nose, sore throat, hoarse voice, dry cough, tight chest, short of breath, in bed.

### 10.2–10.5 Other routes
Kept from v3 as plans: norovirus (hand washing, survives stomach acid, vomiting event), salmonella (stomach acid, good bacteria, antibiotics), staphylococcus (closing wound, sepsis), malaria (sporozoite → liver stage, hidden from the immune system → merozoites infect red blood cells; killer T cells can't destroy infected red blood cells, phagocytes can remove them).

---

## 11. Secret sepsis route

- **Exactly one** secret fast finish: **sepsis**, on the wound route.
- Get bacteria into the **blood vessel** under the skin → infection enters the bloodstream → *"Ali was taken to intensive care: sepsis."*
- No written hints. Visual hints: the vessel pulses faintly; a locked "???" card with a heart in the encyclopedia.
- Medical tone ("intensive care", "sepsis"), not "died."
- Records are split: **Normal** / **Secret route**.

---

## 12. Teaching in both modes

### 12.1 Attack mode (you are the pathogen)
| Learning goal | How the game teaches it |
|---|---|
| **1. Microbe types differ** | **Ammo works differently.** Virus: ammo runs out unless you infect cells. Bacterium: ammo refills by doubling. Malaria: you must switch stages. |
| **2. Routes and prevention** | The route is the level. Ali's prevention habits are hazards: a handwashing timer wipes the hand level; undercooked vs. properly cooked chicken changes your starting army. |
| **3. First lines of defense** | Barriers are the terrain: mucus treadmill, acid pools, good bacteria already in place, fever slowing you. |
| **4. Innate vs. adaptive** | Early enemies are **generalists** (macrophages swallow anything). From day 5 come **specialists**: antibodies hunting your most-used form, killer T cells going for your factories. |
| **5. Antibiotics** | Virus route: pills rain down, nothing happens. Bacteria route: most of the army dies, but units with the resistance mutation survive and take over. **Selection, visible.** |
| **6. Vaccines and mutation** | Vaccinated Ali: your normal units bounce off waiting antibodies; the mutant form gets through. The spike shape visibly doesn't match the antibody. |

### 12.2 Defense mode (you are the immune system)
| Learning goal | How the game teaches it |
|---|---|
| **1. Microbe types differ** | **Each enemy needs a different answer.** Bacteria are outside cells, so you can shoot them. Viruses **hide inside cells**, so you need killer T cells to remove the infected cells (sacrificing your own). |
| **2. Routes and prevention** | Before a wave, a scout report says "Incoming via: dirty hands." **Prevention upgrades** (hand washing, mask, mosquito net) make the next wave smaller. *(A smaller dose means a smaller infection.)* |
| **3. First lines of defense** | Barriers are your **wall weapons**: cough cannon, acid gate, fever switch (costs energy), and good bacteria as a garrison you must not kill. |
| **4. Innate vs. adaptive** | Innate units are available at once (cheap neutrophils that die fast). Adaptive units must be **unlocked by carrying a sample to the lymph node** (12.3), and they only fit that form. |
| **5. Antibiotics** | A weapon you choose: devastating on bacteria, **zero** on viruses. It also kills your good bacteria, which opens space for invaders. Every dose leaves the survivors more resistant. |
| **6. Vaccines and mutation** | **Memory across matches.** Beat a flu strain and the next match starts with memory cells ready. Then the flu returns **mutated**, and memory only half works: why there's a new flu shot every year. |

### 12.3 The carry mechanic (Planned)
Real biology: **dendritic cells grab a piece of the pathogen and carry it to the lymph node**, which starts the adaptive response.
- **Defense:** the player grabs a sample (E), runs it to the lymph node while enemies chase them, and unlocks antibodies for that form.
- **Attack (built in 2.2b):** a dendritic cell grabs a sample (a free virus or an infected cell) and runs for the lymph node, leaving a pink trail; a pink arrow and the distance show on screen. **Catch it** and the adaptive cells (killer T, antibodies, plasma cells) come a day later, up to 3 days. If it escapes, they come on time.
- It teaches **why adaptive immunity takes days**, through play. *(Goes on `biology_to_check.md`, together with the fact that some real viruses interfere with this step.)*

---

## 13. Teaching tools (no reading tutorial)

| Tool | How it works |
|---|---|
| **Game rules** | Where the real teaching happens (sections 8–12) |
| **First area = hidden tutorial** | Controls are revealed one at a time; first encounters are with a single enemy |
| **Unit/enemy cards** | 1–2 sentences in a corner when something new appears. Never pauses. Longer ones show during the calm between waves. *Built in 2.3:* "Field notes" cards, one at a time in the calm (14 s each, only while playing); texts in `Editor/TeachingTexts.cs` for the teacher. |
| **Patient log (news ticker)** | *"Ali's temperature: 38.5°C"*, *"Doctor prescribed antibiotics… but you're a virus."* *Built in 2.3:* `PatientLog` posts lines from `News settings` on new days, quiet calms, mutations, lost areas, the boss, dendritic cells and symptom milestones (cells infected). Lines never repeat back to back. |
| **Commander radio lines** | *"Macrophage incoming!"*, *"Antibodies can't see our mutants!"* |
| **Defeat line** | One-sentence reason: *"Killer T cells destroyed your factories: infected cells are their targets."* *Built in 2.3:* `LossCauses` counts how your viruses died and which factories killer T cells destroyed; the biggest cause is added to the loss reason and logged as `defeat_cause`. |
| **Post-match doctor's report** | "What really happened in this match?" in 3 lines. *Built in 2.3:* how far the infection got; what the body did (killer T cells, dendritic cells, antibiotics, or the innate defence); one real flu fact from the last mutation you bought (or about the vaccine). |
| **Encyclopedia** | A card for everything met. Optional, collectible. *Built in 2.3:* a page of the Tab screen with three columns (your viruses, immune system, the body: cough, interferon, fever, antibiotics). A unit counts as met within 30 m; cards are saved on the computer; `encyclopedia_cards_opened` is logged. |

All text short, witty, in game language, and **checked by the biology teacher**.

---

## 13.5 Progression, achievements and records

### Unlockable secret diseases
| Condition | Unlocks | Feature |
|---|---|---|
| Win 3 different routes | **Tuberculosis** (bacterium, droplet) | **Hides inside macrophages.** Being swallowed is hiding, not death. |
| Win 3 different routes *(changed from 5)* | **Rabies** (virus) | Travels **along nerves to the brain**; a completely different map |
| Win a bacterial match where the antibiotic event happened | **Superbug** (MRSA) | Antibiotics don't work on it |

Cancer: **shelved** (not contagious; the body's own cells; a sensitive topic).

### Records
- **Fastest time to make Ali sick**, per route. Categories: **Normal** / **Secret route** (sepsis).

### Achievements (approved)
| Name | How |
|---|---|
| Never look back | Win without a single retreat |
| One of a kind | Win using only one form |
| Shot through | Make a vaccinated Ali sick with the flu |
| ??? | Find the secret route |
| Fast and furious | Win a route in **under 20 minutes** |
| Every way in | Win all five routes |
| Antibody hero | Win a defense match |
| Doctor's orders | Stop the flu without giving antibiotics |
| Survival of the fittest | Win with the superbug |
| Caught red-handed *(new, Planned)* | Catch 5 dendritic cells before they reach the lymph node |

*Built (achievements branch, not tested in Unity yet):* an Achievements page in the Tab screen and the fastest-time record per route. The five that fit flu can be earned now; the other five are listed with what they're waiting for. *Builder's choices:* progress is saved per participant code, so students sharing a computer in the experiment don't see each other's; "Caught red-handed" counts 5 catches in one match. New achievements are logged in the CSV (`achievements_earned`, `new_record`). Guns can be tied to an achievement (`unlockAchievement` in Weapon settings), but all four stay open until the team decides (roadmap question 9).

---

## 14. Defense mode (approved)

- **Unlock:** after the first win. Optional.
- **Player:** first-person commander of the immune system. Same controls; the "units" are immune cells and the "weapons" are body defenses.
- **Structure:** *Hold the Wall*-style. Pathogens arrive in waves through the route's entry; between waves you spend energy on upgrades and units.
- **Army:** macrophages and neutrophils first; killer T and B cells after the lymph-node carry and a few days. Reinforcements arrive from the blood.
- **Stake:** Ali's healthy cells, shown as a glowing pile that shrinks.
- **Win:** no pathogen left. **Lose:** the pathogen takes the last region (or the healthy-cell pile runs out).
- **Teaching decisions (kept from v3):** antibiotic (R) is strong on bacteria, zero on viruses, kills good bacteria, builds resistance with every extra dose; fever (F) slows pathogens but drains energy; vaccine is a pre-match option.
- **First defense map:** flu, in the same 3D airway as the attack route.
- *Built (defense branch, parts 1-3 of `plan_step_4.md`, not tested in Unity yet), with the builder's picks for the plan's choices until the team ticks them:* chosen on the start screen (open in the editor, and after a first attack win in the build). Your immune cells are your ammo: 1-4 choose a kind, left click throws one and it guards where it lands, R calls them back, G holds, Q knife hits viruses, E hook. Flu waves come in through the nose for 7 days and the viruses act on their own (they look for cells, infected cells release more). The healthy-cell bar is the stake: below 40% the flu wins. Win: after the last wave, no virus and no infected cell left. Energy from every wave and from viruses destroyed; the shop (Tab) sells neutrophils and macrophages from day 1, killer T cells from day 5, antibodies from day 6. *Parts 4-5 and the vaccine (defense branch):* a virus sample drops when your cells destroy a virus (always the first time, then sometimes); walk over it and carry it to the lymph node in the throat (the green ball). Killer T cells and antibodies need that carry and come from the next day (and not before day 5 / 6); antibodies are made for the forms you carried. F turns a fever on (virus factories at 60%, costs energy every second). The antibiotic is a shop item that does nothing to flu. A vaccinated Ali starts with 8 antibodies for the normal form. "Antibody hero" and "Doctor's orders" can be earned. Not built yet: memory across matches (needs choice 5), defense teaching texts, unlock polish (parts 6-8).

### 14.1 Co-op bonus mode (Planned)
- **For fun only, not part of the experiment.** The study uses solo play.
- Several players in one room, joined by a shared link, attack or defend together. More players → bigger waves.
- Co-op matches are logged with a `coop` flag and **left out of the analysis**.
- Network method: **Open**. Browsers can't host a game, so it needs a relay or server (e.g. Unity Relay). Built after the solo game works.

---

## 15. Team, ownership and code contracts

**Decided by Kaan:** Claude Code builds both halves and stops only for real decisions.

**Unity working rules:**
- Claude Code writes **C# scripts, ScriptableObjects and editor scripts** (which can also create prefabs and set up scenes). The team arranges scenes in the editor.
- **Never edit the same scene at the same time.** Split levels into prefabs and additive scenes so people can work in parallel.

### Shared contracts
1. **Damage:** every attack goes through one shared damage function with a **damage type** (`physical`, `phagocytosis`, `antibody:<form>`, `killer_t`, `antibiotic`, `acid`, `fever`…). Each unit decides what it's immune to (viruses ignore `antibiotic`).
2. **Unit tags:** every unit has `team` (red/blue), `microbeType` (virus/bacteria/parasite/immune) and `form`.
3. **Region API:** the region system publishes control percentage, state and events (`RegionCaptured`, `RegionLost`, `RetreatStarted`).
4. **Event bus:** global events (fever, cough, antibiotic, day change, wave start/end) go through one event system. Ticker, AI and data logging listen to the same events.
5. **Settings in data:** numbers live in **ScriptableObjects**, not in code.

---

## 16. Data logging (required for TÜBİTAK)

- At the start, the player enters a **participant code** (e.g. `G-07`). Names are never asked.
- **Log per match:**
  - participant code, match number, date/time, **solo or co-op**
  - mode (attack/defense), route, difficulty (vaccinated or not)
  - result (win/loss/sepsis), duration, waves survived
  - regions captured/lost, retreats
  - forms used and how many of each were fired
  - whether the mutant form was used against a vaccinated patient
  - **defense:** antibiotics used, **how many against viruses** (key misconception indicator), resistant bacteria appearing, prevention upgrades bought, lymph-node carries
  - **attack:** dendritic cells caught
  - encyclopedia cards opened, sepsis route found
- **Export:** a **"Download results"** button downloads JSON/CSV (in the web build through a small JavaScript plugin).
- **Privacy:** the code-to-name list is kept only in a private team file.
- *Added for playtests (Builder's choice):* `guns_fired` (trigger pulls per gun) and `specials_used` (specials and the hook) at the end of the CSV, for balance. `tools/csv_summary.py` turns a folder of CSVs into one report (duplicates counted once, co-op left out); `docs/playtest_sheet.md` is the observer's sheet.

---

## 17. Learning goals (the pre/post test is written from these)

1. **Microbe types differ:** viruses only replicate in a host cell, bacteria divide on their own, parasites have a life cycle.
2. **Transmission routes and prevention:** droplet, contact/hands, food, wound, vector (mosquito), and how to protect against each.
3. **The body's first lines of defense:** skin, mucus/cilia, stomach acid, good bacteria, fever.
4. **Innate vs. adaptive immunity:** macrophages/neutrophils are fast and general; antibodies/T cells are slower but specific.
5. **Antibiotics only work on bacteria.** Unnecessary use creates resistance.
6. **Vaccines and mutation:** vaccines create memory, and microbes can escape it through mutation.

Pre/post test: 2 questions per goal, in English, written with the biology teacher.

---

## 18. Experiment (summary)

- **Participants:** 9th graders who haven't studied the topic in depth.
- **Permissions:** MEB research permit and parent consent forms, with the advisor teacher.
- **Groups:** random split into a **game group** (`G-`) and a **lesson group** (`L-`, textbook or video for the same time).
- **Flow:** pre-test → intervention → post-test. Optional: delayed test 1 week later, short enjoyment survey.
- **Analysis:** score gains between groups, plus in-game data.
- **Time:** not tied to one class period. How long the game group plays (and whether they play attack, defense or both) is **Open**.
- **Solo play only** for the game group.

---

## 19. Development order

**One great route first.** Flu is built, playtested with real people and polished before any other route starts.

0. **Engine test (first week):** a small Unity Web build: first-person movement in a tube-shaped airway, firing units, 50 units on a NavMesh. Open it in Safari and Chrome on an M4 MacBook Air. Check smoothness, loading time and download size.
1. **Core systems:** first-person commander, fire / recall / hold orders, damage, regions, waves, event bus, data logging.
2. **Flu attack route:** 3D airway map, three acts, mutation tree, cards and news lines, boss.
3. **Playtest flu with real people:** time real runs, see where players get stuck or bored, fix it. Repeat until it's good.
3.5. **Map redesign, High on Life style (Decided after playtest 5):** real level design for the flu airway (height, side paths, moving and breathing walls, shortcuts, grapple points for the HA hook) and the art pass (wet tissue, real models, lighting). After the playtests (they show what to change) and before defense mode (it uses the same airway). *Grey box built as the `Flu v2` scene (December 2026), using Claude's picks from `docs/map_redesign_proposal.md` until the team ticks the choices:*
   - *Ali breathes;*
   - *three floors in the nose;*
   - *the epiglottis, the food pipe and the vocal folds;*
   - *a steep right bronchus and the heart beside the left one;*
   - *breathing air sacs;*
   - *marked grapple points.*

   *The old `Flu` scene stays the one the web build uses until v2 is playtested and better.*
4. **Flu defense mode** in the same airway.
5. **Polish:** sound, effects, game feel. *Started early (Builder's choice, away-work branch):* placeholder sounds made in code (`Sfx`) for guns, hits, kills, infections, immune attacks winding up (a rising tone, so you hear attacks from behind), the hook, slam, specials, cough, waves, banners and achievements, plus a volume slider. Real sounds replace them by name (Game config → Sounds). *Game feel pass (away-work):* camera recoil per gun, head bob, wider view when sprinting or on the hook, a camera that sinks when the commander goes down, sparks on hits, deaths and the slam, a small bud on infected cells each time a virus leaves, a floating "+0.5" over killed immune cells, red screen edges and a mark pointing to where a hit came from, a red pulse at low health. A "Shake" slider (0% = still camera) for players who feel motion sick.
6. **Then the other routes, one at a time:** norovirus → salmonella → staphylococcus → malaria → tuberculosis, rabies, MRSA. Each finished and playtested before the next. *Norovirus started (December 2026): grey box `Noro.unity` with Claude's picks, see `docs/plan_step_6_norovirus.md`.*
7. **Co-op bonus mode.**
8. **Biology teacher's review** of all text and `docs/biology_to_check.md`.

The **old 2D Godot version** (https://therealegolas.github.io/BioDefenders/) stays online as the first prototype and can be shown as part of the project's history.

---

## 20. Left to the builder (Claude Code)
- All numbers (health, damage, speeds, thresholds, day length, production rates, army cap).
- Code architecture and scene structure (following section 15).
- Unit AI details and pathfinding setup.
- Data export method.
- Map details (following section 10).

## 21. Open questions (the team will answer)
1. **Experiment time:** how long the game group plays, and which modes.
2. **Unlock conditions:** rabies now needs 3 wins, the same as tuberculosis. Move tuberculosis to 2 wins? And since only flu exists at first, unlocks wait until more routes are built.
3. **Co-op network method** (relay/server).
4. **Biology check** of `docs/biology_to_check.md`, and the teacher's review of all text.
5. **Thematic area and permits**, with the advisor teacher.
6. **Working title.**

## 22. Biology accuracy checklist
Ask for every new mechanic:
- [ ] Does this rule match real biology?
- [ ] Could the player learn something wrong from it?
- [ ] Has the text been checked by the biology teacher?
- [ ] Is a sensitive topic (death, serious illness) handled with an appropriate tone?

**New facts in v4 to add to `docs/biology_to_check.md`:**
- Dendritic cells carry pathogen pieces to the lymph node, which starts adaptive immunity.
- Some viruses interfere with antigen presentation.
- Antibiotics kill good gut bacteria, which can make room for harmful ones.
- A smaller infectious dose (thanks to prevention) usually means a smaller infection.
- Memory cells make the second response faster; antigenic drift lets a changed flu partly escape them.
- Resistance spreads because antibiotics kill the sensitive bacteria and the resistant ones survive (selection).

---

## 23. Where the game stands (18 December 2026)

| Part | State |
|---|---|
| v3 2D prototype (Godot) | Built and online. Not continued. |
| Engine test (`game/Assets/EngineTest`, see `docs/engine-test.md`) | **Passed** on an Apple M4 Mac (19 December 2026). Editor: about 940 units at 159 fps. **Web build (9.6 MB): 60 fps (the browser's limit) with up to 1000 units in both Chrome and Safari.** Chrome showed the first frame 3.0 s after opening the page (served from the same Mac). Still to check: load time from GitHub Pages over school Wi-Fi. |
| v4 3D game (Unity) | **Step 1, core systems: first version built** (`game/Assets/Game`, see `docs/contracts.md`). Commander, fire/recall/hold, damage, regions with retreat, waves with calm and cough, mutation shop, data logging with CSV/JSON download, grey-box test map (menu **Pathogen Commander → Core**). Playtested and tuned. **Step 2.1, flu route: built** (menu **Pathogen Commander → Flu**): 9 areas in 3 acts going downhill, act banners, Ali's symptoms, nose hairs, mucus escalator, interferon, resident alveolar macrophages, the 9-choice flu mutation tree. Playtests 1-5 fixes (throws, fleeing, E to gather, Tab pause, reinforcements, momentum, body map, mutation screen in columns). **Step 2.2 started:** after playtest 6 the combat was rebuilt (2.2a): four guns that shoot your viruses, specials on right click, F strain switch, knife, points from infecting and killing (section 8.6). Then (2.2a, pushes 2-3) the immune cells got shooter-style attacks (section 9.2a), the Armour column, a harder knife, procedural animation, hit markers, mucus strands and droplet clouds. **Step 2.2b built:** fever from act 3, the antibiotic event (day 4), dendritic cells you can catch to delay adaptive immunity, the air-sac boss. Then the HA hook became an item on E (recall moved to R) and gun 1 got the budding burst. **Step 2.3 built on the `step-2.3` branch (not tested in Unity yet):** field-notes cards in the calm, Ali's patient log, the defeat line, the doctor's report, the encyclopedia, and a balance sheet (`docs/balance.md`, nothing changed yet). Next: test 2.3, then step 3 (playtests). |
| Design | This document |
| Biology check and teacher review | Not done |

**Dropped ideas:** the survivor-like game (v1), blocking the vaccine, the latent flu virus, an ability for viruses, cancer (shelved), the 2D top-down Pikmin-style camera (replaced by first person), the 4 January deadline and the one-class-period limit.

**Other files:** `docs/decisions.md` (builder's choices in detail), `docs/biology_to_check.md` (facts to check), `docs/contracts.md` (how the code parts fit together).
