# Levels

Layouts live in the `PopulateLevelLayout` switch in `ShadowStrikeLevelBuilder`. Every corridor is 11 m wide; the camera shows about 10 m at the player's depth. Every room has boxes for cover (keep them clear of patrol routes).

Helpers: `AddGate` (low wall with one opening), `AddCrate`, `SpawnGuard` (patrol waypoints), `SpawnLookout` (turning on the spot), `SpawnLaser` (static beam of a given length), `SpawnSweeper`, `SpawnHidingSpot`.

## Design rules

- Gates or walls must make lasers and boss approaches impossible to bypass.
- Every boss needs a timed approach; walking straight at it must fail.
- Every level must be clearable, with every guard killed, without being seen.
- Leave a gap of at least 1.2 m beside a static beam (the player is 0.8 m wide).

| Level | Title | Teaches |
|---:|---|---|
| 1 | First Shadow | Back-arc kill; guards turn |
| 2 | Patrol Timing | Following patrols |
| 3 | Laser Gate | Static beams |
| 4 | Sweeping Beams | Timing sweeps |
| 5 | Under Fire | Gunners and flanking |
| 6 | Vanish | First Hunter and hiding spots |
| 7 | Crossfire | Two Gunners, line of sight |
| 8 | Laser Gauntlet | Room-by-room mix |
| 9 | Inner Sanctum | Clearing every guard |
| 10 | Shogun Keep | Finale |
