# Shadow Strike — Complete Project & Codebase Context

> **Purpose:** Self-contained reference for any AI agent or developer starting work on **Shadow Strike**. Contains the game design essence, architecture, exact script logic, default values, event contracts, physics/layer rules, generated assets, animation state machines, all 10 level layouts, Editor build pipeline, and known gotchas/discrepancies.

---

## 1. Project Identity & Technical Stack

- **Title:** Shadow Strike (`ShadowStrikeTeam` / `Shadow Strike`)
- **Genre:** Mobile 3D top-down stealth-assassin
- **Engine:** Unity 6 (`6000.6.6f1`)
- **Render Pipeline:** URP (`com.unity.render-pipelines.universal` `17.6.0`), Mobile RP asset (`Assets/Settings/Mobile_RPAsset.asset`)
  - Real-time shadows: **OFF** (`m_MainLightShadowsSupported = false`, `m_AnyShadowsSupported = false`, directional light `LightShadows.None`, character renderers `ShadowCastingMode.Off` / `receiveShadows = false`)
  - SRP Batcher: **ON** (`m_UseSRPBatcher = true`)
- **Packages (Key):**
  - `com.unity.inputsystem` `1.20.0`
  - `com.unity.ugui` `2.6.0` (includes TextMesh Pro)
  - `com.unity.render-pipelines.universal` `17.6.0`
- **Target Platform:** Android Portrait (locked; no upside-down, no landscape)
  - Package ID: `com.shadowstrike.stealthgame`
  - Scripting Backend: **IL2CPP**, Architecture: **ARM64**
  - Performance Budget: Default **30 FPS** (user-toggleable to **60 FPS** via Main Menu, persisted in `PlayerPrefs`). On Android device builds: `vSyncCount = fps >= 60 ? 1 : 0`; in Editor: `vSyncCount = 0`.
- **UI Reference Resolution:** `1080 × 1920` (`ScaleWithScreenSize`, `matchWidthOrHeight = 0.5f`), wrapped in `SafeAreaFitter` for notched devices.

---

## 2. Core Architectural Rule: Source of Truth

Everything under these folders is **procedurally generated** by Editor scripts in `Assets/_Game/Scripts/Editor/`:
- `Assets/_Game/Scenes/` (`MainMenu.unity`, `Level_01.unity`–`Level_10.unity`)
- `Assets/_Game/Prefabs/`
- `Assets/_Game/Art/` (palette PNG, materials, meshes)
- `Assets/_Game/Data/` (ScriptableObject `.asset` files)
- `Assets/_Game/Animations/` (Animator `.controller` files)

**Rules for working in this repo:**
- **Treat `Assets/_Game/Scripts/` (including `Editor/*.cs`) as the source of truth.** Never hand-edit generated scenes/prefabs/controllers if the change belongs in an Editor builder script — rebuilding will overwrite manual edits.
- **`Assets/Blink/` is an input library**, not generated output. It provides the low-poly humanoid prefab/mesh/texture and starter animation clips. If the Blink prefab is missing, `ShadowStrikeAssetBuilder` falls back to primitive palette meshes.
- **Avoid reading noise:** `ProjectSettings/*.asset`, `Packages/*`, `.vscode/*`, `*.meta`, and generated YAML under `Scenes/`, `Prefabs/`, `Data/`, `Animations/` unless a task specifically requires it.

---

## 3. Repository & Code Map

Unity project root: `shadow-striker/`

### Namespaces & Scripts (`Assets/_Game/Scripts/`)

| Folder | Namespace | Files |
|---|---|---|
| `Core/` | `ShadowStrike.Core` | `GameTagsAndLayers.cs`, `GameEvents.cs`, `IResettable.cs`, `GameManager.cs`, `AudioManager.cs`, `CharacterVfxHelper.cs`, `UnityRemoteEventSystemFix.cs` |
| `Player/` | `ShadowStrike.Player` | `PlayerController.cs`, `TopDownCameraFollow.cs` |
| `Guards/` | `ShadowStrike.Guards` | `GuardSettings.cs`, `WeaponSettings.cs`, `VisionSensor.cs`, `VisionConeVisual.cs`, `TargetRingVisual.cs`, `GuardBase.cs`, `SentinelGuard.cs`, `GunnerGuard.cs`, `Projectile.cs` |
| `Hazards/` | `ShadowStrike.Hazards` | `LaserHazard.cs`, `HidingSpot.cs` |
| `Level/` | `ShadowStrike.Level` | `LevelRegistry.cs`, `LevelProgress.cs` |
| `UI/` | `ShadowStrike.UI` | `VirtualJoystick.cs`, `SafeAreaFitter.cs`, `HUDController.cs`, `MainMenuController.cs` |
| `Editor/` | `ShadowStrike.Editor` | `ShadowStrikeProjectSetup.cs`, `ShadowStrikeAssetBuilder.cs`, `ShadowStrikeAnimationBuilder.cs`, `ShadowStrikeLevelBuilder.cs` |

### Other Notable Files
- `CLAUDE.md` — concise repo guidance (source-of-truth rules)
- `README.md` — quick start & architecture overview
- `docs/` — subsystem docs (`asset-generation.md`, `build-pipeline.md`, `guards.md`, `hazards.md`, `known-gotchas.md`, `levels.md`, `player.md`)
- `Shadow_Strike_Stealth_Game_Design_Doc___Build_Plan.docx` — original GDD/build plan

---

## 4. Game Design Essence & Core Loop

- **Premise:** The player is a shadow ninja infiltrating vertical portrait corridors patrolled by guards and protected by laser beams.
- **One-Thumb Controls:** Floating virtual joystick in the bottom-third thumb zone (`VirtualJoystick`). Also supports `WASD`/Arrow keys fallback via the new Input System for Editor testing.
- **Core Verb (Stealth + Auto-Kill):** There is **no manual attack button**. Sneak behind a guard (within `1.5m` and inside its rear arc, dot product `<= -0.3`) while not hidden to trigger an automatic assassination strike:
  1. Target ring pulses beneath the guard.
  2. Guard enters a brief `0.18s` kill wind-up while player plays a rotating finisher animation (`AttackIndex` cycles `0 → 1 → 2`) and spawns a slash arc VFX.
  3. Guard dies, disables collider/vision cone, spawns a smoke puff VFX, and raises `GameEvents.OnGuardKilled(isBoss)`.
- **Win Condition:** Eliminate the **Boss** guard (`isBoss = true`). Unlocks `currentLevelNumber + 1` (clamped to `TotalLevels`) in `PlayerPrefs`, transitions `GameManager` to `GameState.Won`, and shows the Win panel.
- **Fail Conditions (`FailReason`):**
  - `SentinelAlert` — A Sentinel's awareness meter reaches `1.0` (instant fail).
  - `LaserContact` — Player touches a static or oscillating `LaserHazard` trigger (instant fail).
  - `OutOfHealth` — Player HP reaches `0` from Gunner projectiles (starts at `3 HP`, `1.0s` post-hit invincibility).
- **Fast Restart:** By default (`useInPlaceRestart = true`), restarting resets all `IResettable` entities in place, despawns pooled projectiles, and destroys transient objects — **no scene reload**.
- **Progression:** 10 hand-crafted levels (`Level_01`–`Level_10`) gradually introducing Sentinels → Patrols → Static Lasers → Oscillating Lasers → Gunners → Hiding Spots → Combined Gauntlets → Finale Boss Keep.

---

## 5. Tags, Physics Layers & Collision Matrix

Defined in `GameTagsAndLayers` (`ShadowStrike.Core`) and configured by `ShadowStrikeProjectSetup.EnsureTagsAndLayers()`:

### Required Tags
`Player`, `Guard`, `Hazard`, `HidingSpot`, `Projectile`

### Required Physics Layers
| Index | Name | Used By |
|---:|---|---|
| `6` | `Obstacle` | Perimeter walls, interior cover crates (**critical** for LOS linecasts, vision cone clipping, and stopping projectiles) |
| `7` | `Player` | Player prefab |
| `8` | `Guard` | Sentinel, Gunner, Boss prefabs |
| `9` | `Projectile` | Projectile prefab |

### Collision Ignore Pairs
- `Projectile` ↔ `Guard` : **Ignored**
- `Projectile` ↔ `Projectile` : **Ignored**

*(Note: Projectile hits on `Obstacle` and `Player` are handled via `OnTriggerEnter` using `obstacleLayerMask` and `CompareTag("Player")`.)*

---

## 6. Event Bus (`GameEvents`)

Static C# event hub in `ShadowStrike.Core`. Resets all delegates via `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (supports domain reload disabled).

| Event | Signature | Raised By | Key Subscribers |
|---|---|---|---|
| `OnPlayerHPChanged` | `Action<int, int>` `(currentHP, maxHP)` | `PlayerController` | `HUDController` |
| `OnPlayerHit` | `Action<int>` `(damage)` | `PlayerController` | `AudioManager` |
| `OnPlayerHiddenChanged` | `Action<bool>` `(isHidden)` | `PlayerController` | `HUDController` |
| `OnGuardKilled` | `Action<bool>` `(isBoss)` | `GuardBase` | `GameManager`, `AudioManager` |
| `OnLevelStarted` | `Action<int>` `(levelNumber)` | `GameManager` | `HUDController` |
| `OnLevelCleared` | `Action<int>` `(levelNumber)` | `GameManager` | `PlayerController`, `HUDController`, `AudioManager` |
| `OnLevelFailed` | `Action<FailReason>` `(reason)` | `GameManager` | `PlayerController`, `HUDController`, `AudioManager` |
| `OnGamePausedChanged` | `Action<bool>` `(isPaused)` | `GameManager` | `HUDController` |

---

## 7. Persistence (`PlayerPrefs`)

| Key | Class | Default | Description |
|---|---|---|---|
| `ShadowStrike_UnlockedLevel` | `LevelProgress` | `1` | Highest unlocked level (clamped `[1, maxLevels]`). `ResetProgress()` sets back to `1`. |
| `ShadowStrike_TargetFPS` | `GameManager` | `30` | Target FPS (`>= 60` stored as `60`, else `30`). |

---

## 8. Subsystem Deep Dives

### 8.1 Core (`ShadowStrike.Core`)

- **`GameManager`** (per-scene singleton `GameManager.Instance`):
  - `GameState` enum: `Playing`, `Paused`, `Won`, `Failed`.
  - `IsInputActive => CurrentState == GameState.Playing`.
  - Serialized fields: `currentLevelNumber = 1`, `totalLevels = 10`, `levelRegistry`, `targetFrameRate = 30`, `useInPlaceRestart = true`.
  - In `Awake()`: enforces singleton, calls `ApplyMobilePerformanceBudget()`, calls `CharacterVfxHelper.Prewarm(3, 6)`, and runs `CollectSceneResettables()` (finds all `MonoBehaviour` implementing `IResettable`, including inactive).
  - `RegisterResettable(IResettable)` / `RegisterTransientObject(GameObject)`.
  - `TriggerFail(FailReason)`: only acts when `Playing`; sets `Failed`, keeps `timeScale = 1f` (so death/caught animations play), raises `OnLevelFailed`.
  - `PauseGame()` / `ResumeGame()`: toggles `Time.timeScale` between `0f` and `1f`.
  - `RestartLevel()`: restores `timeScale = 1f`; if `useInPlaceRestart`, calls `Projectile.DespawnAllActive()`, destroys `_transientObjects`, calls `ResetState()` on all `_resettables`, sets `Playing`, raises `OnGamePausedChanged(false)` and `OnLevelStarted`. Otherwise reloads active scene.
  - `LoadNextLevel()`: if `currentLevelNumber + 1 > TotalLevels`, loads Main Menu; else `LoadLevel(nextLevel)`.
  - `LoadLevel(int)`: resolves scene name via `LevelRegistry`, falls back to `$"Level_{levelNumber:D2}"`.
  - Subscribes to `OnGuardKilled`: if `isBoss && Playing`, sets `Won`, unlocks `currentLevelNumber + 1`, raises `OnLevelCleared`.
  - `OnDisable()`: safety-restores `Time.timeScale = 1f` if `0f`.

- **`IResettable`**: Single method `void ResetState()`. Implemented by `PlayerController`, `TopDownCameraFollow`, `GuardBase` (and subclasses), `LaserHazard`, `HidingSpot`.

- **`AudioManager`**: Listens to `OnGuardKilled`, `OnPlayerHit`, `OnLevelCleared`, `OnLevelFailed` and plays assigned clips via `sfxSource.PlayOneShot(...)`. Loops `musicLoop` on `musicSource` in `Awake()`. Safe when clips/sources are unassigned (currently no audio clips are bundled in `Assets/_Game/Audio/`).

- **`CharacterVfxHelper`** (static, pooled, mobile-friendly):
  - Prewarms `3` `SlashArcRunner` and `6` `SmokePuffRunner` instances.
  - Clears pools on `SubsystemRegistration` and `SceneManager.sceneUnloaded`.
  - `SpawnSlashArc(position, rotation, color, scale = 1.25f)`: procedural crescent mesh (`14` segments), additive URP/Unlit material, `0.22s` sweep from `-55°` to `+65°`, scale `0.7 → 1.35`, alpha fade via `MaterialPropertyBlock`.
  - `SpawnSmokePuff(position, color, count = 7, radius = 0.45f)`: up to `10` rotating cube puffs, opaque URP/Unlit material, `0.45s` outward/upward burst shrinking to zero.

- **`UnityRemoteEventSystemFix`** (`#if UNITY_EDITOR` only):
  - Runs `AfterSceneLoad` and on `SceneManager.sceneLoaded`.
  - Replaces `InputSystemUIInputModule` with `StandaloneInputModule` in Editor Play mode so Unity Remote 5 (legacy `UnityEngine.Input` touches) works without affecting Android builds.

### 8.2 Player (`ShadowStrike.Player`)

- **`PlayerController`** (`[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]`, `IResettable`):
  - Rigidbody setup in `Awake()`: `useGravity = false`, `interpolation = Interpolate`, `constraints = FreezeRotation | FreezePositionY`.
  - Serialized defaults:
    - `moveSpeed = 4f` (m/s)
    - `turnSmoothTime = 0.06f` *(see Section 13: docs say 0.1s)*
    - `maxHP = 3`
    - `hitInvincibilityTime = 1.0f`
  - Reads `joystick.Direction` in `Update()`, moves in `FixedUpdate()` using `SmoothDampAngle` rotation and `_rb.linearVelocity = moveDir * (moveSpeed * inputMagnitude)`.
  - Clears velocity and input when `!GameManager.Instance.IsInputActive`.
  - **Hiding:** Uses `_hidingOverlapCount` (int counter, clamped `>= 0`). Hidden when count `> 0`. Updates Animator `IsHidden`, spawns dark smoke puff on state change, raises `OnPlayerHiddenChanged`.
  - **Damage:** `TakeDamage(int)` ignores `<= 0`, dead, invincible, or inactive gameplay. Subtracts HP, sets `_invincibilityTimer = hitInvincibilityTime`, raises `OnPlayerHit` & `OnPlayerHPChanged`, triggers `Hit`, spawns red smoke puff. Invincibility flashes `_EmissionColor` via `MaterialPropertyBlock` (at `16 Hz`) on `_visualRenderers`, or toggles `visualRoot` if no renderers. At `0 HP`: clears flash, sets `Dead = true`, calls `GameManager.TriggerFail(FailReason.OutOfHealth)`.
  - **Kill Strike:** `PlayKillStrike(Vector3 targetPosition)` snaps facing toward target (flattened Y), sets `AttackIndex` (cycles `0 → 1 → 2`), triggers `Attack`, and spawns slash arc VFX (teal when variant is `1`, crimson otherwise).
  - **Reactions:** On `OnLevelCleared`, sets `Victory = true`; on `OnLevelFailed`, sets `Caught = true` for `SentinelAlert` else `Dead = true`.
  - **Reset:** Restores HP, timers, overlap count, spawn pos/rot, clears flash, rebinds Animator, calls `joystick.ResetJoystick()`.

- **`TopDownCameraFollow`** (`IResettable`):
  - Target defaults to `GameObject.FindGameObjectWithTag("Player")`.
  - Serialized defaults: `targetLookOffset = (0, 0.8, 1.2)`, `pitchAngle = 60f` (`[Range(55, 65)]`), `followDistance = 15f`, `followSmoothTime = 0.07f`, `baseVerticalFov = 50f`, `referenceAspect = 9/16`.
  - Offset formula: `(0, sin(pitch) * dist, -cos(pitch) * dist) + targetLookOffset`.
  - **Responsive FOV:** On portrait screens narrower than `9:16` (e.g. `20:9`), increases vertical FOV to preserve horizontal framing (clamped `[baseVerticalFov, 72f]`).

### 8.3 Guards (`ShadowStrike.Guards`)

- **`GuardSettings`** (`ScriptableObject`, menu `Shadow Strike/Guard Settings`):
  - Fields: `visionRange`, `visionHalfAngle`, `eyeHeight`, `visionStaggerInterval`, `patrolMoveSpeed`, `turnSpeedDegPerSec`, `waypointPauseDuration`, `waypointReachThreshold`, `killRange`, `backArcDotThreshold`, `killWindUpDuration`, `meterFillRate`, `meterDecayRate`, `aimWindUpTime`, `fireInterval`.

- **`WeaponSettings`** (`ScriptableObject`, menu `Shadow Strike/Weapon Settings`):
  - Fields: `projectileSpeed = 6f`, `damage = 1`, `maxLifetime = 4f`.

- **`VisionSensor`**:
  - Assigns each guard a staggered `_staggerOffset = _nextGuardIndex++` (static counter reset on `SubsystemRegistration`).
  - Only runs `EvaluateVision()` every `visionStaggerInterval` (default `5`) `FixedUpdate` ticks.
  - Checks in order: player exists/alive/not hidden → distance `<= visionRange` (using `sqrMagnitude`) → horizontal `Vector3.Angle(flatForward, flatToPlayer) <= visionHalfAngle` → `Physics.Linecast(eyePos, targetPos, obstacleLayerMask, QueryTriggerInteraction.Ignore)` returns false.
  - `IsDetectingPlayer` also guards against dead/hidden player even between staggered ticks.
  - `EvaluateVisionImmediate()` available for on-demand checks.
  - Auto-populates `obstacleLayerMask` from `Obstacle` layer in `Awake()` if `value == 0`.

- **`VisionConeVisual`**:
  - Procedural ground-projected fan mesh (`rayCount = 20`, `groundOffsetY = 0.05f`, `raycastHeightY = 0.75f`), zero per-frame allocations (preallocated arrays).
  - Rebuilds every `updateInterval = 0.066f` (~15 Hz), raycasting against `sensor.ObstacleLayerMask` to clip cone against walls/crates.

- **`TargetRingVisual`**:
  - Procedural ground ring mesh (`innerRadius = 0.65f`, `outerRadius = 0.9f`, `segments = 28`, `groundOffsetY = 0.06f`). Pulses scale at `pulseSpeed = 8f`, `pulseScaleAmount = 0.08f`.

- **`GuardBase`** (abstract, `[RequireComponent(typeof(VisionSensor))]`, `IResettable`):
  - `GuardState` enum: `Patrol`, `Suspicious`, `Attack`, `Dead`.
  - Collects waypoints from `waypointContainer` children if `waypoints` list is empty.
  - Patrol logic: `0` waypoints → face spawn rotation; `1` waypoint → walk to it, then face spawn rotation; `2+` waypoints → loop continuously, pausing `waypointPauseDuration` at each arrival.
  - Auto-kill check runs every `Update()` before `UpdateGuardBehavior`:
    - Eligible when `IsPlayerInBackArcAndRange()` (`!dead`, `!hidden`, horizontal dist `<= killRange`, `dot(guardForward, toPlayer) <= backArcDotThreshold`) **AND** `CanBeAutoKilled()`.
    - On eligible: shows target ring, sets `_isDying = true`, starts `_killWindUpTimer = killWindUpDuration`, triggers guard `Hit`, calls `Player.PlayKillStrike(transform.position)`.
    - When timer expires: `CompleteKill()` sets `Dead`, disables collider & vision cone, spawns smoke puff (gold/10 puffs for boss, grey/6 puffs for normal), triggers `Dead` animation (or hides `visualRoot` if no animator), raises `GameEvents.RaiseGuardKilled(isBoss)`.

- **`SentinelGuard : GuardBase`**:
  - Awareness meter (`0..1`): fills `+meterFillRate * dt` (`0.5/s` = 2s to alert) while `Sensor.IsDetectingPlayer`, decays `-meterDecayRate * dt` (`1.0/s`) otherwise.
  - State is `Suspicious` when meter `> 0`, else `Patrol`. Sets Animator `IsSuspicious`.
  - World-space canvas above head billboards toward `Camera.main` in `LateUpdate()`, lerps fill color yellow → red.
  - Continues patrolling while filling awareness.
  - At `meter >= 1f`: rotates toward player, triggers `Alert`, calls `GameManager.TriggerFail(FailReason.SentinelAlert)`.
  - `CanBeAutoKilled()` returns `_awarenessMeter < 1f`.

- **`GunnerGuard : GuardBase`**:
  - Prewarms `6` projectiles in `Start()`.
  - When `Sensor.IsDetectingPlayer`: enters `Attack`, stops moving, rotates toward player, sets `IsAttacking = true`.
  - Aims for `aimWindUpTime` (`0.25s`), fires first projectile, then fires every `fireInterval` (`1.0s` regular, `0.9s` boss).
  - Losing detection resets combat timers and returns to `Patrol`.
  - `CanBeAutoKilled()` always returns `true` (killable from back arc even while firing).

- **`Projectile`**:
  - Pooled per-prefab using `Dictionary<EntityId, Queue<Projectile>>` + `ActiveProjectiles` list. Pools clear on `SubsystemRegistration` and `SceneManager.sceneUnloaded`.
  - Kinematic trigger (`Rigidbody.isKinematic = true`, `useGravity = false`, `SphereCollider.isTrigger = true`).
  - Moves straight along horizontal `_moveDirection * _speed * dt`.
  - Despawns on: `Obstacle` layer hit, hitting non-invincible/alive `Player` (deals `_damage`), or `maxLifetime` expiry.
  - `DespawnAllActive()` called by `GameManager.RestartLevel()`.

### 8.4 Hazards (`ShadowStrike.Hazards`)

- **`LaserHazard`** (`[RequireComponent(typeof(Collider))]`, `IResettable`):
  - Forces `col.isTrigger = true` in `Awake()`.
  - Static mode: stays at start position.
  - Oscillating mode (advances only while `IsInputActive`):
    - Default: `startPos + oscillationOffset * sin((time / oscillationPeriod) * 2π)` (`offset = (2.5, 0, 0)`, `period = 2.0s`, optional `phaseOffsetSeconds`).
    - Optional `useCustomCurve`: evaluates `oscillationCurve` using `PingPong(time / (period * 0.5f), 1f)`.
  - `OnTriggerEnter`: if `Player` tag and `IsInputActive`, calls `GameManager.TriggerFail(FailReason.LaserContact)`.

- **`HidingSpot`** (`[RequireComponent(typeof(Collider))]`, `IResettable`):
  - Forces `col.isTrigger = true` in `Awake()`.
  - Tracks single `_occupant`. On `Player` trigger enter → calls `EnterHidingSpot()`, enables `activeHighlight`. On exit by same player → calls `ExitHidingSpot()`, disables highlight.
  - Does **not** block projectiles or deal damage.

### 8.5 Level (`ShadowStrike.Level`)

- **`LevelRegistry`** (`ScriptableObject`, menu `Shadow Strike/Level Registry`): Holds `mainMenuSceneName = "MainMenu"` and `List<LevelEntry>` (`levelNumber`, `sceneName`, `displayTitle`, `hintText`).
- **`LevelProgress`** (static): `GetUnlockedLevel()`, `UnlockUpTo(levelNumber, maxLevels)`, `ResetProgress()`.

### 8.6 UI (`ShadowStrike.UI`)

- **`VirtualJoystick`**: Implements `IPointerDownHandler`, `IDragHandler`, `IPointerUpHandler`. Defaults: `handleRange = 90f`, `deadZone = 0.1f`, `floatingMode = true`, `hideWhenIdle = false`, `allowKeyboardFallback = true`. Resets on disable, focus loss, pause, and level reset. Returns `Vector2.zero` when `!IsInputActive`.
- **`SafeAreaFitter`**: Updates `RectTransform` normalized anchors to match `Screen.safeArea` whenever safe area or resolution changes.
- **`HUDController`**: Subscribes to `GameEvents` for HP pips, level label (`LEVEL XX`), hint label (from `LevelRegistry`), hidden badge, Pause/Win/Fail overlays. Provides one-tap Restart on Fail panel. Hides Next Level button on the final level.
- **`MainMenuController`**: Handles Main Panel & scrollable 2-column Level Select Grid (dynamically instantiating locked/unlocked level buttons from `LevelRegistry` + `LevelProgress`). Includes Play (loads highest unlocked level), Level Select, FPS toggle (`30` ↔ `60`), and Reset Progress.

---

## 9. ScriptableObject Tuning Values (`ShadowStrikeAssetBuilder`)

| Asset (`Assets/_Game/Data/`) | `visionRange` | `visionHalfAngle` | `patrolMoveSpeed` | `killRange` | `backArcDot` | `fillRate` / `decayRate` | `aimWindUp` / `fireInterval` |
|---|---:|---:|---:|---:|---:|---|---|
| `SentinelSettings.asset` | `8.0` | `35°` | `2.5` | `1.5` | `-0.3` | `0.5/s` / `1.0/s` | `0.25s` / `1.0s` |
| `GunnerSettings.asset` | `8.0` | `35°` | `2.5` | `1.5` | `-0.3` | `0.5/s` / `1.0/s` | `0.25s` / `1.0s` |
| `BossSettings.asset` | `8.5` | `40°` | `1.8` | `1.5` | `-0.3` | `0.5/s` / `1.0/s` | `0.25s` / `0.9s` |

Common across all guards: `eyeHeight = 1.2`, `visionStaggerInterval = 5`, `turnSpeedDegPerSec = 360`, `waypointPauseDuration = 1.0`, `waypointReachThreshold = 0.15`, `killWindUpDuration = 0.18`.

`GunnerWeapon.asset` (`WeaponSettings`): `projectileSpeed = 6.0`, `damage = 1`, `maxLifetime = 4.0`.

---

## 10. Assets, Palette, Blink Characters & Animation

### 10.1 Shared 4×4 Palette (`Assets/_Game/Art/ShadowStrike_Palette.png`)
64×64 PNG (16×16 cells, point filter, clamp, uncompressed, no mipmaps), row 0 at bottom. Shared URP/Lit material `Mat_ShadowStrike_Shared.mat` (`_Smoothness = 0.12`, `_Metallic = 0`). Mesh UVs pin all vertices to cell center: `((idx % 4 + 0.5)/4, (floor(idx / 4) + 0.5)/4)`.

| Row | Col 0 | Col 1 | Col 2 | Col 3 |
|---|---|---|---|---|
| **3 (top)** | 12 Light Accent `#E2E8F0` | 13 Teal `#38B2AC` | 14 Orange `#ED8936` | 15 White `#FFFFFF` |
| **2** | 8 Hiding Foliage `#2E7D52` | 9 Steel/Weapon `#333A48` | 10 Skin `#EAC7A7` | 11 Dark Visor `#12151C` |
| **1** | 4 Ninja Scarf `#D93845` | 5 Sentinel Armor `#E5AD24` | 6 Gunner Armor `#B83036` | 7 Boss Gold `#F2C94C` |
| **0 (bot)** | 0 Floor Slate `#252B36` | 1 Wall Concrete `#4A5568` | 2 Crate/Cover `#8C6239` | 3 Ninja Suit `#1A1F2E` |

### 10.2 Extra Unlit Materials
- `Mat_VisionCone_Yellow.mat` (transparent, alpha `0.30`) — Sentinel cones
- `Mat_VisionCone_Red.mat` (transparent, alpha `0.33`) — Gunner cones
- `Mat_TargetRing.mat` (transparent, red, alpha `0.90`)
- `Mat_LaserBeam.mat` (opaque bright red)
- `Mat_Projectile.mat` (opaque orange-red)
- `Mat_BlobShadow.mat` (transparent black, alpha `0.35`)

### 10.3 Blink Input Library
- Root: `Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/`
- Availability gate: `Prefabs_Humans/HumanMale_Character_FREE.prefab`
- Avatar model: `Meshes_Humans/HumanMale_Character.fbx`
- Armor texture: `Textures_Humans/LowPolyArmorTexture.png`
- Clips: `Assets/Blink/Art/Animations/Animations_Starter_Pack/`

| Role | Armor/Hair | Accessories | Controller (`Assets/_Game/Animations/`) |
|---|---|---|---|
| `Player` | Starter chest/pants/boots; PlateSet1 gloves; Hair7 | 2 katanas, mask, headband, scarf tail | `PlayerAnimator.controller` |
| `Sentinel` | PlateSet1 helmet/chest/gloves/pants/boots | Halberd | `SentinelAnimator.controller` |
| `Gunner` | Starter chest; PlateSet1 shoulders/gloves/pants/boots; Hair7, Beard6, Moustache4 | Crossbow rifle | `GunnerAnimator.controller` |
| `BossSentinel` / `BossGunner` | All 6 PlateSet1 pieces | Greatsword, crown, 2 horns | `BossAnimator.controller` (shared) |

### 10.4 Animator Parameters
- **`PlayerAnimator`:** `Speed` (Float), `IsHidden` (Bool), `Attack` (Trigger), `AttackIndex` (Int: `0`=Slash, `1`=Spin, `2`=Roll), `Hit` (Trigger), `Dead` (Bool), `Caught` (Bool), `Victory` (Bool).
- **`SentinelAnimator`:** `Speed` (Float), `IsSuspicious` (Bool), `Alert` (Trigger), `Hit` (Trigger), `Dead` (Trigger).
- **`GunnerAnimator`:** `Speed` (Float), `IsAttacking` (Bool), `Fire` (Trigger), `Hit` (Trigger), `Dead` (Trigger).
- **`BossAnimator`:** Shared controller for both boss archetypes (Patrol/Stance/Cast/Alert, Hit/Death).

---

## 11. Scenes & Level Design (MainMenu + Levels 01–10)

All built by `ShadowStrikeLevelBuilder`. Every level spawns the Player at `(0, 0, 2)` inside a walled corridor centered on X=0 extending along +Z, with a `Directional Light` (no shadows), `GameManager`+`AudioManager`, `GameHUD`, `EventSystem`, and `Main Camera` (`TopDownCameraFollow`).

| # | Scene | Title | Hint Text | Corridor (W×L) | Sentinels | Gunners | Boss Type | Static Lasers | Osc. Lasers | Hiding Spots |
|---:|---|---|---|---:|---:|---:|---|---:|---:|---:|
| 1 | `Level_01` | First Shadow | Sneak behind guards to auto-kill. | 10×24 | 1 | 0 | Sentinel | 0 | 0 | 0 |
| 2 | `Level_02` | Patrol Timing | Watch patrol routes and strike from behind. | 10×28 | 2 | 0 | Sentinel | 0 | 0 | 0 |
| 3 | `Level_03` | Laser Grid | Avoid red laser beams. | 10×30 | 1 | 0 | Sentinel | 2 | 0 | 0 |
| 4 | `Level_04` | Sweeping Beams | Time your dash between sweeping lasers. | 11×32 | 2 | 0 | Sentinel | 0 | 2 | 0 |
| 5 | `Level_05` | Under Fire | Gunners fire on sight. Flank behind cover. | 12×34 | 1 | 1 | Gunner | 0 | 0 | 0 |
| 6 | `Level_06` | Vanish | Step into green cover to hide from cones. | 12×34 | 1 | 1 | Gunner | 0 | 0 | 2 |
| 7 | `Level_07` | Crossfire | Dodge shots and flank the Gunners. | 13×36 | 1 | 2 | Gunner | 0 | 0 | 1 |
| 8 | `Level_08` | Laser Gauntlet | Use hiding spots between sweeps. | 13×38 | 2 | 1 | Gunner | 1 | 1 | 1 |
| 9 | `Level_09` | Inner Sanctum | Clear the courtyard to reach the Boss. | 14×40 | 2 | 2 | Gunner | 0 | 1 | 1 |
| 10 | `Level_10` | Shogun Keep | Eliminate the Boss to complete the slice! | 14×42 | 2 | 2 | Gunner | 0 | 1 | 2 |

*(Total guards per level = Sentinels + Gunners + 1 Boss.)*

---

## 12. Editor Build Pipeline (`Shadow Strike` Menu)

| Menu Item | Action |
|---|---|
| `Build Everything (Full Setup)` | Runs **1 → 2 → 3 → 4** in sequence. *(Does not invoke item 5 directly.)* |
| `1. Configure Tags, Layers & Android Settings` | Tags, layers, collision matrix, Android Portrait IL2CPP/ARM64, disables URP shadows, enables SRP Batcher. |
| `2. Create Data, Materials & Prefabs` | Palette, materials, fallback meshes, ScriptableObjects, `LevelRegistry`, all prefabs (attaches Blink models automatically if available). |
| `3. Build MainMenu & Levels 01-10` | Creates/updates `LevelRegistry`, generates `MainMenu` + `Level_01..10`, updates `EditorBuildSettings`. |
| `4. Validate Project Setup` | Checks required tags & layers only (see gotcha below). |
| `5. Rebuild Animated Characters & Controllers` | If Blink prefab exists, invokes `BuildAllAssetsAndPrefabs()`. Run item **3** afterward if scenes need updating. |

Note: `ShadowStrikeAnimationBuilder` has `[InitializeOnLoad]` and automatically builds animated characters once if `PlayerAnimator.controller` is missing and Blink is present.

---

## 13. Known Gotchas & Doc-vs-Code Discrepancies

1. **Doc vs Code Drift — `turnSmoothTime`:** `README.md` and `docs/player.md` state `0.1 s`, but `PlayerController.cs` actually defaults to **`0.06f`**.
2. **`ValidateSetup()` misleading log:** Logs *"All tags, layers, and build scenes passed validation."* — but it only checks tags and layers, **never** `EditorBuildSettings.scenes`.
3. **`Obstacle` layer is mandatory for cover/walls:** Both `VisionSensor` linecasts, `VisionConeVisual` raycasts, and `Projectile` impact stopping check `obstacleLayerMask` (`Layer 6: Obstacle`). Anything on another layer will be seen and shot right through.
4. **Staggered vision checks:** Guards do not check LOS every physics tick (default every `5` `FixedUpdate` ticks, staggered by guard index). Do not assume frame-exact detection on the instant a player enters a cone.
5. **Single occupant per `HidingSpot`:** Player hiding works correctly with overlapping hiding spots (via overlap counter), but each individual `HidingSpot` tracks only one `_occupant` reference.
6. **No real-time shadows:** Shadows are intentionally disabled everywhere for the mobile 30 FPS budget. Prefabs use `BlobShadow` quads instead.
7. **Editor Unity Remote fix:** `UnityRemoteEventSystemFix` swaps `InputSystemUIInputModule` → `StandaloneInputModule` in Editor Play mode only. Do not be surprised if EventSystem components look different during Play mode vs Edit mode.
8. **Shared `BossSettings.asset`:** Both `Guard_Boss_Sentinel` and `Guard_Boss` (Gunner boss) share `BossSettings.asset`. Changing it tunes both boss variants.

---

## 14. Quick Agent Playbook

- **Adding/tweaking a guard stat:** Edit `GuardSettings.cs` and/or `CreateOrUpdateGuardSettings` in `ShadowStrikeAssetBuilder.cs`, then run Menu item `2`.
- **Adding/tweaking a level layout or hint:** Edit `PopulateLevelLayout` in `ShadowStrikeLevelBuilder.cs` and/or `CreateOrUpdateLevelRegistry` in `ShadowStrikeAssetBuilder.cs`, then run Menu item `3`.
- **Adding a new `IResettable` entity:** Implement `ShadowStrike.Core.IResettable`, call `GameManager.Instance?.RegisterResettable(this)` in `Start()` (for dynamically spawned objects), and ensure `ResetState()` restores position/timers/visuals without reloading the scene.
- **Adding audio:** Drop clips into `Assets/_Game/Audio/` and wire them to `AudioManager` in `ShadowStrikeLevelBuilder.BuildLevelScene()` (currently only `sfxSource` is created and wired).
- **Adding a new HUD element:** Add serialized field & event subscription in `HUDController.cs`, update `BuildGameHUDPrefab()` in `ShadowStrikeAssetBuilder.cs`, then run Menu items `2` and `3`.

