# Handoff: how to work on this project

What the game is and where it stands: [project-state.md](project-state.md). Rules for the code: [CLAUDE.md](../CLAUDE.md).

## Git

- Repository `ahsanshaikh1314/shadow-striker`, work goes straight to `main`.
- A teammate pushes to `main` too, and the owner's folder may hold uncommitted changes (their editor rebuilds scenes and prefabs; other tools may edit code). **Run `git fetch` and `git status` first**, never discard changes you did not make, and ask before committing them.
- Large binaries are in Git LFS.

## Where things are

| Path | What |
|---|---|
| `Assets/_Game/Scripts/` | All game code. `Core/`, `Player/`, `Guards/`, `Hazards/`, `Progress/`, `Endless/`, `UI/` |
| `Assets/_Game/Scripts/Editor/` | Builders: the **source of truth** for every scene, prefab, material, mesh and animation controller |
| `Assets/_Game/{Scenes,Prefabs,Art,Data,Animations,Audio,Resources}` | Generated. Never hand-edit; committed to git |
| `Assets/_Game/ArtSource/`, `Assets/_Game/Shaders/` | Hand-made input: rigged characters, ground pictures, shaders |
| `Possible Assets/`, other folders under `Assets/` | Source models and third-party packs, read only |
| `Tools/` | `CharacterRig` (rigs the statue models), `Ground` (ground and wall pictures), `RoomCheck` (checks endless rooms without Unity) |
| `docs/code-tour/` | Plain-English interactive tour of all the code (open the `.html`). `python docs/code-tour/build.py` rebuilds it and lists explanations that are missing or out of date |

Common changes:

| To change | Edit | Then |
|---|---|---|
| A card | its class in `Endless/Cards/`, listed in `CardCatalog` | compile |
| A boss | `Endless/Bosses/`; health in `Editor/EndlessRoomBuilder.cs`, scaled by `EndlessModeConfig.bossHealthScale` | compile (rebuild if the builder changed) |
| Difficulty and pacing | `Endless/EndlessModeConfig.cs` (the builder resets the asset to the code's values), `RoomFiller.cs` | compile |
| A room | `Editor/EndlessRooms.cs` | `Tools/RoomCheck`, then rebuild |
| Menus or HUD | `Editor/ShadowStrikeUIBuilder.cs`, `EndlessHudBuilder.cs`, `UiKit.cs` | rebuild |
| Looks, weapons in hand, skins | `Editor/CharacterLooks.cs`, `Progress/SkinShop.cs` | rebuild |
| A setting | `Core/Preferences.cs`, `UI/SettingRow.cs`, `SettingsRows` in the UI builder | rebuild |

## Building and checking

Full detail in [verification.md](verification.md). In short:

- Unity's location differs between machines (see [verification.md](verification.md)). On an 8 GB machine run one Unity at a time.
- **Never batch-build or test the real folder** while the editor may be open. Mirror `Assets`, `Packages`, `ProjectSettings` to a temporary folder, change `productName` there, and build that.
- To compile-check without starting Unity, give Unity's `Library/Bee/artifacts/*.dag/Assembly-CSharp*.rsp`, with the current list of sources, to the .NET SDK's C# compiler.
- After a builder change, run `ShadowStrike.Editor.ShadowStrikeProjectSetup.BuildEverything` in the copy and bring the generated folders back together.
- Test and screenshot scripts were written in temporary session folders and are **not in the repository**; write your own as verification.md describes.
