# Project state

Start here. Last updated 2026-12-27. How to work on the project (build, test, git) is in [handoff.md](handoff.md).

## The game in one paragraph

Shadow Strike is a portrait mobile stealth-assassin game (Unity `6000.6.6f1`, URP, Android): **an endless roguelike** of hand-made rooms and five boss arenas, where the player moves with a joystick, kills automatically, dashes, throws a chime, uses a super, and builds a hand of cards. A tutorial comes first for a new player.

## Where the work stands

Everything is on `main`. Endless is feature-complete as planned and has had several rounds of the owner's notes from play.

The code was restructured for reading on 2026-12-27 (`CHANGELOG.md` lists the renames). Checked in a scratch copy: it compiles for the editor and Android, a from-empty Build Everything makes the same content as before, and a scripted run of the menu, tutorial and all five bosses found no errors. **It has not been play tested by the owner, and nothing was run on a phone.** The code tour is up to date and has a "Change it" section; its recipes compile but none was tried in the game.

The latest round (2026-12-27, **not yet play tested**): the campaign removed, the chime usable in boss fights, back strikes on bosses charging the super, new in-game music. **Needs Build Everything.**

Earlier rounds (2026-12-26) added a tutorial, Nightmare screens, boss warnings in each boss's colour, hard mode (normal strikes from front and back), phone Back, buffs in the pause menu, a low-health warning, and fixes to cards and bosses; the owner is play testing them.

What is in it:

| Area | State | Details |
|---|---|---|
| Rooms, zones, storm, forks, shrines, Nightmare | built | [endless.md](endless.md) |
| Five bosses, four attacks or more each | built; much tougher since 2026-12-26 | [endless.md](endless.md) |
| Cards: 53 plus 11 fusions, 8 relics, 4 dash forms | built; some never played | [endless.md](endless.md) |
| Saved runs (CONTINUE), records, buff tree | built | [endless.md](endless.md) |
| Characters, rooms, land round the rooms, effects, UI | built | [asset-generation.md](asset-generation.md) |
| Settings: volumes, vibration, shake, glow, 60 FPS, floor shine | built | [player.md](player.md) |
| Hard mode, phone Back, buffs in the pause menu, low-health warning | built | [endless.md](endless.md), [player.md](player.md) |
| Tutorial (`Tutorial.unity`), for a player who has never run | built | [player.md](player.md) |

## Decisions made by the project owner

Do not reverse these without being asked.

- **The campaign is removed (2026-12-27).** Endless is the whole game; do not bring level pieces back.
- **The player's weapons are metal (2026-12-26).** The glowing blades are a thing to buy.
- **The run is a roguelike.** Every run starts from zero: only records, coins, skins and the list of cards seen are kept. A run left unfinished can be taken up again; it is gone once it ends.
- Endless pays coins, for skins: 1 for each 20 m and 15 for each boss.
- **Little to read:** names, cards and hints explain themselves at a glance. No sentences on cards.
- **Builds matter.** The owner likes cards that feed one another (their example: Thunder Step with a short dash cooldown and extra dashes) and wants more of that.
- **Upgrades are rare and felt**, not constant.
- **Bosses must be a real fight:** high health and no stun-locking (2026-12-26).
- **Strikes land from front and back by default; HARD mode is back only (2026-12-26).** Strikes are quick: the first almost at once.
- **In a boss fight the chime can be thrown but lures no boss; only what cards add to it (stun, poison, blasts) affects bosses. Back strikes on a boss charge the super (2026-12-27).**
- Joystick movement; kills are automatic. No instant-death guards or lasers.
- The super meter fills only from kills nobody noticed. The chime is aimed by dragging.
- Subtle warnings and sight cones; the screen must not fill with red. Thunder attacks that are obvious by themselves get no floor mark.
- One elegant serif font (Ibarra Real Nova); the pack's gothic font and Jost were ruled out.
- Buttons are laid out for two thumbs: stick left, dash, chime and super right.
- Teal light is the player's and never an enemy's.

## How the owner likes to work

- They play the build themselves and report what feels wrong. Run only the most needed checks, and say plainly what was not tested.
- They often ask for quick delivery and to spend few tokens.
- Commit directly to `main`, no branches, and push after each piece of work.
- Say whether something is done, not done or untested. Keep it short and in plain words.
- They keep Unity open, run **Build Everything** and press Play. Whatever a builder changes must work without restarting Unity.

## Open items and risks

- Balance: nothing has been balanced from long play. Newest and least known: boss health now that bosses can be hit from the front and more often, guards in normal mode, the 20 synergy cards (Glass Cannon with Lucky Edge, stacked dash cards), Nightmare.
- Never played by script or hand: most new boss moves, the Shogun's wider body against pillars, several card effects.
- The new floor shader reads about nine textures a pixel; its cost on a phone is unmeasured.
- Never run on a phone; no Android APK has been made. Bloom costs about 4 ms a frame on a laptop Intel UHD 620.
- The GitHub repository is public and holds Asset Store packs whose licences appear to forbid that ([LICENSES.md](../LICENSES.md)); it is in history too. Only the repository owner, a teammate, can change this.
- The four `.glb` characters, the spider, `Shanks.fbx` and the two `.mp3` tracks have no recorded source.
- Leaving a run through the pause menu pays no coins; only a run that ends does.
- The original design document (`Shadow_Strike_Stealth_Game_Design_Doc___Build_Plan.docx`) is out of date.
