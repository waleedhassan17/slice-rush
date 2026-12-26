# Slice Rush

An original fruit-slicing arcade game for Android, made with Unity 6.7 LTS and URP.
"Slice Rush" is a code name.

## Getting started

1. Install Unity **6000.7.0f1** with Android Build Support, the SDK and NDK tools, and OpenJDK.
2. Install [Git LFS](https://git-lfs.com), then clone the repository.
3. Create `.claude/unity-path.txt` with one line: the full path of your Unity executable. The file
   is not committed, because it differs on every computer.
   - Linux: `/home/you/UnityDev/Editor/6000.7.0f1/Editor/Unity`
   - Windows: `C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe`
4. Open the project, open `Assets/_Project/Scenes/Boot.unity` and press Play. Always start from
   Boot, because that is where the services are registered.

## Command line

Close the Unity Editor first. Every script prints PASS or FAIL and exits non-zero on failure.

| Task | Linux / macOS | Windows |
|---|---|---|
| Compile | `tools/compile.sh` | `tools/compile.ps1` |
| EditMode tests | `tools/test-edit.sh` | `tools/test-edit.ps1` |
| PlayMode tests | `tools/test-play.sh` | `tools/test-play.ps1` |
| Run a day's setup | `tools/setup-day.sh 2` | `tools/setup-day.ps1 2` |
| Build the Android APK | `tools/build-android.sh` | `tools/build-android.ps1` |

Logs and test results go to `Logs/`. To run only some tests, set `TEST_FILTER` to a test name or class, for example
`TEST_FILTER=SliceRush.Tests.PlayMode.SlicingTests tools/test-play.sh`.

## Setup menu

**Slice Rush > Setup > Day 1** applies the project settings, adds the TextMeshPro essentials, and
creates the Boot and Game scenes.

**Slice Rush > Setup > Day 2** creates the blade's settings, material and prefab, and places the Blade in
the Game scene.

**Slice Rush > Setup > Day 3** creates the launch settings, the pool config, the placeholder Fruit and its
materials, and places the GameplaySystems object (pool registry, gameplay clock, temporary spawner and the launch
debug view) in the Game scene.

**Slice Rush > Setup > Day 4** creates the slice settings, the juice (picture, shader, material and prefab), the
placeholder fruit's two halves and cut-face material, and the FruitHalf prefab, and puts the SliceDetector and the
JuiceSystem in the Game scene.

**Slice Rush > Setup > Day 5** makes the fruit data driven. It creates the four stain pictures and the Splatter
prefab, then the eight fruit (a mesh, two halves, a skin and a flesh picture and material, and a `FruitData` each),
the fruit catalog, and the one generic Fruit prefab, and puts the catalog and the SplatterSystem in the Game scene. To
use your own models, put them in `Assets/_Project/Art/Fruits/Source` first (see the README there).

**Slice Rush > Setup > Day 6** adds Survival's rules: the `SurvivalRules` asset (Freshness numbers, bomb rules, blast and
game-over timings), the seed-pod bomb (mesh, skin, core picture, data, prefab and its fuse sparks), the miss puddle and the
shockwave ring and explosion pictures and prefabs, the pool entries, and, in the Game scene, a Survival object (run
controller, Freshness meter, blast, puddles, blade stun, bomb lane), the camera shake, the HUD meter and the sepia overlay.
It also turns off the spawner's own start: the run controller starts the run.

**Slice Rush > Setup > Day 7** makes the first playable. It draws the leaf, badge and panel pictures, builds the
`MainMenu`, `Hud`, `GameOver` and `DebugOverlay` prefabs (`Assets/_Project/Prefabs/UI`) and puts them in the Game scene under
the HUD canvas with a `UIRouter`, adds the score (`ScorePresenter`) and the event system the buttons need, replaces Day 6's plain
Freshness bar with the leaf, and applies the mobile settings: the cheap URP asset, ASTC textures, IL2CPP release, GPU instancing on
the fruit and bomb materials and a static-batched background.

**Slice Rush > Setup > Day 8** makes scoring depth. It creates `ScoringConfig.asset` (chains, Clean Cuts, the streak), five popup styles
(`ScriptableObjects/Popups`), the Clean Cut glint picture, the `Popup` and `CleanCutShine` prefabs and their pools, and in the Game scene a `Scoring` object with
the popup and glint systems, and wires the score to the clock and the blade. It also runs the Day 7 interface step, because the streak gauge, the pause screen
(`Pause.prefab`) and the score breakdown on the game over card are part of the interface and a later Day 7 run must not undo them.

**Slice Rush > Tools > Capture Bomb Screenshot** writes `Logs/bomb-colour.png` and `Logs/bomb-greyscale.png`. It needs a
graphics device, so in batch mode leave out `-nographics`.

**Slice Rush > Tools > Halve Selected Mesh** cuts the selected mesh across its middle and saves the two halves next to it.

Run them in order. They are safe to run again: they update what they made and keep anything you added.

## Where things are

| Folder | Contents |
|---|---|
| `Assets/_Project/Scripts/Core` | State machine, event bus, service locator, object pool, logging, boot |
| `Assets/_Project/Scripts/Services` | Saving, audio and haptics |
| `Assets/_Project/Scripts/Data` | ScriptableObject types (settings, `FruitData`, `FruitCatalog`) and save data |
| `Assets/_Project/Scripts/Gameplay` | Camera bounds, the blade, launching (solver, fruit, spawner), slicing (detector, halves, juice, stains), the pool registry and the gameplay clock |
| `Assets/_Project/Scripts/Gameplay/Survival` | Freshness (rules, presenter, events) and the miss puddle |
| `Assets/_Project/Scripts/Gameplay/Bomb` | The bomb, its events, spawn rules and lane |
| `Assets/_Project/Scripts/Gameplay/Run` | The run controller, the blast sequence and its effects (shake, ring, explosions, sepia) |
| `Assets/_Project/Scripts/Gameplay/Scoring` | The score system (a pipeline of score rules), its presenter and the best-score store |
| `Assets/_Project/Scripts/UI` | The router, the panels (menu, HUD, game over), the Freshness leaf, the debug overlay and their pure logic |
| `Assets/_Project/Editor` | Setup scripts, the fruit factory, the bomb and UI builders, and the Android build script |
| `Assets/_Project/Art/Fruits` | The fruit meshes, halves, pictures and materials. `Source` is where models go to be imported |
| `Assets/_Project/Tests` | EditMode and PlayMode tests |

Project rules are in `CLAUDE.md`, progress in `PROGRESS.md`, and the reasons behind choices in
`DECISIONS.md`. `PLAYTEST.md` lists what to try by hand, and `ORIGINALITY.md` how we stay original.

## Building an APK

`tools/build-android.sh` (or `.ps1`) builds `Builds/Android/SliceRush-<version>-<code>.apk` in batch mode. The Editor must be
closed, and the first build takes a long time (it imports for Android and compiles with IL2CPP). The version code is the number of
git tags, so every tagged day makes a higher one. The folder `Builds/` is not in version control.

| Command | What it makes |
|---|---|
| `tools/build-android.sh` | A release build, signed with your keystore (see below) |
| `tools/build-android.sh --development` | A development build. With no keystore variables it is signed with Unity's debug key |
| `tools/build-android.sh --output DIR` | The same, into `DIR` |

To put it on a phone: turn on USB debugging, connect it and run `adb install -r Builds/Android/SliceRush-*.apk`.

### Creating a keystore

A release build is signed with a key only you have. Make one once, keep the file and its passwords somewhere safe (if you lose
it you can never update the app under the same listing) and **never commit it**: `*.keystore` and `*.jks` are in `.gitignore`.

```bash
keytool -genkeypair -v -keystore ~/keys/slicerush.keystore -alias slicerush \
  -keyalg RSA -keysize 2048 -validity 10000
```

`keytool` comes with the JDK in the Unity install (`.../Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin`) or with any
Java. It asks for the passwords and some details about you. Then give the build the key through environment variables, which
are read only while it runs and are never written to a file or a log:

```bash
export SLICERUSH_KEYSTORE_PATH=~/keys/slicerush.keystore
export SLICERUSH_KEYSTORE_PASS='the keystore password'
export SLICERUSH_KEY_ALIAS=slicerush
export SLICERUSH_KEY_PASS='the key password'
tools/build-android.sh
```

On Windows, set them with `$env:SLICERUSH_KEYSTORE_PATH = 'C:\keys\slicerush.keystore'` and so on, then run
`tools/build-android.ps1`. A release build with any of the four missing stops at once and names the ones that are missing.
After a build, check the signature with `apksigner verify --print-certs Builds/Android/*.apk` (in the Android SDK's `build-tools`).

## Playing and testing on a phone

In the game, **tap the screen with three fingers at once** to show or hide the frame-rate readout (average frames a second, the
slowest frame and the 1% low). On a keyboard, F3 does the same. It is off by default and costs nothing while hidden.

## Troubleshooting

**Package downloads fail with `ETIMEDOUT`.** On a slow connection, Unity's package manager gives up
on a server after a quarter of a second. Raise the limit for that session, then try again:

```bash
export NODE_OPTIONS="--network-family-autoselection-attempt-timeout=10000"
```
