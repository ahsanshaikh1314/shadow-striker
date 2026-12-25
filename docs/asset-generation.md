# Asset Generation

## Palette and UVs

Palette 64×64; 4×4 16×16 cells, row 0 bottom.

| 12 Light Accent | 13 Teal Highlight | 14 Orange Accent | 15 White |
|---|---|---|---|
| 8 Hiding Foliage | 9 Steel/Weapon | 10 Skin | 11 Dark Visor/Trim |
| 4 Ninja Scarf | 5 Sentinel Armor | 6 Gunner Armor | 7 Boss Gold |
| 0 Floor Slate | 1 Wall Concrete | 2 Crate/Cover | 3 Ninja Suit |

Endless zones have their own copies, `Palette_Zone_1.png` to `_5`, with floor, wall, crate, leaves and gate colours changed, and a material each (`Mat_Zone_n`, plus `Mat_Zone_n_Accent` for lanterns). Colours are set in `EndlessRoomBuilder`.

Palette meshes clone primitives; all UVs pin to cell center: `((index % 4 + .5)/4, (floor(index / 4) + .5)/4)`. Import: point, clamp, uncompressed, no mipmaps. Shared URP/Lit: palette BaseMap, white, smoothness .12, metallic 0.

## UI

`ShadowStrikeUIBuilder` draws the icon sprites into `Art/UI/` and builds `GameHUD` and the main menu. Colours are in `Scripts/UI/UITheme.cs`; rebuild after changing them. The card schools' and weapons' pictures (`ui_school_*`, `ui_weapon_*`) are drawn there too; the hand of cards itself is laid out in `ShadowStrikeEndlessBuilder`.

## Blink Input

`Assets/Blink/` is input, not output. This prefab gates Blink builds; otherwise character builders use fallback.

Character root: `Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/`.

| Input | Relative path or use |
|---|---|
| Character prefab | `Prefabs_Humans/HumanMale_Character_FREE.prefab` (availability check) |
| Avatar model | `Meshes_Humans/HumanMale_Character.fbx` |
| Armor texture | `Textures_Humans/LowPolyArmorTexture.png` |
| Animation clips | `Assets/Blink/Art/Animations/Animations_Starter_Pack/`; controllers output to `Assets/_Game/Animations/`. |

## Blink Roles

Enabled Blink pieces:

| Role | Enabled armor/hair | Accessories | Controller |
|---|---|---|---|
| Player | Starter chest/pants/boots; PlateSet1 gloves; Hair7 | Two katanas, mask, headband, scarf tail | PlayerAnimator |
| Sentinel | PlateSet1 helmet/chest/gloves/pants/boots | Halberd | SentinelAnimator |
| Gunner | Starter chest; PlateSet1 shoulders/gloves/pants/boots; Hair7, Beard6, Moustache4 | Crossbow rifle | GunnerAnimator |
| BossSentinel, BossGunner | All six PlateSet1 pieces | Greatsword, crown, two horns | BossAnimator |

Controllers: **Player** locomotion/hiding, attacks, Hit/Caught/Death/Victory; **Sentinel** Patrol/Suspicious, Alert/Hit/Death; **Gunner** Patrol/AimReady/FireShot, Hit/Death; **Boss** Patrol/Stance/Cast/Alert, Hit/Death (shared).

`Guard_Sniper`, `Guard_Lookout`, `Guard_Spitter`, `Guard_Bomber` and `Guard_Ninja` reuse the Gunner role and controller, told apart by cone colour and a marker over the head. `Turret` is built from primitives. Sentinel, Gunner and Boss controllers also have a `Strike` state for melee blows. The builders also create the laser, key, glass, coin, switch and warning materials.

## Primitive Fallback

Fallback meshes: Floor, Wall, Crate, NinjaBody, NinjaScarf, SentinelBody, GunnerBody, BossCrown, HidingBush, WeaponSteel, SkinHead, Visor. Player: NinjaBody `(0,.75,0)`, SkinHead `(0,1.55,0)`, Hood `(0,1.62,-.02)`, Scarf `(0,1.32,-.15)`. Guards: role body `(0,.78,0)`, SkinHead `(0,1.58,0)`, Visor `(0,1.62,.16)`; bosses add BossCrown `(0,1.96,0)`. Gunner adds WeaponSteel `(.32,1,.45)`.

## Prefab Shape

| Generated prefab | Root and immediate children |
|---|---|
| `Player` | Rigidbody, CapsuleCollider, PlayerController; `VisualRoot`; `BlobShadow`. |
| `Guard_Sentinel`, `Guard_Boss_Sentinel` | CapsuleCollider, VisionSensor, SentinelGuard; VisualRoot, VisionCone, TargetRing, awareness canvas. |
| `Guard_Gunner`, `Guard_Boss`, `Guard_Hunter` | CapsuleCollider, VisionSensor, GunnerGuard (Hunter: HunterGuard); VisualRoot, VisionCone, TargetRing, spawn point. |
| `Laser_Static`, `Laser_Oscillating` | BoxCollider, LaserHazard; beam, two emitters. |
| `HidingSpot` | BoxCollider, HidingSpot; two foliage parts, `ActiveHighlight` (the teal ring). |
| `Projectile` | Rigidbody, SphereCollider, Projectile; sphere visual. |
| `GameHUD` | Canvas, CanvasScaler, GraphicRaycaster, HUDController; SafeArea -> bar, badge, joystick, panels. |