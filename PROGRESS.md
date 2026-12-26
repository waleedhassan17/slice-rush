# Progress

## Day 1: foundation, tooling and architecture (2026-12-13)

### Done
- Repository with Git LFS, `.editorconfig`, and compile, test and setup scripts for Bash and PowerShell.
- Packages: Input System 6.7.0, Test Framework 1.9.0, PrimeTween 1.5.3. Only the new input system is
  active. TextMeshPro essentials are in the project.
- Four assemblies. Any warning in our code fails the compile.
- Project settings for Android: IL2CPP, ARM64, API 26 or newer, landscape only, one mobile quality level.
- Core: GameManager with its state table, EventBus, ServiceLocator, JSON saving, Bootstrapper, GameLog.
- CameraBounds with safe-area support.
- Boot and Game scenes, built by **Slice Rush > Setup > Day 1**.
- Tests: 77 EditMode and 3 PlayMode, all passing.

### Known bugs
- None known.

### Not checked yet
- No Android build has been made and nothing has run on a phone. The scripts do compile for Android,
  in release and development. Make the first build early.
- The PowerShell scripts work in PowerShell 7 on Linux, but have not been run on Windows.

### Blocked
- Nothing.

### Next
- Audio and haptics are silent stand-ins until their own days.

## Day 2: input and blade (2026-12-13)

### Done
- BladeInput follows the first finger, ignores touches that start on UI, and ends the swipe if the
  finger is lost. It reads touch on a phone or in the Device Simulator, and the mouse elsewhere.
- Every touch sample between two frames is used, not just the latest position.
- Blade: 32-point history, smoothed speed, cutting with separate start and stop speeds, a new SwipeId
  per touch, and the BladeStarted, BladeSegments and BladeEnded events.
- Trail: one mesh that tapers, fades and curves through the samples. It never joins two touches.
- BladeSettings asset, the trail shader and its material.
- BladeDebugDraw: sample points, cut segments and a samples-per-frame counter. Off by default.
- The Blade prefab, placed in the Game scene by **Slice Rush > Setup > Day 2**.
- Tests: 118 EditMode and 27 PlayMode, all passing. They show identical cuts at 30, 60 and 120 fps,
  and no memory allocations over 300 frames of swiping.

### Known bugs
- None known.

### Not checked yet
- **Nothing has run on a phone.** How the blade feels, its lag, and how many samples per frame a real
  touchscreen delivers are all unknown. The scripts and the trail shader do compile for Android.
- The debug view's on-screen text and Gizmos have not been looked at. The automated test only shows
  that switching them on causes no errors.

### Blocked
- Nothing.

### Next
- Make a first Android build and try the blade on a real phone before building on top of it.
- Day 3 work order.

## Day 3: fruit launching and pooling (2026-12-17)

### Done
- **ObjectPool and IPoolable:** prewarm, Get and Release that allocate nothing, growth with one warning, a hard
  maximum, and a clear error for a double release or an object from another pool. The active list can be read
  without allocating.
- **PoolConfig and PoolRegistry:** one asset lists each pooled prefab with its prewarm count and maximum. The
  registry makes a pool the first time it is asked, and parents the objects under the Pools root. It registers
  itself in the ServiceLocator. `ServiceLocator.Unregister` was added for this.
- **LaunchSolver:** pure maths. Given a start X, the screen edges and the settings, it picks a launch whose peak
  falls in the allowed fraction of the screen height and whose whole arc stays inside the sides, with the fruit's
  radius to spare. The same seed gives the same launches.
- **Launchable and Fruit:** their own physics, no Rigidbody. The step is exact, so the path is the same at any frame
  rate or time scale. Fruit has the states Waiting, Flying, Sliced and Missed, and when it falls back off the bottom
  it publishes `FruitMissed` and returns to its pool.
- **GameplayClock:** a gameplay time scale on top of Unity's, from 0 to 10.
- **TemporarySpawner behind ISpawner:** one fruit every 0.8 s, now and then two or three. Random spin and size.
  `FruitLaunched` is the hook for a launch sound.
- **LaunchDebugDraw:** the predicted arc of every fruit, the area and the peak band, and a counter. Off by default.
- **Setup:** **Slice Rush > Setup > Day 3** creates the settings, the config, the materials and the Fruit prefab,
  and places GameplaySystems in the Game scene. A second run changes nothing.
- Tests: 182 EditMode and 44 PlayMode, all passing. Among them: 10,000 random launches at 16:9 and at 20:9, 60
  simulated seconds at 4x speed, no memory allocations over 600 frames of spawning and missing, and a gameplay scale
  of 0.5 that halves the travel while the UI's time stays the same. I checked that the launch test and the allocation
  test do fail when the code is made wrong on purpose.

### Known bugs
- None known.

### Not checked yet
- **Nothing has run on a phone.** Whether the arcs feel readable and fair, whether 0.8 s between fruit is right, and
  whether gravity 14 and the 55 to 85 percent peak range look good are all unknown. They are starting values.
- **The debug view has not been looked at.** Gizmos are not drawn in batch mode, so only "switching it on causes no
  errors" is tested, not what it looks like.
- Fruit launch from the start of the Game scene, whatever the game state. There is no menu to start it yet.
- If the screen's safe area changes while fruit are in the air, fruit already launched keep their arcs.

### Blocked
- Nothing.

### Next
- Slicing (Day 4) will test the blade's segments against `Fruit.Position` and `Radius`, call `MarkSliced`, and return
  the fruit with `ReturnToPool`.
- Day 9 replaces TemporarySpawner. Whatever replaces it should implement ISpawner and use LaunchSolver.


## Day 4: slicing (2026-12-17)

### Done
- **SliceDetector:** tests every blade segment against every fruit in play as a segment against a circle, with no
  physics engine. The fruit's position is worked out for the moment of each segment from where it was at the start
  and at the end of the frame, so a fast fruit and a fast blade can't pass through each other. The maths is in
  `SegmentCircle`, in double precision, so a segment a million units long is still exact.
- **When a fruit counts as cut:** the blade goes in and comes out, or the swipe ends inside after having gone in,
  or the swipe began on the fruit and leaves. A tap makes no segments, so it can never cut. A touching graze is a
  miss. A fruit can only be cut once, and halves can't be cut at all.
- **SliceResult:** entry, exit, direction, swipe number and time, plus the cut's normal and angle.
- **Fruit.Slice:** hides the whole fruit, takes two halves from a pool, turns the cut to follow the swipe, pushes
  the halves apart at a right angle to it with opposite spin, keeps the fruit's velocity and gravity, and publishes
  `FruitSliced`. The halves fall off the bottom and go back to their pool.
- **MeshHalver (Editor):** cuts any closed mesh by a plane into two halves, each with a flat cut face as its own last
  submesh (so it can take the flesh material). Handles several outlines (a ring cut gives two) and concave outlines
  (ear clipping). **Slice Rush > Tools > Halve Selected Mesh** saves `Name_Left` and `Name_Right` next to the mesh.
- **Juice:** a pooled `JuiceBurst` (a round puff, a spray along the swipe and a few droplets that fall) in the
  fruit's colour, with a small unlit `Slice Rush/Juice` shader. It gives itself back when its particles are gone.
- **Hit-stop:** `GameplayClock.RequestHitStop`. Off by default, 30 ms when switched on in `SliceSettings`.
- **Setup:** **Slice Rush > Setup > Day 4** makes the settings, the juice picture, shader, material and prefab, the cut-face
  material, the two halves of the placeholder fruit (from the built-in sphere), the FruitHalf prefab, their pool
  entries, and puts the SliceDetector and JuiceSystem in the Game scene. I ran it twice and compared 23 asset files
  (scenes, prefabs, assets, materials, pictures, shader): identical.
- **Half orientation, logged by the tests:** at swipes of 0, 45, 90 and 135 degrees, forwards and backwards, the
  cut line lies along the swipe and both cut faces turn toward the camera (their normals have z = -0.82 and point at the
  cut). For example, at 0 degrees the left half has Euler (55, 0, 0) and the right half (305, 0, 0); at 45 degrees the
  left half has (35.4, 45.3, 60.2).
- Tests: 235 EditMode and 74 PlayMode, all passing (53 EditMode and 30 PlayMode are new). Among them: a 5,000-case
  comparison of the swept test against a fine brute-force one, a fruit moving 2 units a frame against a blade moving 5
  in the other direction, 500 slices in a row (at most 12 of 96 halves and 6 of 24 bursts at once, no pool ever grew, all
  back to zero), and no memory allocations over 34 cuts.
- **Checked on purpose:** I broke the code three ways (the swept test ignoring the fruit's motion, a half saying it
  can be cut, a garbage allocation inside `Slice`). Each was caught by the tests meant to catch it, and I restored it.
- `tools/*.sh test-*` now take `TEST_FILTER` (a test name or class) to run just some tests.

### Known bugs
- ~~A pooled burst makes one small allocation the first time it really plays.~~ **Fixed on Day 5.** The cause was not the
  particle systems: it was the first use of `transform` on each pooled object, which makes a small object for the engine
  to hand back. `JuiceBurst` now asks for it once in `Awake`, and the allocation test no longer needs to play every burst
  first.
- **A half only goes back to its pool by falling off the bottom,** so it relies on gravity being above zero, as every
  real launch is. A half cut from a fruit held still with no gravity (only tests do that) never leaves.

### Not checked yet
- **The app going to the background has not been tried on a phone.** The test sends Unity's `OnApplicationPause` message by hand. Unity sends it on Android when the app is put away, but I have not seen that happen.
- **I have not seen any of it.** Batch mode draws nothing, so how the halves, the flesh faces, the juice and the tilt
  look is untested by eye. The tests prove where things are and how they are turned. `PLAYTEST.md` says what to look at.
- **The Juice shader has only been compiled for the Editor's platform,** not for Android.
- **Nothing has run on a phone.** Every feel number (separation speed 1.8, tilt 55 degrees, spin 60 to 240, juice counts
  14 / 10 / 8, hit-stop 30 ms) is a starting value.
- **The halves are cut ahead of time,** so on a fruit with a stem the stem will jump at the moment of the cut. The
  placeholder is a sphere with no stem, so this shows only from Day 5.
- A swipe can't cut a fruit while the clock is frozen at scale 0 (the fruit don't move, but the blade does). I have not
  tested that case.

### Blocked
- Nothing.

### Next
- Day 5 turns the fruit into data (`FruitData`, a catalog, eight fruit with their own halves, flesh and juice colours)
  and adds the splatters. It replaces the placeholder fields on `Fruit` and the pre-cut sphere halves.
- Scoring and the combo rules (a later day) can listen to `FruitSliced`, which already carries the fruit, the swipe
  number, the position and the juice colour.

## Day 5: data-driven fruit variety (2026-12-17)

### Done
- **FruitData** (a ScriptableObject): id, name, behaviour (Normal, Bomb, PowerUp, MultiHit, Golden), whole mesh, left and
  right half meshes, skin and flesh materials, juice colour and amount, stain sprite, base points, radius, scale range,
  spawn weight, launch speed multiplier, spin range and slice sound key. `juiceAmount` is my addition to the work order.
- **FruitCatalog:** the list of fruit, with `Validate` (an empty catalog, an empty entry, a duplicate id, a missing mesh
  or material, a weight that isn't above zero, bad radius or ranges). `OnValidate` logs a warning, and the inspector
  has a **Validate** button that lists every problem, or shows each fruit's chance of being launched. The spawner
  validates it too and stops with one error that lists the problems, instead of launching broken fruit.
- **WeightedRandom<T>:** pure C#, seeded by the caller's `System.Random`, one number per pick, no garbage. A weight of zero
  is never picked.
- **One Fruit prefab and one FruitHalf prefab.** `Fruit.Configure(FruitData)` sets the mesh, material and size when it is
  launched, and `Slice` gives the halves their meshes and the skin and flesh materials from the same data. The Day 3
  green marker block and its material are gone.
- **The spawner** picks a kind by weight, uses that kind's own scale and spin ranges, and its `launchSpeedMultiplier` m
  (speed times m, gravity times m squared: the same arc, only quicker). With no catalog it still launches the prefab
  as it is.
- **FruitFactory (Editor):** with no models it makes eight fruit from code: apple, orange, lemon, lime, watermelon,
  kiwi, plum and peach. Each has a mesh with its own shape and a small stem on most, a
  skin picture, a flesh picture (seeds, rind, segments, pits) and material, both halves with the flesh as the last
  submesh, and a FruitData. Common fruit weigh 1.0 and the watermelon 0.5. With models in `Art/Fruits/Source` it
  imports them instead (import settings, scaled to the standard size and centred, halved, flesh made, data made).
  Nothing that exists is overwritten, so a fruit changed by hand is kept.
- **Splatters:** `SplatterSystem` leaves a stain on the background where a fruit is cut. It sits right behind the cut
  as seen from the camera, is turned along the swipe, is a random size, is tinted with the juice colour, fades over
  3 seconds and goes back to its pool. The cap is 24 and the oldest goes first. Four stain pictures are made by code.
  All numbers are in `SliceSettings`.
- **Setup:** **Slice Rush > Setup > Day 5** runs all of that, checks the catalog and fails if it isn't valid. I ran it
  on a clean slate and again: the 477 asset files (scenes, prefabs, assets, materials, pictures, meshes, metas) were
  identical.
- Tests: **286 EditMode and 98 PlayMode, all passing** (51 EditMode and 24 PlayMode are new). In short: 100,000 draws
  within 1.5 points of the weights; a zero weight is never drawn; the same seed gives the same sequence; the catalog
  finds a missing mesh, a duplicate id and a zero weight; each of the eight fruit has closed whole and half meshes, the
  halves fit the whole, and the flesh face lies on the cut and faces away from its half; one Fruit prefab and one
  FruitHalf prefab; a model (made by the test as an OBJ file) is imported, scaled and halved; running the factory twice
  changes nothing; each fruit is launched and cut once in the real scene with the right meshes, skin and flesh
  materials, juice colour and stain; thirty real cuts in a row stay at the cap of 24; stains fade and go back to their
  pool; and the spawner's choices follow the weights and repeat with a seed.
- **Found by the tests and fixed:** the stems were not closed (their two end caps ran the wrong way round the ring, 16
  open edges on the apple). The Day 3 peak test assumed one gravity for every fruit. A splatter and a burst each made
  an allocation the first time one was used (see Day 4's note above).
- **Checked on purpose:** I broke the code six ways: `>=` in the weighted pick, no duplicate-id check, weights ignored
  by the picker, no stain cap, `Configure` not setting the mesh, and gravity not squared. Each was caught by the tests
  meant to catch it, and I restored each one.

### Known bugs
- **The first splatter of a session allocates about 15,000 small objects once** (the first time the engine meets a sprite
  in this scene, seen in the Editor). It happens once, not each frame, and may be Editor only. Not checked on a phone.
- **The stem jumps when a fruit is cut.** The halves are cut ahead of time with the stem on the top half, while the whole
  fruit turns freely, so at the moment of the cut the stem can appear to move.
- **Stains fade on real time,** not the gameplay clock, so they keep fading while the game is paused or in hit-stop.

### Not checked yet
- **I have not seen any of it.** Batch mode draws nothing. How the eight fruit, their skins and flesh, and the stains
  look, and whether a lime can be told from a kiwi at a glance, is unchecked. `PLAYTEST.md` says what to look at.
- **Only my own OBJ sphere has been imported,** not a real model. A real model might have several materials, a different
  scale, or an open mesh (the halver needs a closed one and says so).
- **Nothing has run on a phone.** Fruit and stain counts at once, and the cost of 24 stains, are untested there.
- All the new feel numbers (stain size 0.8 to 1.4, start alpha 0.85, fade 3 s, the radii, the watermelon's speed 0.9,
  the lime's 1.05) are starting values.

### Blocked
- Nothing.

### Next
- Scoring and combos can use `FruitSliced`, which now carries the fruit's id, so each kind can score its own
  `basePoints`. `FruitBehaviour` is ready for bombs and power-ups, which will be new rows of data.
- A fruit's `sliceSoundKey` is set but not used until the audio day.

## Day 6: bombs and the Freshness meter (2026-12-18)

### Done
- **Freshness meter** instead of strikes (no X marks): 0 to 100, starts at 100. A missed fruit drains it by size (small 12,
  medium 18, large 25; the size comes from the fruit's radius, so no data changed), every fruit of a slice chain of 3 or more gives
  back 4 (the third pays 3 x 4 at once), a bomb takes 45, halves never count. `FreshnessSystem` is pure C#. `FreshnessChanged`
  and `FreshnessEmpty` go on the event bus, and `FreshnessEmpty` fires exactly once. The HUD shows a bar and a number. Below 25 the
  bar swells and shrinks, and the music is asked to darken through `IAudioService.MusicDarkness` (a hook: there is no music yet).
- **Miss feedback:** a squelch hook (`PlaySfx("sfx_squelch")`) and a bruise-coloured puddle that rises from the bottom edge where
  the fruit fell and fades over 1 s. At most 8. Pooled.
- **Bomb:** an original seed pod: a spiky body with pale tips, a yellow core that pulses and never turns with the pod, and a fuse with
  sparks. It is a `Launchable` with its own pool, made from a `FruitData` with behaviour Bomb. `BombArmed` / `BombDisarmed` are the
  ticking-loop hook. A bomb that falls away costs nothing.
- **BombBlast:** 0.25 s freeze, shockwave ring, camera shake, explosion particles, Freshness -45, and the blade **stunned for 0.6 s**
  (grey trail, cuts nothing). If the bomb empties Freshness, or Freshness runs out any other way, the game over plays instead:
  a 0.8 s fade to a sepia tint, then the run ends. Neither can be interrupted by input, and the tests swipe through both.
- **Spawn rules** from `SurvivalRules`: no bomb in the first 5 s, never two in one burst in the first 30 s, 8% a launch after that.
- **Game over / RunController:** `StartRun`, `ResetRun`, `EndRun(cause)`. `ResetRun` returns every pooled object, clears stains and
  puddles, resets Freshness, the clock, the stun, the shake, the ring and the sepia, and **never reloads the scene**. `RunEnded`
  carries a `RunResult` (mode, score placeholder 0, duration, fruit sliced, fruit missed, bombs hit, and the cause: Bomb,
  FreshnessEmpty or Quit). Spawning stops; flying objects freeze under the sepia (or finish their arc if `freezeOnGameOver` is off).
- **`GameplayClock.SlowMo(scale, duration, easeIn, easeOut)`:** the strongest request wins and durations never add (`SlowMoState`).
- **`ORIGINALITY.md`** is now the table of core designs, starting with the Freshness meter, the bomb stun and the bruise puddle, with
  the earlier days below. Every later day adds rows.
- **Setup:** **Slice Rush > Setup > Day 6**. Run twice, the 556 scene, prefab, asset, material, picture, meta, shader and text files
  were identical (one hash of all of them, before the first run, after it and after the second).
- **Greyscale check:** `Logs/bomb-colour.png` and `Logs/bomb-greyscale.png` (made by **Slice Rush > Tools > Capture Bomb Screenshot**,
  which renders the Game scene's own camera and light). The pod reads as a dark spiky star with a bright core in the middle. These
  are in `Logs/`, which git ignores, so they are not in the repository.
- Tests: **379 EditMode and 132 PlayMode, all passing** (93 EditMode and 34 PlayMode are new). Required ones: Freshness drain by size,
  refill only on chains of 3+, the 0 to 100 clamp, `FreshnessEmpty` exactly once and no events after; slow-motion stacking; a bomb at
  full Freshness stuns the blade and the run goes on; a bomb at 30 ends the run with cause Bomb; and **StartRun, 20 s of play, ResetRun,
  twenty times**, which finds no pooled object, stain, puddle, juice or explosion left, Freshness 100, clock scale 1, and no drift in
  the scene's object count or the pools' sizes. The others: input during the blast and the game over changes nothing (the freeze
  lasts 14 to 17 frames and the whole fatal sequence 62 to 66, whatever the swipes); the stun is 0.6 s; chain refills over real swipes (three in
  a swipe gives 12, three in three swipes gives nothing); the low meter's pulse and music; a puddle's rise and fade; the cap of 8;
  nothing counts outside a run; bombs never in the first 5 s and never in pairs before 30 s; the same seed gives the same
  launches; the Boot scene starts the run and the game manager follows it; closed bomb mesh and 3:1 greyscale contrast.
- **Found by the tests and fixed:** `Time.unscaledDeltaTime` is real time even under `Time.captureFramerate`, so every timed
  sequence ran on the wall clock in tests (new `FrameTime`). Pooled objects that are missed outside a run made puddles, which
  `LaunchingTests` caught (puddles now only appear while a run is going). The bomb's core was scaled twice.
- **Checked on purpose:** I broke the code six ways: the chain threshold 3 to 2, `Emptied` firing twice, slow-motion durations adding,
  the stun not blocking cuts, `ResetRun` not releasing the pools, and bombs allowed in the first 5 s. Each was caught by the tests
  meant to catch it (9 EditMode and 6 PlayMode failures), and I restored each one.

### Known bugs
- **TextMeshPro makes about two small allocations each time the Freshness number changes** (found with the allocation meter: it
  is the text, not the code around it; a char array instead of `SetText` didn't change it). It is once per miss, chain or bomb, never
  per frame, and may be Editor only. The allocation test hides the label. Not checked on a phone.
- **The bomb's pale spike tips are hard to see** in the screenshot: the pod is mostly a dark silhouette. It reads by shape and by
  its glow, but a lighter body or a rim light would help. Needs a look by eye.
- **The older scene tests need `QuietScene`.** The scene starts a run by itself, and a run ends when fruit are missed. A new test of
  the Game scene that lets fruit fall must call `QuietScene.Apply()` first.
- **`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`, `ProjectSettings/PackageManagerSettings.asset` and
  `ProjectSettings/UIToolkitProjectSettings.asset`** were changed by Unity itself, not by this work. They are **not** in the Day 6 commits.

### Not checked yet
- **I have not seen the game.** Batch mode draws nothing, so the ring, the shake, the explosion, the puddles, the HUD, the sepia and
  the grey trail have not been looked at in motion. Only the bomb has a screenshot (`Logs/`, not in git). `PLAYTEST.md` says what to look at.
- **The sepia is a tinted overlay,** not a true colour grade. A real one would be a URP volume.
- **There is no sound.** The squelch, the blast, the ticking and the darkening music are hooks only (`IAudioService`).
- **Nothing has run on a phone.** Every feel number (freeze 0.25 s, stun 0.6 s, shake 0.35 for 0.45 s, drains, the 4-point refill, the
  8% bomb chance, the puddle size) is a starting value, all in `SurvivalRules.asset`.
- **There is no Play button yet.** A run starts by itself (at once with no game manager, 0.75 s after the Menu with one) until the menus.
- **The score is a placeholder** (0 in `RunResult`) until scoring.

### Blocked
- Nothing.

### Next
- Scoring and combos can use `FruitSliced`, `BombHit` and `RunResult`. Rush and Calm modes can reuse `RunController`; `GameMode` already lists them.
- Real audio: `IAudioService.PlaySfx` and `MusicDarkness`, and the `BombArmed` / `BombDisarmed` events, are ready for it.
- Menus: a Play button should call `RunController.StartRun`, and `RunEnded` is the cue for the game-over screen.

## Day 7: playable vertical slice on Android, the end of Phase 1 (2026-12-19)

### Done
- **Score:** `ScoreSystem` (pure) runs each cut through a sorted list of `IScoreRule`s (`BasePointsRule` today; Day 8's combos, multipliers and
  Clean Cuts plug in), fires `ScoreChanged(old, new, reason)`, and keeps the **best score per mode** through `ISaveService`. `SaveData` is **version 2**
  and migrates from 1 without losing the volumes. `ScorePresenter` counts only while a run is going. `FruitSliced` carries the points and `RunResult`
  carries `Best`, `IsNewBest` and `Accuracy`.
- **UI** (uGUI + TextMeshPro, 1920 x 1080 match 0.5, safe area): a **main menu** (Play Survival and the best score), a **HUD** (score with a punch, best, a
  placeholder pause button and a **leaf-shaped Freshness meter** that leans and browns as it drains), and a **game over card** (PrimeTween scale and fade, the
  score counting up, a NEW BEST seal, fruit sliced, accuracy and time, **Retry** and **Menu**). `UIRouter` shows **exactly one panel per game state**, and the
  Android Back button (Escape) goes through it. Day 6's plain bar is gone and `FreshnessPresenter` only hands numbers to the leaf.
- **Run flow:** the temporary auto-start is deleted; **Play** starts a run, **Retry** starts a fresh one (score 0, Freshness 100, nothing left in play)
  and **Menu** returns (`RunController.ReturnToMenu`).
- **Android build:** `tools/build-android.sh` and `.ps1` run `BuildScript.BuildAndroid` in batch mode. Version code = number of git tags, signing from four environment
  variables (never in a file or a log, and a missing one is named), `-sliceDevelopment` and `-sliceOutput`. **It produced a signed APK**: `SliceRush-0.1.0-6.apk`, 30.6 MB
  (a development one is 44 MB), arm64-v8a, minimum API 26, package `com.wgames.slicerush`, version code 6 (there were 6 tags). `apksigner verify` passes; I signed it
  with a throwaway key made in a temporary folder outside the repo, which is not the release key. A development build with no keystore variables is signed with
  Unity's debug key, and a release build with none of them stops and names all four. The build leaves nothing in `ProjectSettings`. `README.md` has "Creating a keystore".
- **Mobile settings** (**Slice Rush > Setup > Day 7**): the URP asset has MSAA 2x, no HDR, no shadows, no depth or opaque texture and the SRP Batcher on (checked by a test);
  ASTC, IL2CPP release, medium stripping, optimised frame pacing; GPU instancing on 19 fruit and bomb materials; a static-batched background.
- **Frame counter:** a three-finger tap (or F3) shows frames a second, the slowest frame and the 1% low. Off by default and free while hidden.
- **Phase 1 review** with the refactors it asked for is in `DECISIONS.md`.
- **Setup:** run twice, the 516 asset, scene, prefab, material, picture, meta, shader and text files (and `ProjectSettings.asset`) were identical (one hash after each of
  Day 7, Day 7 again, Day 6 again and Day 7 once more). Re-running Day 6 does not bring the old bar back.
- Tests: **491 EditMode and 142 PlayMode, all passing** (112 EditMode and 10 PlayMode are new). Score points, rule order, ties, overflow and per-mode best saved
  through the real file service (and a v1 file migrating); panel map, back rules, count-up, safe area, digits, leaf lean, frame counter and three-finger tap; build version
  from tags, signing rules (names only, never values), build arguments; every UI prefab wired and only buttons blocking the blade; the scene wired; URP, instancing, batching
  and ASTC. **PlayMode:** the full loop (menu, Play, ten fruit sliced with real swipes, a fatal bomb, the game over card with the right score, NEW BEST and saved best,
  Retry gives score 0 and Freshness 100, a worse run is not a best, Menu shows the best); exactly one panel in every state; Back in every state; nothing counts outside a run;
  the punch swells and settles; the leaf leans and stands up again; the Boot scene ends in the menu with Play ready; and scoring allocates nothing.
- **Checked on purpose:** I broke the code five ways: score rules in the wrong order, a new best on a tie, the router showing the HUD under game over too, Retry not resetting
  the score, and a version code that isn't the tag count. Each was caught by the tests meant to catch it (9 EditMode failures from the first three, 2 PlayMode failures from the router and the Retry changes), and I restored each one.
- **Found by the tests and fixed:** a menu button in the middle of the screen ate swipes that started on it (so the Game-scene tests now hide the panels), PrimeTween allocated
  on a hidden target (so a hidden score isn't tweened), and a build leaves `'{inproject}: '` in the keystore name unless the settings are put back by their serialized field.

### Known bugs
- **TextMeshPro makes about two small allocations each time the score or the Freshness number changes.** Once per cut or miss, never per frame, but it is the one place
  the HUD breaks "zero allocations in play", and it has not been looked at on a phone. The allocation test hides the labels. A digit-sprite renderer would fix it.
- **The pause button does nothing** (it is a placeholder), so Back does nothing during play. There is no way to leave a run except to lose it.
- **A swipe that starts on the pause button is lost** (it blocks the blade, like every button).
- **The first APK has not been installed on a phone** (none was attached). It was only checked with `apksigner` and `aapt`.
- **Unity changes some files by itself** and they are **not in the Day 7 commits**: `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`,
  `ProjectSettings/PackageManagerSettings.asset`, `ProjectSettings/MultiplayerManager.asset`, the untracked `ProjectSettings/UIToolkitProjectSettings.asset` and
  `ProjectSettings/Packages/`, and, after an Android build, the shader-prefilter fields of `Assets/Settings/Mobile_RPAsset.asset`, a list of overrides in
  `Assets/Settings/DefaultVolumeProfile.asset` and `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`. `.utmp/` (an Android build's scratch folder) is now ignored.

### Not checked yet
- **I have not seen the game.** Batch mode draws nothing, so the menu, the HUD, the leaf, the game over card and the seal have not been looked at in motion. Colours, sizes and
  positions are starting values. `PLAYTEST.md` says what to look at.
- **Nothing has run on a phone.** 60 frames a second, the three-finger tap, the safe area on a notch, the Back button and the feel of every number are unchecked.
- **Signing is proven only with a throwaway key.** Make your release keystore (README) and build once to check it.
- **GPU instancing probably does nothing** under the SRP Batcher. It is on, and recorded as unproven.
- **A first Android build takes minutes** (the release build took 8 minutes, a later development one 6).

### Blocked
- Nothing.

### Next
- **Play it on a phone** and write down which numbers are wrong (`PLAYTEST.md`, Day 7).
- Day 8: combos, multipliers and Clean Cuts are new `IScoreRule`s with a higher order; Day 9: the wave design replaces the temporary spawner rhythm.
- Before Phase 2, the "To do" list at the end of the Phase 1 review in `DECISIONS.md`: split the HUD from gameplay by events, a real pause, a non-allocating number renderer.


## Day 8: scoring depth, popups, the streak and a real pause (2026-12-26)

### Day 7 playtest issues, fixed first
`PROGRESS.md` held no results from playing (nothing has run on a phone), so I took **Day 7's Known bugs** as the list. If you have notes from a real session, give them and they join it.
- **Fixed: the pause button did nothing and Back did nothing during play.** There is a real pause now (`RunState.Paused`, `RunController.Pause/Resume`, a pause screen with RESUME and MENU, a pressable button, and Back
  pauses and resumes). Gameplay time stops, the blade is off, the streak does not run, and MENU ends the run as a quit so a best score is kept. Tested in the scene.
- **Kept, and written down: a swipe that starts on the pause button is lost.** Every button blocks the blade by design, and the button is small and in a corner.
- **Not fixed: TextMeshPro garbage per text change.** It needs a digit renderer (Phase 2 list). The popups add to it, so it is now measured: about **6 allocations per popup**, with a test budget of 12.
- **Not fixed (not possible here): the APK has not been installed on a phone.**

### Done
- **Slice Chain.** `ChainTracker` (pure): 3 or more cuts of one swipe, each within 0.25 s of the one before; closed when the swipe ends, the time runs out or a bomb is cut; reported once as `ChainCompleted(count, centroid, swipeId, bonus)`.
  Pays a table in `ScoringConfig` (3 = +3, 4 = +5, 5 = +8, then +2 each) **as it grows**. `ChainExtended` carries the pitch and haptic hooks for Phase 3 (events only).
- **Clean Cut and PERFECT EDGE.** A cut whose line passes within 15% of the fruit's radius from its centre (measured in the fruit's own frame, `SliceGeometry.CenterOffset`) pays +3 and plays a white glint; three in a row pays +15.
- **No-Drop Streak.** `StreakMultiplier` (pure): x1, x1.5, x2, x2.5, a step every 15 s of gameplay time without a miss or a bomb, one step lost for either, per-mode switches (Survival and Rush on, Calm off). A leaf gauge under BEST shows it.
- **Score pipeline.** Base (0), Clean Cut (10), chain (20), multiplier (30), each rule's points added to its own part, so the **breakdown** (fruit, chains, clean cuts, streak bonus) always adds up to the score. `RunResult` carries it and **the game over card shows it** in a new box beside the stats.
- **Popups.** Pooled world-space TextMeshPro popups (`Popup`, `PopupSystem`, five `PopupStyle` assets): "+N", CLEAN CUT, PERFECT EDGE, "SLICE CHAIN x5 +8" and "STREAK x1.5". A layout solver places each as near as it can to where it wants to be without meeting any
  popup at any moment of both lives (checked every 25 ms as they swell, rise and shrink). A pooled glint for Clean Cuts.
- **Pause.** See above.
- **Editor setup.** **Slice Rush > Setup > Day 8** (`RunDay8`) makes `ScoringConfig`, five popup styles, the glint picture, the `Popup`, `CleanCutShine` and `Pause` prefabs, their pool entries, the scene systems and wiring, the HUD gauge and the breakdown box.
  The UI parts are in `UiBuilder` so a later Day 7 run does not undo them. **Run three times and in the order 8, 7, 6, 8 the 817 asset, scene, prefab, picture, meta and text files (and `ProjectSettings.asset`) were identical every time.**
- **Docs:** ORIGINALITY rows for Clean Cut, Slice Chain, the No-Drop Streak, the popups and the pause; DECISIONS (Day 8); README; PLAYTEST (Day 8).
- Tests: **648 EditMode and 173 PlayMode, all passing** (157 EditMode and 31 PlayMode are new, 8 of them from the QA pass below). **EditMode:** the chain tracker (0.24 s joins, exactly 0.25 s joins, 0.26 s splits, separate swipes never merge, a bomb closes a chain, a chain is reported once), the Clean Cut thresholds, PERFECT EDGE
  after exactly three and reset by a non-clean cut or a bomb, the streak's steps up and down, the **15-scenario table** for the pipeline's totals and breakdowns (plus the order test and "the parts always add up"), the config and its validation,
  the geometry, the popup words, motion and layout, the Day 8 assets and wiring, the panel map and Back rules with Pause. **PlayMode:** a scripted swipe through five apples gives **exactly one `ChainCompleted(5)`** worth 13 (or 43 through the centres), and the real renderer bounds of the 12 popups never overlap in any frame;
  a pause in the middle of a swipe splits a chain; a bomb closes it in its own frame; Clean Cut, glint and PERFECT EDGE; the streak stepping up by itself after 15 s, scaling a cut, and a miss and a bomb each dropping one step; the gauge; the breakdown on the card adding up; the pause freezing fruit, clock, blade and streak; and the popups' garbage.
- **Checked on purpose:** I broke the code seven ways: the multiplier before the chain, a chain bonus that is not incremental, `<` for `<=` on the window, the 15% ignored, a miss dropping to x1, the popup layout skipped and a breakdown that does not add up.
  **All seven were caught** (3, 5, 1, 8, 3, 4 and 4 EditMode failures) and each change was restored.
- **Found by the tests and fixed:** the layout kept every popup apart by the whole distance it rises, so a burst of twelve filled the screen and the last ones fell back on top of the others (now it compares them over time); the "fewest meetings" count stopped too early and called every spot free once one was (the layout test caught it);
  a request above the screen made every "down" try clamp to the same place; and the popup pool logged an error each time it was full (it now reuses the oldest).

### QA pass before the merge (senior QA review of the whole Day 8 diff)
I read the Day 8 code again as a reviewer, looking for what a player on a phone would hit, and fixed what was really wrong. **Three defects were found and fixed**, each with a test that fails on the old code (the old sources were put back and four of the eight new tests failed):
- **A chain that was open when the game was paused closed behind the pause card**, where its SLICE CHAIN popup is not shown, so the player lost the word. `ScorePresenter` now leaves an open chain alone while the run is paused and closes it in the first frame after Resume, with its popup.
- **Popups kept rising and fading over the frozen game and the pause card.** `PopupSystem` now waits while the run is paused and carries on after Resume.
- **Nothing paused the run when the app went to the background** (a call, the home button, the screen locking), so the player came back to a game that had run on without them. `RunController.OnApplicationPause(true)` now pauses a run that is going. It never resumes by itself, and it does nothing outside a running run (idle, ending, ended). Focus events are not used, since the Editor loses focus all the time.
- **New tests (8, `PauseEdgeTests`):** the chain and its popup after a pause in the middle of a swipe; popups frozen and then ageing again; going to the background pauses, twice is the same as once, and coming back does not resume; nothing happens in Idle or Ended; Pause and Resume twice in a row keep the clock's speed; a new run started from a pause leaves nothing frozen; a cut after a pause scores; a pause during the ending does nothing.
- **Checked and found sound:** no per-frame allocation, `Find*` or LINQ in the new runtime code; every `EventBus` and C# event subscription is paired with an unsubscription; every popup and glint comes from a pool, the pools never grow, and a full pool reuses its oldest; `ScoringConfig` clamps and validates its numbers, and the shipped asset is validated by a test; the streak handles empty steps and a step time of 0; the three Clean Cut limits (0, 0.15 of the radius, unknown) and the chain window (0.25 s exactly joins) are tested at their edges; no secrets in the diff; the Day 8 diff touches only `Assets/_Project` code, assets, tests and the five docs.
- **Results after the fixes:** compile 0 warnings; EditMode 648/648; PlayMode 173/173; **a development Android build (IL2CPP, arm64, debug key) succeeded** (0 errors; the 3 warnings are Unity's own notes about big TextMeshPro methods; the APK is 40 MB), so the Day 8 code compiles and links for the phone. The build target was switched back and Day 8 setup run again: **no committed file changed**. It was not installed on a phone (none attached).

### Known bugs
- **A long chain scatters its popups.** Twelve words at once do not fit near the fruit, so some land a long way from where they were earned (the SLICE CHAIN word came out under the fruit in the test). Smaller words, shorter lives or fewer popups per cut are the fixes; a playtest says which.
- **TextMeshPro makes about 6 allocations per popup** (and two per HUD text change). Not per frame, but it breaks "zero allocations" for every cut. A digit and word renderer would fix it.
- **The Freshness chain (0.6 s) and the Slice Chain (0.25 s) disagree**, so a player can get one and not the other. Logged in DECISIONS.
- **A swipe that starts on the pause button is lost** (by design).
- **The HUD is hidden while paused** (one panel per state).
- **Unity changes some files by itself** and they are **not in the Day 8 commits** (the same list as Day 7: `LiberationSans SDF.asset`, `PackageManagerSettings.asset`, `MultiplayerManager.asset`, `UIToolkitProjectSettings.asset`, `ProjectSettings/Packages/`, and three files in `Assets/Settings`).

### Not checked yet
- **I have not seen any of it.** Batch mode draws nothing: the popups, the glint, the gauge, the pause card and the breakdown box have been checked by tests and numbers only. Sizes, colours and positions are starting values. `PLAYTEST.md` says what to look at.
- **15% of the radius is a very small target** (about 0.075 units on an apple, a few millimetres on a phone). It may make Clean Cuts too rare. It is one number in `ScoringConfig`.
- **The glint is a travelling star, not a shine on the cut face** of the halves (that would break the halves' shared materials).
- **Popup widths are an estimate** (a test checks it is at least the real width at rest).
- **Nothing has run on a phone.** 60 fps with twelve popups, five glints and a chain, and the feel of every number, are unchecked.
- **Every number is a guess:** the table, 3, 15, 15 s, the steps, 0.25 s, the popup sizes and lives.

### Blocked
- Nothing.

### Next
- **Play it** and write down which numbers are wrong (`PLAYTEST.md`, Days 7 and 8).
- Day 9: the wave design replaces the temporary spawner rhythm; chains will matter more once fruit come in groups.
- Phase 3: play `ChainExtended`'s pitch and haptic from the audio and haptics services.
- Before Phase 2: the digit and word renderer (the TextMeshPro garbage), and the HUD split by events.
- Let Freshness listen to `ChainCompleted` so there is one definition of a chain.

