# How the code fits together

The code contracts from design doc section 15, as built. Code is in `game/Assets/Game/Scripts`, one folder per part.

## The parts

| Folder | What's in it |
|---|---|
| `Core/` | `EventBus` (global events), `GameEvents` (every event type), `GameTypes` (enums), `GameInput` (all keys), `GameSession` (one match: front line, mutations, win/lose), `Radio` / `Ticker` |
| `Data/` | ScriptableObjects: `UnitDefinition`, `MutationDefinition`, `CommanderSettings`, `MatchRules`, `WaveSettings`, `GameConfig` |
| `Combat/` | `Damage.Deal`, the one shared damage function, plus `DamageInfo` and `IDamageable` |
| `Units/` | `Unit` (base), `PathogenUnit` (your army), `ImmuneCell` (immune system), `HostCell` (body cells and factories), `Army` (orders and counts), `UnitVisuals` |
| `Commander/` | `Commander` (movement, health, respawn, hook pull and slam moves), `CommanderOrders` (guns 1-4, fire, F strain, R recall, hold, knife), `CommanderWeapons` (the HA hook item on E, and right-click specials: budding burst, NA spray, PB1-F2 slam, NS1 silencer), `CommanderLauncher` (the arm you see, knife) |
| `World/` | `Region` (areas and control), `RuntimeNavMesh`, `MucusZone`, `NoseHair` (catches fired viruses) |
| `Waves/` | `WaveDirector` (days, waves, calm, cough) |
| `Logging/` | `MatchRecord`, `MatchLogger`, `FileDownload` (+ `Plugins/WebGL/FileDownload.jslib`) |
| `UI/` | `GameUI`: start screen, HUD, Tab panel, pause, end screen (placeholder IMGUI) |

## Contract 1: damage
Every hit goes through `Damage.Deal(target, new DamageInfo(type, amount, source, antibodyForm))`.
- The target's own resistances come from its `UnitDefinition.damageMultipliers` (0 = immune). Viruses have `Antibiotic = 0`.
- The shared rules live in `Damage.Deal`: antibodies hit any form other than their own at `MatchRules.antibodyOffTargetMultiplier`.
- Body cells only take `KillerT` damage, and only while infected.

## Contract 2: unit tags
`UnitDefinition.team` (Red/Blue), `microbeType` (Virus/Bacteria/Parasite/Immune) and the definition itself as the form (`formId` in logs).

## Contract 3: regions
`Region.All`, `Region.At(position)`, `region.Control` (0-1), `region.State` (Enemy/Contested/Captured), `region.IsOpen`, `region.IsFront`.
Each region also has `act` (1-3, shows the act banner when it changes), `lowerAirway` (Deep-lung grip counts there) and optional resident immune cells (`residentImmune`, `residentCount`) that stay home and patrol.
Events: `RegionCaptured`, `RegionLost`, `RetreatStarted`, `FrontAdvanced`. `GameSession` moves the front line and runs the retreat.

## Contract 4: events
`EventBus.Subscribe<T>(handler)` in `OnEnable`, `EventBus.Unsubscribe<T>(handler)` in `OnDisable`, `EventBus.Publish(new T { ... })`.
All event types are in `Core/GameEvents.cs`. The HUD, ticker, radio and `MatchLogger` only learn things from events.

## Contract 5: numbers in data
Every number is a field on a ScriptableObject in `game/Assets/Game/Data`. The menu **Pathogen Commander → Core → Create core test scene** creates missing assets and never overwrites existing ones, so tuning is safe.

## Contract 6: mutations
A `MutationDefinition` only holds numbers (unlocks a form, factory speed, faster first release, extra releases, extra releases deep in the lungs, mucus resistance, interferon block, damage to phagocytes) plus `requires` and `excludes`. `GameSession.Buy` adds it to `GameSession.Mods` (`MutationModifiers`), and the code that cares reads `Mods`: `HostCell` (factory, interferon), `MucusZone`, `ImmuneCell` (PB1-F2). A new effect = a new field + one line where it applies.

## Contract 7: interferon
When a cell gets infected it warns healthy cells within `MatchRules.interferonRadius` for `interferonDuration` (both × `Mods.InterferonFactor`). Warned cells use the Warned material and `IsInfectable` is false until `ProtectedUntil`.

## Contract 8: guns and specials
Numbers in `WeaponSettings` (Game config → Weapons; defaults if empty): `guns[]` (one `GunSettings` per key 1-4: pellets, spread, speed, range, cooldown, damage, pierce, lobbed, decoy, and `special`) and the special numbers. `GameSession.IsGunUnlocked(i)` (all open for now) and `IsWeaponUnlocked(k)` (true when an unlocked gun carries that special; the hook is the E item, open while `WeaponSettings.hookStartsUnlocked`). `CommanderWeapons.BuddingActive` divides the gun cooldown by `buddingFireRate`. New `WeaponKind`s go at the end of the enum (assets store the number). Every shot takes a `PathogenUnit` that is with the commander: `PathogenUnit.Shoot(from, dir, gun)` flies straight and checks the segment against `Unit.Blue` by hand (units have no colliders), dealing `DamageType.Infection`; `LaunchDecoy` lobs and turns into `State.Decoy` (stays put, more health, then removed). `ImmuneCell` goes for `PathogenUnit.NearestDecoy` first (not killer T). `CommanderWeapons` does the specials through existing pieces: `Commander.StartPull/StartSlam/StartLeapSlam`, `MucusZone.Clear`, `HostCell.ReleaseNow/Silence`, `ImmuneCell.Stagger`, and `Unit.Die` for the slam (not for `UnitDefinition.isBoss`). Mutation points: `GameSession` adds `MatchRules.pointsPerCellInfected` per `CellInfected` and `UnitDefinition.pointsOnKill` per dead Blue unit.

## Adding things
- **A new immune cell:** Assets → Create → Pathogen Commander → Unit, pick a behaviour, add it to Wave settings → Entries.
- **A new mutation:** Assets → Create → Pathogen Commander → Mutation, add it to the Game config's Mutations list.
- **A new region:** an empty object with a BoxCollider and a `Region`; set its order, rally point, gate and spawn points. Put body cells (spheres with `HostCell`) inside its box, but not under the Level object.
- **The flu map:** menu **Pathogen Commander → Flu → Create flu route scene** rebuilds `Scenes/Flu.unity` (build index 0) and the flu data (`Game config (flu)`, `Data/Mutations`). It is a grey-box: reshape it in the editor, but note that running the menu again replaces the scene.
- **The body map (HUD):** set `Region.bodyMapPoints` (0-1 on a front view of the head and chest). Regions without points don't show; a scene with none hides the map.

## Contract 9: immune attacks, armour, mucus strands (playtest 6)
- `UnitDefinition.attack` (`EnemyAttack`) picks how an immune cell fights the commander; its numbers are under "Fighting the commander". `ImmuneCell.UpdateAttack` winds up (`Charge01`, aim line), then fires `ImmuneShot` (granule, antibody, histamine, NET) or grabs (`Commander.Grab/Release`). `ImmuneCell.Stagger` cancels an attack and releases a grab. `ImmuneBehavior.Shooter` cells keep their distance and never melee.
- `Commander`: `MaxHealth` (with armour), `Knockback`, `Slow(factor, seconds)` / `SpeedFactor`, `Grab`, `Release`, `Heal`. The hook releases a grab.
- Armour is mutation data: `commanderHealthBonus`, `unitHealthBonus` (also applied to living units on purchase), `antibodyShield` (in `Damage.Deal` for the red team), `stealth` (`Mods.NoticeFactor` on immune cells' aggro and reach).
- `MucusZone` creates `MucusStrand`s (slow the commander; `DissolveNear` for NA spray) and `DropletCloud`s (`DropletCloud.Blur` for the HUD) at Start, with a fixed seed. `NetTrap.ClearNear` for the NA spray and the slam.
- Editor: `CoreTestSetup.Upgrade(unit, ...)` applies playtest 6 values once to units made earlier (`dataVersion`), then leaves them to the team.
- Animation: `Unit.LateUpdate` squashes, stretches and bobs every unit (`AnimVelocity`, `ExtraScale` overrides); `Effects.Burst` for deaths, `Effects.Hit` for the crosshair hit marker.
- Effects are pooled (`Effects.Pop`, `Effects.Sparks`; capped at 120 pops and 160 sparks, extra ones are skipped). `Effects.FloatText(position, text, colour)` puts a word that floats up, drawn by GameUI (used for the "+0.5" mutation points over killed immune cells).
- Camera: `CameraShake` is static. `Add(trauma)` for shake, `Recoil(degrees)` for gun kick (`RecoilFor(gun)` works it out from the gun's cooldown and pellets), `FovPunch(degrees)`. `Commander` builds the eye pose once a frame through `CameraShake.Apply` (mouse look, shake, recoil, head bob, landing dip, sprint and hook field of view, the knocked-out camera); nothing else sets the eye's position, rotation or FOV. `CameraShake.Strength` (PlayerPrefs `shake`) scales all of it.
- Hits on the commander that have a source (`DamageInfo.source` is a component) are kept in `Commander.HurtMarks` for the red direction marks on the HUD.

## Contract 10: act 3 events (step 2.2b)
- `BodyEvents` (added to the GameSession object at Awake): fever (`HostCell.FactorySpeed`, `FeverChanged`), the antibiotic event (`AntibioticGiven`, damage type Antibiotic through `Damage.Deal`), dendritic results (`DendriticGotSample/Caught/Escaped`, `WaveDirector.DelayAdaptive`), the boss (`GameConfig.boss`, `BossAppeared/Defeated`, `BossGuards(region)` checked by `Region.Update` before capture). Numbers in Wave settings ("Adaptive immunity and the dendritic cell", "Fever and medicine").
- `ImmuneBehavior.Carrier` = dendritic cell (`ImmuneCell.CarryingSample`). `UnitDefinition.summonUnit/Count/Interval` for bosses. `WaveDirector.FirstDayOf(entry)` applies the adaptive delay to entries from `adaptiveFromDay`.
- `BannerMessage` shows a banner from anywhere. The match record and CSV gain `dendritic_escaped`, `antibiotic_event`, `boss_defeated` (at the end of each row; `dendritic_caught` now counts).

## Contract 11: web build and test shortcuts
- `GameBuild` (editor): builds only `Assets/Game/Scenes/Flu.unity` for WebGL with Brotli, decompression fallback and data caching, into `Builds/Game`, writes `build_info.txt` (size, date, commit) and zips it to `Builds/PathogenCommander-web.zip` with `index.html` at the top. `BuildFromCommandLine` for batch mode exits with code 1 on failure.
- Materials made only at runtime can lose shader variants in a build. See-through things use `UnitVisuals.TransparentMaterial`, which copies `GameConfig.transparentMaterial` (a saved transparent URP Lit asset, "See-through.mat", made by the setup menus). `UnitVisuals.MakeTransparent(material)` is the one place that switches a material to transparent.
- `DebugKeys` is compiled only in the editor (`#if UNITY_EDITOR`, added by `GameSession.Awake`). It uses `GameInput.DebugKeyDown(8..11)`, `Region.DebugCapture(form)` and `WaveDirector.DebugEndWave()`; nothing in a build calls those.

## Contract 12: teaching texts (step 2.3)
- `UnitDefinition.longCardText`: the "field notes" card. `GameUI` queues a unit when it is first met and shows the queue one by one in the calm. Texts are filled by `Editor/TeachingTexts.cs` (only where empty).
- `PatientLog` (added to the GameSession object at Awake) turns events into ticker lines from `GameConfig.news` (`NewsSettings`; built-in defaults when empty). Use `Ticker.Post` for exact one-off lines; add a list to `NewsSettings` for lines that should vary.
- `LossCauses` (added at Awake) counts how Red units died and factories lost to killer T cells; `GameSession.EndMatch` adds `Sentence()` to a loss reason. `DoctorReport.Lines(record)` makes the 3 end-screen lines.
- `Encyclopedia` (added at Awake) builds entries from the config (player forms, wave units, dendritic cell, boss, cells already in the level) plus body events, and saves met ids in PlayerPrefs (`encyclopedia_met`). Texts come from `longCardText` (else `cardText`). New logged columns at the end of the CSV: `calm_cards_shown`, `defeat_cause`, `encyclopedia_cards_opened`.
- `Achievements` (added at Awake): ids in `Achievements.All`; earned ids and best times in PlayerPrefs per participant code (`achievements_<CODE>`, `record_<CODE>_<route>_<normal|secret>`). `GameSession.EndMatch` calls `MatchEnding(result)` before publishing `MatchEnded`. `GameSession.IsGunUnlocked` also accepts `GunSettings.unlockAchievement`.
- `Sfx` (added at Awake): `Sfx.Play(SfxId)` for sounds without a place, `Sfx.PlayAt(SfxId, position)` for 3D ones; both skip a sound played again within `minGap`. Most sounds come from events (`GunFired`, `SpecialUsed`, `UnitDied`, `CellInfected`...). `GameConfig.sounds`: real clips named like an `SfxId` replace the placeholders. Volume: `Sfx.Volume` (PlayerPrefs `volume`).
- `GunFired` (one trigger pull, `gun` 0-3) and `SpecialUsed` (`WeaponKind`) are logged as `guns_fired` / `specials_used`.

## Contract 13: defense mode (plan_step_4.md parts 1-3)
- `GameSession.Mode` / `IsDefense`, set by `StartMatch(code, vaccinated, mode)`. In defense, `WaveDirector`, `BodyEvents` and `PatientLog` are switched off, `Region` only measures control, and mutation points, retreats and the front line are not used.
- `DefenseMode` (added at Awake) runs the match: days, flu waves from `GameConfig.defense` (`DefenseSettings`), energy, the shop (`Buy`, `WhyCantBuy`), the healthy-cell measure (`Healthy01`), win and lose. `DefenseMode.Active` is true while a defense match runs.
- Your cells are `ImmuneCell`s with `Allied = true` (made by `DefenseMode.SpawnAlly`): they follow the commander (`FollowCommander`), guard a spot (`HoldAt`), can be thrown (`Launch`), only fight within `followLeash` of where they were told to be, and never attack the commander.
- Viruses in defense call `PathogenUnit.StartSeeking()`; with nothing to infect nearby they walk deeper (`DefenseMode.DeeperPoint`). Infected cells release viruses that seek at once.
- `DefenseOrders` (on the commander, defense only) handles 1-4, left click, R, G and Q; `CommanderOrders` and the gun specials sit defense out (the E hook still works).
- Achievements: a defense win earns `antibody_hero` only; records stay attack-only. Defense opens on the start screen after an attack win (`Achievements.HasWon`), always in the editor.
- `LymphNodeCarry` (added by `DefenseMode.Begin`): samples drop from viruses your side destroys; `Carried` holds the forms delivered; `AdaptiveReadyDay` is the day after the first delivery. `DefenseMode.WhyCantBuy` checks `needsCarry` and that day. Antibodies get `FixedAntibodyForm` = `BestCarriedForm()`.
- Fever in defense: `DefenseMode.ToggleFever` (F) sets `HostCell.FactorySpeed` and publishes `FeverChanged`; it is reset when the match ends. The antibiotic: `DefenseMode.GiveAntibiotic` publishes `AntibioticGiven { unitsHurt = 0 }`.
- Waves come in at `session.commanderStart` (the nose); from `deepLandingFromDay`, a `deepLandingShare` of each wave lands next to a random cell in an area from the throat on (`DefenseMode.DeepLandingRegion`).
- `DefenseMode.AgingPaused`: while true (defense, `ageOnlyInWaves`, not in a wave) allied cells with a lifetime push their end back, so they only age during waves.

## Contract 14: gun unlocks (design 8.6)
- `WeaponSettings.gunsFromAchievements` (off by default): when off, `GameSession.IsGunUnlocked` is always true. When on, a gun is open if `startsUnlocked`, or its `unlockAchievement` is earned (`Achievements.Has`).
- `GameSession.GunUnlockHint(i)` is the "Earn ..." line for a locked gun; `GameSession.OpenGuns()` gives "1;2;4" for the CSV column `guns_open` (attack matches only).
- `Achievements.OpensGun(id, out key)`: the gun an achievement opens (null when the switch is off). `Earn` adds it to the banner and the radio.
- `WeaponSettings.SuggestedUnlocks` is Claude's pick; the flu setup menu copies it only into guns that have no `unlockAchievement` yet. `OnValidate` warns about ids that aren't in `Achievements.All`.

## Contract 15: editor self-test
- `SelfTest` (editor only, `#if UNITY_EDITOR`) plays a match by itself when the menu **Pathogen Commander → Self-test** asks for one (`SelfTest.Request`, via `SessionState`). It starts through `GameUI.StartForTest` (the real start button) with the code `ZZ-999`, logs `[SelfTest] PASS/FAIL` lines and a `DONE` line, and stops Play mode.
- The defense test briefly moves `DefenseSettings.loseHealthyBelow` to test losing and always puts it back (also in `OnDestroy`). `tools/csv_summary.py` skips codes starting with `ZZ-`.
- When a system changes, update its checks in `SelfTest.cs`.
- A MonoBehaviour or ScriptableObject that a scene or asset holds must be in a file with its own name (Unity drops it on load otherwise). `Editor/ScriptFileCheck.cs` warns about any that aren't after each compile (also **Self-test → Check script file names**); classes only added at runtime are listed in its `RuntimeOnly`.

## Contract 16: the moving airway (map redesign, Flu v2 scene)
- `AirwaySettings` (`GameConfig.airway`, `AirwaySettings.Current` falls back to defaults) holds the numbers.
- `BreathingCycle` (on the Game session object in Flu v2): `Inhaling`, `Fill01` (0 out, 1 in), `Flow` (+ deeper). `MucusZone.PushAt` = the mucus + `BreathingCycle.PushAt`, so the commander and viruses (`PushAgent`) feel the air. The airway's direction comes from its `trunk` / `rightBranch` / `leftBranch` centre lines. Fever (`FeverChanged` ≥ `feverFrom`) makes it faster. It only pushes during a match.
- Moving parts sit under "Moving airway", outside the level root, so `RuntimeNavMesh` doesn't bake them. Those that block the way carry carving `NavMeshObstacle`s:
  - `SwallowGate` (epiglottis): it switches a `MucusZone` on while closed, as the slide toward the food pipe;
  - `VocalFolds` follow `Fill01`, and shut when Ali talks.
- The look-only parts:
  - `HeartWall` shoves the commander (`Knockback`) on each beat;
  - `InflatingRoom` scales the air-sac look with `Fill01`.
- `FoodPipeEnd` removes viruses inside it and sends the commander back to the start of the throat.
- `GrapplePoint.Aim` (in `CommanderWeapons.Hook`): a marked point within 7° of the aim and 1.4 × hook range catches the hook first.
- `FluRouteSetup` is partial: `FluRouteSetup.V2.cs` builds the new map from the same building blocks. `Corridor` can slope, `CellsAlong` follows the slope, and `MakeRegion` takes the box's depth below the floor and its height.


## Contract 17: step 5 polish (sound, effects, performance)
- `EffectsSettings` (`GameConfig.effects`, `EffectsSettings.Current` falls back to defaults) holds every look/feel number and the particle material. The Flu setup menu creates `Data/Effects settings.asset` and `Materials/Particles (soft).mat` (a URP Particles/Unlit material saved as an asset so the shader reaches the web build).
- `GameSession.Awake` adds four parts to the session, so old scenes get them too:
  - `Ambience`: background hum, breath (follows `BreathingCycle` when the map has one), heartbeat, a pulse under waves. It also sets `Heartbeat.Temperature` from `FeverChanged`.
  - `ScreenEffects`: a global URP `Volume` made in code (bloom, vignette, colour adjustments, chromatic aberration). It switches the commander camera's `renderPostProcessing` / `renderShadows` to follow the Graphics setting. The hit flash's colour split is scaled by `CameraShake.Strength`.
  - `AirMotes`: specks round the camera, pushed by `BreathingCycle.PushAt`.
  - `PerfOverlay`: F3 (also in builds) shows FPS; `AverageFps` / `LowFps` (1% low) for the current match.
- `Heartbeat` is the one heart clock (`T`, `Pulse`, `Lub`, `Dub`; faster with fever by `AirwaySettings.feverHeartPerDegree`). `HeartWall`, `Ambience` and the low-health vignette all use it.
- `ParticleKit.Make` builds a bare particle system with the shared material; `ParticleKit.Puff` is called from `Effects.Burst` (Medium/High only). No particle material → no particles, nothing breaks.
- `GraphicsQuality.Level` (0 Low, 1 Medium, 2 High; PlayerPrefs "graphics"; default Medium in the web build, High elsewhere). High uses the "PC" quality level, the others "Mobile". In the editor, the quality level is put back when Play mode ends. The settings row has a Graphics button.
- CSV: `fps_avg`, `fps_low`, `graphics` at the end of every row.

## Contract 18: route 2, norovirus (step 6, `docs/plan_step_6_norovirus.md`)
- **Route words** (`GameConfig`): `microbeName`, `startLine`, `preventionToggle` (empty = no box), `preventionStartLine`, `introRadio`, `expelLine` (`{n}`), `expelSoftLine`, `expelCardId`, `doctorWinEnd`, `doctorPreventionLine`, `doctorRecoveryLine`, `doctorPlace`, `bodyMap` (`Airway` / `Gut`), `reinforcementsOnlyFromCells`. GameSession, WaveDirector (cough line), BodyEvents (antibiotic lines), DoctorReport and GameUI read them; the flu defaults give the old text.
- `WeaponSettings.hookName / buddingName / sprayName / slamName / silencerName`: a route renames the specials. `WeaponSettings.Name(k)` reads the match's weapons, falling back to `FluName(k)`.
- `WaveSettings.wavesFromRegion`: the first calm waits until the front reaches that region (norovirus: 6).
- `MatchRules.crossNeedsAtMostWholeArmy`: `Region.CrossRequiredNow` is `min(crossRequired, Unit.Red.Count)`.
- `Encyclopedia`: body events carry a route id ("" = all); `Encyclopedia.MeetEvent(id)` lets route parts open cards.
- `GutSettings` (`GameConfig.gut`, `GutSettings.Current`) holds the numbers for the gut parts in `World/` (`HandWash`, `SafeSpot`, `AcidPool`, `Churn`, `Peristalsis`, `Pylorus`, `CardZone`, `VomitEvent`, one file each):
  - `SafeSpot` (static `All`, `Shelters(p, properWash)`);
  - `HandWash` (the sweep along its local Z; sends the commander to `sendBackTo`; publishes `HandsWashed`; `session.Vaccinated` = proper wash);
  - `AcidPool` (deals `DamageType.Acid`; norovirus units have a 0 multiplier);
  - `Churn` and `Peristalsis` (drive a `MucusZone`'s push);
  - `Pylorus` (a door with a carving obstacle, outside the level root);
  - `CardZone`;
  - `VomitEvent` (on the session; `Bounds[] areas`; publishes `VomitHappened`).
- CSV: `hand_washes`, `washed_off`, `vomits`.
- `FluRouteSetup.Noro.cs` (a part of `FluRouteSetup`, so it shares the building blocks) builds `Noro.unity` and the `(norovirus)` data assets. It copies the flu rules, waves and weapons, then changes them, and only fills empty fields after that.

## Contract 19: the living airway (map and graphics upgrade, `docs/superpowers/specs/2026-12-24-living-airway-design.md`)
- `Editor/TissueMesh.cs` makes the shapes (tube, shelf, rolled edge, mucus sheet, hair, close-up texture). Pure geometry, no Unity objects. `Editor/FluRouteSetup.Look.cs` turns them into materials, meshes (`Assets/Game/Meshes/Flu v2/`) and the nose.
- The tissue under the level root is what you see, what you bump into and what the NavMesh is built from. Anything only to look at goes in a root of its own, outside the level.
- `NosePoint(x, z)` gives a spot on the nose's floor, bend included. Place everything in the nose with it. The bend is zero at every gate.
- `Shaders/Tissue.shader` needs no UVs. Vertex colour: rgb = tint, a = how much that spot swells. `AirwayMood` sets its globals `_AirwayFill` (from `BreathingCycle.Fill01`) and `_TissueLow` (Low graphics).
- `AirwayMood` blends `LookSettings` (one mood per act) by the camera's Z. It owns the ambient light, fog and camera background in this scene.
- Materials, once made, keep the team's tuning. Delete one and rebuild the scene to get the default back.
