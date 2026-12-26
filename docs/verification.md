# Checking changes without disturbing the open editor

Unity is under `C:\Program Files\Unity\Hub\Editor\6000.6.6f1` or `D:\GameDev\Unity\Editor\6000.6.6f1`, depending on the machine. The owner usually has the project open, so **never run a batch build or test on the real folder**.

## Scratch copy

1. Copy `Assets`, `Packages` and `ProjectSettings` to a temporary folder.
2. In the copy, change `productName` in `ProjectSettings.asset`, so tests cannot touch real save data (`PlayerPrefs`).
3. Point `TEMP`/`TMP` at the temporary folder.
4. Build: `-batchmode -nographics -quit -projectPath <copy> -executeMethod ShadowStrike.Editor.ShadowStrikeProjectSetup.BuildEverything -logFile <log>`. The first run imports the library and takes several minutes.
5. Play tests: put a `MonoBehaviour` in `<copy>/Assets/Smoke/`, spawn it with `[RuntimeInitializeOnLoadMethod]` when an environment variable is set, and run without `-quit` and without `-nographics` (needed for screenshots); finish with `EditorApplication.Exit(0)`.

With the editor open there may not be memory for a second Unity. To only compile-check, feed Unity's own `Library/Bee/artifacts/*/Assembly-CSharp*.rsp`, with the current list of sources, to the C# compiler in the .NET SDK.

## Copying results back

- Script-only changes need no copy: the owner's editor just recompiles.
- If a builder changed, copy `Scenes`, `Prefabs`, `Art`, `Data`, `Animations` and `Audio` together (plus `TagManager.asset` and `EditorBuildSettings.asset` if changed). Copying prefabs without the scenes can break per-scene overrides.
- If only the animator builder changed, build just the controllers (`EnsureAllControllersAndMaterials`, then `SaveAssets`) and copy the four `.controller` files. Their IDs do not change.
- Scripts are referenced by the ID in their `.meta` file. For a new script, use the same `.meta` in both places (the open editor may already have made one).

## Test pitfalls that have caused false results

- A teleport "in front of" a guard often lands behind a wall. Check the line first.
- A searching or hunting guard can legitimately see the player where the test parked them.
- Static events are cleared when play starts: subscribe after that.
- Use `Time.captureFramerate = 30` for repeatable timing. To run faster, also set `Application.targetFrameRate = -1` in the test's `Update` (GameManager caps it again on every scene load).
- A kill slows the game for 0.06-0.14 s of real time, which fills many frames when uncapped. Measure in game seconds, never in frames.
- Endless guards more than 22 m from the player are switched off. Keep a hidden player near (`EnterHidingSpot`).
- Endless asks for a weapon at the start of **every** run, restarts included, and for cards after levels. The clock stands still until a button `Card_n` is pressed, and taps in the first third of a second are ignored.
- Disabling a system (`EndlessProgressionController`, say) also stops it answering a restart. Enable it first.
- `EndlessWorldStreamer.Seed` makes a run repeatable. A teleported player still strikes guards it lands behind.
- Exact half turns can go either way through rounding: compare patrols only where the turn is made definite.
- Test the owner's way of working too: Build Everything, then Play, in one editor session, twice. Hold references to the character prefabs during the build, as an open editor does. A windowless run lets go of them, reads them afresh and hides broken links.
- An object that is switched on is not always seen. Draw the frame with and without its renderer and count the pixels that differ.
- Before blaming a change for a failure, run the same test on the last commit in a second copy.
- To walk a test player through walls, ignore layer collisions between `Player` and `Obstacle`/`Guard`/`Glass`.
- The card screen stops the clock. A test that waits on game time there hangs for ever: wait for frames.
- An object saved switched off in a room prefab never wakes, and restarting a run then fails on it. Save it on and hide it at run time.
- To fake the joystick, set `VirtualJoystick._isDragging` and `_pointerInput` by reflection.
- An `ArgumentOutOfRangeException` from `UnityEditor.Search.SearchDatabase` is editor noise.

## Faster checks outside Unity

- Shaders: copy the `HLSLPROGRAM` block out, define stand-ins for the URP calls (and `half` as `float`) and compile with the Windows SDK's `fxc`.
- Compile: build a temporary `.csproj` that references the DLLs listed in `Assembly-CSharp*.csproj` and includes `Assets/_Game/Scripts/**/*.cs`.
- **Endless rooms:** `Tools/RoomCheck` (needs only the .NET SDK) checks every plan, fills each room many times with the game's own code, searches for an unseen way through each filling and deals 1,000 runs. From that folder: `dotnet run -c Release`, or `dotnet run -c Release -- draw rooms.html` for a page showing every room. Run it after editing `EndlessRooms.cs`, `RoomFiller.cs` or `RoomDeck.cs`.
- Its guards must move exactly as the game's do. If patrol, look-round or turret timing changes in `GuardBase` or `TurretHazard`, change `RouteSearch.cs` too. Replaying its routes inside the game (111 of 116 clean, the rest caught by hundredths of a second) is how the two were matched.
- **Campaign plans:** `LevelPlan.cs`, `LevelPlans.cs` and `LevelValidator.cs` use no `UnityEngine` either. `RoomCheck` does not know keys and locked doors, so it cannot search the campaign yet.

The in-game test scripts lived in temporary session folders and are not in the repository.

Before copying generated folders back, mirror the real ones into the scratch copy (or check `git status`), so that a rebuild does not overwrite changes someone else has made.

## Performance

One test run takes about 1.7 GB of memory. Check what is free before running two at once.

Measure endless mode over several hundred metres, logging frame time, active rooms and guard count. A healthy run holds 5 rooms, up to about 13 living guards and 31 to 34 guards made in all, with a steady frame time.
