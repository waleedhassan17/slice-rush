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
| `Assets/_Project/Editor` | Setup scripts, the fruit factory and the bomb builder |
| `Assets/_Project/Art/Fruits` | The fruit meshes, halves, pictures and materials. `Source` is where models go to be imported |
| `Assets/_Project/Tests` | EditMode and PlayMode tests |

Project rules are in `CLAUDE.md`, progress in `PROGRESS.md`, and the reasons behind choices in
`DECISIONS.md`. `PLAYTEST.md` lists what to try by hand, and `ORIGINALITY.md` how we stay original.

## Troubleshooting

**Package downloads fail with `ETIMEDOUT`.** On a slow connection, Unity's package manager gives up
on a server after a quarter of a second. Raise the limit for that session, then try again:

```bash
export NODE_OPTIONS="--network-family-autoselection-attempt-timeout=10000"
```
