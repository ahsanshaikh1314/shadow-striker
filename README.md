# Shadow Strike

Mobile 3D stealth-assassin game built with Unity 6 (`6000.6.6f1`), URP, targeting Android Portrait (IL2CPP, ARM64, 30 FPS). 15 campaign levels and an endless mode.

## Quick start

1. Open the project in Unity `6000.6.6f1`.
2. Run **Shadow Strike > Build Everything (Full Setup)**. It configures tags, layers and Android settings, then generates all data, prefabs, scenes (`MainMenu`, `Level_01`-`Level_15`, `EndlessMode`) and adds them to the build.
3. Open `Assets/_Game/Scenes/MainMenu.unity` and press **Play**. Drag in the bottom third to move (or use `WASD`/arrows); drag the Chime button to aim. The menu's PLAY starts endless mode, which is what is being worked on; the campaign is on hold.

## Code (`Assets/_Game/Scripts/`)

| Folder | Contents |
|---|---|
| `Core/` | Game state, events, audio, effects, run modifiers |
| `Player/` | Movement and health, abilities (chime, supers), camera (`CameraConfig`) |
| `Guards/` | `GuardBase` and every enemy kind, alarm, projectiles, bombs, warnings |
| `Hazards/` | Lasers, hiding spots, turrets and switches, poison pools, lightning plates |
| `Level/` | Progress, wallet, supers, keys, doors, coins, pathfinding |
| `Endless/` | Rooms, gates, storm, levels, weapon and cards (`Endless/Cards/`), bosses |
| `UI/` | HUD, menus, shop, joystick |
| `Editor/` | Builders that generate everything under `Scenes`, `Prefabs`, `Data`, `Art` and `Animations` |

Never hand-edit generated assets: change a builder and rebuild. After changing an endless room, run `Tools/RoomCheck` (see [verification](docs/verification.md)).

## Documentation

Start with [docs/project-state.md](docs/project-state.md), then [docs/handoff.md](docs/handoff.md) for how to work on it. See also [endless mode](docs/endless.md), [asset generation](docs/asset-generation.md), [guards](docs/guards.md), [player](docs/player.md), [levels](docs/levels.md), [hazards](docs/hazards.md), [build pipeline](docs/build-pipeline.md), [verification](docs/verification.md) and [asset licences](LICENSES.md).
