# Levels

The 15 campaign levels are floor plans in `Scripts/Editor/LevelPlans.cs`: rectangular rooms, the doors between them and what stands inside. `LevelPlan` works out the walls, so a building can be any shape; `LevelPlan.Parse` documents the notation. `PlanGeometry` builds the pieces, for these levels and for the endless rooms alike. `ShadowStrikeLevelBuilder` turns a plan into a scene, and `LevelValidator` logs an error for overlapping rooms, bad doors, patrols through walls, unreachable things and guards that see the spawn point.

After editing a plan, run **Shadow Strike > Build Everything**. Levels 9 and up turn every beam into an alarm laser.

## Design rules

- Read, then move: threats are on screen before they can hurt you. The camera shows about 7 m across and 4 m behind the player.
- Each room asks one question and allows two answers. Prefer loops and pockets to dead ends.
- One new idea at a time. Levels 6, 9 and 12 are deliberate breathers.
- Consecutive levels never share a building shape.
- Doors at least 2 m wide; rooms about 9 m across at most.
- Walls: inside 1.5 m, south-facing outer 0.8 m, other outer 2.5 m.
- Every level must be clearable, with every guard killed, without being seen.

## Pieces

| Piece | Behaviour |
|---|---|
| Key and locked door | Walking over the key lets its door open on approach. Shut doors block sight, bullets and paths |
| Glass (`Glass` layer) | Blocks movement, bullets and kills, but not sight |
| Floor coin | 5 coins, paid as it is picked up and only once ever |
| Turret and switch | See [guards.md](guards.md) |
| Hiding spot, static beam, sweeper | See [hazards.md](hazards.md) |
| Poison pool, lightning plate | See [hazards.md](hazards.md). Only endless rooms use them so far |

Put hiding spots against walls and corners beside patrol routes and doorways, never in a doorway or a beam. Every level from 2 on has at least one.

| Level | Title | Shape | Teaches |
|---:|---|---|---|
| 1 | First Shadow | bar | Back-arc kill |
| 2 | Patrol Timing | L | Walkers |
| 3 | Laser Gate | T | A beam and the long way round |
| 4 | Sweeping Beams | ring | Timing, loops |
| 5 | Under Fire | Z | Gunners and flanking |
| 6 | Vanish | comb | Hunter and hiding |
| 7 | Crossfire | H | Two gun lines |
| 8 | Locked Ward | plus | Keys |
| 9 | Looking Glass | U | Glass |
| 10 | Shogun's Gate | ring round the vault | Charge or flank |
| 11 | Laser Gauntlet | serpentine | Beams with patrols |
| 12 | Treasury | cell block | Loot against speed |
| 13 | Glass Cage | glass core | A key you can see but not yet reach |
| 14 | Inner Sanctum | stair | Two keys |
| 15 | Shogun Keep | double ring | Everything |

## Progress and coins

`LevelProgress.LevelCount` is the level total. Clearing pays 15 coins and each other star 10; with floor coins and the 50 starting coins the game holds 665. Saves made for older level sets are cleared once (`LevelProgress.EnsureSaveVersion`).
