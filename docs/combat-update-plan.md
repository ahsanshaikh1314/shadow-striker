# Combat update plan: enemies, health, abilities

Every item applies to the campaign **and** endless mode (see `CLAUDE.md`). Numbers are starting values for playtesting.

## Health
- Player: 100 HP shown as a bar. Enemies: 1 hit, armoured guards and bosses 2 (bosses 3 from level 10), shown as pips.
- A hit that does not kill staggers the guard for 0.6 s, then it turns toward you (100 deg/s): get behind it again.
- Damage: Gunner bullet 25, boss bullet 30, turret 15, halberd 30, ninja 35, bomb 40, sniper 60, poison 10 + 6/s for 4 s (never below 1 HP), laser 35, storm 25.
- Heal button: +35 HP, 50 coins, doubling within an attempt.

## Lasers
- Levels 1-8 and endless zones 1-2: damage only.
- Levels 9-15 and endless zone 3+: purple **alarm lasers** that damage and raise the alarm.

## Enemies
| Enemy | Plan letter | Behaviour | Counter |
|---|---|---|---|
| Warden (replaces the Sentinel) | S | Meter fills, then shouts: guards within 10 m hunt you, 8 s cool-down, then home. Halberd in melee | Kill before the meter fills; hide |
| Sniper | N | 13 m, 10 deg half-angle. Aim line, 1 s aim, locks, 60 damage | Sidestep after the lock |
| Lookout | W | 4.5 m, 70 deg half-angle. Three pellets | Stay out, or come from directly behind |
| Ninja | J | Crouches, shows a lane, dashes 5 m | Sidestep; he is open from any side while recovering |
| Bomber | M | Lobs a bomb; red circle, 1.2 s | Leave the circle. Blasts hurt guards too |
| Spitter | P | Poison dart | Hiding spot or heal cures |
| Turret | turret | Wall camera that sweeps and fires; cannot be killed | Timing, or its floor switch where there is one |
| Hunter, Gunner | H, G | As before; the Hunter now goes home after a cool-down | |

## Player abilities
- **Chime** (distraction): thrown 4.5 m ahead; unalerted guards walk to it. 2 per level; endless starts with 2, +1 per boss, max 3.
- **Super meter:** 3 stealth kills (victim unaware, no alarm) charge it. A fresh detection removes a third.
- **Supers**, bought in the main menu, one equipped:

| Super | Price | Effect |
|---|---:|---|
| Shadow Dash | free | Dash to the nearest enemy within 6 m: 1 hit |
| Whirlwind | 150 | Every enemy within 3.5 m: 1 hit, any side |
| Shadow Flurry | 300 | Up to 4 enemies within 7 m: 2 hits each |

## Where things appear
| Level | New | Level | New |
|---:|---|---:|---|
| 1 | Warden | 9 | rest; alarm lasers |
| 2 | super meter | 10 | armoured guards, 3-hit boss |
| 3 | chime | 11 | Sniper |
| 4 | Lookout | 12 | rest |
| 5 | Gunners, 2-hit boss | 13 | Bomber |
| 6 | rest | 14 | Spitter |
| 7 | Ninja | 15 | turret without a switch |
| 8 | turret with a switch | | |

Endless: zone 1 Warden, Gunner, Lookout; zone 2 Ninja, switch turret, armoured; zone 3 Bomber, Spitter, alarm lasers; zone 4 Sniper, plain turret. A new enemy appears alone in its chunk; at most 2 special types per chunk.

## Order of work
1. Health 100, bar, damage values, lasers.
2. Pathfinding for any guard, per-chunk grid in endless, alarm system, Warden.
3. Enemy hit points and stagger, attack warnings, Lookout, Sniper.
4. Chime, super meter, three supers and the shop.
5. Ninja, turret and switch, Bomber, Spitter.
6. Place everything in levels and endless chunks; test.
