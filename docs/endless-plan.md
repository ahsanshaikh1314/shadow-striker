<!-- Approved by the project owner on 2026-12-25. -->
> **Historical.** All phases are built and much has changed since. For current behaviour read [endless.md](endless.md) and [project-state.md](project-state.md).

# Shadow Strike: endless mode as a roguelike

## Context
Endless is one corridor repeated, with one boss, 12 upgrades and a storm nobody feels. You want it to be its own game: a roguelike where enemies and player both keep growing, with real builds, a storm that presses, maps as good as the campaign's, five different bosses and more powers.

Your choices: a **dash button**, **health bars with damage numbers**, runs of **10-12 minutes**, and **records only** between runs. So every run starts from zero, and all the variety has to come from inside the run.

The campaign does not change. Numbers marked † come from a paper model, not from play, and will be tuned after you try them.

## What is wrong today
| Area | What the code does now |
|---|---|
| Storm | Moves at 1.6 m/s; you run at 4. Each kill freezes it for a second, and it slows down within 4 m of you, just as it would come on screen. A runner never has it closer than 10 m†, while a careful stealth player is caught by the second room†. It punishes the wrong player. |
| Enemies | Ordinary guards' health and damage never change. Only patrol speed (up to 1.4x) and fire rate (up to 1.5x) rise. |
| Upgrades | They dry up: level 6 by room 10, only level 9 by room 30†. Half of the 12 are plain percentages. |
| Maps | All 12 rooms are the same 12 x 24 m box with up to four crates. No inner walls, and nothing stops you sprinting past everyone. |
| Bosses | One gunner who stands still and takes 2-4 hits. |

## The run
```
pick a weapon -> ZONE 1 ........................................ ZONE 5 -> NIGHTMARE (loops, harder)

one zone, about 2 minutes:
opener -> stealth room -> fork -+- door A -+-> peak room -> shrine -> BOSS -> relic, next zone
                                +- door B -+
tension:  low      medium       your choice      high        rest     highest
```

## 1. The storm
**It paces itself to the room.** A route search finds how fast each room can be crossed unseen. The storm gets 2.4 times as long in zone 1, down to 1.6 times from zone 6. Hard rooms give more time, and dawdling costs you anywhere.

| Zone | Storm speed | Furthest it falls behind | You can stand still for | Closest it gets: good stealth / careful player |
|---|---|---|---|---|
| 1 | 1.0 m/s | 10 m | 10 s | 6.4 m / 3.8 m |
| 3 | 1.2 m/s | 9 m | 7 s | 4.7 m / 1.6 m |
| 5 | 1.4 m/s | 8 m | 5.5 s | 2.9 m / caught |

(†) It is slower than today's storm, but it is always right behind you.

- **Four named stages per zone**, announced ahead and shown on the HUD: *Rising Wind* (wall only), *Downpour* at 45 s (bolts hit near the front), *Black Lightning* at 80 s (a marked circle on your position every 3 s, 0.9 s to leave it), *The Maw* at 115 s (the wall surges 4 m every 8 s, with a warning). Killing the boss resets them.
- **Kills buy ground** instead of freezing it: 2 m, 3 m for an ambush, 6 m for an elite. An alarm costs you 3 m.
- **Caught:** 10 damage every half second, growing by zone. No instant death.
- **Boss fights:** the storm closes in as a ring, down to 5.5 m over 75 s.
- **Seen and heard:** a rolling wall up to 2.5 m high (any taller and it would hide you from this camera), rain, a wind sound that grows as it nears, a distance meter, and the camera pulls back when it is within 8 m.

## 2. Growth
- **Enemies, every room:** health +8.5%, damage +4%, compounding. Bosses gain 6% health. Lasers, turrets and the storm grow too.
- **You, every level:** +3% strike damage, +3 max health, heal 10, and a choice of three cards. About 6 levels in zone 1, then 4 a zone.
- **Base numbers:** your strike does 100 and an ambush doubles it. Lookout and Sniper 80 health, Gunner and Ninja 100, Warden 120, Hunter 130, armoured x1.6, elite x2.5, boss 770.

| Zone | Enemy health / damage | Open hits to kill a Warden: random / decent / focused build | By ambush | Boss strikes needed |
|---|---|---|---|---|
| 1 | x1 / x1 | 2 / 2 / 2 | 1 / 1 / 1 | 8 / 8 / 7 |
| 3 | x2.7 / x1.6 | 2.2 / 2.0 / 1.5 | 1.1 / 1 / 1 | 11 / 8 / 5 |
| 5 | x7.1 / x2.6 | 3.9 / 2.6 / 1.0 | 1.9 / 1.1 / 1 | 16 / 10 / 4 |
| 7 | x19 / x4.1 | 7.3 / 4.2 / 1.8 | 3.0 / 1.6 / 1 | 24 / 13 / 4 |

(†) Random picks slowly lose, a decent build lasts to about zone 6, and a focused one still kills in one or two hits. Ambushing stays the best way to kill.

**Elites** (one or two a zone, more later) carry one visible trait: *Swift*, *Shielded* (ignores the first hit), *Volatile* (explodes after death), *Stormbound* (a bolt where you stood every 3 s), *Captain* (nearby guards act 25% faster), *Regenerating*.

## 3. Maps
Rooms are written in the campaign's floor-plan notation, so they get inner walls, side rooms, loops and any shape. Each is hand-made; what fills it changes every run.

**What makes them different each time**
- Every room also exists mirrored. Entrances and exits sit at different places, so the path bends.
- Guards are not fixed. Rooms have marked spots (patrol, post, long view, elite), filled from a budget that grows: 5 points in room 1, up to 14. A Warden costs 2, a Sniper 3, an elite +4. At most 6 guards, 1 Sniper, 1 Bomber and 2 Ninjas a room.
- No room repeats within a zone, and never the same shape twice in a row.
- **Exits are sealed** until you kill 1-3 guards or reach a lever in a side room. That ends sprinting past everyone. Guards taken by the storm count, so you can never be stuck.
- **Forks:** two doors, each showing its reward (heal, big XP, rarer next card, or all three cards from one school). The other door shuts behind you.

| Zone | Look | New danger | Joins the enemies | Boss |
|---|---|---|---|---|
| 1 Moonlit Barracks | blue | patrols, bushes | Warden, Gunner, Lookout | Iron Shogun, always |
| 2 Laser Vaults | teal | beams, turrets | Hunter | one of the other four |
| 3 Poison Gardens | green | poison pools | Spitter, Bomber | one of the other three |
| 4 Sniper Rooftops | amber | long views, glass | Sniper, Ninja | one of the other two |
| 5 Black Citadel | crimson | everything | more elites | the last one |
| Nightmare | shifts | zones in random order | elite in every room | bosses start in their second half |

**First set: 23 rooms and 5 arenas**

| Kind | Rooms (shape: what it asks) |
|---|---|
| Opener, 3 | Gatehouse (bar with pockets: which side?), Split Hall (two lanes: take the one the guard just left), Moon Garden (yard: use the bushes) |
| Stealth, 8 | Hook (L), Ring Walk (ring: follow one round), Cell Block (six cells: dive in and out), Twin Bridges (H: each watched from the other), Comb (spine and side rooms), Glass Ward (glass core: see all, reach none), Zigzag (Z: a gun at each bend), Crossroads (plus: the lever is in one arm) |
| Fork, 4 | Blade or Shadow (guards / bushes), Vault or Road (treasure and guards / short beam), High or Low (sniper / turret), Elite Door (elite / two guards and a heal) |
| Gauntlet, 3 | Beam Stairs (sweepers), Turret Alley (switch in a pocket), Thunder Walk (marked squares) |
| Elite, 3 | Duel Court (four pillars), Kennel (elite Hunter), Captain's Hall (elite Warden and two walkers) |
| Shrine, 2 | storm held back 10 s; choose: heal 40%, raise a card one rank, or change your dash |

New lines in the notation, using Hook as the example:
```
room a -7 1 0 9
room b -7 7 9 20
door a b -5
in -3                  # where you enter, on the south edge
out 5                  # the exit gate, on the north edge
seal 2                 # kills that open it
slot walk -5 3 -5 8    # filled at run time
slot post 4 12 W/S
slot range 5 18 S
hide -6.2 1.5
par 9                  # best unseen time, written by the route search
```
Campaign rules still apply: threats on screen before they can hurt, two answers per room, loops instead of dead ends, doors 2 m clear, cover near a guard's back, at most three sight cones at once.

## 4. The player
**Dash:** 4.5 m, through guards but not walls, untouchable for 0.3 s, 4 s cooldown. Dash through a guard and you stop just behind it, so your automatic strike lands. Shrines can change it: *Smoke Step* (leaves smoke), *Blade Step* (cuts everyone you pass), *Twin Step* (two charges), *Phase Step* (through inner walls and glass).

**Weapon, chosen at the start, all available from the first run**
| Weapon | Feel |
|---|---|
| Katana | 100 damage. Dashing through a guard halves the cooldown |
| Twin Fangs | 65 damage, faster, ambush x3.5 instead of x2 |
| Nodachi | 160 damage, slower, hits everyone in a 2.2 m arc, ambush x1.5 |

**Cards: five schools plus Body.** Three ranks unless noted. C common, R rare, E epic. A school's *mastery* appears once you own three of its cards.

| School | Card | Effect by rank |
|---|---|---|
| **Shadow**: strike unseen | Assassin's Patience C | Ambush damage +50 / 100 / 150% of a strike |
| | Silent Footwork C | Guards see 10 / 20 / 30% less far and grow suspicious slower |
| | Smoke Shroud R | Kills leave smoke that hides you for 2.5 / 3.5 / 4.5 s |
| | Vanish R | An ambush kill makes you invisible for 1 / 1.5 / 2 s |
| | First Blood E, 1 rank | Your first strike in every room is an ambush, from any side |
| | *Mastery: Chain Blink* | Ambush kills blink you behind the next guard within 5 m and strike it |
| **Blade**: fight in the open | Keen Edge C, 5 ranks | +20% strike damage each |
| | Flow C | Each hit within 4 s adds 10% damage, up to 5 / 8 / 12 hits |
| | Cleave R | Strikes also hit everyone within 1.8 / 2.4 / 3 m for 60% |
| | Relentless R | Struck guards are not thrown clear; open to another hit for 0.6 / 0.9 / 1.2 s |
| | Counter E, 1 rank | After a dash, your next strike works from the front for double damage |
| | *Mastery: Executioner* | Any hit kills a guard under 35% health and readies your dash |
| **Storm**: use what chases you | Static Blade C | Strikes arc to 1 / 2 / 3 nearby guards for 35% |
| | Eye of the Storm C | Within 5 m of the storm: +20 / 35 / 50% damage, +10% speed |
| | Storm Leech R | Kills push the storm 2 / 3 / 4 m further and heal 3 / 5 / 7 |
| | Thunder Step R | Dashing calls a bolt at both ends, 80 / 120 / 160% |
| | Conductor E, 1 rank | Storm bolts spare you and hit guards |
| | *Mastery: Black Sky* | Every 5 s a bolt hits the strongest guard within 8 m for 200% |
| **Venom**: let it work | Envenomed Edge C | Strikes poison for 50 / 80 / 110% more over 4 s |
| | Caltrops C | Running drops spikes every 3 / 2.5 / 2 s: slow and poison |
| | Paralytic R | Poisoned guards act 20 / 35 / 50% slower |
| | Plague R | Poisoned guards burst on death, spreading it 2 / 2.5 / 3 m |
| | Toxic Chime E, 1 rank | Chimes burst into a poison cloud |
| | *Mastery: Black Lotus* | Poison does double to guards who have not noticed you |
| **Spirit**: never alone | Afterimage C | Dashing leaves a decoy guards go for, 1.5 / 2.5 / 3.5 s |
| | Echo Chime C | Chimes refill every 20 / 15 / 10 s |
| | Shadow Twin R | A shadow repeats each strike on a second guard for 40 / 60 / 80% |
| | Crow R | Marks the most dangerous guard: +25 / 40 / 55% damage to it |
| | Soul Harvest E, 1 rank | Every 8th kill fills your Super |
| | *Mastery: Procession* | Decoys strike too, and guards go for them first |
| **Body**: fits any build | Iron Will C, Swift Steps C, Thick Skin C | +25 max health; +8% speed; -8 / 15 / 21% damage taken |
| | Blood Oath R, Quick Feet R | Heal 4 / 6 / 8 per kill; dash cooldown -15 / 28 / 40% |
| | Blade Deflect E | While moving, send a shot back at its shooter |

**Fusions** (offered once you own both): *Blood Fog* Smoke Shroud + Envenomed Edge, smoke poisons. *Ghost Lightning* Vanish + Static Blade, reappearing shocks everyone within 4 m. *Mirror Counter* Afterimage + Counter, attacking your decoy triggers a counter. *Rolling Thunder* Thunder Step + Flow, combo hits shorten the dash cooldown. *Plague Crow* Plague + Crow, killing the marked guard poisons the room. *Red Harvest* Cleave + Blood Oath, every hit heals and extra healing becomes a shield.

**Relics** (pick 1 of 3 after a boss): *Shogun's Crest* blocks the first hit in each room. *Twin Moons* every strike lands twice, the second at 50%. *Cracked Bell* chimes stun for 2 s. *Hourglass* the storm waits 6 s in each new room. *Puppet Heart* once a zone, survive a killing blow. *Blood Contract* +60% damage, -40% max health. *Golden Mask* four cards to choose from. *Raven Feather* dash twice.

**Choosing:** cards wait until no guard is after you, so they never interrupt a fight. Each draft includes a school you already use. One free reroll a zone; skipping heals 10.

## 5. Bosses
All five share: a health bar, a name card, every attack drawn on the floor first, a gold ring when it can be hit from any side, and a second half that remixes attacks you have already seen.

| Boss | Arena | Attacks | How you open it | Second half |
|---|---|---|---|---|
| **Iron Shogun** | courtyard, four pillars | blocks from the front; three advancing cleaves; bull charge | bait the charge into a pillar: stunned 2.5 s | charges twice; ground slam if you camp behind a pillar |
| **Crescent Twins** | ring with bushes | crossing dashes; five-blade fans; smoke, then reappear behind you | the twin that misses is open 1.5 s | one falls, the other gains both sets, faster |
| **Bell Abbess** | hall, three bells | expanding sound rings with gaps; calls two guards | shielded until you strike all three bells, then stunned 5 s | rings in pairs, bells recover faster |
| **Storm Caller** | open roof | blinks between five pads; bolts that chase you; two turning beams | after three blinks he must ground himself for 3 s | four beams; bolts leave charged floor |
| **Puppeteer** | workshop, crates | three false copies; thrown mines; pop-up turrets; a hook that drags you in | only the real one leaves footprints: hit it and all collapse for 3 s | five copies that swap places |

## 6. Why it should be hard to put down
| Every | You get |
|---|---|
| kill (3-6 s) | damage number, XP orbs that fly to you with a rising note, the storm pushed back |
| room (15-20 s) | the gate bursts open with a reward, plus stamps for *Unseen*, *Swift* and *Untouched*, each +25% XP |
| level (20-35 s) | three cards, rarer ones revealed with a flash |
| zone (2 min) | boss kill in slow motion, relic, new colours |
| run | your build on one screen, damage by source, and how far you were from each record |

**Records:** distance, zone, kills, bosses, fastest kill of each boss, and best run with each weapon.

## 7. How to build it
Everything is off by default in `RunModifiers`, so the campaign plays as now. Paths are under `Assets/_Game/Scripts/`.

| Work | Files |
|---|---|
| Storm pacing, stages, bolts, ring | `Endless/ShadowStormController.cs` (rewrite), new `Endless/StormStrike.cs`, `Player/TopDownCameraFollow.cs` |
| Health, damage, poison, slow | `Guards/GuardBase.cs` (`TakeHit`, `BeginKillWindUp`, `IsKilledOrDying`, health points in place of hits), new `Guards/GuardStatus.cs`, `Player/PlayerController.cs` (`TakeDamage`), `Core/RunModifiers.cs` |
| Choosing rooms, enemies, elites, rewards | new `Endless/EndlessDirector.cs` and `GuardPool.cs`; `Endless/EndlessChunkInstance.cs` (spots, seals, gate); `Endless/EndlessWorldStreamer.cs` (line up entrances) |
| Room plans | new `Editor/EndlessRooms.cs`; `Editor/LevelPlan.cs` and `LevelValidator.cs` (new lines); geometry moved out of `Editor/ShadowStrikeLevelBuilder.cs` into a shared `Editor/PlanGeometry.cs`, used by `ShadowStrikeEndlessBuilder.cs` too; new `Hazards/PoisonPool.cs` |
| Dash and weapons | new `Player/PlayerDash.cs`, `Editor/ShadowStrikeUIBuilder.cs` (button, endless only) |
| Cards | new `Endless/Cards/`: one small class per card reacting to strike, kill, hurt, dash, hide or tick; `Endless/EndlessProgressionController.cs` |
| Bosses | new `Endless/Bosses/`: a shared base and one file each |
| HUD, records, sound | `Endless/EndlessHUDController.cs`, `Endless/EndlessProgress.cs`, `Editor/ShadowStrikeAudioBuilder.cs` |
| Docs | new `docs/endless.md`; `docs/project-state.md`, changelog; the consistency rule in `CLAUDE.md` gains "endless has its own growth on top of the shared pieces" |

**Reuse:** `AttackTelegraph` (lane, wedge, disc), `Projectile.Spawn` and `Reflect`, `Bomb.Throw`, the Ninja's dash in `LungeGuard`, `TurretHazard`, `LevelPlan.Parse` and its wall maker, `LevelValidator.Check`, `GuardBase.RebindSpawnPose` (already accepts new patrol routes), the weighted card draw in `EndlessProgressionController`, `EndlessDebugHarness` keys.

**Speed on phones:** today about 60 guards are created at load. A shared pool needs about 24, with at most 14 active.

## 8. Order of work
Each phase ends with something you can play. After each one I stop for your feedback. Nothing is committed until you ask.

| Phase | Work | What you can play |
|---|---|---|
| 0 **done** | Finish the walking and wall-sliding fix (already in your project, not committed): one line for legs that lag when a guard spins in a crowd, rerun the test, update the docs and changelog | the fix, complete |
| 1 **done** | Storm, growth, health bars, damage numbers, XP orbs, steadier levels | today's rooms, but with real pressure and growth |
| 2 **done, awaiting playtest** | Room builder, enemy budget, seals, forks, zones, 23 rooms | a different map every run |
| 3 **done, awaiting playtest** | Dash, three weapons, card system, Shadow, Blade, Storm and Body (24 cards) | first real builds |
| 4 **done, awaiting playtest** | Five bosses, arenas, relics | the full loop |
| **Cut line** | **a complete roguelike if time runs out here** | |
| 5 **done, awaiting playtest** | Venom and Spirit, fusions, dash forms, elites' traits | wide build variety |
| 6 **done but for balance** | Records page, run summary, sound and effects polish, balance from your playtests | finished |

**Built differently so far:** a shrine's third offering stays a full super until the dash can be changed (phase 5). Champions have no traits yet (phase 5). In phase 3, simulated runs moved some numbers: masteries need four cards of a school, not three (they came in the first zone); Twin Fangs strike for 70 and ambush for x4, the Nodachi strikes for 135 (it was best at everything), and the Katana gets three quarters of its dash back rather than half; Assassin's Patience multiplies by 1.3 to 1.9 instead of adding, or it favoured heavy weapons; Relentless gives a number of strikes rather than a time. The current numbers are in [endless.md](endless.md).

My part is roughly one to two hours each for phases 1-6, judging by the walking fix (35 minutes with its tests, and much smaller). Your playtests come on top.

## 9. Verification
All in a scratch copy, never in your open project (`docs/verification.md`).

- **Storm:** scripted runner, good stealth and careful players; the closest approach must match the table within 1 m in zones 1, 3 and 5.
- **Growth:** read health, damage and hits to kill from the running game in zones 1-7 and compare with the table.
- **Rooms:** the validator plus the route search on every room and its mirror: everything reachable, an unseen way through, best time recorded. Then 200 generated zones: no overlaps, repeats, stuck seals or broken limits.
- **Cards and fusions:** one test each that the effect happens, stacks by rank and is gone after a restart.
- **Bosses:** for every attack, standing still gets hit and stepping out does not; each boss can be beaten with the starting weapon and no cards.
- **Long run:** 1,000 m and 20 restarts, no growing lag, at most 14 active guards, frame time within 10% of today.
- **Campaign:** all 15 levels still win, and guards still take the same number of hits.
- **You:** after each phase, three runs. Did the storm make you move? Could you say what killed you? Did two runs feel different?

## Assumptions to change if you disagree
- The campaign's bought Super is not used here. Everyone starts with Shadow Dash; Whirlwind and Shadow Flurry turn up as epic cards.
- Endless records start again, since the old distances are not comparable.
- Endless still pays no campaign coins.
- Strikes stay automatic, guards' sight stays short, and only the guard that sees a body reacts, as you decided before.

## Research used
- [Dead Cells level design](https://deepnight.net/tutorial/the-level-design-of-dead-cells-a-hybrid-approach/): hand-made rooms, a fixed frame per zone, enemies placed by budget with special rules, "dramatic peaks and relaxing breaks".
- [Invisible, Inc. alarm design](https://gamedeveloper.com/design/game-design-deep-dive-alarm-systems-in-klei-s-i-invisible-inc-i-): pressure in a stealth game works with a few big, predictable steps and a warning before the next. Their first version had 20-30 small ones and failed. It still felt unfair to some players, hence the gentle zone 1.
- [Risk of Rain 2 difficulty](https://riskofrain2.wiki.gg/wiki/Difficulty): enemies gain 30% health and 20% damage a level, with levels driven by time and stages. I kept health growing faster than damage, at a gentler rate.
- [Boss phases](https://molbv.github.io/blog/2025-07-08-boss-phases.html) and [boss fight basics](https://choostgames.com/blog/what-makes-a-good-boss-fight/): show every attack first, and remix known attacks later. Read only as search summaries, like the next two.
- [Item synergies](https://bugnet.io/blog/how-to-design-a-roguelike-item-and-synergy-system) and [Vampire Survivors](https://jboger.substack.com/p/the-secret-sauce-of-vampire-survivors): combinations make builds; frequent small rewards with a long-term goal keep people playing.
