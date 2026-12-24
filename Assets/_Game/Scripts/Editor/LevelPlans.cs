namespace ShadowStrike.Editor
{
    /// <summary>The 15 campaign floor plans. Notation: see LevelPlan.Parse.</summary>
    public static class LevelPlans
    {
        public static LevelPlan[] Load()
        {
            var plans = new LevelPlan[Text.Length];
            for (int i = 0; i < Text.Length; i++)
            {
                plans[i] = LevelPlan.Parse(i + 1, Text[i]);
            }
            return plans;
        }

        private static readonly string[] Text =
        {
            // 1: straight bar. The back-arc kill.
            @"title First Shadow
              hint Strike from behind. A guard who sees you raises the alarm.
              room porch -3 3 0 6
              room hall -4 4 6 13
              room vault -4 4 13 21
              door porch hall -1.5
              door hall vault 1.5
              look S 1.5 10 N
              look S -2.5 11 N/E
              look SB 0 18 W/E",

            // 2: L shape. Walkers.
            @"title Patrol Timing
              hint Unseen kills charge your Super.
              hide 10 19
              room porch -3 3 0 6
              room a -3 3 6 14
              room gallery -3 11 14 20
              room vault 3 11 20 28
              door porch a 0
              door a gallery -1
              door gallery vault 8
              walk S -2 10 2 10
              walk S 0 15.5 8 15.5
              walk S 8 18.5 0 18.5
              look SB 7 25 E/W
              box 7 22.5",

            // 3: T shape. A beam guards the short route; the wings go round it.
            @"title Laser Gate
              hint Drag Chime to throw a stone and lure a guard away.
              hide -4 10
              hide 2 10
              room porch -3 3 0 6
              room mid -3 3 6 16
              room west -9 -3 6 16
              room east 3 9 6 16
              room vault -6 6 16 25
              door porch mid 0
              door mid west 8
              door mid east 8
              door mid vault 0 4
              door west vault -4.5
              door east vault 4.5
              laser 0.6 16 2.8
              look S 0 12 E/W
              walk S -6 8 -6 14
              look S 6 11 N/W
              look SB 0 21 W/N/E/S",

            // 4: ring round an open yard. Sweeper and a loop.
            @"title Sweeping Beams
              hint Lookouts see wide but not far.
              hide -6 12
              hide 6 21.5
              room porch -3 3 0 5
              room south -7 7 5 10
              room west -7 -2 10 20
              room east 2 7 10 20
              room north -7 7 20 25
              room vault -5 5 25 34
              door porch south 0
              door south west -4.5 3
              door south east 4.5 3
              door west north -4.5
              door east north 4.5
              door north vault 0
              sweep 4.5 15 3 0
              walk S 4.5 22.5 -4.5 22.5 -4.5 8.5 4.5 8.5
              look S -4.5 15 N/W
              look S 4.5 18 N
              look W 0 23 E/W
              look SB 0 30 E/W
              box -2 28
              box 2 28",

            // 5: Z shape. First Gunners, flanked through the side passage.
            @"title Under Fire
              hint Gunners turn slowly. Their boss takes two strikes.
              hide -7 7
              hide -5 21
              spawn -5 2
              room porch -8 -2 0 6
              room a -8 0 6 14
              room gallery -8 -4 14 22
              room b -4 6 14 22
              room vault -2 8 22 32
              door porch a -5
              door a gallery -6
              door a b -2
              door gallery b 19
              door b vault 3
              walk S -7 9 -1 9
              look S -6 18 N/W
              look G 1 18 S/E
              look G 3.5 20 W/S
              look B 3 28 E/S/W
              box 0 16.6
              box 0.5 25.5
              box 5.5 25.5
              box 0.5 30
              box 5.5 30",

            // 6: comb. First Hunter; side rooms form loops to lose it in.
            @"title Vanish
              hint Orange Hunters give chase. Duck into a side room.
              hide -3 20
              hide 1 15
              hide 3 24
              room porch -3 3 0 5
              room spine -2 2 5 29
              room w1 -7 -2 7 14
              room w2 -7 -2 14 21
              room e1 2 7 9 17
              room e2 2 7 17 25
              room vault -5 5 29 38
              door porch spine 0
              door spine w1 10
              door spine w2 18
              door w1 w2 -4.5
              door spine e1 13
              door spine e2 22
              door e1 e2 4.5
              door spine vault 0
              walk S 0 23 0 15
              look S -5 19 W
              look S 5 21 N/E
              look H 5 14 W/N
              look B 0 34 E/S/W
              coin -5.5 20
              coin -3.5 16
              coin 5.5 11
              box -1.4 12 0.9 0.9
              box 1.4 20 0.9 0.9
              box -2.5 32
              box 2.5 32
              box -2.5 36
              box 2.5 36",

            // 7: H shape. Two Gunners cover each other across the bridge.
            @"title Crossfire
              hint The Ninja dashes. Step aside, then strike.
              hide -8 10
              hide 4 12
              hide -8 22
              room porch -3 3 0 5
              room foyer -9 9 5 11
              room lw -9 -3 11 23
              room rw 3 9 11 23
              room bridge -3 3 15 20
              room north -9 9 23 29
              room vault -5 5 29 38
              door porch foyer 0
              door foyer lw -6
              door foyer rw 6
              door lw bridge 17.5
              door bridge rw 17.5
              door lw north -6
              door rw north 6
              door north vault 0
              walk S -7 9.5 7 9.5
              look J 0 17.5 N/S
              walk S -7.5 13 -4.5 13
              look G -6 21 S/E
              look G 6 21 S/W
              look H 0 26 W/E
              look B 0 34 E/S/W
              box -4.5 15
              box 4.5 15
              box -7.5 19
              box 7.5 19
              box -2.5 32
              box 2.5 32
              box -2.5 36
              box 2.5 36",

            // 8: plus shape. The first key and locked door.
            @"title Locked Ward
              hint Find the key. A floor plate shuts off the turret.
              hide -6.5 13
              hide 3 10.5
              room porch -3 3 0 5
              room hub -4 4 5 15
              room west -10 -4 7 14
              room east 4 10 7 14
              room vault -5 5 15 25
              door porch hub 0
              door hub west 8.5
              door hub west 12.5
              door hub east 8.5
              door hub east 12.5
              door hub vault 0 red
              look S 0 12 E/W
              walk S -8 8 -8 13
              look S -9 11 W
              look G 7.5 12.5 E/S
              look H 8 8.5 W/N
              look B 0 21 E/S/W
              turret 3.6 14.6 S a
              switch -3 10.5 a
              key 9 13 red
              coin -9 8
              coin -5 13
              box 0 9
              box 7 10.5
              box -2.5 19
              box 2.5 19
              box -2.5 23
              box 2.5 23",

            // 9: U shape round a glass-walled yard.
            @"title Looking Glass
              hint Purple beams call the guards.
              hide 8 12
              hide -8 10
              room porch -3 3 0 5
              room base -9 9 5 11
              room lg -9 -2 11 24
              room rg 2 9 11 24
              room vault 2 10 24 33
              door porch base 0
              door base lg -5.5
              door base rg 5.5
              door rg vault 5.5 red
              glass lg E
              glass rg W
              walk S -7 9.5 7 9.5
              walk S -5.5 13 -5.5 21
              look W -4 22 W/N
              look S 7 16 N/W
              look G 3.5 19 W/S
              look B 6 29 E/W
              key -7.5 22.5 red
              box 4 27
              box 8 31",

            // 10: ring round the vault. Charge the swept front door or fetch the key and flank.
            @"title Shogun's Gate
              hint Armoured guards take two strikes.
              hide -8 24
              hide -8 12
              hide 4 21
              room porch -3 3 0 5
              room south -9 9 5 10
              room west -9 -5 10 22
              room east 5 9 10 22
              room north -9 9 22 27
              room vault -5 5 10 22
              door porch south 0
              door south west -7
              door south east 7
              door west north -7
              door east north 7
              door south vault 0 4.5
              door east vault 19 red
              sweep 0 10 2.6 0
              walk S -7 24.5 7 24.5
              walk S -7 12 -7 20
              look S 7 14 N/S hp2
              look G 7 21 E/S hp2
              look G -7 21 W/N
              look H 6.5 25.5 W/N
              look B 0 16 S/S/W
              key -8 21 red
              coin -8 6
              coin 8 6
              box -2.5 13
              box 2.5 13
              box -2.5 19
              box 2.5 19",

            // 11: serpentine. Each beam's timing has to match a patrol.
            @"title Laser Gauntlet
              hint Snipers aim, lock, then fire. Move after the lock.
              hide 8 14
              hide -8 7.5
              hide 2 21.5
              spawn -6 2
              room porch -9 -3 0 5
              room a -9 3 5 12
              room b -3 9 12 19
              room c -9 3 19 26
              room vault -5 7 26 35
              door porch a -6
              door a b 0 4.5
              door b c 0 4
              door c vault -1 4.5
              sweep 0 12 2.6 0
              laser 0.6 19 2.8
              sweep -1 26 2.4 1.3
              walk S -7 10 1 10
              walk S -1 15.5 7 15.5
              look H 7 17.5 E/S
              look S -6 23 N/W
              look N 0 25 S
              look B 1 31 E/S/W
              box -1.5 29
              box 3.5 29
              box -1.5 33
              box 3.5 33",

            // 12: cell block. Loot against speed, no guns.
            @"title Treasury
              hint Grab what you dare. Coins count only if you win.
              hide -2 22
              hide -8 10
              hide 4 10
              room porch -3 3 0 5
              room hall -3 3 5 23
              room l1 -9 -3 5 11
              room l2 -9 -3 11 17
              room l3 -9 -3 17 23
              room r1 3 9 5 11
              room r2 3 9 11 17
              room r3 3 9 17 23
              room vault -5 5 23 32
              door porch hall 0
              door hall l1 8
              door hall l2 14
              door hall l3 20
              door hall r1 8
              door hall r2 14
              door hall r3 20
              door l1 l2 -6
              door l2 l3 -6
              door r1 r2 6
              door r2 r3 6
              door hall vault 0
              look S -6 8 W
              look S 6 14 E
              look S -6 20 N/W
              look S 6 20 N/E
              walk S 0 15 0 21 hp2
              look SB 0 28 W/S/E
              coin -8 6.5
              coin -5 9.5
              coin -8 12.5
              coin -8 21.5
              coin 8 9.5
              coin 5 12.5
              coin 8 21.5
              coin 5 18.5
              box -1.5 10
              box 1.5 17
              box -2.5 26
              box 2.5 26",

            // 13: a glass cage in the middle holds the key.
            @"title Glass Cage
              hint Get out of the red circle before the bomb lands.
              hide -4 13
              hide 7 9
              hide -2 20
              room porch -3 3 0 5
              room south -8 8 5 11
              room west -8 -3 11 21
              room east 3 8 11 21
              room cage -3 3 11 21
              room north -8 8 21 27
              room vault -5 5 27 36
              door porch south 0
              door south west -5.5
              door south east 5.5
              door west north -5.5
              door east north 5.5
              door north cage 0
              door north vault 3 red
              glass cage W
              glass cage S
              glass cage E
              walk S -6 9.5 6 9.5
              walk S -5.5 12.5 -5.5 17
              look M -5.5 19 E/S
              look G 5.5 13 W/N
              look S 0 15 E/S/W
              look H -6 25 E/S
              look B 0 32 E/S/W
              key 0 12.5 red
              box -2.5 30
              box 2.5 30
              box -2.5 34
              box 2.5 34",

            // 14: stair. Two keys.
            @"title Inner Sanctum
              hint Poison darts: hide or heal to cure.
              hide -3 14
              hide 3 23
              hide 5 17
              room porch -3 3 0 5
              room a -4 4 5 13
              room west -10 -4 5 13
              room c -4 4 13 22
              room east 4 10 13 22
              room d -4 4 22 28
              room vault -6 6 28 38
              door porch a 0
              door a west 7.5
              door a west 11
              door a c 0 red
              door c east 15
              door c east 20
              door c d 0
              door d vault -2 blue
              glass c S
              look S 0 11 E/W
              walk S -8.5 6.5 -8.5 11.5
              look H -6 12 E/S
              walk S 2 15.5 -2 15.5 -2 20 2 20
              look S 6 15 N/E
              look P 8.5 20 S/W
              walk S -2.5 25 2.5 25
              look H 3 26.5 W/S
              look B 0 34 E/S/W
              key -9 12 red
              key 9 21 blue
              coin -9 6
              coin -5 6
              coin 9 14
              box 0 17.5
              box -3 31
              box 3 31
              box -3 36
              box 3 36",

            // 15: double ring finale.
            @"title Shogun Keep
              hint This turret has no switch. Time your run.
              hide 3 18
              hide -8 8
              hide -8 23.5
              hide -3 20
              room porch -3 3 0 5
              room fore -9 9 5 11
              room gw -9 -4 11 25
              room ge 4 9 11 25
              room court -4 4 11 19
              room ante -4 4 19 25
              room back -9 9 25 30
              room vault -6 6 30 41
              door porch fore 0
              door fore court 0 4.5
              door fore gw -6.5
              door fore ge 6.5
              door court ante 0
              door ante gw 22
              door ante ge 22
              door gw back -6.5
              door ge back 6.5
              door back vault -3 red
              door back vault 3 4.5
              glass court W
              glass court E
              sweep 0 11 2.6 0
              sweep 3 30 2.4 1.0
              walk S -7 9.5 7 9.5
              walk S 2 13 -2 13 -2 17 2 17
              walk S -6.5 13 -6.5 23
              look S 6.5 17 N/W
              look G -2 23.5 S/W
              look H 2 23.5 S/E
              look G 7.5 23 S
              look H 7.5 27.5 W
              turret -8.6 29.6 E
              look B 0 36 E/S/W
              key 0 20.5 red
              box 0 15
              box -3 34
              box 3 34
              box -3 39
              box 3 39"
        };
    }
}
