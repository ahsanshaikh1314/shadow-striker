# Changelog

Only the changes worth knowing. Full history is in git.

## Unreleased

- **Code tidied for reading, with no change to the game:** `Level/` is split into `Progress/` (coins, skins, tutorial) and `Core/` (pathfinding); `LevelPlan` and `LevelValidator` are `FloorPlan` and `FloorPlanValidator`; the level events and calls are run ones (`OnRunStarted`, `OnRunFailed`, `RestartRun`, `FailRun`); `GuardBase` and the asset builder are split into files by job; `SuperType` has its own file. Saves are untouched.
- **The campaign is removed.** The 15 levels, level select, stars, floor coins, keys and locked doors, the paid heal, the supers shop and the win screen are gone, with the pieces only they used (multi-hit pips, boss room limits, the Victory and Caught animations, the win sound, an unused music loop). The game is the endless run and its tutorial. Saves keep coins, skins, records and runs.
- **Chime in boss fights:** throwable whoever has seen you. It lures no boss, but its cards work: blast, bolts and poison, and Cracked Bell now freezes a boss for up to 1.5 s, once every 10 s.
- **Striking a boss from behind charges the super**, a third at a time, and a super now lands on a boss even in its moment of guard after a hit (shields still hold).
- **New in-game music** (`sneaky-fight.mp3`).
- **Nightmare's ring** (every boss, from rank III) is now drawn with pillars' shadows in it, as the Bell Abbess's rings are. It already could not hit through them.
- **Storm Caller's daises:** the flat blue discs are now octagonal stone steps with circles and the storm's sign cut in, four conductors holding crystals, and cables in the floor between them. The one he stands on brightens and beats, and arcs jump to him as he lands.
- **Puppeteer:** every time he brings out his copies, the first included, he too vanishes in smoke and comes out somewhere else, facing as they do.
- **Strikes are quicker:** the first lands almost at once (about 0.06 s; the Nodachi a little later), and a guard that survives can be hit again after 0.55 s instead of 1.2 s, thrown back 1.5 m instead of 2.8 m. Bosses: 1.1 s between hits (was 1.6), 0.65 s when open (was 0.9).
- **Front and back by default; HARD mode** (chosen above PLAY) is back only. It is saved with the run and keeps its own best distance. The Front strikes setting is gone.
- **BUFFS in the pause menu**, with the cards of this run marked OWNED.
- **Health:** a bigger bar with a heart and a bold number, and red edges that pulse below 40% health.
- **Phone Back** (button or edge swipe) closes what is open, pauses a run, and from the menu puts the app away.
- **Cards that did not work:** Puppet Heart's cheated death was taken straight back by the storm; Plague Crow almost never counted its kill; Plague missed kills by a poison's last tick; Wind Runner missed speed from cards taken after it; Thorns did nothing behind a full shield; Conductor still let lightning plates hurt.
- **Hiding:** vents hide across as much as their steam shows (1.8 m, was 1.5); Stormbound champions no longer call lightning on a hidden player; the Puppeteer's copies no longer turn to follow one.
- **English** rewritten in card, tutorial, boss, shrine and summary text.
- **Tutorial made sturdy:** the bell, dash and super are locked until their lessons; each lesson starts with its guard at post and the alarm quiet; being seen for a few seconds starts the lesson over at its door; a lured guard waits longer and, if he does go home, the words say to ring again; the dash lesson needs a dash through the beam.
- **App icon:** the ninja under the gold moon. The pictures are in `Assets/_Game/ArtSource/Icon/`; **Shadow Strike > Set App Icon** (also part of the settings step of Build Everything) puts them in the player settings.
- **Tutorial can't be skipped by accident:** the steam guard can only be struck from the steam, the chime guard only once the chime has drawn him, and the last three only by the super, which takes all of them there. The words follow what the guard is doing.
- **Tutorial:** a new player's first PLAY walks them through walking, striking, steam, the chime, the dash and the super, then the card schools. SKIP or F9 leaves it; F9 in the menu turns it off; the menu's TUTORIAL button replays it.
- **Nightmare has a face:** a full screen for each rank (number, name, newcomer, what changes), NIGHTMARE II and a red mark on the HUD, and a NIGHTMARES page behind the records.
- **Boss colours:** each boss marks the floor in its own colour, and every floor strike flashes, throws sparks and, on circles, sends a ring out. The ring at a Twin's feet during a whirl now cuts.
- **The decoy a dash leaves** is a see-through copy of you in your pose.
- **Plate wires** go dark with their plate.
- **Unused art removed:** 437 files (93 MB) from the asset packs, the old stylized ninja and old generated files.
- **Endless only, for a play test:** the CAMPAIGN and SUPERS buttons are hidden from the menu (the supers only ever counted in the campaign). `ShowCampaign` in `ShadowStrikeUIBuilder` brings them back.
- **Chime button moved** above the super, larger, with room to drag every way. The campaign's coins and heal button moved to the left.
- **Three real swords:** a curved katana, hooked twin fangs and a long nodachi in forged steel, each its own model. The old glowing blades are LIGHT BLADES on the skins page, 200 coins. Weapon icons redrawn to match.
- **Rough ground:** the floor is lit through normal maps, its joints sink as the camera passes, and wet patches are puddles with ripples. Poison pools ripple too.
- **Puppeteer:** the hook and the threads now visibly fly and hurt what they pass through. The hook follows you before it holds; the threads are wider.
- **Iron Shogun:** he turns all the way round before attacking, his charge follows and leads you before it locks, and he steps clear of whatever is at his elbow first.
- **Crescent Twins:** faint lines show where each ring of blades will fly.
- **Bell Abbess:** health 700 to 525.
- **Floor shine:** the ground is much less glossy, and a Settings switch turns its glints off.
- **Tougher bosses:** two and a half times the health; a hit no longer throws them back or restarts their attack, and their openings are shorter with slower strikes.
- **Front strikes (trial):** a switch in Settings lets strikes land from any side, not only from behind. Off to begin with.
- **More builds:** 20 new cards. Dash (spare dashes, momentum, kills that recharge it), chime as a weapon, grit (shields, thorns, last stand) and one or more for each school, with five new fusions.
- **Buff tree:** a BUFFS page in the menu shows every card by school; taken ones are bright, unseen ones stay hidden.
- **Settings:** separate music and effects volumes, vibration and screen shake, also from the pause menu.
- **Swords held properly:** blades point forward, down and out from the fist, and the player idles with arms low.
- **Kunoichi** replaces the red-sash ninja as the second skin.
- **One new move per boss:** the Iron Shogun splits the floor in fans, the Twins whirl blades all round, the Bell Abbess tolls sound down on you, the Storm Caller cages you in bolts with one way out, and the Puppeteer and its copies all cast threads at once.
- **Buttons for two thumbs:** dash, chime and super sit larger in the bottom right corner; the joystick rests bottom left.
- **Fixed:** the camera jumping back and forth after a later boss, holes in the white samurai, and the Iron Shogun sinking into pillars and walls.
- **Land round the rooms:** rocks, pines, grass and stone lanterns on lower ground in each zone's colours, instead of empty black.
- **Spin your character** in the menu by dragging; it goes back when you let go.
- **Quieter controls and warnings:** a fainter joystick, and the Storm Caller's turning beams are no longer marked in red (the lightning is the warning). Bolts from above still are.
- **Carry on a run:** leaving an endless run keeps it; the menu offers CONTINUE (or NEW RUN) and it starts at the door of the room you were in, with your health, cards and levels. It ends only when you fall or start over.
- **Nightmare climbs:** Reavers (two dashes) join at its first rank, Gatlings (five-shot fans) at the second, Demolishers (three bombs) at the third, with more champions, bigger and faster volleys, redder light, and an extra attack laid over every boss.
- **Shots that look like what fired them:** bullets, rifle tracers, arrows, poison darts, turret bolts and the Twins' spinning blades, with trails and sparks, all flying two to three times faster. The Hunter carries a bow.
- **Real windows** in place of the flickering glass: framed panes that stop short of the walls they meet.
- **The electric floor** is sixteen smaller tiles, wall to wall, with no gaps to stand in.
- **Sharper characters in the menu:** the whole mesh, full-size textures with relief and shine, rendered at full resolution. In play they stay light.
- **UI rebuilt around the Bloodlines pack:** its framed buttons, pressed states, pointed bars, rings and check boxes on every screen, an elegant serif, a HUD of thin lines and bare numbers, settings on a page of their own, records as a trophy wall with portraits of the bosses, and a run summary that counts up.
- **Cards at a glance:** every name and text shortened to a few words.
- **Clearer fights:** sight cones are hardly more than a breath of colour, fade with distance, and bosses have none; attack warnings are a light wash with a clear edge. The Bell Abbess's waves break on bells and pillars. The Puppeteer's footprints are faint and brief, its copies throw too, and it trades places among decoys.
- **Enemies step as they turn,** head first, instead of spinning on the spot.
- **Walls of real masonry** with cracks, chips and moss, wooden crates, banners and rubble.
- **New look for every screen:** black, crimson, bone and gold in the Bloodlines style, a new font and icons, sounds on every button, and a 3D main menu with your character in it that leads with endless mode.
- **Skins and coins:** endless runs pay coins (1 for every 20 m, 15 for each boss); two skins to buy, Red Sash and White Samurai.
- **New effects:** a different blade streak for each weapon, soft smoke, sparks off armour, guards that flash when hurt and go dark when they fall, lighter sight cones that let the ground and warnings show through. Turrets stand on a post so they can be seen over walls.
- **New characters:** the player is a cyber ninja; every enemy and boss has a body, colours and weapon of its own, made from the team's model packs and moved by the same animations as before. The turret is a spider machine that keeps its legs still and turns its head.
- **New surroundings:** walls and pillars from the Maze pack in five zone colours, ground of paving, gravel and earth that blend into each other, banded crates, torii gates with bars of light, lanterns, bells, shrine statues. Bushes are now steam vents, and the player turns to a clear shimmer while hidden, dashing or vanished. Bright things spill light (bloom); GLOW in the menu turns it off.
- **Endless, fewer and stronger upgrades:** a level about half as often (3 in zone 1, then 2 or 3 a zone), each worth twice as much; most cards and relics hit much harder; a mastery opens with three cards; bosses have less health and damage and enemies grow more slowly.
- **Endless phase 6, records and finish:** a records page (furthest run, best with each weapon, fastest kill of each boss) opened from the weapon choice; a summary at the end of a run with what felled you, how it compares with your records, your build and where damage came from; a red flash when hurt and sounds for boss warnings and victories.
- **Endless phase 5, wider builds:** two new schools, Venom (poison) and Spirit (afterimages, a crow, a shadow that strikes with you); six fusion cards for pairs you already hold; four other ways to dash, offered at shrines; and champions that each carry a trait.
- **Endless phase 4, five bosses:** the Iron Shogun in zone 1, then the Crescent Twins, the Bell Abbess, the Storm Caller and the Puppeteer in a new order each run, each with its own arena, warnings drawn on the floor, a way to be opened up and a second half. A fallen boss offers one of three relics out of eight.
- **Endless phase 3, builds:** a dash that slips through guards and comes out at their backs; three weapons to choose from at the start of every run; 26 cards in four schools with ranks, masteries and new supers in place of the old upgrades; one new hand a zone, or skip and heal. Forks can now pay in cards of one school.
- **Endless phase 2, a different map every run:** 23 hand-made rooms with inner walls, side rooms and loops in place of the corridors, dealt in a new order, mirrored at random and filled with new enemies each time. Gates stay sealed until enough guards fall; forks offer two doors with different prizes; shrines give a rest and a choice before the boss. Five zones with their own colours, dangers and enemies, then Nightmare. Champions, poison pools, lightning plates and XP stamps for rooms played unseen, swiftly or untouched. Endless records start again.
- `Tools/RoomCheck` checks the endless rooms without Unity and draws them all on one page.
- Turrets switched off by a floor plate now stay off in endless too.
- Fixed: endless could freeze on the card screen once every card was at its highest rank.
- **Endless becomes a roguelike, phase 1:** a storm that keeps right behind you, worsens in four named stages and rings boss fights; enemies whose health and damage grow every room; levels that make you stronger; health bars, damage numbers and XP orbs; cards that wait until a fight is over.
- **Walking fixed for every guard:** legs follow the real direction and speed, no more gliding in a standing pose, guards turn before they set off, and guards answering an alarm no longer shove each other for one spot.
- The player slides along walls instead of sticking, and runs on after a strike instead of gliding.
- Lean into a guard to shove it aside. Guards notice bodies from much further, and only the witness investigates.
- Fixed: the clock kept running behind endless mode's upgrade cards.
- Fixed: after Build Everything in an open editor, every guard stood in a T-pose until Unity was restarted.
- Fixed: the ring round a bush you hide in never showed, nor did the red flash under a guard as you strike it. The bush's ring is now teal, to match the HIDDEN badge.

## 2026-12-25

- Imported third-party source packs: Adjustable Slash VFX, Alebardium Bloodlines UI, Maze modular kit, Modern GDR icons, Same Gev Dudios sci-fi robots and Timofei Shukshin UI sounds; documented under `docs/imported-assets.md`.
- **Combat update:** 100 HP; no more instant death; Warden alarm; Ninja, Sniper, Lookout, Bomber, Spitter and turrets; armoured guards and multi-hit bosses; drag-to-aim chime; stealth-charged supers bought with coins.
- **Stealth:** strike from bushes, shorter guard sight, hiding spots on every level from 2, knockback when a guard survives a hit.
- **Fixed:** endless mode's growing lag (a new chunk was spawned every frame); floor coins now pay when picked up.

## 2026-12-24

- **15 campaign levels** built from room-based floor plans in different building shapes, with keys, locked doors, glass and floor coins.
- **Endless mode** (merged from a teammate) connected to the menu and made to start correctly.
- UI overhaul; Hunter guards with pathfinding; gunner bosses with a three-bullet fan.

## 2026-12-23 and earlier

- Core game: joystick movement, automatic backstabs, vision cones, lasers, hiding, stars, coins and paid healing.
- All content generated by Editor builders; audio and UI art generated in code.
