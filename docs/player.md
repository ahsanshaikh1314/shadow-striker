# Player

`PlayerController` reads `VirtualJoystick.Direction` in `Update` and applies movement in `FixedUpdate`. Input becomes an X/Z direction, with magnitude clamped to 1; speed is `moveSpeed * inputMagnitude` (default 4 m/s). A Rigidbody moves the player, with gravity disabled and Y position and rotation frozen. Turning uses `Mathf.SmoothDampAngle` with a default 0.1 s turn-smoothing time. When game input is inactive, movement input and velocity are cleared.

Health is 100. `TakeDamage` ignores non-positive damage, dead players, active invincibility, and inactive gameplay. Accepted damage reduces HP, starts the configured invincibility timer (default 0.6 s), raises hit/HP events, and triggers the Hit animation. While the timer remains, further damage is ignored and the visual flashes through an emission property block when renderers are available, or by toggling the visual root otherwise. Reaching zero HP triggers `FailReason.OutOfHealth` and the Dead animation state.

Hiding uses an overlap counter rather than a single boolean input: entering a hiding-spot trigger increments it and exiting decrements it, clamped at zero. The player is hidden while the count is greater than zero, which updates the `IsHidden` animator parameter and raises `OnPlayerHiddenChanged`. Vision checks and guard auto-kills both reject a hidden player.

When a guard begins its kill wind-up, it calls `PlayKillStrike`. The player faces the target, writes the current value to Animator integer `AttackIndex`, and triggers `Attack`; the index cycles through 0, 1, and 2. A slash arc is also spawned. This trigger occurs at the start of the guard's wind-up, before the guard is marked dead.

## Healing and coins

`GameManager.TryHeal` restores 35 health for coins while playing and below max HP. The price starts at 50 and doubles with each use in the same attempt. `Wallet` (PlayerPrefs) starts at 50 coins; coins are earned only the first time each star is earned (clear +15, every guard +10, unseen and unhurt +10); with floor coins the 15 levels hold 665 coins in total. Spent coins are not refunded on restart. "Reset progress" resets stars, best times and the wallet. Healing is an addition to the original design doc, which specified joystick-only input and no monetization; coins cannot be bought.

## Stars and feedback

`GameManager` scores each clear and stores stars and best time through `LevelProgress`. `GameFeel` adds hit-stop, camera shake and vibration. Win and fail panels appear after 0.8 s.

## Abilities

`PlayerAbilities` holds the chime (2 per level; drag its button to aim a thrown stone, guards within 5 m of where it lands go to look; unusable once any guard or turret has noticed you) and the super meter (3 kills made while no guard has noticed you; nothing takes it away). `SuperShop` stores which super is owned and equipped. Poison (`ApplyPoison`) never takes health below 1; hiding or healing cures it.
