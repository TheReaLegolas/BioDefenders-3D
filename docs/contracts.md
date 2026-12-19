# How the code fits together

The code contracts from design doc section 15, as built. Code is in `game/Assets/Game/Scripts`, one folder per part.

## The parts

| Folder | What's in it |
|---|---|
| `Core/` | `EventBus` (global events), `GameEvents` (every event type), `GameTypes` (enums), `GameInput` (all keys), `GameSession` (one match: front line, mutations, win/lose), `Radio` / `Ticker` |
| `Data/` | ScriptableObjects: `UnitDefinition`, `MutationDefinition`, `CommanderSettings`, `MatchRules`, `WaveSettings`, `GameConfig` |
| `Combat/` | `Damage.Deal`, the one shared damage function, plus `DamageInfo` and `IDamageable` |
| `Units/` | `Unit` (base), `PathogenUnit` (your army), `ImmuneCell` (immune system), `HostCell` (body cells and factories), `Army` (orders and counts), `UnitVisuals` |
| `Commander/` | `Commander` (movement, health, respawn), `CommanderOrders` (fire, recall, hold, forms, melee), `CommanderLauncher` (the arm you see) |
| `World/` | `Region` (areas and control), `RuntimeNavMesh`, `MucusZone` |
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
Events: `RegionCaptured`, `RegionLost`, `RetreatStarted`, `FrontAdvanced`. `GameSession` moves the front line and runs the retreat.

## Contract 4: events
`EventBus.Subscribe<T>(handler)` in `OnEnable`, `EventBus.Unsubscribe<T>(handler)` in `OnDisable`, `EventBus.Publish(new T { ... })`.
All event types are in `Core/GameEvents.cs`. The HUD, ticker, radio and `MatchLogger` only learn things from events.

## Contract 5: numbers in data
Every number is a field on a ScriptableObject in `game/Assets/Game/Data`. The menu **Pathogen Commander → Core → Create core test scene** creates missing assets and never overwrites existing ones, so tuning is safe.

## Adding things
- **A new immune cell:** Assets → Create → Pathogen Commander → Unit, pick a behaviour, add it to Wave settings → Entries.
- **A new mutation:** Assets → Create → Pathogen Commander → Mutation, add it to the Game config's Mutations list.
- **A new region:** an empty object with a BoxCollider and a `Region`; set its order, rally point, gate and spawn points. Put body cells (spheres with `HostCell`) inside its box, but not under the Level object.
