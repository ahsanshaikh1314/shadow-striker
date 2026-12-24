# Guards

`GuardBase` owns the shared `Patrol`, `Suspicious`, `Attack`, and `Dead` states, waypoint movement, target-ring visibility, and auto-kill resolution. Patrol waypoints are taken from the serialized list, or collected from the waypoint container when that list is empty. Multiple waypoints loop with a pause at each arrival; a single waypoint is approached and the guard then looks around. A guard with no waypoints cycles through its `lookHeadings` (yaw offsets from spawn), turning at 90°/s and pausing 1.6 s; with no headings it faces its spawn rotation. The Warden (class `SentinelGuard`) sets `Suspicious` while awareness is nonzero; Gunner behavior uses `Attack` while detecting the player.

`VisionSensor` rejects detection when the player is missing, dead, or hidden. Otherwise it checks range, the horizontal angle against `visionHalfAngle`, then line-of-sight using a physics linecast from eye height to player eye height against `obstacleLayerMask`. Checks are staggered across `visionStaggerInterval` `FixedUpdate` ticks (default 5), with each guard assigned an offset.

Sentinels add `meterFillRate * deltaTime` while the sensor detects the player and subtract `meterDecayRate * deltaTime` otherwise, clamped to 0–1. Defaults are 0.5/s fill and 1/s decay. While awareness is above 0 the Sentinel stops patrolling and turns (60°/s) toward where it last saw the player. At 1, the guard shouts the alarm (`AlarmNet`) and chases at 3.2 m/s and fights with a halberd (30 damage, 2.6 m reach, 0.45 s wind-up, stepping into the blow); Warden bosses fight inside their own room. Nothing is an instant fail.

Gunners begin with an aim wind-up (default 0.25 s), fire once it expires, and then fire on the configured interval (default 1 s) while detection continues. While engaging they turn at only 90°/s (bosses 75°/s) so a circling player can reach the back arc. Bullets (3.5 m/s) are slower than the player (4 m/s). Losing detection returns them to patrol and resets their combat timers. Their projectiles are straight-line triggers; projectile settings define speed, damage, and lifetime.

Auto-kill is checked before each guard's behavior update. The player must be alive, not hidden, within `killRange` (default 1.5 m), with clear line of sight, and behind the guard: the normalized horizontal forward-to-player dot product must be at or below `backArcDotThreshold` (default -0.3). The guard type must also allow it; every guard does, except a Ninja mid-dash. A successful check starts the configured kill wind-up (default 0.18 s), triggers the player's strike, then deals one hit. A guard with more hit points (armoured 2, bosses up to 3) staggers for 0.6 s and turns to look; at zero it dies and raises the guard-killed event with its boss flag.

The first time a guard notices the player it shows a `!` mark and raises `OnPlayerSpotted`, which forfeits the unseen star.

## Gunner bosses

`Guard_Boss` (levels 5-10) is a `HunterGuard` confined to the room behind the last gate. It fires 3 bullets 14 degrees apart, chases at 1.8 m/s and stops 3 m away. Post-hit invincibility means one volley costs at most one bullet (30).

## Hunters

`HunterGuard` extends `GunnerGuard` (prefab `Guard_Hunter`, orange cone, levels 6-10). While it sees the player it chases at 2.2 m/s (player: 4 m/s), stops 2.5 m away and fires every 1.4 s. On losing sight it walks to the last seen spot, then roams within 5 m for 8 s and walks home. Vision range is a fixed 7 m. Paths come from `NavGrid`, a 0.5 m A* grid that treats the `Obstacle` layer as blocked; other guards still move in straight lines between waypoints. Tuning is in `HunterSettings` (written by the asset builder).

## Alarm and errands

A shout recruits up to 4 guards within 10 m. They path to the last place anyone saw the player until nobody has seen them for 8 s (endless 5 s), search briefly, then walk home. Bosses never leave their post. `GuardBase` also handles the chime's investigate errand. `NavGrid.At(position)` finds the level's grid, or the endless chunk's.

## Other enemies

`Guard_Sniper`, `Guard_Lookout`, `Guard_Spitter` are Gunners with their own settings; `Guard_Bomber` (`BomberGuard`) lobs `Bomb`s; `Guard_Ninja` (`LungeGuard`) dashes and is open from any side while recovering. `TurretHazard` sweeps and fires but is not a guard; `TurretSwitch` powers it down (endless: for 10 s). Numbers and placement: `combat-update-plan.md`.

## Sight and hiding spots

Ordinary guards see 6.4 m with a 31.5 degree half-angle (`LevelPlan.Vision` holds every kind); bosses and turrets are unchanged. Hiding spots go against walls and corners beside patrol routes and doorways, never in a doorway or a beam, and every level from 2 on has at least one.

## Struck guards, bodies, Ninja and walking

A hit that does not kill throws the guard back up to 2.8 m and leaves it untouchable for 1.2 s; it spins to face the attacker, then fights or searches. A guard that sees a fallen comrade goes to investigate (once per body), and a Warden on such a search raises the alarm the instant it sees the player. From a hiding spot the player strikes from any side with 0.3 m extra reach, except guards already wounded. The Ninja stalks into dash range, leads a moving target, cannot be hurt mid-dash, and keeps track of the player within 7 m for 4 s after losing sight of them. The walk animation is driven by how far a guard actually moved each frame (`GuardBase.LateUpdate`), so movement code does not set it.
