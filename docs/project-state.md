# Project state and handoff

Start here. Last updated 2026-12-25.

## Where the work stands

- Everything up to endless phase 2, the walking fixes and the T-pose fix is on `main` and pushed (2026-12-25, `7081b62`). `feat/level-design` and `feat/gameplay-overhaul` are fully merged.
- Endless phase 3 (dash, weapons, cards) is committed locally, not pushed. The owner is away and asked for phases 4 to 6 to be finished, tested and committed one by one without waiting for them.
- `origin/main` has two commits of a teammate's that are not merged here (13 generated material files). Merge them before pushing.
- **In progress:** endless mode as a roguelike, in phases ([endless-plan.md](endless-plan.md), how it works: [endless.md](endless.md)). Phases 1 (storm, growth, levels), 2 (rooms, seals, forks, shrines, zones) and 3 (dash, weapons, cards) are built and tested by script. The owner has given no feedback on how any of them plays, so ask for it. Stop after each phase. Next: phase 4, five bosses, their arenas and relics.
- Building in the owner's editor rewrites scenes and prefabs with new internal IDs. Such changes are generated output, not hand edits.

## What the game is now

- 15 campaign levels built from text floor plans (`Editor/LevelPlans.cs`), each a different building shape.
- Endless mode: 23 hand-made rooms and a boss arena (`Editor/EndlessRooms.cs`), dealt in a new order, filled with new enemies and mirrored at random on every run, through five zones. The player picks one of three weapons, has a dash, and builds a hand from 26 cards in four schools (`Endless/Cards/`).
- Player: 100 HP, joystick, automatic kills, bush ambushes, drag-to-aim chime, stealth-charged super (three to buy), coins and paid healing.
- Enemies: Warden (alarm and halberd), Gunner, Hunter, Sniper, Lookout, Ninja, Bomber, Spitter, turrets with floor switches, armoured guards, multi-hit bosses.
- Level pieces: keys and locked doors, glass, lasers (alarm lasers from level 9), hiding spots, floor coins.
- Details: [endless.md](endless.md), [guards.md](guards.md), [player.md](player.md), [hazards.md](hazards.md), [levels.md](levels.md).

## Decisions made by the project owner

Do not reverse these without being asked.

- Campaign comes first, but **every feature must also work in endless mode** (see `CLAUDE.md`).
- Joystick movement; kills are automatic. No instant-death guards or lasers. Lasers damage; later ones also raise the alarm.
- Two-hit enemies react: knocked back, briefly untouchable, aware of the attacker.
- **Only the guard that sees a body is alerted.** No alarm, nobody else is called.
- The super meter fills only from kills nobody noticed, and nothing drains it. Supers are bought with coins; one is equipped.
- The chime is aimed by dragging, does no damage, and cannot be used once detected.
- Ordinary guards' sight is deliberately short (80% of the original range, 90% of the angle). Bosses kept theirs.
- The Ninja cannot be hurt mid-dash. Wardens attack by advancing and out-reach the player.
- Coins count the moment they are picked up.
- **Endless is its own game, a roguelike.** Every run starts from zero: only records are kept, no permanent upgrades. It gets a dash button (the campaign does not), health bars with damage numbers, and runs of 10-12 minutes.

## How the owner likes to work

- They play the build themselves and report what feels wrong. Verify fixes before saying they are fixed.
- They keep Unity open, run **Build Everything** and press Play straight away. Whatever a builder changes has to work without restarting Unity.
- Say plainly whether something is done, not done, or untested. Keep it short.
- Commit and push only when asked. "Push to main" means commit and push `main`.
- For large features they have asked for research and a written plan first.

## Open items and risks

- Not played by hand for balance, and never run on a phone. No Android APK yet; the build target may still be desktop.
- The GitHub repository is public and contains the Blink character pack, whose licence appears to forbid that (`LICENSES.md`). It is also in history.
- The two `.mp3` music tracks have no recorded source or licence.
- The original design document (`.docx`) is out of date.
- Art pass not started. Free CC0 candidates discussed: KayKit Adventurers, Skeletons, Character Animations and Dungeon packs; Kenney and OpenGameArt audio.
- Endless mode has no floor coins, one boss for every zone (four more come in phase 4), champions without special traits and only one kind of dash (phase 5). Its balance rests on a paper model and on bots, not on people.
- No on-screen icon shows that a key is held.
- The automated route check ignores attacks, second hits and bodies.

## Checking work

See [verification.md](verification.md).
