# Endless mode

Its own game: a roguelike where every run starts from zero and only records are kept. The full plan and its phases are in [endless-plan.md](endless-plan.md). **All six phases are built** (storm, growth, levels, rooms, zones, dash, weapons, cards, five bosses, relics, Venom and Spirit, fusions, dash forms, champion traits, records and run summary). The owner has played it and sent several rounds of notes; numbers have not been balanced by long play.

## A run

Each zone has six rooms in a fixed rhythm: **opener, stealth, fork, peak** (a gauntlet or a champion), **shrine, boss**. `RoomDeck` deals them from shuffled piles, so a room comes back only after the others of its kind, never twice in a zone and never the same shape twice running. Any room may be built mirrored. Everything that grows is worked out from the room's number.

| Zone | Look | Danger | Joins the enemy |
|---|---|---|---|
| 1 Moonlit Barracks | blue | none | Warden, Gunner, Lookout |
| 2 Laser Vaults | teal | beams, sweepers, turrets | Hunter |
| 3 Poison Gardens | green | poison pools | Spitter, Bomber |
| 4 Sniper Rooftops | amber | walls turn to glass | Sniper, Ninja |
| 5 Black Citadel | crimson | everything | more champions |
| 6 on: Nightmare | the zone's, reddening | zones again in any order | see below |

Names, newcomers and dangers are in `EndlessZones` (`RoomTypes.cs`), colours in `Editor/EndlessRoomBuilder.cs`.

## Nightmare

The rank is how many zones past the fifth you are (`EndlessZones.NightmareRank`). Each banner names what is new.

| Rank | Joins | Also |
|---|---|---|
| 1 | **Reaver** in every Warden's place: a red samurai that dashes twice | a champion in every room, one more shot per volley, a third Abbess helper |
| 2 | **Gatling** in Gunners' places: a five-shot fan | two champions, two more shots, one more bomb, one more chained dash |
| 3 | **Demolisher** in places of Bombers, Spitters and some Gunners: three bombs in a row | a ring from every boss |
| 4 on | | two more bombs, two more chained dashes |

Shots fly 12% faster a rank (up to 45%), shooters aim 10% quicker a rank (down to 65%), and the room's budget grows 2 points a rank (up to 6). The numbers are in `EndlessRunManager.ApplyTierScaling` and `RoomFiller`. The newcomers never see further or wider than whoever they replace, so the route check still holds.

Each rank opens with a screen of its own (`Nightmares` holds its words; the HUD builder lays it out), the HUD counts the rank in red, and the records have a page of them.

**Bosses** get a layer of their own on top (`BossGuard.Hex`): ground that bursts under you, up to three in a row, and from rank 3 a ring with one gap, which pillars and walls shelter from. It pauses while the boss is open. Their own attacks also grow with the rank (more cleaves and charges, bolts and beams, blades and a second fan, rings, helpers, bombs).

## Rooms

- **Plans** are in `Editor/EndlessRooms.cs`, floor plans of rooms, doors and what stands inside (`FloorPlan.Parse` documents the notation; walls are worked out from the rooms). Doors at least 2 m wide; walls 1.5 m inside, 0.8 m on the south side so the camera sees over. 23 rooms and an arena. A 3 m porch is added to each entrance, and the next entrance is lined up with the last gate.
- **Filling** (`RoomFiller`): marked spots (`slot walk`, `post`, `range`, `elite`) get guards from a budget of 5 points in room 1 up to 14. Warden, Gunner and Lookout cost 2, the rest 3, armour 1, a champion 4 more. At most 6 guards, 1 Sniper, 1 Bomber and 2 each of Ninja, Hunter and Spitter. Marked dangers are switched on by zone, up to 2 or 3.
- **Seals** (`EndlessGate`): the gate opens once enough guards have fallen, one lantern for each. A guard taken by the storm counts, so nobody is ever stuck. Some rooms also have a golden plate that opens the gate.
- **Forks** (`ForkRoom`): two doors with their prizes written over them (heal 40%, big XP, three rare cards, three cards of one school, or a full super and a chime). Entering one shuts the other.
- **Shrines** (`ShrineRoom`): the storm waits 10 s; choose health, one more rank on a card you hold, or another way to dash.
- **Champions:** 2.5 times the health, larger, with a gold ring and a bar that always shows. Worth 3 times the XP and 6 m of storm. Each has one trait, named over its head: *Swift* (35% faster once roused), *Shielded* (ignores the first blow), *Volatile* (explodes after death), *Stormbound* (a bolt where you stand every 3 s), *Captain* (guards near it act 25% faster), *Regenerating*. No trait changes a patrol, so the route check still holds.
- **Stamps:** *Unseen*, *Swift* and *Untouched* each add 25% to the room's XP.

`EndlessWorldStreamer` keeps about 48 m built ahead. One prefab of each room is reused (`EndlessChunkInstance` puts every part back, or on the other side when mirrored). Guards come from `GuardPool`, about 31 in all, and are placed one a frame when the player enters the room before.

**After editing a room**, run `Tools/RoomCheck` (see [verification.md](verification.md)). It must report no faults: that is what guarantees an unseen way through every filling. Rules it enforces or that kept rooms fair:

- Leave 1.8 m clear beside a beam or a pool; put sweepers where the way is at least 4 m wide.
- A standing guard needs room behind it for at least one way it faces, and should not stare at the only way in.
- `par` is a little above the quickest unseen time. The storm and the Swift stamp are measured by it.

## Bosses and relics (`Endless/Bosses/`)

Iron Shogun always holds zone 1; the other four come in a new order in zones 2 to 5, then all five again in Nightmare, where they start in their second half. Each has an arena of its own (`boss ...` lines in `EndlessRooms.cs`, built by `EndlessRoomBuilder.BuildArena`).

| Boss, health | Attacks | How it opens | Second half (under 50%) |
|---|---|---|---|
| Iron Shogun, 550 | three cleaves; lines that split the floor in a fan; every third turn a charge whose lane follows you, then locks | charge into a pillar: 1.5 s | charges twice, five lines, slams a player hiding behind a pillar |
| Crescent Twins, 290 each | one vanishes and dashes, one throws five blades and every third time whirls them all round (marked faintly); every third dash they cross | a dash that misses: 1 s | the one left takes up both, faster |
| Bell Abbess, 525 | sound rings with three gaps, stopped by bells and pillars; every 9 s tolls fall on where you stand; calls two Gunners | cannot be hurt until three bells ring: 3 s | rings in pairs; bells ring 14 s instead of 24 |
| Storm Caller, 560 | blinks between five pads; in turn, bolts that follow, turning beams (lightning is the only warning) and a ring of bolts with one gap | grounds himself after three blinks: 1.8 s | four beams, five bolts, charged floor |
| Puppeteer, 560 | four copies that also throw, a flying hook every other round, every third round a thread from each of them; swaps with a copy while another pair pretends to | strike the real one (it alone leaves footprints, faint and gone in 2.4 s): 1.6 s; then he and the copies all reappear in new places | five copies, swaps and hooks every round, two bombs at once, two turrets |

- **Health:** the number in the table is what the boss is built with; endless multiplies it by 2.5 (`bossHealthScale`) and by the growth per room.
- **Shared rules** (`BossGuard`): a hit does not stop a boss or restart its attack; it cannot be hurt again for 1.1 s (`GuardSeconds`, shorter with Twin Fangs). While open (gold ring) it stands helpless and can be struck from any side, 0.65 s apart.
- **Chime in a fight:** it can be thrown whoever has seen the player, and lures no boss. What cards add to it (blast, bolts, poison) lands as usual. A stun (Cracked Bell) freezes a boss mid-move for at most 1.5 s, once every 10 s (`BossGuard.Daze`), and it can then be struck from any side; not a Twin gone in smoke, and while the Puppeteer's copies are out they all freeze together, with no ring, so the real one is not given away.
- **Super in a fight:** each strike of the blade that lands on a boss from behind adds a third of the meter (`GameEvents.OnBossBackstab`); the super's own blows do not. A super strikes through a boss's moment of guard after a hit (`IsSuperProof`, `DropGuard`), though not through a shield. Bosses keep `BodyRadius` clear of walls (the Shogun 0.8 m). It attacks where a hidden player was last seen. Lingering harm (`GuardBase.Sap`) ignores the stagger but not a shield.
- **Warnings:** a `FloorShape` both draws the warning and decides who is hit.
- **Colour and impact:** each boss's warning material has its own colour (`EndlessRoomBuilder.Theme`); call `Impact(shape)` as a patch is struck and `FloorImpact` shows it in that colour.
- **Aiming:** `Square` turns a boss all the way round to you and `AimLane` lets a lane follow before it holds. A plain `Turn` is timed and can stop short of anyone behind.
- **Harm inside a step** can end the fight there and then (the Thorns card strikes back). Do it last, or check `Fighting` after it.
- **The arena** (`BossArenaController`) takes several bosses, adds up their health for one bar, shows the name card and raises `OnBossBeaten` once, which is what counts a boss and pays a relic.
- Arena residents are not mirrored, so keep arenas symmetrical. Puppet copies are guards that give no kill, XP or streak and leave a bomb.

**Relics** (`Cards/RelicCards.cs`, one of three after a boss; a rare hand once all are held): Iron Crest (first hit of a room does nothing), Twin Moons (a second cut for 80%), Cracked Bell (chimes stun 3.5 s, bosses 1.5 s), Hourglass (the storm waits 10 s a room), Puppet Heart (once a zone survive a killing blow), Blood Contract (+100% damage, -35% health), Golden Mask (four cards), Raven Feather (two dashes).

## Storm (`ShadowStormController`, look and sound in `StormVisuals`)

- **Pace:** it crosses the player's room in that room's `par` times a slack of 2.4 in zone 1, down to 1.6 from zone 6. It never falls further behind than its leash, 10 m down to 7.5 m.
- **Stages**, by time in the zone: Rising Wind, Downpour (45 s, bolts near the front), Black Lightning (80 s, bolts on the player), The Maw (115 s, surges of 4 m). Killing the boss starts them again.
- **Ground:** a kill pushes it back 2 m, an ambush 3 m, a champion 6 m; an alarm brings it 3 m closer. Being ahead of the leash cannot be banked.
- **Caught:** 10 damage each half second, growing. No instant death.
- **Boss fights:** it becomes a ring closing from 16 m to 5.5 m over 75 s.
- The cloud stays below 2.5 m because the camera looks over it. `TopDownCameraFollow.LookBack` drops the camera back as it nears.

## Growth

- **Enemies**, each room: health +7%, bosses +5%, damage +3.5%, from a start of 0.8 of each kind's base damage. Base health and XP are per kind in `GuardSettings` (`healthPoints`, `xpValue`).
- **Player:** each level adds 6% damage, 6 max health, 20 healing and a hand of cards. About 3 levels in zone 1, then 2 or 3 a zone: upgrades are meant to be rare and felt.
- **XP** flies in as orbs (`XpOrbs`) and counts on arrival; leaving a room pays 30 more, growing with distance.
- Damage numbers, health bars and stamps: `CombatFeedback`.

## Dash, weapon and cards

**Dash** (`PlayerDash`; the button, or Space): 4.5 m the way the stick points, through guards but not walls, untouchable for 0.3 s, ready again after 4 s. With a guard in the way it ends 0.95 m behind it, stretching a little if it must, and strikes wait until it is over. It passes lasers, blades and shots.

**Weapon** (`Weapon.All`), asked for at the start of every run:

| | Strike | Ambush | Also |
|---|---|---|---|
| Katana | 100 | x2 | a dash through a guard leaves only a quarter of the wait for the next |
| Twin Fangs | 70, lands sooner | x4 | a guard that survives can be hurt again after 0.33 s instead of 0.55 s |
| Nodachi | 135, lands later | x1.5 | hits everyone in front within 2.2 m |

**Dash forms** (from shrines, one held at a time): *Smoke Step* (leaves smoke), *Blade Step* (cuts everyone you pass for 130%), *Twin Step* (one more dash in store), *Phase Step* (through inner walls and glass, never outer walls or sealed gates).

**Cards** (`Endless/Cards/`): 53, and 11 fusions, listed in `CardCatalog`. Three ranks unless marked. The table and fusions below are the first set; the second set follows them.

| School | Common | Rare | Epic | Mastery |
|---|---|---|---|---|
| **Shadow** | Ambusher (ambush +50% a rank), Soft Steps (sight -15%, meter -25% a rank) | Smoke Shroud (kills leave smoke, 4 to 7 s), Vanish (ambush kills make you invisible, 2 to 4 s) | First Blood (1): your first three strikes in a room are ambushes from any side | Chain Blink: ambush kills blink you on within 7 m, up to five times |
| **Blade** | Keen Edge (+40% a rank), Flow (+18% a hit, up to 5, 8, 12) | Cleave (100% to everyone within 2.4 to 4 m), Relentless (2 to 4 more strikes before a guard is thrown clear) | Counter (1): after a dash, a triple strike from any side | Executioner: under 50% health any hit kills; kills ready the dash |
| **Storm** | Static Blade (60% to 2 to 4 more), Storm Rage (+40, 70, 100% within 5 m of it) | Storm Leech (pushes it 4 to 8 m, heals 6 to 14), Thunder Step (bolts at both ends of a dash, 150 to 290%) | Conductor (1): storm bolts spare you and strike guards for 250% | Black Sky: every 4 s a bolt for 350% on the toughest guard in sight |
| **Venom** | Venom Edge (strikes poison for 100, 150, 200% more over 4 s), Caltrops (running drops spikes every 2.5, 2, 1.5 s) | Paralytic (poisoned guards 35, 50, 65% slower), Plague (they burst as they die, 3 to 4 m) | Toxic Chime (1): chimes leave a poison cloud worth 220% | Black Lotus: poison does triple to the unaware |
| **Spirit** | Afterimage (a dash leaves a decoy for 3 to 6 s), Echo Chime (a chime back every 14, 10, 6 s) | Shadow Twin (each strike repeats on a second guard, 75 to 125%), Crow (+50, 80, 110% on the most dangerous guard) | Soul Harvest (1): every 5th kill fills the super | Procession: decoys strike and draw every guard |
| **Body** | Iron Will (+50 health), Swift Steps (+12%), Thick Skin (-15, 27, 36% damage) | Blood Oath (kills heal 9, 14, 19), Quick Feet (dash 25, 42, 55% sooner) | Blade Deflect (every 1, 0.6, 0.3 s) | none |
| **Supers** | | | Whirlwind, Flurry (1): either replaces Shadow Dash, which every run starts with | |

**Fusions** (one rank, in the deck once both cards are held): *Blood Fog* (Smoke Shroud + Venom Edge: smoke poisons), *Ghost Bolt* (Vanish + Static Blade: reappearing strikes everyone within 4 m for 200%), *Mirror* (Afterimage + Counter: a guard going for the decoy is struck for triple), *Thunder Rush* (Thunder Step + Flow: quick strikes bring the dash back sooner), *Plague Crow* (Plague + Crow: killing the marked guard poisons the room), *Red Harvest* (Cleave + Blood Oath: hits heal, the spare becomes a shield).

**The synergy set** (`SynergyCards.cs`, never played yet):

| Build | Cards | Fusions |
|---|---|---|
| Dash | Spare Step (Body, +1 dash a rank, 2), Momentum (Blade, each dash adds damage, stacks 4), Killing Step (Shadow, kills recharge the dash) | *Storm Dancer* (Thunder Step + Spare Step), *Blade Cyclone* (Momentum + Killing Step) |
| Chime | Resonance (Spirit, the chime hurts), Storm Bell (Storm, it calls bolts) | *War Bell* (Resonance + Echo Chime) |
| Grit | Last Stand (damage when hurt), Thorns (being hit hurts those near), Bulwark (shield each room), all Body | *Undying* (Last Stand + Blood Oath) |
| Others | Lucky Edge and Glass Cannon (Blade), Wind Runner (Body, speed adds damage), Predator (Shadow, ambush kills stack until hit), Virulence (Venom, more on the poisoned), Lightning Rod (Storm, kills call a bolt), Grave Ward (Spirit, kills leave a decoy) | *Venom Trail* (Venom Edge + Quick Feet) |

**Buff tree** (`UI/CodexPage`, the menu's BUFFS): a tab for each school and one for supers, dash forms and relics. `CardLog` keeps which cards were ever offered or taken; only those are named. It is cleared by Reset progress.

**Hands** (`CardDeck`): three cards per level. An open mastery is always among them; otherwise one card at least comes from a school you use, there is a rare or better every second hand at the latest, and a boss's hand has no common cards. A mastery opens with **three different cards** of its school. New cards can be asked for once a zone (kept up to three); skipping heals 20. Cards wait until nobody has been after the player for 0.6 s, and ignore taps for the first third of a second. When every card is at its top rank, levels heal instead.

**How it fits together:** `Loadout` holds the weapon and the cards and is the run's `IBlade` (`RunModifiers.Active.Blade`, null in the tutorial). `GuardBase` asks it whether a guard may be struck from the front, how hard a strike lands, and tells it when one has. Lasting effects are added up afresh by `Loadout.Recompute` whenever anything changes; passing ones (`Card.Live`) every frame. Harm that is not the blade goes through `GuardBase.Jolt`, which holds a guard up for half a second instead of throwing it.

**Poison, slows, decoys and traits** live on the guard (`Guards/GuardBase.Status.cs`). Poison ticks through `Sap`; slows and traits scale the time a guard acts by (`Tempo`); a decoy is handed to its `VisionSensor`, so every guard that uses its sensor goes for it.

**To add a card**, write its class next to the others, with its numbers beside its words, and list it in `CardCatalog`.

**Pacing** was changed after the owner's first play (upgrades came too thick): levels cost 130 plus 60 a level (was 60 plus 14), most cards were made half again to twice as strong, and bosses lost about 30% of their health and 25% of their damage. These are estimates, not yet played.

**Balance so far** (measured before that change) comes from a paper model and about 300 runs by bots that play by the rules, not from people. For a bot that sneaks, one school is worth about four rooms over random picks (Shadow and Storm most). For one that brawls, attack cards alone gain nothing, because it dies as soon; Blade with a third of the hand spent on staying alive took it about eleven rooms further. The weapons ended close, within wide margins. Small samples misled more than once: compare the same seeds, and at least a dozen of them.

## Putting a run by (`RunSave`)

One run is kept in PlayerPrefs. It is written when a room is entered (and again 1.5 s later, once the room's pay has landed), after cards are picked, and after a prize or a boss. Leaving through the pause menu (SAVE AND QUIT), or the app going away, lowers the saved health to what is left but keeps the rest. CONTINUE starts at the door of that room with its guards fresh; once a room's prize is taken or its boss beaten, at the door of the next. Falling, restarting or NEW RUN ends it.

It holds the room (and whether mirrored), the zones dealt, the storm's stage, health, supers, chimes, weapon, cards and ranks, level, XP, kills, bosses, rerolls and hands still owed. **A card that remembers anything from one room to the next must override `Kept` and `Resume`**, and anything new that grows during a run must be added to `RunSave`.

## Records and the run summary

- **Records** (`EndlessProgress`, the only thing kept between runs): furthest distance and zone, most kills and bosses, best distance with each weapon, fastest kill of each boss. The page (`RecordsPage`) opens from the main menu and the weapon choice; the reset in the menu's settings clears them.
- **Summary** (`RunSummaryPage`, filled by `EndlessRunManager`): the distance counts up beside the best, then zone, kills, bosses and coins land one by one, over the retry panel.
- **Sources of harm:** wrap anything that hurts in `using (DamageTag.As("NAME"))`, or the summary says THE DARK felled you.

## Normal and hard mode

Normal mode lets a strike land on any guard or boss from any side; hard mode (`Preferences.HardMode`, chosen above PLAY on the menu) only from behind (`RunModifiers.AnySide`, set by `EndlessRunManager`). Ambush damage still needs a guard that has not noticed you. The mode is fixed for a run and saved with it (`RunSave.hard`); hard runs also keep their own best distance (`EndlessProgress.BestHardDistance`). The tutorial plays by normal rules.

## Looks of a run

Below and round every room is lower ground with rocks, pines, grass and stone lanterns (`StageKit.Outskirts`, one mesh a room, coloured by `ZoneLook.outside`). Walls marked for glass become framed windows. Each weapon has its own projectile.

## Run rules and the tutorial

`RunModifiers` starts neutral, and `StrikeDamage` returns plain hits unless `IsEndlessMode` is on, which is how the tutorial plays. The dash is added to the player by the scenes that have it, not by its prefab.

## Tuning and testing

Change numbers in `EndlessModeConfig.cs`, not in the asset: the builder resets the asset to the values in code. The enemy budget is in `RoomFiller.cs`.

In the editor: F1 gains a level, F2 jumps to the zone's boss, F3 takes damage, F4 raises the alarm, F5 shifts the world, F6 brings on the next storm stage, F7 opens the gate, F8 jumps to the next zone.
