# Asset Generation

## Where the asset builder's work is

`ShadowStrikeAssetBuilder.BuildAllAssetsAndPrefabs` runs the steps in order; each is made by a builder in `Editor/`: `MaterialBuilder` (palette, materials, palette meshes), `FontBuilder`, `GuardDataBuilder` (guard and weapon numbers), `ProjectileBuilder`, `PlayerPrefabBuilder` (player and skins), `GuardPrefabBuilder`, `HazardPrefabBuilder` (turrets, switches, lasers, hiding spots) and `PrefabKit` (small shared parts).

## Palette and UVs

Palette 64×64; 4×4 16×16 cells, row 0 bottom.

| 12 Zone light (glows) | 13 Vent light (glows) | 14 Lamp (glows) | 15 White |
|---|---|---|---|
| 8 Unused | 9 Steel | 10 Crate bands | 11 Dark |
| 4 Gate red | 5 Trims and joints | 6 Ledges | 7 Boss Gold |
| 0 Unused | 1 Wall | 2 Crate | 3 Unused |

The cells have names in `StageKit`. A cell's alpha is how strongly it glows.

Endless zones have their own copies, `Palette_Zone_1.png` to `_5`, with the wall, crate, gate and light cells changed, and a material each (`Mat_Zone_n`, plus `Mat_Zone_n_Accent` for lanterns). Colours are set in `EndlessRoomBuilder`.

Palette meshes clone primitives; all UVs pin to cell center: `((index % 4 + .5)/4, (floor(index / 4) + .5)/4)`. Import: point, clamp, uncompressed, no mipmaps. The shared and zone materials use the shader `Shadow Strike/Room`.

## UI

`UiKit` cuts the pieces out of the Bloodlines pack (framed buttons with pressed and disabled faces, pointed bars redrawn to size, rings that fill, square icon frames, check boxes, frames) and icons out of the Modern GDR sheet, all into `Art/UI/`, and has a function for each kind of widget. `ShadowStrikeUIBuilder` lays out `GameHUD` (with the pause menu's settings and the death panel), the main menu, its skins, settings, records and buff tree pages; `EndlessHudBuilder` endless mode's HUD, cards and summary. Colours are in `Scripts/UI/UITheme.cs`; rebuild after changing them.

- **Style:** one framed red button to a screen, everything else grey; numbers and icons before words; in a run only thin lines and bare numbers, with one soft shade along the top edge instead of plates. Cards say what they do in six words or fewer.
- The font is Ibarra Real Nova SemiBold (`FontBuilder.GetOrCreateTmpFont`), made once and then kept, with LiberationSans behind it. The owner has ruled out the pack's gothic font and Jost.
- `PortraitBuilder` photographs bosses and skins from their models. It needs a graphics card, so a `-nographics` build keeps the pictures it finds.
- `MenuStageBuilder` builds the corridor behind the menu, with the worn skin in it, and picks the menus' sounds (`Resources/UiSounds.asset`; any button with `PressFeedback` plays them).

## Effects

`CharacterVfxHelper` draws every slash, puff and spark: one particle system for all smoke, one for all sparks, and arcs that are used again. `EffectBuilder` draws the three blades' streaks and gathers the materials in `Resources/EffectArt.asset`, which also keeps their shaders in a build. `HitFlash` lights a guard up when hurt and puts its lights out when it falls. Sight cones wear `Shadow Strike/Sight`, a breath of colour with a thin line where sight ends; they fade for guards far from the player, and bosses have none. Attack warnings wear `Shadow Strike/Warning`: a light wash with a clear edge.

## Blink Input

`Assets/Blink/` is input, not output. This prefab gates Blink builds; otherwise character builders use fallback.

Character root: `Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/`.

| Input | Relative path or use |
|---|---|
| Character prefab | `Prefabs_Humans/HumanMale_Character_FREE.prefab`: availability check, and how its hands hold things |
| Animation clips | `Assets/Blink/Art/Animations/Animations_Starter_Pack/`; controllers output to `Assets/_Game/Animations/`. |

## Characters

`ShadowStrikeAnimationBuilder.AttachCharacter(visualRoot, role)` stands a role's model up under a character. `CharacterLooks` says what each `CharacterRole` looks like: model, colours, size, triangles and what it carries. To change or add a look, edit its table. Teal light is the player's and never an enemy's.

| Step | Where |
|---|---|
| The four statues (`Possible Assets/*.glb`, no skeleton) get bones and skin weights, once, by hand-placed joints | `Tools/CharacterRig/rig.py`, into `ArtSource/Characters/` |
| Statues and the pack's robots become one light mesh, some 17 bones, a T-pose and a humanoid avatar | `CharacterModelBuilder.Stand`, into `Art/Characters/` |
| Recoloured textures and glow masks, shader `Shadow Strike/Character` | `CharacterModelBuilder.Paint` |
| Weapons, halos, tanks, bells: simple shapes in one mesh with colours in its corners, shader `Shadow Strike/Prop` | `PropMesh`, into `Art/Props/` |

Robots are simplified piece by piece; done whole, Unity's simplifier drops a chest and keeps the rivets. A mesh asset must be cleared and refilled (`PropMesh.SaveInPlace`), as `EditorUtility.CopySerialized` over one of another size scrambles it.

Names other code relies on: `VisualRoot`, `CharacterModel`, and `Katana` under `jointItemR`/`jointItemL`. On the player's models it holds `Steel_0` to `Steel_2` (by weapon; the left hand has only the fangs) and `Light` with a child `Blade`, which `PlayerSwords` shows and stretches. Enemies' `Katana` holds the blade directly.

Forged weapons use `PropMesh.Forged` and `Wrapped` and the shader `Shadow Strike/Steel` (`Mat_Steel`), where a corner's alpha is polish, not glow, and 1 means a cutting edge.

Controllers: **Player** locomotion/hiding, attacks, Hit/Death; **Sentinel** (the Warden) Patrol/Suspicious, Alert/Hit/Death; **Gunner** (all other guards) Patrol/AimReady/FireShot, Hit/Death; **Boss** Patrol/Stance/Cast/Alert, Hit/Death. Sentinel, Gunner and Boss also have a `Strike` state for melee blows. The builders also create the laser, glass, switch and warning materials.

## Rooms

`StageKit` makes the pieces and `PlanGeometry` places them. Walls and pillars are the Maze pack's models resized to a plan's measurements; crates, torii gates, lanterns, vents, bells and laser posts are made there. A piece's collider stays the plain box it always was: only looks may change here. Every piece must be symmetrical, as endless mirrors its rooms. Walls, crates and gates take their colour from the palette and their surface from `Tools/Ground/walls.py` (masonry, boards, dirt), read by place in the world by `Shadow Strike/Room`; dirt and moss climb from the ground in the zone's earth colour. `PlanGeometry.Wear` hangs banners and drops rubble.

The ground is three seamless pictures (`Tools/Ground/ground.py`): `Ground.png` (how light paving, gravel and earth are, with no sun painted on, and a noise), `GroundNormals.png` and `GroundRelief.png` (which way each surface and the water lean; imported as data, not colour). `Shadow Strike/Ground` mixes them in patches by place in the world, lights them, sinks the joints a little and floods some into puddles, so it has no tiles and runs on from room to room. Poison pools use `Shadow Strike/Liquid`. Each zone has three ground colours (`Mat_Zone_n_Ground`). When endless moves the world back, `GroundPattern` tells the shader, or the ground would jump; the sizes in the shader must keep fitting into 120 m.

Bloom is a volume in the endless scene (`Art/Glow.asset`, made by `GlowProfile`) at a quarter of the screen's size; the Glow setting switches all post-processing off (`GlowSetting`). Things that should spill light need a colour above 1. Smoke and light use `Shadow Strike/Soft`, the player's invisibility `Shadow Strike/Cloak`.

## Skins

`CharacterRole.Player`, `StylizedNinja` and `WhiteSamurai` are the three skins (Cyber Ninja, Kunoichi, White Samurai). The second is now the Catherine robot in black, pearl and teal; its role keeps the old name, and the `stylized-ninja` model is no longer used. Only statue models have `_menu_*` pictures, so robots skip the menu's close-up. `rig.py` cuts the held swords off the statues, sparing red and silver armour, and keeps small loose parts the cut never touched. The hand grip is the middle of each model's own hand (`CharacterModelBuilder.Fist`).

## Tutorial scene

`TutorialBuilder` (run at the end of the endless build) lays `Tutorial.unity` out from a plan of its own with endless mode's first colours, the shared HUD and its own canvas.

## Primitive Fallback

Fallback meshes: Floor, Wall, Crate, NinjaBody, NinjaScarf, SentinelBody, GunnerBody, BossCrown, WeaponSteel, SkinHead, Visor. Player: NinjaBody `(0,.75,0)`, SkinHead `(0,1.55,0)`, Hood `(0,1.62,-.02)`, Scarf `(0,1.32,-.15)`. Guards: role body `(0,.78,0)`, SkinHead `(0,1.58,0)`, Visor `(0,1.62,.16)`; bosses add BossCrown `(0,1.96,0)`. Gunner adds WeaponSteel `(.32,1,.45)`.

## Prefab Shape

| Generated prefab | Root and immediate children |
|---|---|
| `Player` | Rigidbody, CapsuleCollider, PlayerController; `VisualRoot`; `BlobShadow`. |
| `Guard_Sentinel`, `Guard_Boss_Sentinel` | CapsuleCollider, VisionSensor, SentinelGuard; VisualRoot, VisionCone, TargetRing, awareness canvas. |
| `Guard_Gunner`, `Guard_Boss`, `Guard_Hunter` | CapsuleCollider, VisionSensor, GunnerGuard (Hunter: HunterGuard); VisualRoot, VisionCone, TargetRing, spawn point. |
| `Laser_Static`, `Laser_Oscillating` | BoxCollider, LaserHazard; beam, two emitters. |
| `HidingSpot` | BoxCollider, HidingSpot; a grate, steam, `ActiveHighlight` (the teal ring). |
| `Projectile`, `Arrow`, `PoisonDart`, `Shot_Rifle`, `Shot_Bolt`, `Shot_Blade` | Rigidbody, SphereCollider, Projectile; a model and a trail each. |
| `Skin_1` to `Skin_3` | The player's looks. In the menu `CharacterLooks.CloseUp` swaps in the whole mesh and a `Shadow Strike/Showcase` material built from `{model}_menu_*.jpg` (`python Tools/CharacterRig/rig.py --menu` takes those from the models). |
| `GameHUD` | Canvas, CanvasScaler, GraphicRaycaster, HUDController; SafeArea -> bar, badge, joystick, panels. |