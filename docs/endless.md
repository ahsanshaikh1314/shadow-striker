# Endless mode

Its own game: a roguelike where every run starts from zero and only records are kept. The full plan and its phases are in [endless-plan.md](endless-plan.md). **All six phases are built** (storm, growth, levels, rooms, zones, dash, weapons, cards, five bosses, relics, Venom and Spirit, fusions, dash forms, champion traits, records and run summary). None of it has been balanced from play.

## A run

Each zone has six rooms in a fixed rhythm: **opener, stealth, fork, peak** (a gauntlet or a champion), **shrine, boss**. `RoomDeck` deals them from shuffled piles, so a room comes back only after the others of its kind, never twice in a zone and never the same shape twice running. Any room may be built mirrored. Everything that grows is worked out from the room's number.

| Zone | Look | Danger | Joins the enemy |
|---|---|---|---|
| 1 Moonlit Barracks | blue | none | Warden, Gunner, Lookout |
| 2 Laser Vaults | teal | beams, sweepers, turrets | Hunter |
| 3 Poison Gardens | green | poison pools | Spitter, Bomber |
| 4 Sniper Rooftops | amber | walls turn to glass | Sniper, Ninja |
| 5 Black Citadel | crimson | everything | more champions |
| 6 on: Nightmare | shifts | zones again in any order | a champion in every room |

Names, newcomers and dangers are in `EndlessZones` (`RoomTypes.cs`), colours in `Editor/EndlessRoomBuilder.cs`.

## Rooms

- **Plans** are in `Editor/EndlessRooms.cs`, in the campaign's notation plus a few lines (`LevelPlan.Parse` lists them). 23 rooms and an arena. A 3 m porch is added to each entrance, and the next entrance is lined up with the last gate.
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
| Iron Shogun, 770 | three cleaves; every third turn a charge | charge into a pillar: 2.5 s | charges twice; slams a player hiding behind a pillar |
| Crescent Twins, 400 each | one vanishes and dashes, one throws five blades; every third dash they cross | a dash that misses: 1.5 s | the one left takes up both, faster |
| Bell Abbess, 1000 | sound rings with three gaps; calls two Gunners | cannot be hurt until three bells ring: 5 s | rings in pairs; bells ring 14 s instead of 24 |
| Storm Caller, 800 | blinks between five pads; bolts that follow, or turning beams | grounds himself after three blinks: 3 s | four beams, five bolts, charged floor |
| Puppeteer, 800 | three copies, mines, a hook | strike the real one (it leaves footprints): 3 s | five copies that swap places, two turrets |

- **Shared rules** (`BossGuard`): struck from behind it is thrown clear and its attack is dropped. While open (gold ring) it stays put and can be struck from any side, 0.55 s apart. It attacks where a hidden player was last seen. Lingering harm (`GuardBase.Sap`) ignores the stagger but not a shield.
- **Warnings:** a `FloorShape` both draws the warning and decides who is hit.
- **The arena** (`BossArenaController`) takes several bosses, adds up their health for one bar, shows the name card and raises `OnBossBeaten` once, which is what counts a boss and pays a relic.
- Arena residents are not mirrored, so keep arenas symmetrical. Puppet copies are guards that give no kill, XP or streak and leave a bomb.

**Relics** (`Cards/RelicCards.cs`, one of three after a boss; a rare hand once all are held): Shogun's Crest (first hit of a room does nothing), Twin Moons (a second cut for 50%), Cracked Bell (chimes stun 2 s), Hourglass (the storm waits 6 s a room), Puppet Heart (once a zone survive a killing blow), Blood Contract (+60% damage, -40% health), Golden Mask (four cards), Raven Feather (two dashes).

## Storm (`ShadowStormController`, look and sound in `StormVisuals`)

- **Pace:** it crosses the player's room in that room's `par` times a slack of 2.4 in zone 1, down to 1.6 from zone 6. It never falls further behind than its leash, 10 m down to 7.5 m.
- **Stages**, by time in the zone: Rising Wind, Downpour (45 s, bolts near the front), Black Lightning (80 s, bolts on the player), The Maw (115 s, surges of 4 m). Killing the boss starts them again.
- **Ground:** a kill pushes it back 2 m, an ambush 3 m, a champion 6 m; an alarm brings it 3 m closer. Being ahead of the leash cannot be banked.
- **Caught:** 10 damage each half second, growing. No instant death.
- **Boss fights:** it becomes a ring closing from 16 m to 5.5 m over 75 s.
- The cloud stays below 2.5 m because the camera looks over it. `TopDownCameraFollow.LookBack` drops the camera back as it nears.

## Growth

- **Enemies**, each room: health +8.5%, bosses +6%, damage +4%, from a start of 0.8 of the campaign's damage. Base health and XP are per kind in `GuardSettings` (`healthPoints`, `xpValue`).
- **Player:** each level adds 3% damage, 3 max health, 10 healing and a hand of cards. About 6 levels in zone 1, then 4 to 5 a zone.
- **XP** flies in as orbs (`XpOrbs`) and counts on arrival; leaving a room pays 30 more, growing with distance.
- Damage numbers, health bars and stamps: `CombatFeedback`.

## Dash, weapon and cards

**Dash** (`PlayerDash`; the button, or Space): 4.5 m the way the stick points, through guards but not walls, untouchable for 0.3 s, ready again after 4 s. With a guard in the way it ends 0.95 m behind it, stretching a little if it must, and strikes wait until it is over. It passes lasers, blades and shots.

**Weapon** (`Weapon.All`), asked for at the start of every run:

| | Strike | Ambush | Also |
|---|---|---|---|
| Katana | 100 | x2 | a dash through a guard leaves only a quarter of the wait for the next |
| Twin Fangs | 70, lands sooner | x4 | a guard that survives can be hurt again after 0.7 s instead of 1.2 s |
| Nodachi | 135, lands later | x1.5 | hits everyone in front within 2.2 m |

**Dash forms** (from shrines, one held at a time): *Smoke Step* (leaves smoke), *Blade Step* (cuts everyone you pass for 70%), *Twin Step* (one more dash in store), *Phase Step* (through inner walls and glass, never outer walls or sealed gates).

**Cards** (`Endless/Cards/`): 38, and 6 fusions, listed in `CardCatalog`. Three ranks unless marked.

| School | Common | Rare | Epic | Mastery |
|---|---|---|---|---|
| **Shadow** | Assassin's Patience (ambush +30% a rank), Silent Footwork (sight -10%, meter -15% a rank) | Smoke Shroud (kills leave smoke, 2.5 to 4.5 s), Vanish (ambush kills make you invisible, 1 to 2 s) | First Blood (1): first strike in a room is an ambush from any side | Chain Blink: ambush kills blink you on, up to three times |
| **Blade** | Keen Edge (5 ranks, +20% each), Flow (+10% a hit, up to 5, 8, 12) | Cleave (60% to everyone within 1.8 to 3 m), Relentless (1 to 3 more strikes before a guard is thrown clear) | Counter (1): after a dash, a double strike from any side | Executioner: under 35% health any hit kills; kills ready the dash |
| **Storm** | Static Blade (35% to 1 to 3 more), Eye of the Storm (+20, 35, 50% within 5 m of it) | Storm Leech (pushes it 2 to 4 m, heals 3 to 7), Thunder Step (bolts at both ends of a dash, 80 to 160%) | Conductor (1): storm bolts spare you and strike guards | Black Sky: every 5 s a bolt for 200% on the toughest guard in sight |
| **Venom** | Envenomed Edge (strikes poison for 50, 80, 110% more over 4 s), Caltrops (running drops spikes every 3, 2.5, 2 s) | Paralytic (poisoned guards 20, 35, 50% slower), Plague (they burst as they die, 2 to 3 m) | Toxic Chime (1): chimes leave a poison cloud | Black Lotus: poison does double to the unaware |
| **Spirit** | Afterimage (a dash leaves a decoy for 1.5 to 3.5 s), Echo Chime (a chime back every 20, 15, 10 s) | Shadow Twin (each strike repeats on a second guard, 40 to 80%), Crow (+25, 40, 55% on the most dangerous guard) | Soul Harvest (1): every 8th kill fills the super | Procession: decoys strike and draw every guard |
| **Body** | Iron Will (+25 health), Swift Steps (+8%), Thick Skin (-8, 15, 21% damage) | Blood Oath (kills heal 4, 6, 8), Quick Feet (dash 15, 28, 40% sooner) | Blade Deflect (every 1.5, 1, 0.5 s) | none |
| **Supers** | | | Whirlwind, Shadow Flurry (1): either replaces Shadow Dash, which every run starts with | |

**Fusions** (one rank, in the deck once both cards are held): *Blood Fog* (Smoke Shroud + Envenomed Edge: smoke poisons), *Ghost Lightning* (Vanish + Static Blade: reappearing strikes everyone within 4 m), *Mirror Counter* (Afterimage + Counter: a guard going for the decoy is struck for double), *Rolling Thunder* (Thunder Step + Flow: quick strikes bring the dash back sooner), *Plague Crow* (Plague + Crow: killing the marked guard poisons the room), *Red Harvest* (Cleave + Blood Oath: hits heal, the spare becomes a shield).

**Hands** (`CardDeck`): three cards per level. An open mastery is always among them; otherwise one card at least comes from a school you use, there is a rare or better every third hand at the latest, and a boss's hand has no common cards. A mastery opens with **four different cards** of its school, usually around room 8 for someone set on it. New cards can be asked for once a zone (kept up to three); skipping heals 10. Cards wait until nobody has been after the player for 0.6 s, and ignore taps for the first third of a second. When every card is at its top rank, levels heal instead.

**How it fits together:** `Loadout` holds the weapon and the cards and is the run's `IBlade` (`RunModifiers.Active.Blade`, null in the campaign). `GuardBase` asks it whether a guard may be struck from the front, how hard a strike lands, and tells it when one has. Lasting effects are added up afresh by `Loadout.Recompute` whenever anything changes; passing ones (`Card.Live`) every frame. Harm that is not the blade goes through `GuardBase.Jolt`, which holds a guard up for half a second instead of throwing it.

**Poison, slows, decoys and traits** live on the guard (`Guards/GuardStatus.cs`). Poison ticks through `Sap`; slows and traits scale the time a guard acts by (`Tempo`); a decoy is handed to its `VisionSensor`, so every guard that uses its sensor goes for it.

**To add a card**, write its class next to the others, with its numbers beside its words, and list it in `CardCatalog`.

**Balance so far** comes from a paper model and about 300 runs by bots that play by the rules, not from people. For a bot that sneaks, one school is worth about four rooms over random picks (Shadow and Storm most). For one that brawls, attack cards alone gain nothing, because it dies as soon; Blade with a third of the hand spent on staying alive took it about eleven rooms further. The weapons ended close, within wide margins. Small samples misled more than once: compare the same seeds, and at least a dozen of them.

## Records and the run summary

- **Records** (`EndlessProgress`, the only thing kept between runs): furthest distance and zone, most kills and bosses, best distance with each weapon, fastest kill of each boss. The page opens from the weapon choice; the menu's reset clears them.
- **Summary** (`EndlessRunManager`, figures from `RunStats`): shown a moment after the fall, over the retry panel, with a CONTINUE button.
- **Sources of harm:** wrap anything that hurts in `using (DamageTag.As("NAME"))`, or it is counted as the blade (dealt) or THE DARK (taken).

## How it stays out of the campaign

`RunModifiers` starts neutral, and `StrikeDamage` returns plain hits unless `IsEndlessMode` is on. The dash is added to the player by the endless scene, not by its prefab. The same guard field counts hits in the campaign and health points here. Poison pools and lightning plates are shared pieces: the campaign's plans may use them too (`pool`, `plate`).

## Tuning and testing

Change numbers in `EndlessModeConfig.cs`, not in the asset: the builder resets the asset to the values in code. The enemy budget is in `RoomFiller.cs`.

In the editor: F1 gains a level, F2 jumps to the zone's boss, F3 takes damage, F4 raises the alarm, F5 shifts the world, F6 brings on the next storm stage, F7 opens the gate, F8 jumps to the next zone.
