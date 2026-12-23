# Asset Generation

## Palette and UVs

The palette is 64×64 pixels, divided into 4×4 cells of 16×16 pixels; row 0 is at the bottom.

| 12 Light Accent | 13 Teal Highlight | 14 Orange Accent | 15 White |
|---|---|---|---|
| 8 Hiding Foliage | 9 Steel/Weapon | 10 Skin | 11 Dark Visor/Trim |
| 4 Ninja Scarf | 5 Sentinel Armor | 6 Gunner Armor | 7 Boss Gold |
| 0 Floor Slate | 1 Wall Concrete | 2 Crate/Cover | 3 Ninja Suit |

Grid rows are shown top-to-bottom. Each generated palette mesh clones a Unity primitive; every UV is pinned to its cell center: `((index % 4 + 0.5)/4, (floor(index / 4) + 0.5)/4)`. Import uses point filtering, clamp wrap, no mipmaps, and uncompressed data. Shared material: URP/Lit, palette BaseMap, white tint, 0.12 smoothness, 0 metallic.

## Blink Roles

Enabled toggleable Blink pieces:

| Role | Enabled armor/hair | Accessories | Controller |
|---|---|---|---|
| Player | Starter chest/pants/boots; PlateSet1 gloves; Hair7 | Two katanas, mask, headband, scarf tail | PlayerAnimator |
| Sentinel | PlateSet1 helmet/chest/gloves/pants/boots | Halberd | SentinelAnimator |
| Gunner | Starter chest; PlateSet1 shoulders/gloves/pants/boots; Hair7, Beard6, Moustache4 | Crossbow rifle | GunnerAnimator |
| BossSentinel, BossGunner | All six PlateSet1 pieces | Greatsword, crown, two horns | BossAnimator |

Controllers: **Player** has locomotion/hiding blends, three indexed attacks, Hit/Caught/Death/Victory. **Sentinel** has Patrol/Suspicious blends, Alert, Hit/Death. **Gunner** has Patrol/AimReady/FireShot, Hit/Death. **Boss** has BossPatrol/Stance/CastFire/Alert, Hit/Death. Both boss roles share one controller.

## Primitive Fallback

Without Blink, palette meshes are Floor, Wall, Crate, NinjaBody, NinjaScarf, SentinelBody, GunnerBody, BossCrown, HidingBush, WeaponSteel, SkinHead, Visor. Player parts: NinjaBody `(0,.75,0)`, SkinHead `(0,1.55,0)`, Hood `(0,1.62,-.02)`, Scarf `(0,1.32,-.15)`. Guards: role body `(0,.78,0)`, SkinHead `(0,1.58,0)`, Visor `(0,1.62,.16)`; bosses add BossCrown `(0,1.96,0)`. Gunner adds WeaponSteel `(.32,1,.45)`.

## Prefab Shape

| Generated prefab | Root and immediate children |
|---|---|
| `Player` | Rigidbody, CapsuleCollider, PlayerController; `VisualRoot` (Blink model or fallback parts); `BlobShadow`. |
| `Guard_Sentinel`, `Guard_Boss_Sentinel` | CapsuleCollider, VisionSensor, SentinelGuard; `VisualRoot`, `VisionCone`, `TargetRing`, `AwarenessMeterCanvas` (boss flag differs). |
| `Guard_Gunner`, `Guard_Boss` | CapsuleCollider, VisionSensor, GunnerGuard; `VisualRoot`, `VisionCone`, `TargetRing`, `ProjectileSpawnPoint`; fallback VisualRoot includes Weapon. |
| `Laser_Static`, `Laser_Oscillating` | BoxCollider, LaserHazard; `LaserBeam`, `EmitterA`, `EmitterB`. |
| `HidingSpot` | BoxCollider, HidingSpot; `FoliageBase`, `FoliageTop`, `ActiveHighlight`. |
| `Projectile` | Rigidbody, SphereCollider, Projectile; `Visual` sphere. |
| `GameHUD` | Canvas, CanvasScaler, GraphicRaycaster, HUDController; `SafeArea` (SafeAreaFitter) -> TopBar, hidden badge, joystick zone, pause/win/fail panels. |