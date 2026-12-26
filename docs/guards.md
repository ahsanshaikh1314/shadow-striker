# Guards and enemies

All numbers are the values written by `GuardDataBuilder`; sight per kind lives in `FloorPlan.Vision`. Change builders, then run **Build Everything**.

## Shared behaviour (`GuardBase`)

One class in several files in `Guards/`: `GuardBase.cs` (fields, the frame's update, reset and pooling), then `.Movement` (patrols, paths), `.Errands` (alarm, noises, searching), `.Strikes` (being struck by the player), `.Damage` (health, stuns, death), `.Status` (poison, slows, champion traits) and `.Animation` (legs, chest and head).

- **Sight** (`VisionSensor`): range, half angle, then a linecast at eye height against `Obstacle` (glass is see-through). Hidden players are never seen. Checked every 5 physics ticks, staggered.
- **Auto-kill:** within 1.5 m with no wall or glass between, landing 0.06 s after it begins (times the weapon's `WindUp`). Hard mode needs the player behind the guard; endless normal mode and the tutorial allow any side (`RunModifiers.AnySide`). From a hiding spot: any side and 1.8 m, unless the guard has already been hit. A red ring flashes under the guard as the blow lands.
- **Toughness:** in the tutorial a guard falls to one hit; in a run it has health points (see [endless.md](endless.md)). Surviving a hit throws the guard back up to 1.5 m and leaves it untouchable for 0.55 s, facing the attacker, after which it fights or searches. An extra-strike card stuns it there instead.
- **Other ways to be hurt** (runs use them all): `HitAtOnce` is a blow without the wind-up, `Jolt` hurts and holds a guard up for a moment, `Stun` leaves it helpless and open from any side. Bosses cannot be stunned or thrown back (see [endless.md](endless.md)).
- **Errands:** `Alerted` (hunting with the alarm), `Investigate` (chime), `Search` (walk to a spot, look round, go home), `Returning`. Paths use `NavGrid.At(position)`: one grid per room in a run, one for the tutorial. Bosses stay in their room.
- **Bodies:** noticed within 3 m all round, or 2 m beyond and 40 degrees wider than the vision cone. The guard that notices goes to look, once per body; one that is hunting notices it afterwards. Nobody else is called.
- **Shoving:** leaning into a guard moves it aside at 1.6 m/s; a standing guard no more than 1.5 m from its post.
- **Alarm** (`AlarmNet`): a shout recruits up to 4 guards within 10 m, who hunt the last place the player was seen until nobody has seen them for 8 s (endless 5 s).
- **Moving:** a guard turns toward its path before it sets off (`Facing`). Turning on the spot takes small side steps, head first, then chest (`Shuffle`, `Lead`); slow looks round ease in and out. When several are sent to one spot, the first takes it and the rest stop round it (`SpotTaken`, which needs extra room before it lets go, or guards tremble on the edge).
- **Animation:** all walking happens in one animator state, `Walk`, which blends the pack's running clips by direction. `GuardBase.LateUpdate` sets direction, step length and cadence from how far the guard really moved. The `Moving` switch pulls it out of any standing pose at once; an attack that travels or a shout overrides `HoldsPose`. Never make that switch wait for an exit time: Unity tests it on a single frame and usually misses.

## Kinds

| Kind (plan letter) | Sight | Behaviour |
|---|---|---|
| Warden `S` (class `SentinelGuard`) | 6.4 m, 31.5° | Meter fills (0.5/s, up to 3x close), then shouts. Chases at 3.2 m/s; halberd reach 2.6 m, 0.45 s wind-up, 30 damage, steps into the blow |
| Gunner `G` | 6.4 m, 31.5° | 0.45 s aim (locks for the last 0.15), a bullet a second (9 m/s), 25 damage, turns at 90°/s |
| Hunter `H` | 5.6 m, 31.5° | An archer (arrows, 11 m/s) that chases at 2.2 m/s, roams 8 s after losing you, then goes home |
| Sniper `N` | 10.4 m, 9° | 1.35 s aim line, locks 0.35 s, 60 damage; sweeps ±35° |
| Lookout `W` | 3.6 m, 63° | Three pellets, 20 each |
| Spitter `P` | 6.4 m, 27° | Dart: 10, then 6/s for 4 s; poison never takes the last point |
| Bomber `M` | 6.4 m, 40.5° | Lobbed bomb, 1.8 m circle, 1.2 s fuse, 40 damage; hurts guards too |
| Ninja `J` (`LungeGuard`) | 4.8 m, 45° | Stalks at 3.4 m/s, dashes 5 m leading your movement, 35 damage. Untouchable mid-dash, open from any side while recovering, remembers you for 4 s within 7 m |
| Reaver (Nightmare 1+) | 6.4 m, 31.5° | A Ninja that dashes twice running |
| Gatling (Nightmare 2+) | 6.4 m, 27° | Five bullets in a fan, 16 each |
| Demolisher (Nightmare 3+) | 6.4 m, 27° | Three bombs in a row |
| Turret `turret` | 6.5 m, 22° | Sweeps ±45°, fires after 0.6 s, 15 damage, cannot be killed; some have a floor switch that turns them off for good |

`Guard_Boss_Sentinel` and `Guard_Boss` are only the bodies the five bosses are built from (`EndlessRoomBuilder.MakeBoss`); no room places the `SentinelBoss` or `GunnerBoss` kinds.

Each weapon has a shot of its own (`ProjectileBuilder.BuildProjectilePrefab`): bullet, rifle tracer, arrow, dart, turret bolt, spinning blade. A `Projectile` sweeps the ground it covers each frame, so speed cannot carry it through anyone.

## Endless

The same prefabs and code, but with health points in place of hits: see [endless.md](endless.md). New kinds arrive by zone. Guards are borrowed from `GuardPool`: `Station` gives one a new post and round, `SetRank` makes it ordinary, armoured or a champion, then `ResetState`. They turn about to their right (to their left in a mirrored room), so a round can be learnt. Endless bosses are `BossGuard` subclasses in `Endless/Bosses/`. An alarm also brings the storm closer.
