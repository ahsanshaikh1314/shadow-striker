using System.Collections.Generic;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// The rooms endless mode is dealt from. Notation: see LevelPlan.Parse. A porch is added below each
    /// entrance, and the game may build any room mirrored. Design rules: docs/endless.md.
    /// </summary>
    public static class EndlessRooms
    {
        public static List<LevelPlan> Load()
        {
            var plans = new List<LevelPlan>();
            for (int i = 0; i < Text.Length; i += 2) plans.Add(LevelPlan.Parse(0, Text[i + 1], Text[i]));
            return plans;
        }

        private static readonly string[] Text =
        {
            // ---------------------------------------------------------------- openers: a gentle question
            // Which side of the counter? A pocket on either hand to wait in.
            "Gatehouse",
            @"kind opener
              shape bar
              par 9.5
              in 0
              out 0
              seal 1
              room hall -3.5 3.5 0 16
              room west -7 -3.5 3 9
              room east 3.5 7 7 13
              door hall west 6 2.5
              door hall east 10 2.5
              box 0 5.2 2.2 1.2
              box -0.4 11 1.2 1.2
              hide -5.9 4.1
              hide 5.9 11.9
              slot walk 2.3 13.6 2.3 4
              slot walk -2.3 8.4 -2.3 14
              slot post -5.2 7.6 E/W
              slot post 5.2 8.4 W/E
              slot post 1 14.6 S/W
              slot beam -2.3 9.4 1.8
              slot sweep 0 8.4 2.8 0
              slot turret -2.9 12.6 E
              slot pool 2.1 8 2 1.8
              slot pool -2.1 12.8 1.8 1.8
              slot glass west E
              slot glass east W",

            // Two lanes and one round: take the lane the guard has just left.
            "SplitHall",
            @"kind opener
              shape lanes
              par 8
              in 0
              out 0
              seal 1
              room south -5 5 0 4
              room left -5 0 4 13
              room right 0 5 4 13
              room north -5 5 13 17
              door south left -2.5 3
              door south right 2.5 3
              door left north -2.5 3
              door right north 2.5 3
              hide -4 8.6
              hide 4 8.6
              slot walk -2.5 5.6 -2.5 15 2.5 15 2.5 5.6 2.5 15 -2.5 15
              slot post 0 15.4 W/E
              slot post -3.6 10.8 S/N
              slot post 3.6 7.2 N/S
              slot beam -3.6 6.4 2.2
              slot sweep 2.5 11 2.8 0
              slot turret -3.2 16.5 S
              slot pool 1.2 8.4 1.8 2
              slot pool -1.2 11.6 1.8 1.8
              slot glass left E",

            // An open yard: move from vent to vent.
            "MoonGarden",
            @"kind opener
              shape yard
              par 8
              in 2
              out -2
              seal 1
              room yard -6 6 0 15
              hide -2.8 4
              hide 3.4 6.2
              hide -4.8 8.6
              hide 0.6 10.4
              hide 4.8 12.2
              box -0.2 6.8 1.6 1.2
              box -2.4 12 1.2 1.2
              box 4.8 2.8 1.2 1.2
              slot walk 4.8 8.6 -3 8.6
              slot walk -4.8 2.6 -4.8 6.4
              slot post 0.6 13.4 S/W
              slot post -4.6 12.8 E/S
              slot beam 1.4 12.4 2.6
              slot sweep -2 13.2 2.8 0
              slot turret 5.5 10 W
              slot pool 1.6 3.8 2 1.8
              slot pool -2.2 9.8 2 1.6",

            // ---------------------------------------------------------------- stealth: the heart of a zone
            // An L: the second hall is watched from its far end.
            "Hook",
            @"kind stealth
              shape L
              par 10
              in -3
              out 5
              seal 2
              room a -7 1 0 9
              room b -7 7 9 19
              door a b -4.5 2.5
              box -1.4 4.6 1.4 1.4
              box 0.8 13 1.4 1.4
              box -3 16 1.2 1.2
              hide -0.2 7.8
              hide -5.8 17.8
              hide 3.4 10.2
              slot walk -5.4 4.4 -5.4 7.4 -2.6 7.4
              slot walk 5.6 11 5.6 17
              slot post 3 15.4 W/S
              slot post -5.6 12 E/N
              slot range 1.6 17.6 W/E
              slot pool -0.6 10.6 2 1.8
              slot pool 3.6 12.8 2 2
              slot turret 6.6 14 W
              slot beam -5.8 9 1.8
              slot sweep 2.6 14.6 3 0",

            // A ring: pick a round and follow it.
            "RingWalk",
            @"kind stealth
              shape ring
              par 10
              in 0
              out 0
              seal 2
              room south -6 6 0 4
              room west -6 -2 4 13
              room east 2 6 4 13
              room north -6 6 13 17
              door south west -4 3
              door south east 4 3
              door west north -4 3
              door east north 4 3
              hide -5 10
              hide 5 7
              hide -5 1
              hide 5 16
              slot walk -4 2.2 -4 15 4 15 4 2.2
              slot walk 4 6 4 15 -4 15 -4 6 -4 15 4 15
              slot post -0.6 15.8 W/E
              slot post -3 7 S/N
              slot post 3 11.4 N/S
              slot beam 4.75 4 1.5
              slot sweep -4 8.2 2.8 0
              slot turret 0 13.5 N
              slot pool 4.9 9.6 1.7 2
              slot pool -1.8 2.9 2 1.6
              slot glass west E
              slot glass east W",

            // Cells either side of a patrolled corridor: dive in, wait, dive out.
            "CellBlock",
            @"kind stealth
              shape cells
              par 11
              in 0
              out 0
              seal 2
              room hall -2 2 0 18
              room l1 -6.4 -2 2 7
              room l2 -6.4 -2 7 12
              room l3 -6.4 -2 12 17
              room r1 2 6.4 2 7
              room r2 2 6.4 7 12
              room r3 2 6.4 12 17
              door hall l1 4.5
              door hall l2 9.5
              door hall l3 14.5
              door hall r1 4.5
              door hall r2 9.5
              door hall r3 14.5
              door l1 l2 -4.6
              door r2 r3 4.6
              hide -5.3 3.1
              hide 5.3 8.1
              hide -3.1 15.9
              slot walk 0 4.8 0 16
              slot post -4.6 9.5 E/S
              slot post 4.6 4.5 W/N
              slot post 4.6 14.5 W/S
              slot post -4.8 14.2 E/N
              slot walk 3.4 8.4 3.4 10.8
              slot beam -1 7 1.5
              slot sweep 0 12.2 2.6 0
              slot turret -1.6 17.4 S
              slot pool 0.9 11.6 1.7 1.8
              slot pool -4.6 5.4 1.8 1.6
              slot glass l2 E
              slot glass r2 W",

            // Two bridges, each in sight of the other.
            "TwinBridges",
            @"kind stealth
              shape H
              par 10.5
              zone 2
              in -3
              out 3
              seal 2
              room south -6 6 0 4.5
              room bl -5 -1 4.5 13
              room br 1 5 4.5 13
              room north -6 6 13 18
              door south bl -3 2.5
              door south br 3 2.5
              door bl north -3 2.5
              door br north 3 2.5
              glass bl E
              glass br W
              hide 4.9 1.1
              hide -4 11.8
              hide 4 6
              hide -4.9 16.9
              box 0 15.4 1.2 1.2
              slot post -3.6 8.6 E/N
              slot post 3.6 9.4 W/S
              slot walk -3 6 -3 15.4
              slot walk 3 15.4 3 6
              slot post 1.4 16.4 W/S
              slot range -4.4 15.4 E
              slot beam 3.95 7.8 1.6
              slot sweep -3 9.6 2.8 0.6
              slot turret 0 17.4 S
              slot pool 2.1 11.2 1.7 1.8
              slot pool -3.4 2.4 1.6 1.6",

            // A spine with rooms down one side that also join one another.
            "Comb",
            @"kind stealth
              shape comb
              par 11
              in -4.5
              out 2
              seal 2
              room spine -6.5 -2.5 0 19
              room c1 -2.5 5 1.5 7
              room c2 -2.5 5 7 13
              room c3 -2.5 5 13 19
              door spine c1 4.2 2.5
              door spine c2 10 2.5
              door spine c3 16 2.5
              door c1 c2 3.4 2.2
              door c2 c3 3.4 2.2
              box -0.4 10 1.4 1.4
              hide -5.5 9
              hide 3.9 2.6
              hide -1.5 17.9
              slot walk -4.5 5 -4.5 17
              slot walk 3.6 11.4 3.6 4.4 0 4.4 3.6 4.4
              slot post 1.4 8.4 N/W
              slot post -0.6 15 E/W
              slot post 3.4 16.6 W/S
              slot beam -5.45 12.4 1.6
              slot sweep -4.5 7 2.8 0
              slot turret -6.1 18.6 S
              slot pool 3.9 10 1.6 1.8
              slot pool -3.6 13.6 1.7 1.6
              slot glass c1 W
              slot glass c2 W",

            // A guard in a glass room sees everything round it and can be reached from one door only.
            "GlassWard",
            @"kind stealth
              shape core
              par 11
              zone 2
              in 0
              out 0
              seal 2
              room south -6.5 6.5 0 4
              room west -6.5 -2.5 4 13
              room east 2.5 6.5 4 13
              room core -2.5 2.5 4 13
              room north -6.5 6.5 13 18
              door south west -4.5 2.5
              door south east 4.5 2.5
              door west north -4.5 2.5
              door east north 4.5 2.5
              door north core 0 2.5
              glass core W
              glass core E
              glass core S
              box -5.4 8.5 1.2 1.6
              box 5.4 8.5 1.2 1.6
              hide -5.5 5.2
              hide 5.5 11.8
              hide 3 16.9
              slot post 0 8.4 W/S/E
              slot walk -4.4 15.4 4.4 15.4
              slot walk 4.1 5.4 4.1 11.6
              slot post -3.8 10.6 S/N
              slot post -4.6 2 E/N
              slot beam 3.55 11.2 1.6
              slot sweep -4.5 11.2 2.8 0
              slot pool 5.3 6 1.7 1.6
              slot pool 0 2.9 2.2 1.5",

            // Three halls joined corner to corner, a gun looking through each door.
            "Zigzag",
            @"kind stealth
              shape Z
              par 12
              in -4
              out -4
              seal 2
              room a -7 0 0 7
              room b 0 7 2.5 15.5
              room c -7 0 11 18
              door a b 4.8 2.5
              door b c 13.2 2.5
              box 2.4 9 1.6 1.4
              box -3 14.4 1.2 1.2
              box -2.6 2.2 1.2 1.2
              hide -5.8 5.8
              hide 1.1 7
              hide 5.9 12
              hide -1.1 16.9
              slot post 5.4 5 W/N
              slot walk 4.6 7 4.6 13.4
              slot post -5.2 12.6 E/N
              slot walk -1.6 5.6 -5.4 5.6
              slot post 2 13.8 E/S
              slot range -5.2 16.2 E
              slot beam 5.6 9.6 2.2
              slot sweep 3.5 11.2 2.8 0
              slot turret 6.6 15 W
              slot pool 5.6 9.4 2 2
              slot pool -4.4 13 1.8 1.8
              slot glass a E
              slot glass b W",

            // A plus. Kill three, or find the plate at the end of an arm.
            "Crossroads",
            @"kind stealth
              shape plus
              par 11
              in 0
              out 0
              seal 3
              lever 6.8 9.8
              room south -2.5 2.5 0 5
              room hub -4 4 5 12
              room west -8 -4 6 11
              room east 4 8 6 11
              room north -2.5 2.5 12 17
              door south hub 0 2.5
              door hub west 8.5 2.5
              door hub east 8.5 2.5
              door hub north 0 2.5
              box 0 8.5 1.4 1.4
              hide -2.9 6.1
              hide 2.9 10.9
              hide -6.9 10
              hide 1.5 13.2
              slot walk -2.4 9.6 -2.4 7 2.6 7 2.6 9.4 2.6 7 -2.4 7
              slot post -6.2 7.6 E/W
              slot post 6 7.6 W/E
              slot post 0 15.4 S/W/E
              slot walk -6.4 8.5 -2.2 8.5 -1.5 10 1.3 10 2.2 8.5 6.2 8.5 2.2 8.5 1.3 10 -1.5 10 -2.2 8.5
              slot sweep 0 2.8 2.8 0
              slot beam 6.9 8.8 1.7
              slot turret -2 11.5 S
              slot pool 2.7 6.3 1.8 1.6
              slot pool -2.7 10.7 1.8 1.6
              slot glass hub E
              slot glass hub W",

            // ---------------------------------------------------------------- forks: two doors, two prices
            // Fight your way or hide your way.
            "BladeOrShadow",
            @"kind fork
              shape fork
              par 11
              in 0
              out 0
              room hall -4.5 4.5 0 5
              room a -7 0 5 16
              room b 0 7 5 16
              room end -4 4 16 20
              door hall a -1.9 2.2
              door hall b 1.9 2.2
              door a end -2.5 2.2
              door b end 2.5 2.2
              lane a 2 experience/rarecard/school
              lane b 0 heal/focus
              box -3.4 10.4 1.4 1.4
              hide -5.9 7
              hide 5.9 7.2
              hide 1.2 10
              hide 5.4 12.6
              slot walk -5.6 9 -1.4 9
              slot walk -1.4 12.8 -5.4 12.8
              slot post -5.2 14.2 E/S
              slot walk 4 14.2 4 8.6
              slot post 1.4 13.4 E/S
              slot beam -1.3 7 1.9
              slot sweep 3.5 10.9 2.8 0
              slot pool -3.4 8 2 1.4
              slot pool 3 11.6 2 1.6",

            // Treasure behind guards, or a short road behind a beam.
            "VaultOrRoad",
            @"kind fork
              shape fork
              par 12
              zone 2
              in 1
              out 1
              room hall -3.5 5.5 0 5
              room a -7 1 5 16
              room b 1 6.8 5 16
              room end -4 6 16 20
              door hall a -0.9 2.2
              door hall b 2.9 2.2
              door a end -2.5 2.2
              door b end 3.2 2.2
              lane a 2 rarecard/experience/school
              lane b 0 heal/focus
              box -5.4 10.4 1.4 1.4
              box -0.6 10.4 1.4 1.4
              hide -5.9 6.2
              hide -0.1 14.9
              hide 5.7 10.8
              slot walk -3 7.6 -3 13.6
              slot post -5.2 13 S/N
              slot post -0.8 7.4 W/N
              slot post 2.2 14 S/E
              sweep 3.9 8.4 3 0
              slot beam -5.6 8.4 2.2
              slot turret 1.5 6 N
              slot pool -5.6 8.4 2 1.6
              slot pool 1.9 9.6 1.4 1.6
              slot glass a E",

            // A long view with crates to break it, or a gun with a switch.
            "HighOrLow",
            @"kind fork
              shape fork
              par 11
              zone 2
              in 0
              out 0
              room hall -4.5 4.5 0 5
              room a -7 0 5 18
              room b 0 7 5 18
              room end -4 4 18 22
              door hall a -1.9 2.2
              door hall b 1.9 2.2
              door a end -2.5 2.2
              door b end 2.5 2.2
              lane a 1 experience/rarecard/school
              lane b 0 focus/heal
              box -3 8.4 1.6 1.2
              box -5.2 11.6 1.6 1.2
              box -2 13.4 1.6 1.2
              box 2 10.4 1.4 1.4
              hide 5.9 16.9
              hide -5.9 7
              slot range -4.4 16 S
              slot post -1.6 15.8 W/S
              slot walk 5.4 7 5.4 13
              turret 6.6 15 W gun
              switch 5.8 6.4 gun
              slot beam -1.2 11 1.9
              slot sweep 3.5 13.2 2.8 0
              slot pool -1.3 10.8 1.8 1.8
              slot pool 1.3 13 1.8 1.6
              slot glass a E",

            // One champion, or two ordinary guards and a drink of water.
            "EliteDoor",
            @"kind fork
              shape fork
              par 10
              in 0
              out 0
              room hall -4.5 4.5 0 5
              room a -7 0 5 16
              room b 0 7 5 16
              room end -4 4 16 20
              door hall a -1.9 2.2
              door hall b 1.9 2.2
              door a end -2.5 2.2
              door b end 2.5 2.2
              lane a 1 rarecard/school
              lane b 1 heal/focus
              box -5 8.6 1.4 1.4
              box -2 12.4 1.4 1.4
              box 3.6 10.4 1.6 1.6
              hide -5.9 14.9
              hide 5.9 7
              hide 1.1 14.9
              slot elite -3.4 10.6 S/W/N/E
              slot walk 5.6 9 5.6 14 1.6 14 5.6 14
              slot post 1.6 8.4 E/N
              slot beam 1.2 12.4 1.8
              slot sweep -3.5 8.2 2.8 0
              slot pool -5.6 12 2 1.8
              slot pool 1.3 11 1.8 1.6
              slot glass a E",

            // ---------------------------------------------------------------- gauntlets: the peak, by timing
            // Stairs of offset landings with a beam sweeping each step.
            "BeamStairs",
            @"kind gauntlet
              shape stair
              par 14
              zone 2
              in -5
              out 3
              seal 1
              room a -7 0 0 7
              room b -4.6 2.4 7 13.5
              room c -2 5 13.5 20
              door a b -2.3 4.4
              door b c 0.2 4.2
              sweep -3.5 3.4 2.6 0
              sweep -2.3 7 2.8 0.7
              sweep 0.2 13.5 2.8 0.3
              hide -5.9 5.8
              hide -3.5 12.3
              hide 3.9 14.7
              slot walk -2.6 9.8 1.4 9.8
              slot post 3.2 17.2 W/S
              slot post 1 11 W/E
              slot pool 3.4 17 2 1.8
              slot beam -3.6 10.4 1.5",

            // Two guns over one corridor. The plate that kills them is in a pocket.
            "TurretAlley",
            @"kind gauntlet
              shape alley
              par 11.5
              zone 2
              in 0
              out 0
              seal 1
              room alley -3 3 0 20
              room pocket 3 7 5 10
              room nook -7 -3 11 16
              door alley pocket 7.5 2.5
              door alley nook 13.5 2.5
              turret -2.6 10 E guns
              turret 2.6 17.6 W guns
              switch 5.8 8.8 guns
              box 0 4.6 1.6 1.2
              box -0.9 11.6 1.2 1.2
              box 1.6 14.2 1.4 1.2
              hide 5.9 6.1
              hide -5.9 14.9
              slot post -5.2 13 E/W
              slot walk 0 16.4 0 18.4
              slot post 5 6.6 W/E
              slot pool 1.6 9.8 1.8 1.8
              slot beam 1.8 11.6 1.8",

            // Squares of floor that lightning strikes in turn.
            "ThunderWalk",
            @"kind gauntlet
              shape tiles
              par 9.5
              in -2
              out 2
              seal 1
              room walk -5 5 0 19
              plate -3.6 4.7 2.4 2.45 3 0
              plate -1.2 4.7 2.4 2.45 3 1
              plate 1.2 4.7 2.4 2.45 3 2
              plate 3.6 4.7 2.4 2.45 3 0
              plate -3.6 7.15 2.4 2.45 3 2
              plate -1.2 7.15 2.4 2.45 3 0
              plate 1.2 7.15 2.4 2.45 3 1
              plate 3.6 7.15 2.4 2.45 3 2
              plate -3.6 9.6 2.4 2.45 3 1
              plate -1.2 9.6 2.4 2.45 3 2
              plate 1.2 9.6 2.4 2.45 3 0
              plate 3.6 9.6 2.4 2.45 3 1
              plate -3.6 12.05 2.4 2.45 3 0
              plate -1.2 12.05 2.4 2.45 3 1
              plate 1.2 12.05 2.4 2.45 3 2
              plate 3.6 12.05 2.4 2.45 3 0
              hide -3.9 1.4
              hide 3.9 14.6
              box -3.8 15.4 1.2 1.2
              slot walk -3.4 16.6 3 16.6
              slot post -0.6 15 S/E
              slot post 3.6 17 W/S
              slot turret 4.6 17 W
              slot pool 0 15.2 2 1.6",

            // ---------------------------------------------------------------- elites: the peak, by the blade
            // Four pillars to break its sight, and one champion.
            "DuelCourt",
            @"kind elite
              shape court
              par 9
              in 0
              out 0
              seal 1
              room court -6 6 0 14
              box -2.8 4.6 1.4 1.4
              box 2.8 4.6 1.4 1.4
              box -2.8 9.4 1.4 1.4
              box 2.8 9.4 1.4 1.4
              hide -4.9 1.1
              hide 4.9 12.9
              slot elite 0 8 S/E/N/W
              slot walk -4.8 12 4.4 11.4
              slot post 4.8 6.6 W/N
              slot pool 0 4.6 1.8 1.8
              slot pool -4.8 7 1.8 1.8
              slot sweep 0 12.4 2.8 0",

            // A hunter that knows its kennels.
            "Kennel",
            @"kind elite
              shape pens
              par 9
              zone 2
              in 2
              out -1.4
              seal 1
              room yard -3 5 0 15
              room p1 -7 -3 1.5 6.5
              room p2 -7 -3 8 13
              door yard p1 4 2.5
              door yard p2 10.5 2.5
              box 1.4 5.4 1.4 1.4
              box 1 10.6 1.6 1.2
              hide -5.9 2.6
              hide -5.9 11.9
              hide 3.9 8
              slot elite 1 13 S/W/E H
              slot walk 3.4 11.8 3.4 4.8
              slot post -5 9.2 E/N
              slot post -5 5.4 E/S
              slot pool -1.4 7.4 1.8 1.8
              slot turret 4.6 14.6 S",

            // The captain at the head of the hall, two rounds between you.
            "CaptainsHall",
            @"kind elite
              shape hall
              par 10
              in 0
              out 0
              seal 1
              room hall -5.5 5.5 0 17
              box -2.6 4 1.2 2.4
              box 2.6 4 1.2 2.4
              box -2.6 9.4 1.2 2.4
              box 2.6 9.4 1.2 2.4
              hide -4.4 6.8
              hide 4.4 11.8
              hide -4.4 14.4
              slot elite 0 14 S/W/S/E S
              slot walk -4.2 2.4 -4.2 12
              slot walk 4.2 9.6 4.2 2.6
              slot post 0 9.4 N/S
              slot pool 0 6.6 1.8 1.6
              slot beam 0 12 2.4",

            // ---------------------------------------------------------------- shrines: breathe, and choose one
            "QuietGarden",
            @"kind shrine
              shape garden
              par 7
              in 0
              out 0
              altar 0 5.6
              room garden -5 5 0 10
              hide -3.9 1.1
              hide 3.9 1.1
              hide -3.9 8.9
              hide 3.9 8.9",

            "OldTemple",
            @"kind shrine
              shape temple
              par 7
              in -2
              out 2
              altar 0 6
              room temple -4.5 4.5 0 11
              box -3.2 2.6 1 1
              box 3.2 2.6 1 1
              box -3.2 9.2 1 1
              box 3.2 9.2 1 1",

            // ---------------------------------------------------------------- the bosses
            // Kept the same on both sides: a boss is not mirrored with its room.
            "ShogunCourt",
            @"kind boss
              boss shogun
              shape arena
              par 12
              in 0
              out 0
              room court -7 7 0 24
              box -3 7 2 2
              box 3 7 2 2
              box -3 17 2 2
              box 3 17 2 2
              hide -5.9 12
              hide 5.9 12",

            // Open ground with vents to lose them in.
            "TwinRing",
            @"kind boss
              boss twins
              shape ring
              zone 2
              par 12
              in 0
              out 0
              room court -7 7 0 24
              box -3.4 12 1.2 1.2
              box 3.4 12 1.2 1.2
              hide -5.9 6
              hide 5.9 6
              hide -5.9 18
              hide 5.9 18",

            "BellHall",
            @"kind boss
              boss abbess
              shape hall
              zone 2
              par 12
              in 0
              out 0
              room court -7 7 0 24
              box -2.6 5.5 1.4 1.4
              box 2.6 5.5 1.4 1.4
              bell -4 10
              bell 4 10
              bell 0 7.6
              hide -5.9 16
              hide 5.9 16",

            // Nothing to hide behind: the pads are where he can stand.
            "OpenRoof",
            @"kind boss
              boss caller
              shape roof
              zone 2
              par 12
              in 0
              out 0
              room court -7 7 0 24
              pad 0 12
              pad -3.8 9
              pad 3.8 9
              pad -3.8 15
              pad 3.8 15
              hide -5.9 12
              hide 5.9 12",

            "Workshop",
            @"kind boss
              boss puppeteer
              shape workshop
              zone 2
              par 12
              in 0
              out 0
              room court -7 7 0 24
              box -3.8 7.5 1.4 1.4
              box 3.8 7.5 1.4 1.4
              box -3.8 16.5 1.4 1.4
              box 3.8 16.5 1.4 1.4
              hide -5.9 4
              hide 5.9 4"
        };
    }
}
