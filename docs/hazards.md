# Hazards and cover

- **Lasers** (`LaserHazard`): static beams and sweepers deal 35 damage on entry. Alarm beams (purple; levels 9+ and endless zone 3+) also raise the alarm. The level builder sets length, sweep amplitude, period and phase. Prefabs carry a kinematic Rigidbody so a moving beam still triggers on a standing player.
- **Turrets** (`TurretHazard`, `TurretSwitch`): see [guards.md](guards.md).
- **Poison pools** (`PoisonPool`): 9 health a second while wading and for 1.5 s after. Hiding cures it, and it never takes the last point. Guards are not affected.
- **Lightning plates** (`ThunderPlate`): a square of floor struck every 3 s for 25 damage, brightening for 1.2 s first.
- **Hiding spots** (`HidingSpot`): a 1.5 m bush. Inside it the player cannot be seen, and may strike from cover. A teal ring round the leaves is on for exactly as long as the bush hides them. It does not stop bullets or blades already on their way. The player counts overlaps, so touching two spots keeps them hidden until leaving both.
