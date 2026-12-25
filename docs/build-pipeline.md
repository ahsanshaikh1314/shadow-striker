# Editor Build Pipeline

The recommended standalone order is **1 → 2 → 3 → Endless → 4**. `Shadow Strike/Build Everything (Full Setup)` runs them all: configure project, generate assets and prefabs, the menu and levels, endless mode, then validate.

| Menu item | Effect |
|---|---|
| `1. Configure Tags, Layers & Android Settings` | Ensures required tags/layers, applies projectile collision ignores, sets Android Portrait + IL2CPP/ARM64, and disables URP real-time shadows while enabling the SRP Batcher. |
| `2. Create Data, Materials & Prefabs` | Ensures tags/layers; generates palette, materials, meshes, tuning ScriptableObjects, level registry, and gameplay/UI prefabs. |
| `3. Build MainMenu & Levels` | Ensures tags/layers, creates/updates the registry, builds the menu and the 15 level scenes from `LevelPlans`, then updates `EditorBuildSettings`. |
| `Endless/Build Endless Mode Assets & Scene` | Generates the room prefabs, zone colours, config and `EndlessMode.unity`. Removes rooms no longer in `EndlessRooms`. Cards and weapons are code, not assets. |
| `4. Validate Project Setup` | Checks the required tags and layers, and that every character prefab still has its animations. |
| `5. Rebuild Animated Characters & Controllers` | If the Blink character prefab is available, invokes the asset/prefab builder; otherwise logs a warning and skips. The four animator controllers are refilled once, before the characters are built. |

The full-setup command does not invoke menu item 5 directly. Use item 5 when the animated character outputs need rebuilding. Since it regenerates prefabs, run item 3 afterward when rebuilding the scenes is needed, then item 4 for the final tags/layers check. Item 2 can be run on its own for a normal asset refresh; item 3 depends on the generated prefabs/materials/meshes being available.