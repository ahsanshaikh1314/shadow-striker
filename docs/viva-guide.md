# Where is it? (viva guide)

**How to use:** pick the letter, then the question, then open the link. The grey `text` is what to **Ctrl+F** if the line has moved.
In VS Code press **Ctrl+Shift+V** on this file for the clickable view.

**[R]** after a link = that line is in a builder, or its number is copied by one: after editing it, run **Shadow Strike > Build Everything**. No mark = just save and Play.

## Start here

```
What is the question about?
|-- You, the ninja .................. A
|-- An ordinary guard ............... B
|-- A boss .......................... C
|-- A vent, laser, poison, trap ..... D
|-- A card, XP, level ............... E
|-- The storm or a room ............. F
|-- A screen, sound, saving, app .... G
```

**Still lost?** 1) Press Ctrl+Shift+F and search the word you were given. 2) A **number or behaviour while playing** is usually in `Player/`, `Guards/`, `Hazards/`, `Endless/`. **Something you see that is built** (model, layout, particles) is in `Editor/`.

## A. YOU (the ninja)

- **Is it about health or damage?**
  - Starting health
    - [PlayerController.cs:28](../Assets/_Game/Scripts/Player/PlayerController.cs#L28) `private int maxHP` **[R]**
  - Invincible / being hit
    - [PlayerController.cs:249](../Assets/_Game/Scripts/Player/PlayerController.cs#L249) `public void TakeDamage`
    - [PlayerController.cs:275](../Assets/_Game/Scripts/Player/PlayerController.cs#L275) `private void LoseHealth`
    - [PlayerController.cs:78](../Assets/_Game/Scripts/Player/PlayerController.cs#L78) `public bool IsInvincible`
  - Storm damage / poison on you
    - [PlayerController.cs:268](../Assets/_Game/Scripts/Player/PlayerController.cs#L268) `public void TakeStormDamage`
    - [PlayerController.cs:220](../Assets/_Game/Scripts/Player/PlayerController.cs#L220) `private void TickPoison`
  - Safe time after a hit
    - [PlayerController.cs:29](../Assets/_Game/Scripts/Player/PlayerController.cs#L29) `private float hitInvincibilityTime` **[R]**
  - Damage multiplier (take double etc.)
    - [RunModifiers.cs:76](../Assets/_Game/Scripts/Core/RunModifiers.cs#L76) `DamageTaken = 1f`
  - Healing
    - [PlayerController.cs:308](../Assets/_Game/Scripts/Player/PlayerController.cs#L308) `public void Heal(`
- **Is it about movement?**
  - Walk speed
    - [PlayerController.cs:24](../Assets/_Game/Scripts/Player/PlayerController.cs#L24) `private float moveSpeed` **[R]**
    - [PlayerController.cs:180](../Assets/_Game/Scripts/Player/PlayerController.cs#L180) `float effectiveMoveSpeed`
  - Joystick
    - [VirtualJoystick.cs:129](../Assets/_Game/Scripts/UI/VirtualJoystick.cs#L129) `public void OnDrag`
  - Dash distance / cooldown
    - [PlayerDash.cs:18](../Assets/_Game/Scripts/Player/PlayerDash.cs#L18) `const float Distance`
    - [PlayerDash.cs:21](../Assets/_Game/Scripts/Player/PlayerDash.cs#L21) `const float Cooldown`
- **Is it about attacking?**
  - Your strike damage
    - [RunModifiers.cs:12](../Assets/_Game/Scripts/Core/RunModifiers.cs#L12) `public const float BaseStrike`
    - [RunModifiers.cs:68](../Assets/_Game/Scripts/Core/RunModifiers.cs#L68) `public int StrikeDamage`
  - Swords: name, damage, ambush, reach
    - [Weapon.cs:24](../Assets/_Game/Scripts/Endless/Weapon.cs#L24) `public static readonly Weapon[] All`
  - How close you must be / from which side
    - [GuardBase.Strikes.cs:18](../Assets/_Game/Scripts/Guards/GuardBase.Strikes.cs#L18) `protected float KillRange`
    - [GuardBase.Strikes.cs:54](../Assets/_Game/Scripts/Guards/GuardBase.Strikes.cs#L54) `public bool IsPlayerInBackArcAndRange`
  - Chime: count, throw, hearing range
    - [PlayerAbilities.cs:18](../Assets/_Game/Scripts/Player/PlayerAbilities.cs#L18) `public const int MaxCharges`
    - [PlayerAbilities.cs:24](../Assets/_Game/Scripts/Player/PlayerAbilities.cs#L24) `const float HearingRadius`
  - Super attack
    - [PlayerAbilities.cs:19](../Assets/_Game/Scripts/Player/PlayerAbilities.cs#L19) `public const int MeterFull`
    - [PlayerAbilities.cs:242](../Assets/_Game/Scripts/Player/PlayerAbilities.cs#L242) `public void CastSuper`
- **Is it about how you look?**
  - Model, colours, weapon in hand
    - [Editor/CharacterLooks.cs](../Assets/_Game/Scripts/Editor/CharacterLooks.cs) **[R]**
  - See-through when hidden
    - [Player/GhostLook.cs](../Assets/_Game/Scripts/Player/GhostLook.cs)
  - Skins and prices
    - [SkinShop.cs:13](../Assets/_Game/Scripts/Progress/SkinShop.cs#L13) `public static readonly int[] Prices`
  - Camera angle / distance
    - [CameraConfig.cs:13](../Assets/_Game/Scripts/Player/CameraConfig.cs#L13) `const float FollowDistance`
    - [CameraConfig.cs:10](../Assets/_Game/Scripts/Player/CameraConfig.cs#L10) `const float PitchAngle`

## B. ENEMIES (guards)

- **Stronger / weaker?**
  - Guard health, all ordinary guards
    - [EndlessModeConfig.cs:113](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L113) `public int EnemyHealth`
  - Stat cards: health, speed, range, fire rate
    - [GuardDataBuilder.cs:63](../Assets/_Game/Scripts/Editor/GuardDataBuilder.cs#L63) `asset.healthPoints` **[R]**
    - [GuardDataBuilder.cs:26](../Assets/_Game/Scripts/Editor/GuardDataBuilder.cs#L26) `asset.patrolMoveSpeed` **[R]**
    - [GuardDataBuilder.cs:61](../Assets/_Game/Scripts/Editor/GuardDataBuilder.cs#L61) `asset.fireInterval` **[R]**
  - Special kinds (sniper, ninja, bomber...)
    - [GuardPrefabBuilder.cs:148](../Assets/_Game/Scripts/Editor/GuardPrefabBuilder.cs#L148) `SniperSettings.asset` **[R]**
  - How hard enemies hit
    - [EndlessModeConfig.cs:116](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L116) `public float EnemyDamage`
    - [EndlessModeConfig.cs:64](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L64) `public float enemyDamageStart` **[R]**
  - Growth per room
    - [EndlessModeConfig.cs:59](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L59) `public float enemyHealthGrowth` **[R]**
  - Bullet damage and speed
    - [GuardDataBuilder.cs:98](../Assets/_Game/Scripts/Editor/GuardDataBuilder.cs#L98) `asset.projectileSpeed` **[R]**
    - [ShadowStrikeAssetBuilder.cs:59](../Assets/_Game/Scripts/Editor/ShadowStrikeAssetBuilder.cs#L59) `ArrowWeapon.asset` **[R]**
  - Walking speed
    - [GuardBase.Movement.cs:15](../Assets/_Game/Scripts/Guards/GuardBase.Movement.cs#L15) `protected float PatrolMoveSpeed`
- **Seeing and hearing?**
  - Do they see you?
    - [VisionSensor.cs:130](../Assets/_Game/Scripts/Guards/VisionSensor.cs#L130) `private bool EvaluateVision`
  - How far / wide they see
    - [FloorPlan.cs:87](../Assets/_Game/Scripts/Editor/FloorPlan.cs#L87) `public static void Vision` **[R]**
    - [RunModifiers.cs:97](../Assets/_Game/Scripts/Core/RunModifiers.cs#L97) `VisionRangeMultiplier = 1f`
  - The cone drawn on the floor
    - [Guards/VisionConeVisual.cs](../Assets/_Game/Scripts/Guards/VisionConeVisual.cs)
  - Alarm and shout
    - [AlarmNet.cs:12](../Assets/_Game/Scripts/Guards/AlarmNet.cs#L12) `public const float ShoutRadius`
    - [AlarmNet.cs:18](../Assets/_Game/Scripts/Guards/AlarmNet.cs#L18) `private static float Duration`
  - Chime / noise / body found
    - [Guards/GuardBase.Errands.cs](../Assets/_Game/Scripts/Guards/GuardBase.Errands.cs)
- **Getting hit and dying?**
  - Guard is hit
    - [GuardBase.Damage.cs:34](../Assets/_Game/Scripts/Guards/GuardBase.Damage.cs#L34) `public virtual void TakeHit`
  - Guard dies / death animation
    - [GuardBase.Damage.cs:267](../Assets/_Game/Scripts/Guards/GuardBase.Damage.cs#L267) `protected virtual void CompleteKill`
  - Animation rules (which clip plays)
    - [ShadowStrikeAnimationBuilder.cs:368](../Assets/_Game/Scripts/Editor/ShadowStrikeAnimationBuilder.cs#L368) `private static void AddGuardHitAndDeath` **[R]**
  - Knock-back
    - [GuardBase.Damage.cs:11](../Assets/_Game/Scripts/Guards/GuardBase.Damage.cs#L11) `private const float KnockbackDistance`
  - Poison, slow, champion traits
    - [Guards/GuardBase.Status.cs](../Assets/_Game/Scripts/Guards/GuardBase.Status.cs)
- **Which enemy?**
  - Warden (halberd, suspicion meter)
    - [Guards/SentinelGuard.cs](../Assets/_Game/Scripts/Guards/SentinelGuard.cs)
  - Gunner / Lookout / Sniper (shoots)
    - [Guards/GunnerGuard.cs](../Assets/_Game/Scripts/Guards/GunnerGuard.cs)
  - Hunter (chases)
    - [Guards/HunterGuard.cs](../Assets/_Game/Scripts/Guards/HunterGuard.cs)
  - Ninja / Reaver (dashes)
    - [Guards/LungeGuard.cs](../Assets/_Game/Scripts/Guards/LungeGuard.cs)
  - Bomber
    - [Guards/BomberGuard.cs](../Assets/_Game/Scripts/Guards/BomberGuard.cs)
    - [Guards/Bomb.cs](../Assets/_Game/Scripts/Guards/Bomb.cs)
  - Shared by all guards
    - [GuardBase.cs:21](../Assets/_Game/Scripts/Guards/GuardBase.cs#L21) `public abstract partial class GuardBase`

## C. BOSSES

- **All bosses**
  - Shared boss rules (stun, guard, chime daze)
    - [BossGuard.cs:17](../Assets/_Game/Scripts/Endless/Bosses/BossGuard.cs#L17) `private const float GuardSeconds`
  - Boss health (each)
    - [EndlessRoomBuilder.cs:463](../Assets/_Game/Scripts/Editor/EndlessRoomBuilder.cs#L463) `MakeBoss<IronShogun>` **[R]**
  - Boss health multiplier
    - [EndlessModeConfig.cs:61](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L61) `public float bossHealthScale` **[R]**
  - Arena: gates, health bar, reward
    - [Endless/BossArenaController.cs](../Assets/_Game/Scripts/Endless/BossArenaController.cs)
- **One boss**
  - Iron Shogun
    - [IronShogun.cs:36](../Assets/_Game/Scripts/Endless/Bosses/IronShogun.cs#L36) `protected override IEnumerator Fight`
  - Crescent Twins
    - [Endless/Bosses/CrescentTwin.cs](../Assets/_Game/Scripts/Endless/Bosses/CrescentTwin.cs)
  - Bell Abbess (+ bells)
    - [Endless/Bosses/BellAbbess.cs](../Assets/_Game/Scripts/Endless/Bosses/BellAbbess.cs)
    - [Endless/Bosses/ArenaBell.cs](../Assets/_Game/Scripts/Endless/Bosses/ArenaBell.cs)
  - Storm Caller (+ pads)
    - [Endless/Bosses/StormCaller.cs](../Assets/_Game/Scripts/Endless/Bosses/StormCaller.cs)
    - [Endless/Bosses/StormPad.cs](../Assets/_Game/Scripts/Endless/Bosses/StormPad.cs)
  - Puppeteer (+ copies)
    - [Endless/Bosses/Puppeteer.cs](../Assets/_Game/Scripts/Endless/Bosses/Puppeteer.cs)
    - [Endless/Bosses/PuppetCopy.cs](../Assets/_Game/Scripts/Endless/Bosses/PuppetCopy.cs)

## D. TRAPS and HIDING (vents, lasers, poison)

- **Steam vents**
  - **Remove the steam** (the puffs)
    - [HazardPrefabBuilder.cs:181](../Assets/_Game/Scripts/Editor/HazardPrefabBuilder.cs#L181) `StageKit.Steam(root.transform)` **[R]**
    - [StageKit.cs:554](../Assets/_Game/Scripts/Editor/StageKit.cs#L554) `public static void Steam(` **[R]**
    - [SoftSmoke.cs:7](../Assets/_Game/Scripts/Core/SoftSmoke.cs#L7) `public static`
  - Steam on the main-menu vent
    - [MenuStageBuilder.cs:43](../Assets/_Game/Scripts/Editor/MenuStageBuilder.cs#L43) `StageKit.Steam(vent)` **[R]**
  - Vent grate / whole vent prefab
    - [HazardPrefabBuilder.cs:180](../Assets/_Game/Scripts/Editor/HazardPrefabBuilder.cs#L180) `PropMesh.Place("Grate"` **[R]**
  - Hiding itself (what a vent does)
    - [HidingSpot.cs:40](../Assets/_Game/Scripts/Hazards/HidingSpot.cs#L40) `private void OnTriggerEnter`
    - [PlayerController.cs:236](../Assets/_Game/Scripts/Player/PlayerController.cs#L236) `public void EnterHidingSpot`
  - Where vents stand in rooms
    - [Editor/EndlessRooms.cs](../Assets/_Game/Scripts/Editor/EndlessRooms.cs) **[R]**
  - Smoke from CARDS (not vents)
    - [Endless/SmokeCloud.cs](../Assets/_Game/Scripts/Endless/SmokeCloud.cs)
- **Other traps**
  - Laser damage
    - [LaserHazard.cs:21](../Assets/_Game/Scripts/Hazards/LaserHazard.cs#L21) `public const int Damage`
  - Poison pool
    - [PoisonPool.cs:13](../Assets/_Game/Scripts/Hazards/PoisonPool.cs#L13) `const float PerSecond`
  - Lightning plate
    - [ThunderPlate.cs:15](../Assets/_Game/Scripts/Hazards/ThunderPlate.cs#L15) `const int Damage`
  - Turret and its off-switch
    - [Hazards/TurretHazard.cs](../Assets/_Game/Scripts/Hazards/TurretHazard.cs)
    - [Hazards/TurretSwitch.cs](../Assets/_Game/Scripts/Hazards/TurretSwitch.cs)
  - How traps are assembled
    - [Editor/HazardPrefabBuilder.cs](../Assets/_Game/Scripts/Editor/HazardPrefabBuilder.cs) **[R]**

## E. CARDS, XP, LEVELS

- **Cards**
  - **Card name, rarity, max rank** (see table below)
    - [CardCatalog.cs:8](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L8) `public static readonly CardInfo[] All`
  - What a card does + its text
    - [Card.cs:73](../Assets/_Game/Scripts/Endless/Cards/Card.cs#L73) `public abstract string Text`
  - How many cards offered
    - [CardDeck.cs:15](../Assets/_Game/Scripts/Endless/Cards/CardDeck.cs#L15) `public const int HandSize`
  - Cards you hold / their effects applied
    - [Loadout.cs:189](../Assets/_Game/Scripts/Endless/Loadout.cs#L189) `private void Recompute`
  - All stat multipliers
    - [RunModifiers.cs:73](../Assets/_Game/Scripts/Core/RunModifiers.cs#L73) `public void ResetGrowth`
- **XP and levels**
  - XP needed to level
    - [EndlessModeConfig.cs:119](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L119) `public int XpToLevelUp`
  - Giving XP, level-up, dealing cards
    - [Endless/EndlessProgressionController.cs](../Assets/_Game/Scripts/Endless/EndlessProgressionController.cs)
  - XP orbs
    - [Endless/XpOrbs.cs](../Assets/_Game/Scripts/Endless/XpOrbs.cs)

## F. THE WORLD (storm, rooms)

- **Storm**
  - Speed / damage / stages
    - [ShadowStormController.cs:62](../Assets/_Game/Scripts/Endless/ShadowStormController.cs#L62) `public float Speed`
    - [EndlessModeConfig.cs:32](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs#L32) `public float[] stormSlack` **[R]**
  - Looks: clouds, rain
    - [Endless/StormVisuals.cs](../Assets/_Game/Scripts/Endless/StormVisuals.cs)
  - Lightning bolts
    - [Endless/StormStrike.cs](../Assets/_Game/Scripts/Endless/StormStrike.cs)
- **Rooms**
  - Room layouts (text maps)
    - [Editor/EndlessRooms.cs](../Assets/_Game/Scripts/Editor/EndlessRooms.cs) **[R]**
  - Order of rooms in a zone
    - [RoomDeck.cs:80](../Assets/_Game/Scripts/Endless/RoomDeck.cs#L80) `private static bool Fits`
  - How many guards in a room
    - [RoomFiller.cs:24](../Assets/_Game/Scripts/Endless/RoomFiller.cs#L24) `public static float Points`
  - Rooms appearing / recycled
    - [Endless/EndlessWorldStreamer.cs](../Assets/_Game/Scripts/Endless/EndlessWorldStreamer.cs)
  - One room while playing; its gate
    - [Endless/EndlessChunkInstance.cs](../Assets/_Game/Scripts/Endless/EndlessChunkInstance.cs)
    - [Endless/EndlessGate.cs](../Assets/_Game/Scripts/Endless/EndlessGate.cs)
  - Fork / shrine / floor plate
    - [Endless/ForkRoom.cs](../Assets/_Game/Scripts/Endless/ForkRoom.cs)
    - [Endless/ShrineRoom.cs](../Assets/_Game/Scripts/Endless/ShrineRoom.cs)
    - [Endless/SealPlate.cs](../Assets/_Game/Scripts/Endless/SealPlate.cs)
  - Zone colours, building walls and props
    - [EndlessRoomBuilder.cs:65](../Assets/_Game/Scripts/Editor/EndlessRoomBuilder.cs#L65) `public static ZoneLook[] BuildLooks` **[R]**
    - [Editor/StageKit.cs](../Assets/_Game/Scripts/Editor/StageKit.cs) **[R]**
    - [Editor/PlanGeometry.cs](../Assets/_Game/Scripts/Editor/PlanGeometry.cs) **[R]**

## G. SCREENS, SOUND, SAVING

- **A screen or button**
  - In-game HUD (behaviour)
    - [UI/HUDController.cs](../Assets/_Game/Scripts/UI/HUDController.cs)
    - [Endless/EndlessHUDController.cs](../Assets/_Game/Scripts/Endless/EndlessHUDController.cs)
  - Main menu (behaviour)
    - [UI/MainMenuController.cs](../Assets/_Game/Scripts/UI/MainMenuController.cs)
  - Layout, text, position of buttons
    - [Editor/ShadowStrikeUIBuilder.cs](../Assets/_Game/Scripts/Editor/ShadowStrikeUIBuilder.cs) **[R]**
    - [Editor/EndlessHudBuilder.cs](../Assets/_Game/Scripts/Editor/EndlessHudBuilder.cs) **[R]**
    - [Editor/UiKit.cs](../Assets/_Game/Scripts/Editor/UiKit.cs) **[R]**
  - UI colours
    - [UI/UITheme.cs](../Assets/_Game/Scripts/UI/UITheme.cs)
  - Tutorial lessons and words
    - [TutorialDirector.cs:153](../Assets/_Game/Scripts/UI/TutorialDirector.cs#L153) `private void Enter(`
  - Settings switches
    - [Core/Preferences.cs](../Assets/_Game/Scripts/Core/Preferences.cs)
    - [UI/SettingRow.cs](../Assets/_Game/Scripts/UI/SettingRow.cs)
- **Sound and feel**
  - Which sound plays when
    - [AudioManager.cs:66](../Assets/_Game/Scripts/Core/AudioManager.cs#L66) `private void HandleGuardKilled`
  - Sound files / music plugged in
    - [ShadowStrikeMenuBuilder.cs:73](../Assets/_Game/Scripts/Editor/ShadowStrikeMenuBuilder.cs#L73) `public static void WireGameAudio` **[R]**
    - [Editor/ShadowStrikeAudioBuilder.cs](../Assets/_Game/Scripts/Editor/ShadowStrikeAudioBuilder.cs) **[R]**
  - Screen shake, slow motion
    - [Core/GameFeel.cs](../Assets/_Game/Scripts/Core/GameFeel.cs)
  - Vibration
    - [Haptics.cs:8](../Assets/_Game/Scripts/Core/Haptics.cs#L8) `public static void Vibrate`
  - Sparks, smoke puffs, slashes
    - [Core/CharacterVfxHelper.cs](../Assets/_Game/Scripts/Core/CharacterVfxHelper.cs)
- **Saving and the game's state**
  - Pause, game over, restart
    - [GameManager.cs:125](../Assets/_Game/Scripts/Core/GameManager.cs#L125) `public void PauseGame`
    - [GameManager.cs:113](../Assets/_Game/Scripts/Core/GameManager.cs#L113) `public void FailRun`
  - Start / end of a run, coins
    - [EndlessRunManager.cs:347](../Assets/_Game/Scripts/Endless/EndlessRunManager.cs#L347) `private const int MetresPerCoin`
  - Continue (saved run)
    - [Endless/RunSave.cs](../Assets/_Game/Scripts/Endless/RunSave.cs)
  - Records
    - [Endless/EndlessProgress.cs](../Assets/_Game/Scripts/Endless/EndlessProgress.cs)
    - [Endless/RecordsPage.cs](../Assets/_Game/Scripts/Endless/RecordsPage.cs)
  - Coins wallet
    - [Progress/Wallet.cs](../Assets/_Game/Scripts/Progress/Wallet.cs)
  - App name, icon, phone settings
    - [ShadowStrikeProjectSetup.cs:150](../Assets/_Game/Scripts/Editor/ShadowStrikeProjectSetup.cs#L150) `PlayerSettings.productName` **[R]**

## Card names (A to Z)

To rename: the name is in the catalogue column. To change what it does: the class column.

| Card | Name is at | What it does is at |
|---|---|---|
| AFTERIMAGE | [line 45](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L45) | [SpiritCards.cs:11](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L11) `AfterimageCard` |
| AMBUSHER | [line 10](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L10) | [ShadowCards.cs:9](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L9) `AssassinsPatience` |
| BLACK LOTUS | [line 43](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L43) | [VenomCards.cs:84](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L84) `BlackLotus` |
| BLACK SKY | [line 29](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L29) | [StormCards.cs:88](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L88) `BlackSky` |
| BLADE CYCLONE | [line 69](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L69) | [SynergyCards.cs:276](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L276) `BladeCyclone` |
| BLADE DEFLECT | [line 36](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L36) | [BodyCards.cs:49](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L49) `BladeDeflect` |
| BLADE STEP | [line 88](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L88) | [DashCards.cs:16](../Assets/_Game/Scripts/Endless/Cards/DashCards.cs#L16) `BladeStep` |
| BLOOD CONTRACT | [line 101](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L101) | [RelicCards.cs:124](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L124) `BloodContract` |
| BLOOD FOG | [line 73](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L73) | [FusionCards.cs:10](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L10) `BloodFog` |
| BLOOD OATH | [line 34](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L34) | [BodyCards.cs:33](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L33) `BloodOath` |
| BULWARK | [line 59](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L59) | [SynergyCards.cs:131](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L131) `Bulwark` |
| CALTROPS | [line 39](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L39) | [VenomCards.cs:19](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L19) `Caltrops` |
| CHAIN BLINK | [line 15](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L15) | [ShadowCards.cs:94](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L94) `ChainBlink` |
| CLEAVE | [line 19](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L19) | [BladeCards.cs:48](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L48) `Cleave` |
| CONDUCTOR | [line 28](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L28) | [StormCards.cs:78](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L78) `Conductor` |
| COUNTER | [line 21](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L21) | [BladeCards.cs:73](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L73) `Counter` |
| CRACKED BELL | [line 98](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L98) | [RelicCards.cs:62](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L62) `CrackedBell` |
| CROW | [line 48](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L48) | [SpiritCards.cs:56](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L56) `Crow` |
| ECHO CHIME | [line 46](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L46) | [SpiritCards.cs:20](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L20) `EchoChime` |
| EXECUTIONER | [line 22](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L22) | [BladeCards.cs:98](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L98) `Executioner` |
| FIRST BLOOD | [line 14](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L14) | [ShadowCards.cs:71](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L71) `FirstBlood` |
| FLOW | [line 18](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L18) | [BladeCards.cs:18](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L18) `Flow` |
| FLURRY | [line 81](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L81) | [BodyCards.cs:74](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L74) `FlurrySuper` |
| GHOST BOLT | [line 74](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L74) | [FusionCards.cs:25](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L25) `GhostLightning` |
| GLASS CANNON | [line 61](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L61) | [SynergyCards.cs:168](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L168) `GlassCannon` |
| GOLDEN MASK | [line 102](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L102) | [RelicCards.cs:134](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L134) `GoldenMask` |
| GRAVE WARD | [line 66](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L66) | [SynergyCards.cs:252](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L252) `GraveWard` |
| HOURGLASS | [line 99](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L99) | [RelicCards.cs:77](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L77) `Hourglass` |
| IRON CREST | [line 96](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L96) | [RelicCards.cs:10](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L10) `ShogunsCrest` |
| IRON WILL | [line 31](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L31) | [BodyCards.cs:9](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L9) `IronWill` |
| KEEN EDGE | [line 17](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L17) | [BladeCards.cs:10](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L10) `KeenEdge` |
| KILLING STEP | [line 54](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L54) | [SynergyCards.cs:51](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L51) `KillingStep` |
| LAST STAND | [line 57](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L57) | [SynergyCards.cs:92](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L92) `LastStand` |
| LIGHTNING ROD | [line 65](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L65) | [SynergyCards.cs:231](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L231) `LightningRod` |
| LUCKY EDGE | [line 60](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L60) | [SynergyCards.cs:156](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L156) `LuckyEdge` |
| MIRROR | [line 75](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L75) | [FusionCards.cs:50](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L50) `MirrorCounter` |
| MOMENTUM | [line 53](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L53) | [SynergyCards.cs:20](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L20) `Momentum` |
| PARALYTIC | [line 40](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L40) | [VenomCards.cs:45](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L45) `Paralytic` |
| PHASE STEP | [line 90](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L90) | [DashCards.cs:39](../Assets/_Game/Scripts/Endless/Cards/DashCards.cs#L39) `PhaseStep` |
| PLAGUE | [line 41](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L41) | [VenomCards.cs:53](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L53) `Plague` |
| PLAGUE CROW | [line 77](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L77) | [FusionCards.cs:74](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L74) `PlagueCrow` |
| PREDATOR | [line 63](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L63) | [SynergyCards.cs:192](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L192) `Predator` |
| PROCESSION | [line 50](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L50) | [SpiritCards.cs:127](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L127) `Procession` |
| PUPPET HEART | [line 100](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L100) | [RelicCards.cs:85](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L85) `PuppetHeart` |
| QUICK FEET | [line 35](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L35) | [BodyCards.cs:41](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L41) `QuickFeet` |
| RAVEN FEATHER | [line 103](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L103) | [RelicCards.cs:140](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L140) `RavenFeather` |
| RED HARVEST | [line 78](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L78) | [FusionCards.cs:93](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L93) `RedHarvest` |
| RELENTLESS | [line 20](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L20) | [BladeCards.cs:67](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs#L67) `Relentless` |
| RESONANCE | [line 55](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L55) | [SynergyCards.cs:61](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L61) `Resonance` |
| SHADOW TWIN | [line 47](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L47) | [SpiritCards.cs:37](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L37) `ShadowTwin` |
| SMOKE SHROUD | [line 12](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L12) | [ShadowCards.cs:30](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L30) `SmokeShroud` |
| SMOKE STEP | [line 87](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L87) | [DashCards.cs:10](../Assets/_Game/Scripts/Endless/Cards/DashCards.cs#L10) `SmokeStep` |
| SOFT STEPS | [line 11](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L11) | [ShadowCards.cs:17](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L17) `SilentFootwork` |
| SOUL HARVEST | [line 49](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L49) | [SpiritCards.cs:105](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs#L105) `SoulHarvest` |
| SPARE STEP | [line 52](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L52) | [SynergyCards.cs:14](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L14) `SpareStep` |
| STATIC BLADE | [line 24](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L24) | [StormCards.cs:10](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L10) `StaticBlade` |
| STORM BELL | [line 56](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L56) | [SynergyCards.cs:75](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L75) `StormBell` |
| STORM DANCER | [line 68](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L68) | [SynergyCards.cs:262](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L262) `StormDancer` |
| STORM LEECH | [line 26](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L26) | [StormCards.cs:51](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L51) `StormLeech` |
| STORM RAGE | [line 25](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L25) | [StormCards.cs:30](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L30) `EyeOfTheStorm` |
| SWIFT STEPS | [line 32](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L32) | [BodyCards.cs:17](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L17) `SwiftSteps` |
| THICK SKIN | [line 33](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L33) | [BodyCards.cs:25](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L25) `ThickSkin` |
| THORNS | [line 58](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L58) | [SynergyCards.cs:110](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L110) `Thorns` |
| THUNDER RUSH | [line 76](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L76) | [FusionCards.cs:56](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs#L56) `RollingThunder` |
| THUNDER STEP | [line 27](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L27) | [StormCards.cs:65](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs#L65) `ThunderStep` |
| TOXIC CHIME | [line 42](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L42) | [VenomCards.cs:67](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L67) `ToxicChime` |
| TWIN MOONS | [line 97](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L97) | [RelicCards.cs:30](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs#L30) `TwinMoons` |
| TWIN STEP | [line 89](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L89) | [DashCards.cs:33](../Assets/_Game/Scripts/Endless/Cards/DashCards.cs#L33) `TwinStep` |
| UNDYING | [line 72](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L72) | [SynergyCards.cs:327](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L327) `Undying` |
| VANISH | [line 13](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L13) | [ShadowCards.cs:38](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs#L38) `Vanish` |
| VENOM EDGE | [line 38](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L38) | [VenomCards.cs:9](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs#L9) `EnvenomedEdge` |
| VENOM TRAIL | [line 70](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L70) | [SynergyCards.cs:297](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L297) `VenomTrail` |
| VIRULENCE | [line 64](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L64) | [SynergyCards.cs:219](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L219) `Virulence` |
| WAR BELL | [line 71](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L71) | [SynergyCards.cs:311](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L311) `WarBell` |
| WHIRLWIND | [line 80](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L80) | [BodyCards.cs:68](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs#L68) `WhirlwindSuper` |
| WIND RUNNER | [line 62](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs#L62) | [SynergyCards.cs:179](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs#L179) `WindRunner` |

## What every file holds

### Core

| File | Holds |
|---|---|
| [AudioManager](../Assets/_Game/Scripts/Core/AudioManager.cs) | plays sounds and music |
| [CharacterVfxHelper](../Assets/_Game/Scripts/Core/CharacterVfxHelper.cs) | sparks, smoke puffs, slash effects |
| [DamageTag](../Assets/_Game/Scripts/Core/DamageTag.cs) | label saying what hurt you |
| [EffectArt](../Assets/_Game/Scripts/Core/EffectArt.cs) | holds effect pictures |
| [GameEvents](../Assets/_Game/Scripts/Core/GameEvents.cs) | announcements between scripts |
| [GameFeel](../Assets/_Game/Scripts/Core/GameFeel.cs) | shake, freeze, slow motion |
| [GameManager](../Assets/_Game/Scripts/Core/GameManager.cs) | pause, game over, restart, frame rate |
| [GameTagsAndLayers](../Assets/_Game/Scripts/Core/GameTagsAndLayers.cs) | names of tags and layers |
| [GlowSetting](../Assets/_Game/Scripts/Core/GlowSetting.cs) | glow on/off |
| [GroundPattern](../Assets/_Game/Scripts/Core/GroundPattern.cs) | floor texture position |
| [Haptics](../Assets/_Game/Scripts/Core/Haptics.cs) | phone vibration |
| [HitFlash](../Assets/_Game/Scripts/Core/HitFlash.cs) | white blink when hit |
| [IResettable](../Assets/_Game/Scripts/Core/IResettable.cs) | 'can reset me' rule |
| [NavGrid](../Assets/_Game/Scripts/Core/NavGrid.cs) | path finding |
| [Preferences](../Assets/_Game/Scripts/Core/Preferences.cs) | saved settings |
| [RunModifiers](../Assets/_Game/Scripts/Core/RunModifiers.cs) | ALL multipliers (speed, damage, sight...) |
| [SoftSmoke](../Assets/_Game/Scripts/Core/SoftSmoke.cs) | rising smoke/steam particles |
| [SuperType](../Assets/_Game/Scripts/Core/SuperType.cs) | list of super attacks |
| [UnityRemoteEventSystemFix](../Assets/_Game/Scripts/Core/UnityRemoteEventSystemFix.cs) | editor touch-testing fix |

### Player

| File | Holds |
|---|---|
| [PlayerController](../Assets/_Game/Scripts/Player/PlayerController.cs) | move, health, damage, hiding |
| [PlayerAbilities](../Assets/_Game/Scripts/Player/PlayerAbilities.cs) | chime and super |
| [PlayerDash](../Assets/_Game/Scripts/Player/PlayerDash.cs) | the dash |
| [PlayerSkin](../Assets/_Game/Scripts/Player/PlayerSkin.cs) | swaps the skin model |
| [PlayerSwords](../Assets/_Game/Scripts/Player/PlayerSwords.cs) | sword models in hand |
| [GhostLook](../Assets/_Game/Scripts/Player/GhostLook.cs) | see-through look |
| [ChimeAim](../Assets/_Game/Scripts/Player/ChimeAim.cs) | chime aim arc |
| [TopDownCameraFollow](../Assets/_Game/Scripts/Player/TopDownCameraFollow.cs) | camera follow |
| [CameraConfig](../Assets/_Game/Scripts/Player/CameraConfig.cs) | camera numbers |

### Guards

| File | Holds |
|---|---|
| [GuardBase](../Assets/_Game/Scripts/Guards/GuardBase.cs) | shared guard: setup and every frame |
| [GuardBase.Damage](../Assets/_Game/Scripts/Guards/GuardBase.Damage.cs) | hit, stun, death |
| [GuardBase.Strikes](../Assets/_Game/Scripts/Guards/GuardBase.Strikes.cs) | can you strike it, strike lands |
| [GuardBase.Movement](../Assets/_Game/Scripts/Guards/GuardBase.Movement.cs) | patrol, walking, paths |
| [GuardBase.Errands](../Assets/_Game/Scripts/Guards/GuardBase.Errands.cs) | alarm, noise, search, bodies |
| [GuardBase.Status](../Assets/_Game/Scripts/Guards/GuardBase.Status.cs) | poison, slow, champion traits |
| [GuardBase.Animation](../Assets/_Game/Scripts/Guards/GuardBase.Animation.cs) | legs, head, chest motion |
| [SentinelGuard](../Assets/_Game/Scripts/Guards/SentinelGuard.cs) | Warden |
| [GunnerGuard](../Assets/_Game/Scripts/Guards/GunnerGuard.cs) | shooting guard |
| [HunterGuard](../Assets/_Game/Scripts/Guards/HunterGuard.cs) | chasing gunner |
| [LungeGuard](../Assets/_Game/Scripts/Guards/LungeGuard.cs) | dashing ninja |
| [BomberGuard](../Assets/_Game/Scripts/Guards/BomberGuard.cs) | bomb thrower |
| [Bomb](../Assets/_Game/Scripts/Guards/Bomb.cs) | the bomb |
| [Projectile](../Assets/_Game/Scripts/Guards/Projectile.cs) | bullets and arrows |
| [VisionSensor](../Assets/_Game/Scripts/Guards/VisionSensor.cs) | guard's eyes |
| [VisionConeVisual](../Assets/_Game/Scripts/Guards/VisionConeVisual.cs) | cone on floor |
| [AlarmNet](../Assets/_Game/Scripts/Guards/AlarmNet.cs) | the alarm |
| [AttackTelegraph](../Assets/_Game/Scripts/Guards/AttackTelegraph.cs) | red warning shapes |
| [AlertMarkVisual](../Assets/_Game/Scripts/Guards/AlertMarkVisual.cs) | the '!' |
| [TargetRingVisual](../Assets/_Game/Scripts/Guards/TargetRingVisual.cs) | red target ring |
| [GuardSettings](../Assets/_Game/Scripts/Guards/GuardSettings.cs) | stat card fields |
| [WeaponSettings](../Assets/_Game/Scripts/Guards/WeaponSettings.cs) | enemy weapon fields |
| [GuardKind](../Assets/_Game/Scripts/Guards/GuardKind.cs) | list of guard types |
| [IBlade](../Assets/_Game/Scripts/Guards/IBlade.cs) | what a guard asks your sword/cards |

### Hazards

| File | Holds |
|---|---|
| [HidingSpot](../Assets/_Game/Scripts/Hazards/HidingSpot.cs) | steam vent / smoke hiding |
| [LaserHazard](../Assets/_Game/Scripts/Hazards/LaserHazard.cs) | laser beam |
| [PoisonPool](../Assets/_Game/Scripts/Hazards/PoisonPool.cs) | poison floor |
| [ThunderPlate](../Assets/_Game/Scripts/Hazards/ThunderPlate.cs) | lightning floor |
| [TurretHazard](../Assets/_Game/Scripts/Hazards/TurretHazard.cs) | spider turret |
| [TurretSwitch](../Assets/_Game/Scripts/Hazards/TurretSwitch.cs) | turns turrets off |

### Progress

| File | Holds |
|---|---|
| [Wallet](../Assets/_Game/Scripts/Progress/Wallet.cs) | coins |
| [SkinShop](../Assets/_Game/Scripts/Progress/SkinShop.cs) | skins owned, prices |
| [TutorialProgress](../Assets/_Game/Scripts/Progress/TutorialProgress.cs) | tutorial done? |

### Endless

| File | Holds |
|---|---|
| [EndlessRunManager](../Assets/_Game/Scripts/Endless/EndlessRunManager.cs) | runs the whole game session |
| [EndlessProgressionController](../Assets/_Game/Scripts/Endless/EndlessProgressionController.cs) | XP, levels, card choices |
| [EndlessModeConfig](../Assets/_Game/Scripts/Endless/EndlessModeConfig.cs) | endless mode numbers |
| [EndlessWorldStreamer](../Assets/_Game/Scripts/Endless/EndlessWorldStreamer.cs) | lays and recycles rooms |
| [EndlessChunkInstance](../Assets/_Game/Scripts/Endless/EndlessChunkInstance.cs) | one room while playing |
| [EndlessChunkDefinition](../Assets/_Game/Scripts/Endless/EndlessChunkDefinition.cs) | room's info card |
| [RoomDeck](../Assets/_Game/Scripts/Endless/RoomDeck.cs) | which room next |
| [RoomFiller](../Assets/_Game/Scripts/Endless/RoomFiller.cs) | which guards in a room |
| [RoomTypes](../Assets/_Game/Scripts/Endless/RoomTypes.cs) | room data types |
| [GuardPool](../Assets/_Game/Scripts/Endless/GuardPool.cs) | reuses guards |
| [EndlessGate](../Assets/_Game/Scripts/Endless/EndlessGate.cs) | locked gate |
| [ForkRoom](../Assets/_Game/Scripts/Endless/ForkRoom.cs) | two-door room |
| [ShrineRoom](../Assets/_Game/Scripts/Endless/ShrineRoom.cs) | gift room |
| [SealPlate](../Assets/_Game/Scripts/Endless/SealPlate.cs) | gate plate |
| [RewardPedestal](../Assets/_Game/Scripts/Endless/RewardPedestal.cs) | floating prize |
| [ShadowStormController](../Assets/_Game/Scripts/Endless/ShadowStormController.cs) | the storm |
| [StormStrike](../Assets/_Game/Scripts/Endless/StormStrike.cs) | lightning bolt |
| [StormVisuals](../Assets/_Game/Scripts/Endless/StormVisuals.cs) | storm clouds, rain |
| [Lightning](../Assets/_Game/Scripts/Endless/Lightning.cs) | zig-zag arcs |
| [Loadout](../Assets/_Game/Scripts/Endless/Loadout.cs) | your sword + cards |
| [Weapon](../Assets/_Game/Scripts/Endless/Weapon.cs) | the three swords |
| [Draft](../Assets/_Game/Scripts/Endless/Draft.cs) | a choice screen's data |
| [CardLog](../Assets/_Game/Scripts/Endless/CardLog.cs) | cards seen/taken |
| [XpOrbs](../Assets/_Game/Scripts/Endless/XpOrbs.cs) | XP balls |
| [SmokeCloud](../Assets/_Game/Scripts/Endless/SmokeCloud.cs) | card smoke |
| [FloorPatch](../Assets/_Game/Scripts/Endless/FloorPatch.cs) | card poison/spikes |
| [Afterimage](../Assets/_Game/Scripts/Endless/Afterimage.cs) | card decoy |
| [CombatFeedback](../Assets/_Game/Scripts/Endless/CombatFeedback.cs) | damage numbers, health bars |
| [Nightmares](../Assets/_Game/Scripts/Endless/Nightmares.cs) | Nightmare rank names |
| [BossArenaController](../Assets/_Game/Scripts/Endless/BossArenaController.cs) | runs a boss fight |
| [EndlessHUDController](../Assets/_Game/Scripts/Endless/EndlessHUDController.cs) | run screen: XP, storm, cards |
| [EndlessEvents](../Assets/_Game/Scripts/Endless/EndlessEvents.cs) | run announcements |
| [EndlessProgress](../Assets/_Game/Scripts/Endless/EndlessProgress.cs) | best records |
| [RecordsPage](../Assets/_Game/Scripts/Endless/RecordsPage.cs) | records screen |
| [RunSave](../Assets/_Game/Scripts/Endless/RunSave.cs) | saved run |
| [RunStats](../Assets/_Game/Scripts/Endless/RunStats.cs) | what killed you |
| [RunSummaryPage](../Assets/_Game/Scripts/Endless/RunSummaryPage.cs) | game over screen |
| [EndlessDebugHarness](../Assets/_Game/Scripts/Endless/EndlessDebugHarness.cs) | F-key cheats (editor) |

### Endless/Cards

| File | Holds |
|---|---|
| [Card](../Assets/_Game/Scripts/Endless/Cards/Card.cs) | base of every card |
| [CardCatalog](../Assets/_Game/Scripts/Endless/Cards/CardCatalog.cs) | list of cards: names, rarity |
| [CardDeck](../Assets/_Game/Scripts/Endless/Cards/CardDeck.cs) | deals cards |
| [ShadowCards](../Assets/_Game/Scripts/Endless/Cards/ShadowCards.cs) | stealth cards |
| [BladeCards](../Assets/_Game/Scripts/Endless/Cards/BladeCards.cs) | strike cards |
| [StormCards](../Assets/_Game/Scripts/Endless/Cards/StormCards.cs) | lightning cards |
| [BodyCards](../Assets/_Game/Scripts/Endless/Cards/BodyCards.cs) | health/speed cards |
| [VenomCards](../Assets/_Game/Scripts/Endless/Cards/VenomCards.cs) | poison cards |
| [SpiritCards](../Assets/_Game/Scripts/Endless/Cards/SpiritCards.cs) | crow, decoy, chime cards |
| [DashCards](../Assets/_Game/Scripts/Endless/Cards/DashCards.cs) | dash types |
| [SynergyCards](../Assets/_Game/Scripts/Endless/Cards/SynergyCards.cs) | cards that combine/boost |
| [FusionCards](../Assets/_Game/Scripts/Endless/Cards/FusionCards.cs) | two-card fusions |
| [RelicCards](../Assets/_Game/Scripts/Endless/Cards/RelicCards.cs) | boss relics |

### Endless/Bosses

| File | Holds |
|---|---|
| [BossGuard](../Assets/_Game/Scripts/Endless/Bosses/BossGuard.cs) | shared boss rules |
| [IronShogun](../Assets/_Game/Scripts/Endless/Bosses/IronShogun.cs) | boss 1 |
| [CrescentTwin](../Assets/_Game/Scripts/Endless/Bosses/CrescentTwin.cs) | twin bosses |
| [BellAbbess](../Assets/_Game/Scripts/Endless/Bosses/BellAbbess.cs) | bell boss |
| [ArenaBell](../Assets/_Game/Scripts/Endless/Bosses/ArenaBell.cs) | a bell |
| [StormCaller](../Assets/_Game/Scripts/Endless/Bosses/StormCaller.cs) | lightning boss |
| [StormPad](../Assets/_Game/Scripts/Endless/Bosses/StormPad.cs) | his platforms |
| [Puppeteer](../Assets/_Game/Scripts/Endless/Bosses/Puppeteer.cs) | puppet boss |
| [PuppetCopy](../Assets/_Game/Scripts/Endless/Bosses/PuppetCopy.cs) | his fake copies |
| [FloorShape](../Assets/_Game/Scripts/Endless/Bosses/FloorShape.cs) | attack areas |
| [FloorImpact](../Assets/_Game/Scripts/Endless/Bosses/FloorImpact.cs) | hit flash on floor |

### UI

| File | Holds |
|---|---|
| [HUDController](../Assets/_Game/Scripts/UI/HUDController.cs) | in-game screen |
| [MainMenuController](../Assets/_Game/Scripts/UI/MainMenuController.cs) | main menu |
| [MenuStage](../Assets/_Game/Scripts/UI/MenuStage.cs) | menu's 3D view |
| [TutorialDirector](../Assets/_Game/Scripts/UI/TutorialDirector.cs) | tutorial lessons |
| [VirtualJoystick](../Assets/_Game/Scripts/UI/VirtualJoystick.cs) | thumbstick |
| [ChimeStick](../Assets/_Game/Scripts/UI/ChimeStick.cs) | chime button |
| [DashButton](../Assets/_Game/Scripts/UI/DashButton.cs) | dash button |
| [CodexPage](../Assets/_Game/Scripts/UI/CodexPage.cs) | card list page |
| [SettingRow](../Assets/_Game/Scripts/UI/SettingRow.cs) | a setting switch |
| [VolumeSlider](../Assets/_Game/Scripts/UI/VolumeSlider.cs) | volume slider |
| [SkinShopController](../Assets/_Game/Scripts/UI/SkinShopController.cs) | skin shop screen |
| [BackButton](../Assets/_Game/Scripts/UI/BackButton.cs) | tags buttons for phone Back |
| [PhoneBack](../Assets/_Game/Scripts/UI/PhoneBack.cs) | phone Back button |
| [PopIn](../Assets/_Game/Scripts/UI/PopIn.cs) | pop-in animation |
| [PressFeedback](../Assets/_Game/Scripts/UI/PressFeedback.cs) | button squish and click |
| [SafeAreaFitter](../Assets/_Game/Scripts/UI/SafeAreaFitter.cs) | avoids notches |
| [UITheme](../Assets/_Game/Scripts/UI/UITheme.cs) | colours |
| [UiSounds](../Assets/_Game/Scripts/UI/UiSounds.cs) | button sounds |

### Editor (builds the game)

| File | Holds |
|---|---|
| [ShadowStrikeProjectSetup](../Assets/_Game/Scripts/Editor/ShadowStrikeProjectSetup.cs) | Build Everything menu, app settings |
| [ShadowStrikeAssetBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeAssetBuilder.cs) | runs the builders |
| [ShadowStrikeEndlessBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeEndlessBuilder.cs) | endless scene and settings |
| [ShadowStrikeMenuBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeMenuBuilder.cs) | menu scene, audio wiring |
| [TutorialBuilder](../Assets/_Game/Scripts/Editor/TutorialBuilder.cs) | tutorial scene |
| [PlayerPrefabBuilder](../Assets/_Game/Scripts/Editor/PlayerPrefabBuilder.cs) | player prefab |
| [GuardPrefabBuilder](../Assets/_Game/Scripts/Editor/GuardPrefabBuilder.cs) | guard prefabs, special kinds |
| [GuardDataBuilder](../Assets/_Game/Scripts/Editor/GuardDataBuilder.cs) | guard and weapon numbers |
| [HazardPrefabBuilder](../Assets/_Game/Scripts/Editor/HazardPrefabBuilder.cs) | lasers, turret, vent |
| [ProjectileBuilder](../Assets/_Game/Scripts/Editor/ProjectileBuilder.cs) | bullets, arrows |
| [EndlessRoomBuilder](../Assets/_Game/Scripts/Editor/EndlessRoomBuilder.cs) | builds rooms and bosses |
| [EndlessRooms](../Assets/_Game/Scripts/Editor/EndlessRooms.cs) | room text maps |
| [FloorPlan](../Assets/_Game/Scripts/Editor/FloorPlan.cs) | reads room maps, vision numbers |
| [FloorPlanValidator](../Assets/_Game/Scripts/Editor/FloorPlanValidator.cs) | checks rooms |
| [PlanGeometry](../Assets/_Game/Scripts/Editor/PlanGeometry.cs) | places walls, crates, traps |
| [StageKit](../Assets/_Game/Scripts/Editor/StageKit.cs) | 3D shapes: gates, vents, crates, steam |
| [PropMesh](../Assets/_Game/Scripts/Editor/PropMesh.cs) | shape-making tool |
| [PrefabKit](../Assets/_Game/Scripts/Editor/PrefabKit.cs) | small prefab helpers |
| [MaterialBuilder](../Assets/_Game/Scripts/Editor/MaterialBuilder.cs) | colours/materials |
| [CharacterLooks](../Assets/_Game/Scripts/Editor/CharacterLooks.cs) | character looks and weapons |
| [CharacterModelBuilder](../Assets/_Game/Scripts/Editor/CharacterModelBuilder.cs) | prepares 3D models |
| [PortraitBuilder](../Assets/_Game/Scripts/Editor/PortraitBuilder.cs) | character portraits |
| [ShadowStrikeAnimationBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeAnimationBuilder.cs) | animation controllers |
| [ShadowStrikeAudioBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeAudioBuilder.cs) | makes sound effects |
| [EffectBuilder](../Assets/_Game/Scripts/Editor/EffectBuilder.cs) | effect pictures |
| [ShadowStrikeUIBuilder](../Assets/_Game/Scripts/Editor/ShadowStrikeUIBuilder.cs) | menu and HUD layout |
| [EndlessHudBuilder](../Assets/_Game/Scripts/Editor/EndlessHudBuilder.cs) | endless HUD layout |
| [UiKit](../Assets/_Game/Scripts/Editor/UiKit.cs) | buttons, frames, icons |
| [MenuStageBuilder](../Assets/_Game/Scripts/Editor/MenuStageBuilder.cs) | menu's 3D backdrop |
| [FontBuilder](../Assets/_Game/Scripts/Editor/FontBuilder.cs) | font |
