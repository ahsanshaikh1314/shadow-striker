# Shadow Strike

Mobile 3D stealth-assassin game built with Unity 6 (`6000.6.6f1`), URP, targeting Android Portrait (IL2CPP, ARM64, 30 FPS).

## Quick Start in Unity Editor

1. Open the project in Unity `6000.6.6f1`.
2. In the top menu bar, run **`Shadow Strike -> Build Everything (Full Setup)`**.
   This automatically:
   - Configures required Tags (`Player`, `Guard`, `Hazard`, `HidingSpot`, `Projectile`) and Physics Layers (`Obstacle`, `Player`, `Guard`, `Projectile`) + collision matrix.
   - Configures Android Portrait orientation, IL2CPP, ARM64, and Mobile URP settings (real-time shadows off, SRP Batcher on).
   - Generates the shared palette (`Assets/_Game/Art/ShadowStrike_Palette.png`), shared material (`Mat_ShadowStrike_Shared.mat`), ScriptableObject tuning assets (`Assets/_Game/Data/`), and all Prefabs (`Assets/_Game/Prefabs/`).
   - Builds `MainMenu.unity` and `Level_01.unity` through `Level_15.unity` in `Assets/_Game/Scenes/` and adds them to `EditorBuildSettings`.
3. Open `Assets/_Game/Scenes/MainMenu.unity` (or any `Level_XX.unity`) and press **Play**.
   - **Mobile / Mouse**: Drag anywhere in the bottom-third thumb zone to steer via the floating virtual joystick.
   - **Editor Keyboard Fallback**: `WASD` or `Arrow Keys` also move the player.

## Architecture (`Assets/_Game/Scripts/`)

- **`Core/`**: `GameTagsAndLayers`, `GameEvents` (static C# event layer), `IResettable`, `GameManager` (30 FPS cap, pause, fast in-place restart, boss-kill win & `PlayerPrefs` progression), `AudioManager`.
- **`Player/`**: `PlayerController` (4 m/s movement, 0.06s turn smoothing, 3 HP, 1.0s post-hit invincibility, hiding state), `TopDownCameraFollow` (angled portrait follow, tuned in `CameraConfig` with camera shake).
- **`Guards/`**: `GuardSettings` & `WeaponSettings` (`ScriptableObject`), `VisionSensor` (shared distance + angle + `Obstacle` linecast, staggered every 5 `FixedUpdate` ticks), `VisionConeVisual`, `TargetRingVisual`, `GuardBase` (state machine, waypoint patrol, back-arc auto-kill & `isBoss` clear), `SentinelGuard` (0.5/s fill, 1.0/s decay awareness meter, instant fail), `GunnerGuard` (0.25s wind-up, 1.0s fire interval, back-arc killable while firing), `HunterGuard` (chases, then roams), `Projectile`.
- **`Hazards/`**: `LaserHazard` (static & 2.0s oscillating beam), `HidingSpot` (suppresses vision & auto-kill while inside).
- **`Level/`**: `LevelRegistry` (`ScriptableObject`), `LevelProgress` and `Wallet` (`PlayerPrefs`), `NavGrid`.
- **`UI/`**: `VirtualJoystick`, `SafeAreaFitter`, `HUDController` (1080×1920 reference, notch safe area, one-tap fail restart), `MainMenuController`.
- **`Editor/`**: `ShadowStrikeProjectSetup`, `ShadowStrikeAssetBuilder`, `ShadowStrikeLevelBuilder`, `ShadowStrikeAnimationBuilder`, `ShadowStrikeAudioBuilder` (generated SFX and music), `ShadowStrikeUIBuilder` (icons, HUD and menus; colours in `UI/UITheme.cs`).
