# Biology review for the teacher

Pathogen Commander (TÜBİTAK 2204-A). Every biology fact the game uses, grouped by topic.
142 facts. Made from `biology_to_check.md` by `tools/teacher_doc.py`; the numbers match that file.

**How to check:** mark each line ✅ correct, ⚠️ needs changing (write what), or ❓ unsure.
"Where" says where a student meets the fact in the game, so you can judge if the wording fits a high-school student.

## 1. How viruses (and flu) copy themselves

*Learning goal 1 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 1 | Viruses can only multiply inside a host cell. | Viruses must infect cells; infected cells release new viruses. | | |
| 2 | An infected cell releases new viruses and then dies (it bursts). | Infected cells swell, release viruses, then burst. | | |
| 3 | New viruses released from a cell carry the same form as the virus that infected it (a mutant makes mutants). | Factories release units of the infecting form. | | |
| 37 | In infected tissue the virus keeps spreading: released viruses infect the neighbouring cells until the immune system clears the area. | Reinforcements walk up from areas you hold. | | |
| 43 | Flu viruses come in different shapes: mostly small round particles, but also long thread-shaped (filamentous) ones. | Gun 1 (round virions) and gun 3 (filament virions). | | |
| 44 | Flu particles can stick together in clumps (aggregates). | Gun 2 (virus clump, shotgun). | | |
| 45 | Flu also makes defective particles that can't infect a cell on their own but carry the same surface proteins, so the immune system still reacts to them. | Gun 4 (decoys that immune cells chase). | | |
| 64 | New flu viruses leave an infected cell by budding: they push out through the cell membrane and take a piece of it as their coat. One infected cell releases many new viruses (often said to be hundreds to thousands). | Budding burst (right click, gun 1): the rifle fires much faster for a moment. Also: a small bud pops on the infected cell's surface each time a new virus leaves it. | | |
| 87 | A flu-infected cell starts releasing new viruses within hours; flu often starts suddenly. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 97 | The flu virus has 8 pieces of RNA as its genes, a fatty envelope, and the surface proteins hemagglutinin (HA) and neuraminidase (NA); it needs a cell to make copies. | Encyclopedia / field notes: Flu virus. | | |

## 2. Flu's own proteins

*Learning goals 1 and 6 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 29 | Flu's neuraminidase helps the virus get through mucus and frees new viruses from the cell surface. | Neuraminidase boost and Quick release mutations. | | |
| 30 | Flu's NS1 protein blocks the cell's interferon response. | NS1 blocker mutation. | | |
| 31 | Some flu strains make PB1-F2, a protein that harms immune cells. | PB1-F2 mutation: macrophages that eat a virus get hurt. | | |
| 32 | Some flu strains bind receptors found mostly deep in the lungs, which makes the disease more severe. | Deep-lung grip mutation. | | |
| 38 | Hemagglutinin (HA) on the flu virus binds sialic acid receptors on the cell to get in. | HA hook (E, an item). | | |
| 39 | Neuraminidase (NA) cuts through mucus (and frees new viruses). | NA spray (right click, gun 4; also fact 29). | | |
| 40 | PB1-F2 harms immune cells; NS1 blocks interferon. | PB1-F2 slam (gun 2) and NS1 silencer (gun 3) (also facts 30-31). | | |
| 54 | The flu M1 protein forms a layer under the envelope that holds the particle together. | M1 matrix armour (+health). | | |
| 55 | Flu can add sugar chains (glycans) to hemagglutinin, which hide parts of it from antibodies. | Glycan shield armour (less antibody damage). | | |
| 56 | The flu protein PA-X shuts down the host cell's own gene expression, which dampens the immune alarm. | PA-X shutoff armour (immune cells notice you later). | | |
| 84 | Blocking the interferon alarm with NS1 buys flu time before the body reacts. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 85 | Flu medicines such as oseltamivir block neuraminidase, so new viruses stay stuck on the cell they came from. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 86 | PB1-F2 can kill immune cells; some studies link it to more severe illness. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 88 | Human flu mostly binds receptors in the nose and throat; bird flu prefers receptors deep in the lungs, making people sicker but spreading between people less easily. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 89 | M1 is the most common protein in a flu particle and holds its shape from the inside. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 90 | Over the years, real flu (e.g. H3N2) has added sugar chains to its hemagglutinin, which helps it hide from antibodies. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 91 | PA-X shuts down the infected cell's own protein making, which weakens the cell's alarm. | Doctor's report on the end screen (`DoctorReport.cs`). | | |

## 3. Mutation, drift and vaccines

*Learning goal 6 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 9 | A mutation that changes the surface shape lets a virus partly escape antibodies (antigenic change). | Mutant virus form. | | |
| 10 | A flu shot makes antibodies against that year's strain ready before infection. | "Vaccinated Ali" option: antibodies from day 1 against the normal form. | | |
| 23 | Memory cells make the second response faster; antigenic drift lets a changed flu partly escape them. | (planned: not in the game yet) | | |
| 33 | Antigenic drift keeps adding up, so a second drift makes a third shape that antibodies don't know. | Second drift mutation (third virus form). | | |
| 78 | Flu viruses change all the time (small changes in their genes). | Patient log (news ticker), `NewsSettings`. | | |
| 83 | The flu vaccine is updated every year because flu's surface keeps changing (antigenic drift). | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 92 | Most healthy people get over flu in less than two weeks; the flu vaccine lowers the chance of getting sick; a vaccine trains the body before the real virus comes. | Doctor's report on the end screen (`DoctorReport.cs`). | | |
| 98 | Small copying mistakes change flu's surface proteins (antigenic drift), so antibodies for the old shape fit badly. | Encyclopedia / field notes: Mutant flu virus. | | |
| 99 | Flu drifts every year, so people can catch flu again and the vaccine is updated every year. | Encyclopedia / field notes: Drifted flu virus. | | |

## 4. The airway and the first lines of defence

*Learning goal 3 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 12 | Mucus and cilia move trapped particles back out of the airway (mucociliary clearance). | Mucus floor pushes you toward the nostril. | | |
| 13 | Coughing throws pathogens out of the airway, and an infected airway makes you cough more. | Cough event, more likely the more cells are infected. | | |
| 14 | The airway lining repairs itself: cells destroyed by the immune system are replaced by new healthy cells. | Cells killed by killer T cells grow back after about 40 s. | | |
| 15 | The turbinates are three ridges inside the nasal cavity. | Grey-box nasal cavity. | | |
| 16 | The vocal folds narrow the airway at the voice box (larynx). | Narrow voice box region. | | |
| 17 | The windpipe (trachea) is held open by rings of cartilage. | Rings in the windpipe region. | | |
| 25 | Nose hairs trap particles breathed in. | Nostril: viruses fired through the hairs get caught. | | |
| 26 | The airway goes downward: nose → throat → voice box → windpipe → bronchi → bronchioles → air sacs. | Map order and its three levels going down. | | |
| 27 | Cilia move mucus up the windpipe and out (the "mucus escalator"). | Windpipe mucus pushes viruses back toward the nose. | | |
| 35 | The right main bronchus is wider (and steeper) than the left. | Right branch is wider on the map. | | |
| 41 | The carina is the ridge where the windpipe splits into the two main bronchi. | A pillar named "Carina" at the split. | | |
| 42 | The airway wall is lined with cells (epithelium), the cells the flu virus infects. | The HA hook can grab the wall as well as single cells. | | |
| 57 | Airway mucus is a sticky gel that can form strands. | Hanging mucus strands that slow you. | | |
| 58 | Fast-moving air over the wet airway lining breaks it into tiny droplets (how flu droplets form). | Droplet clouds that blur your view. | | |
| 59 | A higher body temperature (fever) slows how fast the flu virus copies itself. | Fever: infected cells make viruses at 60% speed. | | |
| 60 | The temperatures used: fever starts at about 38.3 °C and can rise to about 40 °C with flu. | Fever ticker lines. | | |
| 93 | Coughing is a reflex that blasts mucus out of the airway; it protects the lungs but spreads flu in droplets. | Encyclopedia: Cough. | | |
| 95 | In a fever, the brain raises the body's temperature in answer to immune signals; many microbes copy worse when warmer, and some immune cells work better. | Encyclopedia: Fever. | | |

## 5. Innate immunity: fast and general

*Learning goal 4 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 4 | Macrophages swallow pathogens (phagocytosis). They are big and slow. | Macrophage unit. | | |
| 5 | Neutrophils are the first responders: fast, numerous, short-lived. | Neutrophil unit (dies after about 35 s; in defense, about one wave). | | |
| 28 | An infected cell releases interferon, which warns neighbouring cells so they resist infection for a while. | Cells near an infected cell turn bluish and can't be infected for a while. | | |
| 34 | Alveolar macrophages live in the air sacs and clear what gets there. | Big resident macrophages in the air sacs. | | |
| 46 | Flu can infect some immune cells, such as macrophages, and harm them. | A virus that hits an immune cell infects and damages it. | | |
| 48 | Neutrophils release granules full of killing proteins (degranulation). | Neutrophil "shotgun" granule burst. | | |
| 49 | Neutrophils can throw out sticky webs of DNA (NETs) that trap and kill microbes, including viruses. | NETs slow you and trap and damage viruses. | | |
| 51 | Mast cells in the airway lining release histamine, which makes the tissue swell (inflammation). | Mast cell histamine blast that throws you back. | | |
| 52 | Macrophages engulf (phagocytose) what they catch. | Macrophages grab and hold you. | | |
| 62 | Macrophages release signals (cytokines) that call neutrophils to the place of infection. | The boss calls neutrophils. | | |
| 63 | The boss is a "giant" alveolar macrophage: real alveolar macrophages are much smaller; the size is a game exaggeration. Please check that this is acceptable. | Air-sac boss. | | |
| 65 | Neutrophils are the most common white blood cells in the blood and the first to arrive at an infection; they swallow microbes, release granules, can throw out NETs (webs of their own DNA), and live only a short time. Dead neutrophils are a big part of pus. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 66 | Macrophages grow from monocytes that leave the blood; they swallow and digest microbes and dead cells (phagocytosis) and release cytokines that call more immune cells. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 67 | Alveolar macrophages live in the air sacs before any infection, clean up dust, microbes and dead cells, and are among the first cells to fight flu deep in the lungs. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 68 | A real alveolar macrophage is about 20 micrometres across. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 72 | Mast cells sit near surfaces such as the airway lining, release histamine that makes small vessels leak and tissue swell, and are the cells behind allergy symptoms. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 94 | Interferon is an alarm signal released by infected cells; neighbouring cells switch on defences that make it harder for the virus to copy itself. | Encyclopedia: Interferon. | | |

## 6. Adaptive immunity: slower but specific

*Learning goal 4 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 6 | Killer T cells destroy infected cells, not free viruses. | Killer T unit targets infected cells only. | | |
| 7 | Adaptive immunity (killer T cells, antibodies) takes several days to develop. | Killer T from day 5, antibodies from day 6. | | |
| 8 | Antibodies are specific: they bind one shape (antigen) strongly and others weakly or not at all. | Antibodies hit their target form hard, others at 10%. | | |
| 19 | Dendritic cells carry pathogen pieces to the lymph node, which starts adaptive immunity. | Dendritic cell (step 2.2b): catch it before the lymph node. | | |
| 20 | Some viruses interfere with antigen presentation. | (planned: not in the game yet) | | |
| 47 | Killer T cells recognise infected cells, not free virus particles. | Killer T cells ignore decoys. | | |
| 50 | Plasma cells are B cells that have turned into antibody factories; many sit in the airway lining. | Plasma cell "sniper" that fires antibodies. | | |
| 53 | Killer T cells move to and kill infected cells quickly. | Killer T "assassin" that dashes to infected cells. | | |
| 61 | Catching (killing) the dendritic cell before it reaches the lymph node delays the adaptive response; some real viruses interfere with this step. | Each caught dendritic cell delays adaptive cells by a day (also fact 19). | | |
| 69 | Killer (CD8) T cells come several days into a first infection, don't attack free viruses, recognise virus pieces shown on an infected cell's surface and make that cell destroy itself. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 70 | Antibodies are Y-shaped proteins made by plasma cells; each fits one shape (e.g. a spot on hemagglutinin); they block viruses from entering cells and mark them for other immune cells. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 71 | A B cell that meets its matching shape multiplies, and many copies become plasma cells; a plasma cell can release thousands of antibodies per second; this takes days in a first infection. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 73 | Dendritic cells carry virus pieces to a lymph node and show them to T cells; only then can targeted killer T cells and antibodies be made. A real body has very many dendritic cells. | Field notes card (step 2.3, `TeachingTexts.cs`). | | |
| 80 | Lymph nodes (e.g. the glands in the neck) can swell while they are busy with an immune response. | Patient log (news ticker), `NewsSettings`. | | |

## 7. Antibiotics

*Learning goal 5 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 11 | Antibiotics have no effect on viruses. | Viruses take 0 damage from antibiotics. | | |
| 21 | Antibiotics kill good gut bacteria, which can make room for harmful ones. | (planned: not in the game yet) | | |
| 24 | Resistance spreads because antibiotics kill the sensitive bacteria and the resistant ones survive (selection). | (planned: not in the game yet) | | |
| 96 | Antibiotics kill bacteria or stop them growing; they don't work on viruses; unneeded use helps bacteria become resistant. | Encyclopedia: Antibiotics. | | |

## 8. Symptoms, spreading and care

*Learning goal 2 (design document section 17).*

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 18 | Symptoms in order of spread: sneezing (nose) → hoarse voice (voice box) → dry cough, sore throat (windpipe). | News ticker lines when regions are captured. | | |
| 22 | A smaller infectious dose (thanks to prevention) usually means a smaller infection. | (planned: not in the game yet) | | |
| 36 | Symptom order used: sneezing, runny/stuffy nose, blocked nose, sore throat, hoarse voice, dry cough, tight chest, short of breath, high fever in bed. | News lines when each area is captured. | | |
| 74 | Flu spreads in droplets, so keeping distance from a sick person lowers the chance of catching it. | Patient log (news ticker), `NewsSettings`. | | |
| 75 | Rest and drinking fluids are the usual advice for people with flu. | Patient log (news ticker), `NewsSettings`. | | |
| 76 | The muscle aches in flu come mostly from the immune system's signals (cytokines), not from the virus infecting the muscles. | Patient log (news ticker), `NewsSettings`. | | |
| 77 | Coughing into your elbow and washing hands help protect the people around you. | Patient log (news ticker), `NewsSettings`. | | |
| 79 | Flu that reaches the lungs can lead to pneumonia; doctors listen to the chest to check. | Patient log (news ticker), `NewsSettings`. | | |
| 81 | A sore throat, losing appetite, and chills (shivering) with a rising fever are common flu symptoms. | Patient log (news ticker), `NewsSettings`. | | |

## 9. Short game lines that repeat facts above

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 82 | Defeat lines: macrophages eat microbes whole (phagocytosis); antibodies stick to the virus surface so it can't enter a cell; killer T cells target infected cells; neutrophils arrive first and in huge numbers. | Defeat line at the end of a lost match (`LossCauses`). | | |

## Not sorted yet

| # | Fact | Where in the game | ✅ ⚠️ ❓ | Note |
|---|---|---|---|---|
| 100 | Viruses multiply inside the body's own cells, where neutrophils and macrophages can't reach them; killer T cells find infected cells and kill them, which stops new viruses being made there (the body sacrifices some of its own cells). | Defense mode: killer T cells remove infected cells and the healthy-cell bar drops a little; doctor's report. | | |
| 101 | Neutrophils and macrophages (innate cells) are ready at once; killer T cells and antibodies (adaptive) take several days to get ready the first time. | Defense mode: killer T cells can be bought from day 5, antibodies from day 6. | | |
| 102 | A healthy person's immune system usually clears flu in about a week. | Defense mode: 7 days of waves; doctor's report after a win. | | |
| 103 | New neutrophils keep arriving from the blood during an infection. | Defense mode: free neutrophils every day. | | |
| 104 | The lymph nodes in the neck collect what comes from the nose and throat; that is where T and B cells meet the virus pieces. | Defense mode: the lymph node (green ball) sits at the throat. | | |
| 105 | Killer T cells and antibodies are only made after virus pieces reach a lymph node, and it takes days; antibodies made for one form fit a changed form badly. | Defense mode: carry a sample to unlock them from the next day; antibodies are made for the forms you carried. | | |
| 106 | A fever slows how fast viruses copy themselves but costs the body a lot of energy. | Defense mode: F fever (factories at 60%, drains energy). | | |
| 107 | Antibiotics don't work on flu; there are separate antiviral medicines for flu. | Defense mode: the antibiotic in the shop does nothing; doctor's report. | | |
| 108 | A flu shot gives the body antibodies (and memory cells) for the strains in the vaccine, ready before the real infection. | Defense mode, vaccinated Ali: you start with antibodies for the normal flu form. | | |
| 109 | Killer T cells often recognise parts inside the flu virus that change less than its surface, so they still help against a drifted flu that antibodies miss. | Defense card: Drifted flu ("Killer T cells and the innate cells still work"). | | |
| 110 | The airway lining grows back after infected cells are destroyed (it takes some time). | Defense: cells removed by killer T cells come back after a while; defense card: killer T cell. | | |
| 111 | Flu spreads in droplets of different sizes: big droplets land in the nose and throat, tiny ones (aerosols) can be breathed further down, into the windpipe and lungs. | Defense mode: from day 3, part of each wave lands deeper in the airway instead of at the nose. | | |
| 112 | The turbinates (bony ridges) split the nasal cavity into three passages (meatuses) and give the nose a big surface to warm and wet the air. | Flu v2 map: the nasal cavity has three floors joined by ramps. | | |
| 113 | The epiglottis closes the way into the windpipe when you swallow, so food goes down the food pipe. | Flu v2 map: every 20-30 s Ali swallows; the flap closes the way to the voice box and things slide toward the food pipe. | | |
| 114 | The vocal folds open wide when you breathe in and close to make sounds (and before a cough). | Flu v2 map: the folds open on the in-breath, narrow on the out-breath and shut when Ali talks. | | |
| 115 | The windpipe is held open by C-shaped rings of cartilage, open at the back, where a softer wall lies against the food pipe. | Flu v2 map: the rings stick out as ledges and grapple points. | | |
| 116 | The right main bronchus is wider, shorter and steeper than the left. | Flu v2 map: the right bronchus is a steep slide. | | |
| 117 | The left main bronchus passes close to the heart. | Flu v2 map: the heart beats next to the left bronchus and shoves you when you're close. | | |
| 118 | The air sacs (alveoli) grow and shrink as you breathe in and out; air flows into the lungs when you breathe in and out when you breathe out. | Flu v2 map: the air pushes you deeper on the in-breath and back on the out-breath; the air sacs swell. | | |
| 119 | *(Check needed)* Flu that gets swallowed doesn't infect you through the stomach: flu infects the cells of the airway. | Flu v2 map: the food pipe is a dead end; viruses there are lost. | | |
| 120 | *(Check needed)* The heart beats faster with fever: roughly 10 more beats a minute for each degree above normal. | Every map: the heartbeat you hear (and the heart wall in Flu v2) speeds up while Ali has a fever. | | |
| 121 | *(Check needed)* Very few norovirus particles are enough to make someone sick: as few as about 18. | Norovirus route: you start with 18 viruses. | | |
| 122 | Norovirus spreads from person to person mostly through the mouth: hands, surfaces and food touched by unwashed hands (the fecal-oral route), and vomit. | The route starts on a toilet door handle and goes hand → mouth. | | |
| 123 | The spots people miss most when washing their hands are the fingertips, the thumbs, between the fingers and under the nails. A quick rinse with water takes off fewer germs than washing with soap for about 20 seconds. | Hand washing: viruses hiding by the thumb, between the fingers and under the nails survive a quick rinse; only the nails survive a proper wash. | | |
| 124 | Alcohol hand gel works less well against norovirus than washing with soap and water. | Encyclopedia card "Hand washing", doctor's report, patient log. | | |
| 125 | Norovirus survives stomach acid: its protein shell has no fatty envelope and stays stable in acid. An enveloped virus like flu would not. | Acid pools in the stomach don't hurt norovirus. | | |
| 126 | Norovirus infects the cells lining the small intestine (on the villi). When the infected cells die, the villi get shorter and the gut takes in less water. | Body cells only in the duodenum, jejunum and ileum, between villi. | | |
| 127 | Norovirus symptoms: nausea, vomiting, watery diarrhea and stomach cramps, sometimes a low fever and aches. People get sick 12-48 hours after swallowing it and usually get better in 1-3 days. | Ali's symptom lines; a low fever (up to about 38.6 C) in act 3; doctor's report. | | |
| 128 | In the gut, most antibodies are IgA, made by plasma cells in the gut wall. Peyer's patches are lumps of immune tissue in the wall of the ileum that sample what passes by. | Gut waves (antibodies, plasma cells); a Peyer's patch with macrophages in the ileum. | | |
| 129 | Vomit and diarrhea from a person with norovirus contain huge numbers of viruses and spread it. People should stay home until two days after their symptoms stop. | Vomiting and diarrhea throw your viruses out; ticker and encyclopedia lines. | | |
| 130 | Norovirus can survive on surfaces for days to weeks, and many cleaners don't kill it; bleach does. | Tough shell armour; patient log. | | |
| 131 | New norovirus variants (mostly GII.4) appear every few years. The part of the shell that changes most, the P2 tip, is where antibodies grab. | New variant form; Changing tip armour. | | |
| 132 | *(Check needed)* Some norovirus strains copy themselves better with bile around (found in lab-grown gut tissue). | Bile boost mutation. | | |
| 133 | Norovirus attaches to sugars on gut cells (histo-blood group antigens, HBGAs). People who don't make these sugars in their gut resist many strains. | Sugar grip mutation. | | |
| 134 | *(Check needed)* Some norovirus proteins slow down what the infected cell sends out, which may weaken its alarm (interferon) signals. | Quiet alarm mutation. | | |
| 135 | *(Check needed)* There is no approved norovirus vaccine yet (vaccines are being tested). | Doctor's report; the start screen's box is hand washing, not a vaccine. | | |
| 136 | Peristalsis: waves of muscle squeezing push food one way along the food pipe and the gut, even upside down. | Push zones in the food pipe and the small intestine. | | |
| 137 | The pyloric sphincter, a ring of muscle at the stomach's exit, opens a little at a time to let food into the small intestine. | A door at the stomach's exit that opens every few seconds. | | |
| 138 | *(Check needed)* Norovirus can leave cells in clusters wrapped in a small bubble (vesicle). | Gun 2 "Vesicle cluster" (biology line). | | |
| 139 | *(Check needed)* Infected cells also make empty norovirus shells with no genes inside, which can't infect. | Gun 4 "Empty shells" (decoys). | | |
| 140 | Diarrhea happens when the damaged gut lining can't take water back in, so the gut empties fast. Losing water is the main danger, so people should drink. | Diarrhea event; patient log. | | |
| 141 | Behind the nose, the adenoid (a lumpy cushion of immune tissue) sits on the roof, and the tube to the middle ear (the Eustachian tube) opens in the side wall. | Landmarks at the back of the nose: a lumpy cushion on the roof and a lit pocket in the right wall. | | |
| 142 | The patch that smells (the olfactory lining) is on the roof of the nasal cavity and looks yellowish. | The roof above the upper passage is tinted yellow. | | |

---

Checked by: ____________________   Date: ____________
