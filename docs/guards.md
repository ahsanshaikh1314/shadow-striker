# Guards

`GuardBase` owns the shared `Patrol`, `Suspicious`, `Attack`, and `Dead` states, waypoint movement, target-ring visibility, and auto-kill resolution. Patrol waypoints are taken from the serialized list, or collected from the waypoint container when that list is empty. Multiple waypoints loop with a pause at each arrival; a single waypoint is approached and the guard then looks around. A guard with no waypoints cycles through its `lookHeadings` (yaw offsets from spawn), turning at 90°/s and pausing 1.6 s; with no headings it faces its spawn rotation. Sentinel behavior sets `Suspicious` while awareness is nonzero; Gunner behavior uses `Attack` while detecting the player.

`VisionSensor` rejects detection when the player is missing, dead, or hidden. Otherwise it checks range, the horizontal angle against `visionHalfAngle`, then line-of-sight using a physics linecast from eye height to player eye height against `obstacleLayerMask`. Checks are staggered across `visionStaggerInterval` `FixedUpdate` ticks (default 5), with each guard assigned an offset.

Sentinels add `meterFillRate * deltaTime` while the sensor detects the player and subtract `meterDecayRate * deltaTime` otherwise, clamped to 0–1. Defaults are 0.5/s fill and 1/s decay. While awareness is above 0 the Sentinel stops patrolling and turns (60°/s) toward where it last saw the player. At 1, the guard triggers `FailReason.SentinelAlert`.

Gunners begin with an aim wind-up (default 0.25 s), fire once it expires, and then fire on the configured interval (default 1 s) while detection continues. While engaging they turn at only 90°/s (bosses 75°/s) so a circling player can reach the back arc. Bullets (3.5 m/s) are slower than the player (4 m/s). Losing detection returns them to patrol and resets their combat timers. Their projectiles are straight-line triggers; projectile settings define speed, damage, and lifetime.

Auto-kill is checked before each guard's behavior update. The player must be alive, not hidden, within `killRange` (default 1.5 m), with clear line of sight, and behind the guard: the normalized horizontal forward-to-player dot product must be at or below `backArcDotThreshold` (default -0.3). The guard type must also allow it; Gunners always do, Sentinels only while awareness is below 1. A successful check starts the configured kill wind-up (default 0.18 s), triggers the player's strike, then marks the guard dead and raises the guard-killed event with its boss flag.

The first time a guard notices the player it shows a `!` mark and raises `OnPlayerSpotted`, which forfeits the unseen star.

## Gunner bosses

`Guard_Boss` (levels 5-10) is a `HunterGuard` confined to the room behind the last gate. It fires 3 bullets 14 degrees apart, chases at 1.8 m/s and stops 3 m away. Post-hit invincibility means one volley costs at most 1 HP.

## Hunters

`HunterGuard` extends `GunnerGuard` (prefab `Guard_Hunter`, orange cone, levels 6-10). While it sees the player it chases at 2.2 m/s (player: 4 m/s), stops 2.5 m away and fires every 1.4 s. On losing sight it walks to the last seen spot, then roams to random points within 5 m until restart. Vision range is a fixed 7 m. Paths come from `NavGrid`, a 0.5 m A* grid that treats the `Obstacle` layer as blocked; other guards still move in straight lines between waypoints. Tuning is in `HunterSettings` (written by the asset builder).
