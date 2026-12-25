# Asset Generation

## Palette and UVs

Palette 64×64; 4×4 16×16 cells, row 0 bottom.

| 12 Zone light (glows) | 13 Vent light (glows) | 14 Lamp (glows) | 15 White |
|---|---|---|---|
| 8 Unused | 9 Steel | 10 Crate bands | 11 Dark |
| 4 Gate red | 5 Trims and joints | 6 Ledges | 7 Boss Gold |
| 0 Unused | 1 Wall boards | 2 Crate | 3 Unused |

The cells have names in `StageKit`. A cell's alpha is how strongly it glows.

Endless zones have their own copies, `Palette_Zone_1.png` to `_5`, with the wall, crate, gate and light cells changed, and a material each (`Mat_Zone_n`, plus `Mat_Zone_n_Accent` for lanterns). Colours are set in `EndlessRoomBuilder`.

Palette meshes clone primitives; all UVs pin to cell center: `((index % 4 + .5)/4, (floor(index / 4) + .5)/4)`. Import: point, clamp, uncompressed, no mipmaps. The shared and zone materials use the shader `Shadow Strike/Room`.

## UI

`ShadowStrikeUIBuilder` builds `GameHUD` and the main menu, `ShadowStrikeEndlessBuilder` endless mode's own HUD, cards and pages. Colours are in `Scripts/UI/UITheme.cs` (ink, crimson, bone, gold; teal only for what is safe or hidden); rebuild after changing them.

- The sprites in `Art/UI/` are made on every build. `Repaint` turns the Bloodlines pack's black and red pictures white, so the game can go on tinting them: button, ink plate, brush for bars, round plate, card frame. `PackIcon` cuts icons out of the Modern GDR sheet; a few (weapons, shadow, venom, spirit) are still drawn in code.
- The font is Jost SemiBold (`GetOrCreateTmpFont`), made once and then kept, with LiberationSans behind it.
- `MenuStageBuilder` builds the corridor behind the menu, with the worn skin in it, and picks the menus' sounds (`Resources/UiSounds.asset`; any button with `PressFeedback` plays them).

## Effects

`CharacterVfxHelper` draws every slash, puff and spark: one particle system for all smoke, one for all sparks, and arcs that are used again. `EffectBuilder` draws the three blades' streaks and gathers the materials in `Resources/EffectArt.asset`, which also keeps their shaders in a build. `HitFlash` lights a guard up when hurt and puts its lights out when it falls. Sight cones wear `Shadow Strike/Sight`: a light wash with a line where sight ends.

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

Names other code relies on: `VisualRoot`, `CharacterModel`, `Katana` with a child `Blade` under `jointItemR`/`jointItemL` (`Weapon.ShowIn` stretches the blade).

Controllers: **Player** locomotion/hiding, attacks, Hit/Caught/Death/Victory; **Sentinel** (the Warden) Patrol/Suspicious, Alert/Hit/Death; **Gunner** (all other guards) Patrol/AimReady/FireShot, Hit/Death; **Boss** Patrol/Stance/Cast/Alert, Hit/Death. Sentinel, Gunner and Boss also have a `Strike` state for melee blows. The builders also create the laser, key, glass, coin, switch and warning materials.

## Rooms

`StageKit` makes the pieces and `PlanGeometry` places them. Walls and pillars are the Maze pack's models resized to a plan's measurements; crates, torii gates, lanterns, vents, bells and laser posts are made there. A piece's collider stays the plain box it always was: only looks may change here. Every piece must be symmetrical, as endless mirrors its rooms. The ground is one seamless picture (`Tools/Ground/ground.py`: paving, gravel, earth and a noise) that `Shadow Strike/Ground` mixes in patches by place in the world, so it has no tiles and runs on from room to room. Each zone has three ground colours (`Mat_Zone_n_Ground`). When endless moves the world back, `GroundPattern` tells the shader, or the ground would jump; the sizes in the shader must keep fitting into 120 m.

Bloom is a volume in the endless scene (`Art/Glow.asset`, made by `GlowProfile`) at a quarter of the screen's size; the menu's GLOW button switches all post-processing off (`GlowSetting`). Things that should spill light need a colour above 1. Smoke and light use `Shadow Strike/Soft`, the player's invisibility `Shadow Strike/Cloak`.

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
| `Projectile` | Rigidbody, SphereCollider, Projectile; sphere visual. |
| `GameHUD` | Canvas, CanvasScaler, GraphicRaycaster, HUDController; SafeArea -> bar, badge, joystick, panels. |