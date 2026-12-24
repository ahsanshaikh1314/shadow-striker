# Editor Build Pipeline

The recommended standalone order is **1 → 2 → 3 → 4**. The `Shadow Strike/Build Everything (Full Setup)` menu command runs the same core sequence in code: configure project, generate assets/prefabs, generate scenes, validate.

| Menu item | Effect |
|---|---|
| `1. Configure Tags, Layers & Android Settings` | Ensures required tags/layers, applies projectile collision ignores, sets Android Portrait + IL2CPP/ARM64, and disables URP real-time shadows while enabling the SRP Batcher. |
| `2. Create Data, Materials & Prefabs` | Ensures tags/layers; generates palette, materials, meshes, tuning ScriptableObjects, level registry, and gameplay/UI prefabs. |
| `3. Build MainMenu & Levels` | Ensures tags/layers, creates/updates the registry, builds the menu and the 15 level scenes from `LevelPlans`, then updates `EditorBuildSettings`. |
| `4. Validate Project Setup` | Checks required tags and layers and logs success if they exist. Despite the success message, this method does not actually inspect the build-scene list. |
| `5. Rebuild Animated Characters & Controllers` | If the Blink character prefab is available, invokes the asset/prefab builder; otherwise logs a warning and skips. The builder ensures animator controllers/materials while attaching the generated character models. |

The full-setup command does not invoke menu item 5 directly. Use item 5 when the animated character outputs need rebuilding. Since it regenerates prefabs, run item 3 afterward when rebuilding the scenes is needed, then item 4 for the final tags/layers check. Item 2 can be run on its own for a normal asset refresh; item 3 depends on the generated prefabs/materials/meshes being available.