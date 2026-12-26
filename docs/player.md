# Player

`PlayerController` moves a rigidbody at 4 m/s from the floating joystick (WASD in the editor). Its capsule is **frictionless**, so it slides along walls and round doorway edges. Health is 100; a hit gives 0.6 s of invincibility. Poison ignores invincibility but stops at 1 health and is cured by hiding or healing.

## Abilities (`PlayerAbilities`)

- **Kills** are automatic (see [guards.md](guards.md)).
- **Chime:** 2 per level (endless: 2, +1 per boss, max 3). Its button stands above the super. Hold it and drag to aim; the stone flies 1.5-8 m, over walls, and guards within 5 m of where it lands go to look. Unavailable once any guard or turret has noticed you.
- **Super meter:** fills from 3 kills that nobody noticed. Nothing drains it.
- **In endless mode** the player also has a dash, a weapon and cards, and starts with Shadow Dash whatever was bought: see [endless.md](endless.md).
- **Supers** (`SuperShop`, main menu, one equipped; the shop's button is hidden while the campaign is): Shadow Dash (free, nearest enemy within 6 m), Whirlwind (150, spins like a top, everyone swept past within 3.5 m), Shadow Flurry (300, four enemies within 7 m, two hits each).

## Health, coins and stars

- **Heal button:** +35 health for 50 coins, doubling with each use in one attempt. Hidden in endless.
- **Coins:** the wallet starts at 50. Clearing a level pays 15, each other star 10, once each. A floor coin pays 5 the moment it is picked up, once ever. The 15 levels hold 665 in all. An endless run pays 1 for every 20 m and 15 for each boss when it ends (`EndlessRunManager.CoinsFor`).
- **Skins** (`SkinShop`, main menu, looks only, in both modes): Cyber Ninja (free), Kunoichi (250), White Samurai (500). `PlayerSkin` swaps the model before anything else on the player wakes.
- **Swords** (`PlayerSwords`): each weapon is its own forged-steel model (`CharacterLooks`); LIGHT BLADES (200, on the skins page, both modes) swaps them for the glowing ones.
- **Stars:** boss killed; every guard killed; never spotted and never hurt.
- **Saves:** `LevelProgress.EnsureSaveVersion` clears progress once when the level set changes (currently version 2). "Reset progress" also clears supers and the endless record.

## Tutorial

`TutorialBuilder` makes `Tutorial.unity`, a corridor of six rooms (plan inside the builder) with a gate after each lesson; `TutorialDirector` runs it and the player cannot fall there. Abilities are locked until their lesson, each lesson settles every guard and the alarm, and `Retry` starts a lesson over when the player has been seen too long. Each lesson's guard carries a `GuardBase.StrikeRule`, so it can only be taken the way it teaches, and the lesson's super is Shadow Flurry (`PlayerAbilities.Lesson`) so that it takes all three; a run's own Shadow Dash takes one. PLAY leads to it only for someone with no run behind them (`TutorialProgress`, records and saved run). SKIP or F9 leaves it, F9 in the menu turns it off, TUTORIAL in the menu replays it, and resetting progress makes the player new again.

## Screen and controls

The joystick floats under the left thumb (it rests bottom left). Dash (largest, bottom corner), super and, on top, chime are stacked up the right edge (`ShadowStrikeUIBuilder`, `EndlessHudBuilder`). In the menu, dragging anywhere off a button spins the character (`MenuStage`). The player idles with arms low, and each sword is aimed from that pose so that it points forward, down and out (`CharacterLooks.Holds`).

## Phone Back

`PhoneBack` (made at start-up, lives across scenes) listens for Android's back callback (13 and later) and the Escape key. It presses the showing `BackButton` of greatest depth; with none, it pauses a game in play, and from the main menu sends the app to the background. A new screen with a way out needs a `BackButton` (`UiKit.GoesBack`).

## Health on screen

The bar at the top left carries the number; below 40% health the edges of the screen pulse red (`HUDController.Warn`).

## Settings (`Core/Preferences`, menu and pause)

Music and effects volumes (music ignores the listener's volume, effects are it), vibration, screen shake, Glow (post-processing), 60 FPS and Floor shine (glints on stone and water; the shader reads `_GroundShine`, and the relief stays either way).
