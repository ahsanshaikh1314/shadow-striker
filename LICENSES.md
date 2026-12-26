# Asset Licenses

All third-party assets imported into `Assets/_Game/Art/ThirdParty/` and `Assets/_Game/Audio/` must be logged here with their source URL and license terms.

## Currently Included Assets

| Asset | Location | Source | License | Notes |
|---|---|---|---|---|
| Procedural Palette & Low-Poly Placeholder Meshes | `Assets/_Game/Art/` | Generated via `ShadowStrikeAssetBuilder` | Project / CC0 | Shared palette texture (`ShadowStrike_Palette.png`) and UV-mapped primitive meshes (`Mesh_*.asset`) |
| Blink Free Low Poly Human and Starter Animations | `Assets/Blink/` | Blink, via the Unity Asset Store (confirm) | Unity Asset Store EULA (confirm): no redistribution in a public repository | Committed to this repo; verify terms |
| Generated SFX and music loop | `Assets/_Game/Audio/` | Generated via `ShadowStrikeAudioBuilder` | Project / CC0 | Placeholder audio |
| Menu and gameplay music (`path-of-the-black-wind-ancient.mp3`, `sneaky-fight.mp3`) | `Assets/_Game/Audio/` | **Unknown** (added by a teammate) | **Unknown: confirm before release** | Record the source and licence |
| Sci-Fi Robots Bundle (Catherine, Engie, Paperman, Robert) | `Assets/Same Gev Dudios/`; lighter copies in `Assets/_Game/Art/Characters/` | Same Gev Dudios, via the Unity Asset Store (confirm) | Unity Asset Store EULA (confirm): **no redistribution in a public repository** | Enemies and three bosses |
| Maze modular kit | `Assets/Maze/`; resized copies in `Assets/_Game/Art/Props/` | Unity Asset Store (confirm); its palette texture is Imphenzia PixPal | Unity Asset Store EULA (confirm): **no redistribution in a public repository** | Walls, floors and pillars |
| Bloodlines UI, Modern GDR icons, UI Sounds Pack, Adjustable Slash VFX | `Assets/Alebardium/`, `Assets/Modern GDR - Free icons pack/`, `Assets/Timofei Shukshin/`, `Assets/Adjustable Slash VFX Pack/` | Unity Asset Store (confirm) | Unity Asset Store EULA (confirm): **no redistribution in a public repository** | Menus, sounds and effects |
| Four characters (`cyber-ninja`, `cyber-samurai`, `armored-samurai-mech`, `stylized-ninja`) | `Possible Assets/*.glb`; rigged by `Tools/CharacterRig` into `Assets/_Game/ArtSource/Characters/` | **Unknown** (added by a teammate) | **Unknown: confirm before release** | The player, the White Samurai skin, the Ninja, Reaver, Shogun and Twins; `stylized-ninja` is no longer used |
| Spider bot and armoured figure (`LowPoly_SpiderBot_Rzenn.fbx`, `Shanks.fbx`) | `Possible Assets/`; copies in `Assets/_Game/ArtSource/` | **Unknown** (added by a teammate) | **Unknown: confirm before release** | Turrets; statues in shrines |
| Ibarra Real Nova SemiBold | `Assets/Modern GDR - Free icons pack/01_Demo/Font/`; font asset in `Assets/_Game/Art/Fonts/` | Google Fonts, shipped with the icon pack | SIL Open Font License 1.1 (`Ibarra_OFL.txt`) | All text in the game |
| Built-in UI Font (`LegacyRuntime.ttf`) | Unity Built-in Resources | Unity Engine | Unity Companion / Built-in | Used for HUD and menus without external font imports |

## Planned Third-Party Packs (Section 8)

Add entries below as packs are imported:

| Pack | Target Folder | Planned Source | License | Status |
|---|---|---|---|---|
| KayKit Adventurers & Skeletons | `Assets/_Game/Art/ThirdParty/KayKit/` | kaylousberg.itch.io / kaykit.com | CC0 1.0 | Pending import (using stylized placeholders) |
| Kenney Building Kit / Modular Buildings | `Assets/_Game/Art/ThirdParty/Kenney/` | kenney.nl | CC0 1.0 | Pending import (using palette-mapped corridors) |
| SFX & Music Loops | `Assets/_Game/Audio/` | Freesound / OpenGameArt / Kenney Audio | CC0 / CC-BY (verify per file) | Optional replacement for the generated audio |
