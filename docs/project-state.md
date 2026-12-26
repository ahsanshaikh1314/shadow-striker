# Project state and handoff

Start here. Last updated 2026-12-26.

## Where the work stands

- **Third round of owner notes, built (2026-12-26), not committed:** chime button moved above the super; Puppeteer hook and threads made visible and damaging; Twins' blade rings marked faintly; Bell Abbess health cut to 525; Iron Shogun's aim fixed; three steel swords, with the old light blades sold on the skins page; floor normal maps and puddles; campaign hidden from the menu. **Checked only lightly:** both assemblies and the four changed shaders compile, and the floor and swords were judged from renders made outside Unity. Nothing was built or played; the owner tests. It needs **Build Everything**.
- Everything up to endless phase 2, the walking fixes and the T-pose fix is on `main` and pushed (2026-12-25, `7081b62`). `feat/level-design` and `feat/gameplay-overhaul` are fully merged.
- **All six phases of endless mode are built** ([endless-plan.md](endless-plan.md), how it works: [endless.md](endless.md)), committed to `main` and pushed one phase at a time (2026-12-25). Phases 4 and 5 were checked by script; phase 6 only compiles and builds, as the owner chose to test by hand. Nobody had played phases 1 to 6 by hand when they were finished, so ask how it feels. The owner then played it: it works, looks and feel aside, but upgrades came too thick. Levels are now half as frequent and stronger, with bosses and enemy growth eased to match ([endless.md](endless.md)); those numbers have not been played. Left to do: balance from play.
- **Second round of owner notes, built** (2026-12-25): windows instead of flickering glass, proper projectiles and a bow, a tighter electric floor, detailed menu characters, saved runs with CONTINUE, and a Nightmare that climbs rank by rank ([endless.md](endless.md)). Checked by script and pictures; the owner has not played it.
- **Visual and UI overhaul: built** (2026-12-25; made for endless, though the campaign shares the pieces). Characters, rooms, blended ground, steam vents and invisibility, bloom, the Bloodlines-style UI (rebuilt once at the owner's request, now in Ibarra Real Nova), a 3D main menu, skins, coins from endless, UI sounds, slashes, smoke, sparks and hit flashes. The owner approved characters, rooms and ground from pictures; the UI and effects came after that and he has not seen them move. How it is made: [asset-generation.md](asset-generation.md).
- The main menu leads with endless (PLAY). The campaign's button and the supers shop are hidden for a play test (`ShowCampaign` in `ShadowStrikeUIBuilder`).
- Building in the owner's editor rewrites scenes and prefabs with new internal IDs. Such changes are generated output, not hand edits.

## What the game is now

- 15 campaign levels built from text floor plans (`Editor/LevelPlans.cs`), each a different building shape.
- Endless mode: 23 hand-made rooms and five boss arenas (`Editor/EndlessRooms.cs`), dealt in a new order, filled with new enemies and mirrored at random on every run, through five zones. The player picks one of three weapons, has a dash, and builds a hand from 38 cards and 6 fusions (`Endless/Cards/`), with relics from bosses and other dashes from shrines.
- Player: 100 HP, joystick, automatic kills, ambushes from steam vents, drag-to-aim chime, stealth-charged super (three to buy), coins and paid healing.
- Enemies: Warden (alarm and halberd), Gunner, Hunter, Sniper, Lookout, Ninja, Bomber, Spitter, turrets with floor switches, armoured guards, multi-hit bosses.
- Level pieces: keys and locked doors, glass, lasers (alarm lasers from level 9), hiding spots, floor coins.
- Details: [endless.md](endless.md), [guards.md](guards.md), [player.md](player.md), [hazards.md](hazards.md), [levels.md](levels.md).

## Decisions made by the project owner

Do not reverse these without being asked.

- **The campaign is on hold and may be removed (2026-12-25).** Work on and test endless only. Leave the campaign as it is; do not delete it until the owner decides. (Before that, the campaign came first.)
- **The campaign is hidden from players (2026-12-26),** as a play test of whether they want only endless. Hidden, not removed.
- **The player's weapons are metal (2026-12-26).** The glowing blades are a thing to buy.
- Endless pays coins, for skins (2026-12-25): 1 for each 20 m and 15 for each boss.
- **Little to read (2026-12-25):** names, cards and hints must explain themselves at a glance. No sentences on cards.
- Joystick movement; kills are automatic. No instant-death guards or lasers. Lasers damage; later ones also raise the alarm.
- Two-hit enemies react: knocked back, briefly untouchable, aware of the attacker.
- **Only the guard that sees a body is alerted.** No alarm, nobody else is called.
- The super meter fills only from kills nobody noticed, and nothing drains it. Supers are bought with coins; one is equipped.
- The chime is aimed by dragging, does no damage, and cannot be used once detected.
- Ordinary guards' sight is deliberately short (80% of the original range, 90% of the angle). Bosses kept theirs.
- The Ninja cannot be hurt mid-dash. Wardens attack by advancing and out-reach the player.
- Coins count the moment they are picked up.
- **Endless is its own game, a roguelike.** Every run starts from zero: only records are kept, no permanent upgrades. A run left unfinished can be taken up again (asked 2026-12-25); it is gone once it ends. It gets a dash button (the campaign does not), health bars with damage numbers, and runs of 10-12 minutes.

## How the owner likes to work

- They play the build themselves and report what feels wrong. Verify fixes before saying they are fixed.
- They keep Unity open, run **Build Everything** and press Play straight away. Whatever a builder changes has to work without restarting Unity.
- Say plainly whether something is done, not done, or untested. Keep it short.
- Commit directly to `main`, no feature branches (asked 2026-12-25).
- Commit and push only when asked. "Push to main" means commit and push `main`. For work in phases they asked for a push after each one.
- For large features they have asked for research and a written plan first.

## Open items and risks

- Not played by hand for balance, and never run on a phone. No Android APK yet; the build target may still be desktop.
- The new floor shader reads about nine textures a pixel; its cost on a phone is unmeasured.
- The GitHub repository is public and contains the Blink character pack, whose licence appears to forbid that (`LICENSES.md`). It is also in history.
- The two `.mp3` music tracks have no recorded source or licence.
- The original design document (`.docx`) is out of date.
- The new art has never run on a phone. Bloom costs about 4 ms a frame on an Intel UHD 620 laptop chip. A furnished room measures 20,000 to 68,000 triangles, and up to three rooms can be in view.
- The repository now also holds six more Asset Store packs, and models made from them; the same licence problem applies. The four `.glb` characters, the spider and `Shanks.fbx` have no recorded source.
- Leaving a run through the pause menu pays no coins; only a run that ends does.
- Endless mode has no floor coins. Its balance rests on a paper model and on bots, not on people, and phases 4 to 6 (bosses, relics, Venom, Spirit, fusions, traits) have had no balance runs at all.
- Never run at all: the records page and the campaign after the phase 4 to 6 changes and the overhaul. Never heard by anyone: the UI sounds, which were picked by length and pitch.
- `Assets/Modern GDR - Free icons pack/01_Demo/Resources` (5.4 MB, unused) ships in every build because of its folder name; removing it is the owner's call.
- Not checked by script either: how anything looks or sounds; the effects of Shadow Twin, Ghost Bolt, Mirror, Thunder Rush, Plague Crow, Blood Fog, Black Lotus, Caltrops, Blade Step and Smoke Step; bosses in Nightmare; boss fights in Workshop or TwinRing without the test forcing their fall.
- No on-screen icon shows that a key is held.
- The automated route check ignores attacks, second hits and bodies.

## Checking work

See [verification.md](verification.md).
