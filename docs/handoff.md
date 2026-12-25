# Handoff: finishing endless mode

For a new session picking this up. Read [project-state.md](project-state.md), [endless.md](endless.md) and [endless-plan.md](endless-plan.md) first.

**The job:** the owner asked for phases 4, 5 and 6 of the plan to be finished one after another without waiting for feedback, each tested thoroughly and then committed. Phases 0 to 3 are done and pushed. **No code for phase 4 exists yet**, only the design below.

**Without Unity** (a cloud session, for example) nothing can be built, compiled or tested, and generated assets cannot be refreshed. Say so plainly, do not call such work tested, and keep it on a branch. It then needs Build Everything and the checks in [verification.md](verification.md) on a machine with Unity 6000.6.6f1. The in-game test scripts were never added to this repo.

## Phase 4 design: bosses

- **Shared base** in `Scripts/Endless/Bosses/`, extending `GuardBase`. Each boss writes its fight as an iterator stepped from `UpdateGuardBehavior`, so it freezes with the game and is cancelled when it is hit. Always `IsBusy`, so errands and bodies never distract it, and in the Attack state for the whole fight. It loses track of a hidden player and attacks where they were last seen.
- **One shape for warning and harm:** a small `FloorShape` (lane, wedge, disc, band) both draws itself through `AttackTelegraph` and answers whether a point is covered. The body's centre outside the shape is safe.
- **When hit:** normally thrown clear and untouchable for a moment, as now. While open (gold ring, any side) it stays put, with about 0.55 s between strikes, so 2.5 s allows roughly three. `GuardBase.TakeHit` and `ComeRound` need small virtual hooks for this, and `ShiftOrigin` must become virtual.
- **Second half** at 50% health; Nightmare bosses start in it.
- **Arena** (`BossArenaController`) takes several bosses, sums their health for the bar, shows a name card with a one-line hint, and raises one "boss beaten" event. Progression counts that event, not each `IsBoss` death, or the Twins would count twice. The kill plays in slow motion through `GameFeel`.
- **Order:** give the four new arenas `zone 2` and their own shapes. `RoomDeck` then deals Iron Shogun in zone 1 and the others without repeats in zones 2 to 5.
- Anything that must stay reachable goes within 5 m of the centre, because the storm ring closes to 5.5 m. Arena residents are not mirrored, so keep arenas symmetrical.

| Boss | Starting numbers, to be tuned |
|---|---|
| Iron Shogun, 770 health | three cleaves (2.8 m, 60 degrees each side, warned 0.65 then 0.5 s), a charge every third turn; into a pillar: open 2.5 s |
| Crescent Twins, 400 each | take turns; one dashes and vanishes, one throws fans; both dash at once as a cross; a miss: open 1.5 s |
| Bell Abbess, 1000 | sound rings at 5 m/s with three 40 degree gaps; bells recover after 24 s, then 14 s; three struck: open 5 s; calls two Gunners through a new `Reinforce` on the room |
| Storm Caller, 800 | five pads; bolts that follow, or beams turning 30 degrees a second; after three blinks: open 3 s |
| Puppeteer, 800 | copies are guards that give no kill, XP or streak and leave a bomb when hit; only the real one leaves footprints and throws the hook; hit it: open 3 s |

## Phase 4 design: relics

Relics are `Card` subclasses in their own list, so every existing hook works. A boss offers one of three; if none are left, a rare hand. New hooks needed on `IBlade`: absorb a hit (Shogun's Crest), survive a killing blow (Puppet Heart), a chime has landed (Cracked Bell, and Toxic Chime in phase 5). `GuardBase` needs a harm that neither stuns nor is blocked by the stagger (Twin Moons, and poison in phase 5). Golden Mask needs a fourth card slot in the HUD; Raven Feather needs dash charges.
