# Endless mode

Its own game: a roguelike where every run starts from zero and only records are kept. The full plan and its phases are in [endless-plan.md](endless-plan.md). **Built so far: phases 1 and 2** (storm, growth, levels, rooms, zones). The dash, weapons, new cards and more bosses are to come.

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
- **Forks** (`ForkRoom`): two doors with their prizes written over them (heal 40%, big XP, three rare cards, or a full super and a chime). Entering one shuts the other.
- **Shrines** (`ShrineRoom`): the storm waits 10 s; choose health, one more rank on a card you hold, or a full super.
- **Champions:** 2.5 times the health, larger, with a gold ring and a bar that always shows. Worth 3 times the XP and 6 m of storm.
- **Stamps:** *Unseen*, *Swift* and *Untouched* each add 25% to the room's XP.

`EndlessWorldStreamer` keeps about 48 m built ahead. One prefab of each room is reused (`EndlessChunkInstance` puts every part back, or on the other side when mirrored). Guards come from `GuardPool`, about 31 in all, and are placed one a frame when the player enters the room before.

**After editing a room**, run `Tools/RoomCheck` (see [verification.md](verification.md)). It must report no faults: that is what guarantees an unseen way through every filling. Rules it enforces or that kept rooms fair:

- Leave 1.8 m clear beside a beam or a pool; put sweepers where the way is at least 4 m wide.
- A standing guard needs room behind it for at least one way it faces, and should not stare at the only way in.
- `par` is a little above the quickest unseen time. The storm and the Swift stamp are measured by it.

## Storm (`ShadowStormController`, look and sound in `StormVisuals`)

- **Pace:** it crosses the player's room in that room's `par` times a slack of 2.4 in zone 1, down to 1.6 from zone 6. It never falls further behind than its leash, 10 m down to 7.5 m.
- **Stages**, by time in the zone: Rising Wind, Downpour (45 s, bolts near the front), Black Lightning (80 s, bolts on the player), The Maw (115 s, surges of 4 m). Killing the boss starts them again.
- **Ground:** a kill pushes it back 2 m, an ambush 3 m, a champion 6 m; an alarm brings it 3 m closer. Being ahead of the leash cannot be banked.
- **Caught:** 10 damage each half second, growing. No instant death.
- **Boss fights:** it becomes a ring closing from 16 m to 5.5 m over 75 s.
- The cloud stays below 2.5 m because the camera looks over it. `TopDownCameraFollow.LookBack` drops the camera back as it nears.

## Growth

- **Enemies**, each room: health +8.5%, bosses +6%, damage +4%, from a start of 0.8 of the campaign's damage. Base health and XP are per kind in `GuardSettings` (`healthPoints`, `xpValue`).
- **Player:** a strike does 100, doubled on a guard that has not noticed anyone (`GuardBase.IsUnaware`). Each level adds 3% damage, 3 max health, 10 healing and a card. About 6 levels in zone 1, then 4 to 5 a zone.
- **XP** flies in as orbs (`XpOrbs`) and counts on arrival; leaving a room pays 30 more, growing with distance.
- **Cards** wait until nobody has been after the player for 0.6 s, so they never interrupt a fight. Once every card is at its top rank, levels heal instead.
- Damage numbers, health bars and stamps: `CombatFeedback`.

## How it stays out of the campaign

`RunModifiers` starts neutral, and `StrikeDamage` returns plain hits unless `IsEndlessMode` is on. The same guard field counts hits in the campaign and health points here. Poison pools and lightning plates are shared pieces: the campaign's plans may use them too (`pool`, `plate`).

## Tuning and testing

Change numbers in `EndlessModeConfig.cs`, not in the asset: the builder resets the asset to the values in code. The enemy budget is in `RoomFiller.cs`.

In the editor: F1 gains a level, F2 jumps to the zone's boss, F3 takes damage, F4 raises the alarm, F5 shifts the world, F6 brings on the next storm stage, F7 opens the gate, F8 jumps to the next zone.
