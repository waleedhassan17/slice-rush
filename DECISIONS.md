# Decisions

Newest day last. Each entry says what was chosen and why.

## Day 1 (2026-12-13)

### Differences from the work order or CLAUDE.md

- **PrimeTween comes from npm, not OpenUPM.** Agreed before the work started. OpenUPM has only version 1.3.3,
  uploaded by someone other than the author and unsigned. The author publishes 1.5.3 on npm, signed.
  CLAUDE.md still says OpenUPM because it was saved exactly as given.
- **Package security is set to "Valid Signatures".** Unity 6.7 normally accepts only packages from
  Unity, the Asset Store or our own organisation, which would block PrimeTween.
- **The project was created before CLAUDE.md was saved.** Unity needs an empty folder for a new project.
- **The frame rate is set when the game starts, not by ProjectConfigurator.** Unity doesn't store
  `Application.targetFrameRate` in the project, so Bootstrapper applies the value from `GameConfig`.

### Unity 6.7

- **Static fields use `[AutoStaticsCleanup]`.** 6.7 keeps static values between Play sessions and
  warns about any that don't say how they reset. EventBus resets itself in `[OnEnteringPlayMode]`
  instead, because each event channel registers only once and must not be thrown away.
- **GameLog is kept by `UNITY_INCLUDE_INSTRUMENTATION` or `DEBUG`.** 6.7 deprecates `DEVELOPMENT_BUILD`.
  Its replacement covers the Editor, but the Development Build option does not define it, so logs would
  have been missing on a phone. `DEBUG` covers that case. Release builds define neither.
- **TextMeshPro essentials are unpacked by our own code.** Unity's import runs some time after the
  call, and never finishes in a batch-mode run.

### Architecture

- **State table:** Boot > Menu. Menu > Playing. Playing > Paused or GameOver. Paused > Playing or Menu.
  GameOver > Playing or Menu. Moving to the current state is illegal. Paused > Playing
  means resume, so restarting a paused round goes through Menu.
- **The state table is a plain C# class** that GameManager wraps, so the rules have no Unity dependency.
- **EventBus:** subscribing twice is ignored with a warning. A handler added during a publish first
  runs on the next one. If a handler throws, the error is logged and the others still run.
- **Exceptions are still logged in release builds.** Info, Warning and Error are removed, but losing
  exceptions would hide real crashes.
- **Saving:** written to a temporary file that then replaces the real one. A damaged file is kept as
  `save.json.corrupt`. A file with no version counts as version 0.
- **SaveData holds only volumes and the haptics switch** for now. Scores and unlocks come with their features.
- **ServiceLocator:** registering again replaces the old service. `Get` throws if one is missing.

### Settings

- **One quality level, "Mobile".** The Editor then shows what the phone will render.
- **Rendering:** full resolution, 2x MSAA, no HDR, no shadows, no extra lights, no depth or colour
  copies. Cheap defaults for a 4 GB phone. Raise them only after measuring on a device.
- **vSync is off,** because Unity ignores the target frame rate while it is on.
- **Target API is Automatic,** which means the newest one installed.
- **Warnings are errors in our four assemblies** (`csc.rsp`). This keeps "zero warnings" true without
  anyone having to check.
- **Removed from the template:** tutorial files, sample scene, sample input actions, desktop rendering
  assets, and the Rider and Unity Version Control packages.

### Scenes

- **Setup finds objects by name and reuses them,** so a second run changes nothing and manual
  additions are kept.
- **The backdrop is 40 x 18 units, 10 units behind the fruit.** That covers screens wider than 21:9.
- **The backdrop is plain dark blue** until the art pass.

## Day 2 (2026-12-13)

### Differences from the work order

- **Touch samples come from `Finger.touchHistory`, not `Touch.history`.** Both hold the same samples,
  but `Touch.history` allocates memory when the touch is still active.
- **Unity's merging of touch moves is switched off** (`disableRedundantEventsMerging`). By default
  Unity keeps only one move per frame, so there would be no samples in between to read.
- **The debug flag is the BladeDebugDraw checkbox.** When it is off, none of its code runs.
- **Two settings were added:** the share of the cutting speed at which cutting stops, and how long a
  finger can send nothing before it counts as still.

### Input

- **The mouse gives one position per frame.** Sub-frame sampling applies to touch only.
- **A second finger never takes over a swipe.** It is ignored until it lifts and touches again.

### Blade

- **Speed is worked out per sample, from the sample's own time.** Frame time is never used, which is
  why the same movement cuts the same at any frame rate.
- **Cutting starts above 10 units per second and stops below 7.** The screen is about 7.3 units high.
  These are starting values and need tuning on a phone.
- **BladeStarted and BladeEnded mean finger down and finger up,** not the start and end of cutting.
- **BladeSegments is only valid during the event.** It is a view of an array that is reused every
  frame, which avoids allocating. Listeners must copy what they want to keep.
- **The blade works in every game state** because there is no menu yet. Later it should be on only
  while playing.

### Trail

- **The drawn trail curves between samples, but cuts use the straight lines.** With straight lines, a
  fast arc showed visible corners. Cutting still follows exactly what the finger reported.
- **An old trail finishes fading after a lift,** as its own strip, even if a new touch has started.
- **The trail draws on top of everything,** so fruit never hides the blade.

### Repository

- **The repository is public.** Commits use GitHub's no-reply address to keep the email address private.

## Day 3 (2026-12-17)

### Differences from the work order or CLAUDE.md

- **A fifth assembly, `SliceRush.Tests.Shared`.** EditMode tests live in an editor-only assembly, and Unity won't
  attach a script from an editor-only assembly to a GameObject. The pool needs a real component to test with, so it
  lives in this small assembly, which both test assemblies use. It is left out of builds by `UNITY_INCLUDE_TESTS`.
- **One PoolConfig asset with a list of entries,** not one asset per pool. Each entry is a prefab, a prewarm count
  and a maximum.
- **A pool is made the first time it is asked for,** not for every entry when the registry starts. The pools are
  typed (`ObjectPool<Fruit>`), and making them from a list of prefabs would need reflection, which IL2CPP handles
  badly. The spawner asks in its `Awake`, so the prewarm cost is paid while the scene loads.
- **`ServiceLocator.Unregister` was added,** so a scene object that registered itself can remove itself when it is
  destroyed. It only removes the service if it is the one registered, so an old scene can't remove a new one's.
- **Launchables move in their own `Update`,** not from a central driver. There are only a few dozen of them, and
  `Step` is public so tests and later systems can move one by hand.

### Pool

- **At the maximum, Get returns null** and logs an error once. The spawner skips that launch. Below the maximum, a
  pool that runs out grows by one and warns once, so the prewarm count can be raised.
- **Release returns false and changes nothing** for a double release or for an object from another pool, after
  logging an error that names the object.
- **Objects destroyed from outside** (for example by unloading a scene) are skipped when taking from the pool and
  dropped from the active list when released.
- **Unity 6.7 wants every type with a static to say how it resets,** so the pool's comparer is an instance, not a
  shared static.

### Launching

- **The step is exact:** position and speed come from the closed formulas for constant gravity, not from adding up
  small steps. So a long frame ends where many short ones would, and the predicted arc is the real arc.
- **Sideways limits come from the safe area, height from the visible screen.** The peak is a fraction of the visible
  height, measured from the bottom edge. The sides use the safe area so a notch can't hide a fruit.
- **The whole arc stays inside the sides,** from the start until it is back at its starting height, with the
  fruit's radius to spare. That is stricter than needed, because the fruit is off screen for the last part, but it
  means the check doesn't depend on where the bottom edge is.
- **The peak is also kept on screen:** the top of the fruit, not just its centre, stays below the top edge.
- **Sideways speed is capped (3.5 units per second).** Without a cap, fruit launched near the middle could drift
  across most of the screen, which looks random rather than readable.
- **The solver draws exactly two random numbers** per launch, in a fixed order, so a seed gives the same launches.
- **Missed means falling and fully below the screen.** A fruit that has just been launched is below the screen too,
  but it is rising, so it isn't missed. A fruit that never rises isn't possible with the solver.
- **Waiting is the state from the pool until the launch.** A fruit back in the pool keeps the state it ended in
  (Missed or Sliced) until it is taken out again, so tests and the slicer can read it.
- **Clearing is not missing.** `ClearAll` returns fruit without publishing `FruitMissed`.

### Time

- **GameplayClock multiplies Time.deltaTime,** so pausing the whole game with Time.timeScale still stops gameplay.
  The UI keeps reading Unity's time and doesn't follow the clock. The top of its range is 10 times normal speed.
- **Tests use Time.captureFramerate = 60,** which makes every frame exactly 1/60 s. "60 seconds at 4x speed" is
  then exactly 900 frames on any machine, and the spawner is repeatable.

### Spawner

- **It starts when the Game scene loads,** like the Blade, because there is no menu or Playing state to start it yet.
- **Launch numbers:** one launch every 0.8 s after a 0.4 s delay. 18 percent of launches are two fruit and 7 percent
  are three. Gravity is 14 units per second squared, peaks are 55 to 85 percent of the screen height, size 0.9 to
  1.15 times, spin 90 to 360 degrees per second in a random direction. An arc lasts about 1.7 to 2 seconds. These
  are starting values for tuning on a phone.
- **A seed of 0 means a new seed each time.** Any other seed repeats exactly.
- **A very long frame launches at most four groups,** and the rest of the backlog is dropped.
- **The pool holds 24 fruit and can grow to 48.** The 60 second test checks that it never needs to grow.
- **The spawn sound is only an event** (`FruitLaunched`). Nothing listens yet.

### Debug view

- **Gizmos, like the Blade's.** It draws the area, the peak band, each fruit's arc, peak and size, and a magenta
  square where the prediction says the fruit is right now. It only draws while the game runs.

### Setup

- **The placeholder fruit has a small green block on its front,** because a plain sphere shows no spin.
- **The sphere's collider is not copied,** because cutting is done by the game and not by physics.


## Day 4 (2026-12-17)

### Differences from the work order or CLAUDE.md

- **`Fruit.Slice` takes a `SliceKit` as well as the result.** The kit holds the half pool, the settings, the clock and
  the camera bounds. A fruit then needs no way to look them up, and nothing is looked up while playing.
- **The halves are cut ahead of time** (by `MeshHalver`, in the Editor), not while playing. Cutting a mesh at run
  time would allocate, and the work order says to use `MeshHalver` as an Editor tool. The price: every fruit's cut
  runs through its middle (the plane Y = 0), so the cut face is always the same, and a stem may jump at the cut.
  `MeshHalver` is general, so a run-time cut remains possible later.
- **The test assembly for EditMode now references `SliceRush.Editor`,** so tests can call `MeshHalver`.
- **`TEST_FILTER` was added to the test scripts** so one test can be run on its own.

### Detection

- **Detection runs after the blade and after the fruit has moved** (execution order -30; the blade is -50 and
  launchables -40). The detector then knows where each fruit was and is, which is exactly the span of time the
  frame's segments cover.
- **A fruit's position at a segment's time is a straight line between the two.** The blade point relative to the fruit
  then moves in a straight line too, so the test is a plain segment against a circle at the origin. It is exact for
  the motion the fruit really has (a fruit's arc is a curve, but over one frame it is close enough to straight).
- **Double precision, and the segment's direction as a unit vector,** so very long or very short segments stay
  exact.
- **A tangent touch is a miss,** and **a segment of no length never cuts.** An in-and-out chord of no length isn't a cut.
- **A cut needs the blade to be inside the fruit and then leave, or the swipe to end there.** The detector keeps a
  small list of "this swipe is inside this fruit" across frames, so a swipe can enter in one frame and leave in the
  next. A swipe that ends inside cuts along the path it had inside.
- **A tap can't cut,** because the blade only makes segments when the finger moves fast enough. With no segment
  there is nothing to test. This is a property of the blade (Day 2), and the test for it is in PlayMode.
- **Two swipes through one fruit in the same frame cut it once,** for the swipe that came first.
- **Halves are protected twice:** the detector only looks at `Fruit`, and `CanBeSliced` is false for a half. The
  second is the one that would catch a later change that makes the detector look at every launchable.

### Halves

- **Each half is turned about the swipe line,** starting at 55 degrees and keeping on at 140 degrees a second, in
  opposite directions for the two. This swings both cut faces toward the camera, so the flesh is visible. The tests check
  that both cut faces face the camera (z of the normal is below -0.5) and face the cut.
- **Separation is the swipe's normal times a speed, added to the fruit's velocity,** so the halves move apart exactly
  at a right angle to the swipe and the pair's average velocity stays the fruit's.
- **A half uses the fruit's gravity.** It leaves the screen like a fruit does, off the bottom, and goes back to its
  pool without a "missed" event.

### Hit-stop

- **A hit-stop is a budget of seconds that the gameplay clock takes from the frame,** once per frame. The blade, the
  trail and the UI use real time, so they carry on. Asking again takes the longer of the two and never adds, so five fruit
  cut in one swipe don't freeze the game for five times as long. It is capped at 0.25 s. It is off by default.

### Juice

- **The colour is set on the particle system's own start colour and the number with `Emit`,** because the modules'
  own curves would allocate when changed.
- **A burst lives on real time,** not gameplay time. It ends when its particles are gone, or after 3 seconds at the
  most, so a burst whose particles never finish can't keep a pooled object for ever.
- **Every pooled object that moves itself keeps its own `Transform`** from `Awake` (see Day 5), so the first play of a burst allocates nothing.

### MeshHalver

- **Vertices within a tiny distance of the plane are moved onto it.** The built-in sphere's equator is about 1e-9 off
  the plane, and cutting there made slivers of triangles that broke the cut face's orientation.
- **The cut face is the last submesh,** with its own vertices (so its normal is the plane's) and UVs fitted to the
  outline's bounds, so a round flesh picture always meets the edge.
- **A mesh and a plane that don't meet give no halves.** The tool says so, and the setup refuses to continue.

### Tests

- **Gravity decides what a test can check.** A fruit held still with no gravity gives halves that never fall off the
  screen, so the tests that need halves to leave (500 slices, the real arc) use a fruit that is dropped or thrown.
- **The allocation test measures the cuts from the seventh on,** after a warm-up of six, and counts every allocation on the main thread.

## Day 5 (2026-12-17)

### Data

- **One `FruitData` asset per kind, one `FruitCatalog` asset for the list.** A fruit is a row of data, not a prefab, so a new
  fruit (or a bomb, with `FruitBehaviour.Bomb`) needs no new prefab and no code.
- **`juiceAmount` is an extra field.** The work order has a juice colour but a watermelon should splash more than a
  lime, so the amount is data too. `FruitSliced` carries both.
- **The catalog checks itself in three places:** `OnValidate` (a warning), the inspector's Validate button (a list), and the
  spawner's `Awake` (one error, and the spawner turns itself off). A broken fruit is therefore never launched.
- **The id is the fruit's name in the code** (`FruitLaunched.FruitId`, `FruitSliced.FruitId`), so scoring and missions
  need no reference to the asset.
- **A fruit's size is a radius in the data,** the same circle the blade tests against. The mesh is scaled so its outline
  fits that circle (the body's furthest point from the middle, as seen in the XY plane; the stem is not counted).

### One prefab

- **`Fruit.Configure(FruitData)` runs when the fruit is launched.** It sets `sharedMesh` and `sharedMaterial` (no copies
  and no garbage) and the base radius. The prefab's own look is a plain orange sphere, shown only if something forgets to
  call it. A fruit that was never configured refuses to be cut and logs an error.
- **Halves are configured at the cut** from the same data, with the skin on every submesh but the last and the flesh on the last.
- **The Day 3 marker block was removed.** It existed to show the spin of a plain ball, which real fruit with a stem and a
  texture don't need. Its material is deleted by setup.

### Launching

- **A speed multiplier m means speed times m and gravity times m squared.** That is the same arc gone through m times as
  fast, so the peak, the width and the fit to the screen are the same as the solver worked out. The Day 3 peak test
  now uses each fruit's own gravity.
- **Scale and spin come from the fruit's own ranges.** With no catalog the spawner uses the launch settings as before and
  draws the same random numbers in the same order, so the Day 3 tests are unchanged.
- **The weights are 1.0 for common fruit and 0.5 for the watermelon,** as asked. The spawner takes one `NextDouble` per pick,
  so a seed repeats exactly.

### WeightedRandom

- **Cumulative weights and a binary search,** with the pick being the first running total that goes past the roll. A zero
  weight shares the running total of the one before it, so it can never be the first. A roll that rounds up to the total goes
  to the last fruit that can be picked, not past the end. Negative, not-a-number and all-zero weights throw.
- **It copies its lists,** so changing the catalog afterwards can't change a running spawner.

### The factory

- **The eight fruit are generated, not hand-drawn.** Each has a shape function (an apple with a dimple, a lemon with ends,
  an egg for kiwi and plum, a peach with a crease), a skin made of noise, stripes and pits, and a flesh picture of seeds, rind or
  segments. Everything is seeded from the id, so a rerun gives the same bytes.
- **The cut is always at the equator, `y = 0`, with the stem on +Y.** A round flesh picture then fits every fruit, and the
  stem ends up on the left half.
- **A stem is a closed little shell with both caps.** An early version had its caps running the wrong way around the
  ring, which left open edges. The tests now check that every whole mesh and every half is closed.
- **A fruit that exists is never overwritten.** The factory only creates what is missing, so an artist can replace a mesh or
  retune a number in the data and setup won't undo it. To make a fruit again, delete its assets.
- **Models are read with `ModelImporter`:** readable, no compression, no blend shapes, cameras, lights or animation. Its mesh is
  merged into one submesh, centred, and scaled until its outline is 0.5 units. The file name, tidied, is the id. This path
  has only been run on an OBJ the test writes.
- **Materials get their picture before they are saved,** so the file is the same on the first run and the second. Setting it
  afterwards made the second run rewrite every material.
- **`Art/Fruits/Source` has a README** so the folder is in git and the factory's folder is the same on every clone.
- **`InternalsVisibleTo` for the Editor tests.** The factory and its builders are internal, so the tests that call them
  need the assembly attribute in `Editor/AssemblyInfo.cs`.

### Splatters

- **A stain is a sprite on the background, behind everything.** It is placed where the line from the camera through the cut
  meets the background, so it appears behind the cut from where the player looks, and it is made bigger by the same stretch so
  its apparent size is the one in settings.
- **The cap is the setting or the pool's size, whichever is smaller (24 each).** At the cap the oldest, found by its order
  number, is given back first, so a new stain always has room. The pool never grows.
- **One loop fades every stain,** in `SplatterSystem.Update`. A stain has no `Update` of its own.
- **They fade on real time,** so a pause doesn't freeze them in the air. The Known bugs in PROGRESS list this.
- **The four pictures are white with alpha,** so the juice colour tints them. They are 128 x 128 and share one material.

### Garbage

- **A pooled object keeps its own `Transform`.** Asking for `transform` the first time makes a small object for the engine to
  hand back. It happened inside the cut, once for each pooled splatter and burst. Both now ask in `Awake`. This is what
  Day 4 called the first-play cost of a burst, so its warm-up in the test is gone.

## Day 6 (2026-12-18)

Bombs and the Freshness meter.

### Time

- **`Time.unscaledDeltaTime` is real time even under `Time.captureFramerate`.** The tests found it: every sequence on unscaled
  time (the blast, the stun, the pulse) ran on the wall clock while the test counted 1/60 s frames, so it depended on how fast
  the machine was. `FrameTime.UnscaledDelta` and `FrameTime.UnscaledNow` give Unity's unscaled clock on a phone and exact
  1/rate frames while a capture frame rate is set. Everything that must not slow down with the game reads them.
- **`Time.timeScale` is still never touched.** A freeze or slow motion is the gameplay clock's multiplier, so the blade,
  the trail, the blast and the HUD carry on at real speed.
- **`RunSeconds` is gameplay time.** Freezes, slow motion and the fade don't count, so a run's length is how long you played.

### Slow motion

- **`SlowMoState` is pure and the strongest request wins.** A lower scale replaces the active one and eases from where the
  multiplier is now. A weaker one is refused. An equal one only makes the end later if that is longer. **Durations never add**,
  as asked: two 1-second requests are one second, not two. An infinite duration holds until cleared (used for the freeze on
  game over). Eases are shrunk to fit short durations. It uses smoothstep.
- **`GameplayClock.DeltaTime` multiplies by it** and `ResetEffects()` clears slow motion, hit-stop and the scale in one call.

### Freshness

- **Size comes from the fruit's radius, not a new field.** Under 0.45 is small (lime, kiwi, plum), 0.6 and up is large
  (watermelon), the rest medium. No asset had to change. Both limits are in `SurvivalRules`. A miss that doesn't say its radius
  counts as medium.
- **A chain is one swipe, each cut within 0.6 s of the last.** The third cut gives back 3 x 4 at once and each later cut 4, so
  a chain of three isn't worth less than its parts. Bombs break a chain. Halves publish nothing, so they never count.
- **`Emptied` fires exactly once.** After it the system ignores everything until `Reset`.
- **The bomb goes through the run controller, not the presenter.** The controller must know whether the bomb emptied the meter
  to choose between a survivable blast and a fatal one, so it calls `ApplyBomb()` and reads the answer, and nothing else listens
  to `BombHit` for Freshness.
- **Only counts while the run is Running.** After it ends, in the fade, or with no run, a miss costs nothing and leaves no puddle.
- **Low (< 25, not "25 or less"):** the bar swells 7% on a sine at 2.5 Hz, the number stays on screen and the music is asked to
  darken (`IAudioService.MusicDarkness`, eased at 2.5 a second). The warning is size and movement, not only colour.
- **`IAudioService` got `MusicDarkness` and `PlaySfx(string)`.** Both are hooks. The null service stores them; real audio is
  a later day.
- **The HUD number is set from a char array,** not `SetText` with a format, and only while its label is active. TextMeshPro
  still makes about two small allocations each time the text changes (see Known bugs). That is once per Freshness change, not
  per frame.

### Bomb

- **A seed pod, not a bomb.** A spiky body with pale tips, a pulsing yellow core and a fuse. The core is its own sprite that
  never turns with the pod, so the glow is always facing the player. It pulses on real time, so it keeps going through a freeze.
- **Readable without colour.** Silhouette (spikes), a core much brighter than the body, and the pulse. An EditMode test asks for
  3:1 contrast between the glow and the body and between the tips and the body, and a screenshot in greyscale is saved.
- **A bomb is a `Launchable`, not a `Fruit`.** `Launchable.TryCut` lets the detector cut either without knowing which. A bomb is
  a data row with `FruitBehaviour.Bomb` but lives in its own pool and is kept out of the fruit catalog (the catalog refuses it),
  so the fruit weights are unchanged.
- **A bomb that falls away is silent.** It costs nothing, counts for nothing and leaves nothing.
- **`BombArmed` / `BombDisarmed` are the hook for a ticking loop,** exactly one of each per bomb: launched, then cut, missed or cleared.
- **Spawn rules are pure.** Never before 5 s, never two in one burst before 30 s, then 8% a launch. Run time comes from the
  run controller. Bombs get their own seeded random so the fruit sequence for a seed does not change. Bombs are launched through
  the same solver as fruit, so they obey the same screen rules.

### The blast and the game over

- **A pure state machine on unscaled time:** Freeze 0.25 s, Recover 0.4 s, then done. A fatal bomb goes Freeze then Fade 0.8 s.
  Empty Freshness from a miss goes straight to the Fade. It cannot be interrupted: `Begin` is refused unless idle, and the
  blade is stunned for the whole thing.
- **The stun counts from the blast.** The 0.25 s freeze is part of the 0.6 s, so the player gets 0.35 s of play with a dead
  blade. A game over that is asked for during a survivable blast waits for it.
- **The freeze is the clock at scale 0.** The blade moves and the trail draws at real speed but the detector throws away what
  the blade does. By default (`freezeOnGameOver`) flying objects hang still under the sepia; turned off, they finish their arc.
- **The sepia is a tinted overlay, not a true grade.** It is a full-screen image that fades to 75%. A real desaturation would be
  a URP volume and can replace it on a polish day.
- **Camera shake is an offset on the camera,** so the camera's own position is kept. `CameraBounds` only refreshes on a screen
  change, so a shake does not move the play area.

### The run

- **`RunController` owns the run and a restart never loads the scene.** `ResetRun` puts everything back in one fixed order
  (stop the spawner, cancel the blast, release every pool, clear the detector and the stun, reset the clock effects, refill
  Freshness, zero the counts). Every object spawned during play comes from a pool, so `PoolRegistry.ReleaseAll` is enough.
- **The `GameManager` is optional,** so a test can load only the Game scene. When it exists the controller moves it Menu or
  GameOver to Playing, and Playing to GameOver, only when legal.
- **A temporary auto-start** stands in for a Play button until the menus: at once with no manager, else 0.75 s after the Menu appears
  so `BootTests` still see the Menu. The spawner's own `startOnLoad` is switched off by setup.
- **`RunResult`:** mode, score (a placeholder 0), duration, fruit sliced, fruit missed, bombs hit, and the cause (Bomb,
  FreshnessEmpty or Quit). A bomb that took the last Freshness is a Bomb.

### Tests

- **Existing scene tests start quiet.** The scene now starts a run by itself and a run ends when fruit are missed, which freezes
  the game, so each older test's SetUp calls `QuietScene.Apply()`: cancel the auto-start and reset the run.
- **`GameSceneDriver`** loads the Game scene with a fake touchscreen and puts fruit and bombs where a test wants them.

## Day 7 (2026-12-19)

### Score

- **A pipeline of score rules, not a formula.** `ScoreSystem` (pure C#) builds a `ScoreContext` for each cut (fruit id, base points,
  swipe, time) and passes it by `ref` through its `IScoreRule` list, sorted by `Order` with ties kept in the order they were added.
  Day 7 has one rule, `BasePointsRule` (order 0: points = the fruit's `BasePoints`). Day 8's combos, multipliers and Clean Cuts
  are new rules with a higher order. Nothing in the system has to change for them.
- **Points are floored at 0 and capped at `int.MaxValue`.** A rule that makes the points negative or zero adds nothing and fires no event.
- **`ScoreChanged(old, new, reason)`** is both a C# event on the system and a struct on the bus (reason: Reset, Slice). Reset fires only
  if the score was not already 0.
- **Best score per mode, saved through `ISaveService`.** `SaveData` is now **version 2** with a `int[]` of best scores indexed by `GameMode`;
  `SaveMigrator` step 1 to 2 keeps the volumes and fills the array. A new best means **strictly higher**: matching it is not beating it.
  The best is settled in `RunController.Finish` *before* `RunEnded` is published, so the game over screen can say "new best".
- **`FruitSliced` carries `Points`** (an optional last constructor argument, so older tests still compile). It comes from `FruitData.BasePoints`.
- **`ScorePresenter` counts only while the run is Running** (like Freshness), so nothing counts in the menu or after the end. Without a
  save service (a scene played on its own) it keeps the best in memory.
- **`RunResult` gained `Best`, `IsNewBest` and `Accuracy`** (sliced / (sliced + missed), 0 if none).

### UI

- **Pure logic first.** `PanelMap` (state to panel), `BackButtonRules`, `CountUp`, `SafeAreaMath`, `DigitBuffer`, `FpsCounter` and
  `ThreeFingerTapDetector` have no Unity types in their logic and 60 EditMode tests. The MonoBehaviours around them are thin.
- **`UIRouter` shows exactly one panel**, chosen by `PanelMap.ForState`. It follows the `GameManager` when there is one; with none (the Game
  scene played on its own, and most tests) it follows the run (`PanelMap.StateForRun`). It refreshes in `Update` and at once on a state change,
  and applies the state when it is enabled, because the Game scene loads before the Menu state arrives.
- **Back (Escape on the new Input System, which is what Android sends) does what the screen asks:** Menu quits the app, Game over returns to the
  menu, Paused resumes, and **during play it does nothing**, so a stray press can't lose a run. Quitting raises `QuitRequested` first (tests listen);
  `Application.Quit` is not called in the Editor.
- **Three panels under the one HUD canvas** (1920 x 1080, match 0.5, safe-area aware) with the sepia overlay kept last so it covers them. The debug
  overlay is its own canvas above everything.
- **Only buttons can be hit by the pointer.** `BladeInput` ignores a swipe that starts on anything the pointer can hit, so every label and
  backdrop has Raycast Target off. An EditMode test checks every prefab. The pause button is drawn but not pressable, so a swipe that starts on
  it is lost: it is small and in a corner.
- **The leaf is a generated sprite** drawn with `Image.fillAmount` from the bottom. It leans (up to 35 degrees, towards the middle, away from the
  pause button) and goes from green to dry brown as it drains; below 25 it swells as Day 6's bar did and the number stays. The number sits on a
  dark pill under the leaf, because white text on a leaf that is green in one place and brown in another didn't read.
- **`FreshnessPresenter` no longer draws anything.** It owns the rules and the music and hands `Show(fraction, number)` and `Pulse(...)` to a
  `LeafMeter`. Day 6's bar and its fields are gone. Day 6 setup now builds only the HUD canvas and the sepia, and re-running it leaves Day 7's HUD alone.
- **Game over** reads the run's last result when it is shown (not from the event, because the panel is hidden when `RunEnded` fires). The
  card scales and fades in with PrimeTween; the count-up runs on `FrameTime` so tests see exact frames; the NEW BEST seal pops when the count ends;
  the buttons wake 0.5 s later. Its title says why it ended.
- **A text that is hidden is not updated.** TextMeshPro makes a little garbage on every change of text, so `HudView` and `LeafMeter` write only
  while their text is active and catch up when it comes back. The score is set from a char array (`DigitBuffer`), not a formatted string.
- **A hidden score is not tweened either.** The allocation test showed PrimeTween allocating about 9 times per punch on a *hidden* target (and
  none on a shown one), so `HudView` only punches a visible score.

### The three-finger tap and the frame counter

- `ThreeFingerTapDetector` (pure) wants three touches down within 0.25 s and all up within 0.35 s of the first, with less than 40 pixels of
  movement. `DebugOverlay` feeds it from `Touchscreen.current.touches` (the controls themselves, no EnhancedTouch needed, no allocation) and
  F3 does the same on a keyboard. `FpsCounter` is a ring of 512 frames over a 1 s window: average, worst frame and 1% low. Hidden, the overlay
  only looks for the tap. **Not tried on a phone.**

### Mobile settings and the build

- **URP:** the Day 1 asset already had MSAA 2x, no HDR, no shadows and the SRP Batcher; Day 7 setup re-applies and a test checks them, adding no depth or opaque texture.
  **ASTC** textures (`PlayerSettings.Android.textureCompressionFormats`; the older `androidBuildSubtarget` is not needed), IL2CPP release, medium
  stripping, incremental GC and optimised frame pacing. The background is **BatchingStatic**. **GPU instancing** is on every fruit and bomb
  material (19). **Under the SRP Batcher this does little**: the batcher already merges draws of one shader, and instancing only helps a path the
  batcher doesn't take. It is cheap to have and is recorded here as unproven.
- **`BuildScript.BuildAndroid`** is the one entry point for `tools/build-android.sh|ps1`. `-sliceDevelopment` makes a development build and
  `-sliceOutput DIR` changes the folder (default `Builds/Android`, not in git). It exits 0 only if the build succeeded and the file exists.
- **Version code = the number of git tags** (`BuildVersion`, pure, min 1). Every `day-NN` tag raises it. The name is `SliceRush-<version>-<code>.apk`.
  The code and the signing are applied for the build only and **put back afterwards**, so a build leaves nothing in `ProjectSettings`.
- **Signing comes from four environment variables** (`SLICERUSH_KEYSTORE_PATH`, `_KEYSTORE_PASS`, `SLICERUSH_KEY_ALIAS`, `_KEY_PASS`), read by
  `BuildSigning`. A release build with any missing stops and **names the missing variables**; messages never contain a value. A development build
  with none uses Unity's debug key; with only some it still fails, because that is always a mistake. Nothing is written to a file.

### Tests

- **The Game scene's own panels are hidden for every game test** (`QuietScene.HideUi`), because a menu button in the middle of the screen
  swallows swipes that start on it (found when five existing tests lost cuts). UI tests bring them back with `GameSceneDriver.ShowUi`.
- **UI flow tests build a real `GameManager` and a save file in a temporary folder** and tear both down (waiting a frame, or the next
  test's manager destroys itself against the old one). Nothing touches the real save.
- **The allocation test compares two identical sets of swipes, one that cuts and one that doesn't.** The test's own coroutines make a little
  garbage, and the warm-up has to let the halves pool grow first (cutting two fruit at a time needs more halves than one). The test asserts that
  no pool grew and that scoring added nothing.

## Day 8 (2026-12-26)

### The score pipeline

- **One subscriber scores a cut.** `ScorePresenter` listens to `FruitSliced` and is the only place that turns a cut into points, so the chain length is known **before** the rules run
  (a second listener would race it). It also owns the chain tracker, the Clean Cut tracker and the streak, and publishes `ChainCompleted`, `ChainExtended`, `SliceScored` and `StreakChanged`
  for everything that only wants to show or play something (popups, glints, and Phase 3's audio and haptics).
- **Order: base (0), Clean Cut (10), chain (20), multiplier (30).** The multiplier is last on purpose: a streak at x2 doubles the cut's whole worth, bonuses included. The order is a test
  (the rules are added in a jumbled order and must still run in that order) and so is a 15-scenario table of totals and breakdowns.
- **The breakdown is by what each rule adds, not by a label on the cut.** `ScoreSystem` runs the rules in order and gives the points each one added to that rule's category (an
  uncategorised rule counts as Fruit). The four parts therefore **always add up to the total**: a property test checks it on every scenario, and a rule can't forget to report itself.
  The multiplier's part is the difference its rounding made ("Streak bonus"). It rounds half away from zero, so x1.5 on 1 point is 2.
- **The chain bonus is paid as it grows (incrementally).** A chain of 3 pays +3 at the third cut, the fourth cut pays +2 more (so 5 in all), the fifth +3 (8 in all). The table in `ScoringConfig`
  says what a chain of N is worth *in total*; the rule pays the difference from N-1, so the score climbs while you swipe and a chain cut short by a bomb keeps what it had earned.
  Six or more: the work order says "+2 per extra fruit", which I read as the last table row (5 fruit = 8) plus 2 for every fruit beyond it (6 = 10, 7 = 12, 8 = 14). The word "extra" was
  ambiguous; this reading keeps the table going up smoothly. It is one number (`ChainPerExtraFruit`) and one array.
- **Clean Cut is measured in the fruit's own frame.** A fruit moves 0.13 units between two frames, but the Clean Cut window is 15% of an apple's radius, 0.075 units. So the detector measures the cut's entry
  and exit each relative to where the fruit was at that moment (`FruitAt`) and takes the distance from the fruit's centre to that line (`SliceGeometry.CenterOffset`). Measured in world space, a fast swipe through the exact
  centre of a fruit on the move would often read as "near the edge". `FruitSliced` carries the offset (-1 = unknown, which is never clean).
- **15% of the radius is a very small target** (about 3 mm on a phone for an apple). It is the work order's number and it lives in `ScoringConfig`; whether it is too hard is a playtest question. PERFECT EDGE is three clean cuts in a row,
  then the run starts again at 0 (six in a row is two). A cut that is not clean, a bomb, or a new run resets it. A **miss does not**: nothing was cut.
- **PERFECT EDGE's popup has no number.** Its 15 points are part of the cut's own "+N" popup, so the same points are not announced twice.

### Chains

- **The scoring chain and Day 6's Freshness chain are different things and disagree.** `FreshnessSystem` still gives back Freshness for 3 or more cuts within **0.6 s** (Day 6, untouched:
  "never rewrite what exists"). The Slice Chain is 3 or more within **0.25 s** of each other in one swipe. A player can cut a Freshness chain and not a Slice Chain. This is **logged as a follow-up**:
  Freshness could listen to `ChainCompleted` instead, once the numbers are felt on a phone.
- **A gap of exactly the window still joins** (`<=`). 0.24 s joins and 0.26 s splits (tests). Two swipes never merge, however close.
- **A chain is closed in three ways, and reported once:** the swipe ends, no cut for 0.25 s, or a bomb. `BladeEnded` is deferred to the next `Update` of the presenter, because a cut made by a swipe that stops *inside* a fruit
  arrives after `BladeEnded`, and ending the chain first would lose it. **A bomb closes a chain, it does not throw it away:** three apples and then a bomb are a chain of 3 and keep their +3. The bomb is not a member.
- **Pitch and haptics are only hooks.** `ChainExtended` carries `PitchSemitones` and `Haptic` (pure `ChainFeedback`: one semitone per cut from the third, capped at 12; medium from 5, heavy from 7). Nothing plays them until Phase 3.

### The streak

- **Time is gameplay time.** The streak counts `GameplayClock.DeltaTime`, so a pause (scale 0), hit-stop and slow motion are counted for what they are: a frozen game does not earn a step.
- **A miss or a bomb drops one step, not to x1**, and restarts the 15 s. A drop from the first step changes nothing and raises no event. At the top step the timer stays reset (nothing to climb to).
- **It is a table, not a formula** (`x1, x1.5, x2, x2.5`) and per-mode switches live in `ScoringConfig` (Survival on, Rush on, Calm off). The gauge is hidden when the mode has none. Calm has no clock and no pressure.
- **The gauge** is a small leaf under the best score that fills towards the next step and goes from green to gold; the multiplier is written beside it. The part that hides is a **child**, so the gauge keeps polling and can come back.

### Popups

- **One system moves them all** (`PopupSystem.Update`), not an `Update` on every popup, on `FrameTime` so hit-stop does not freeze them. They are pooled (12) and, when all are up, the oldest is reused instead of growing the pool.
- **The layout solver is deterministic and works on swept boxes.** A popup rises, so each popup's box is the space from where it starts to where it will be after its rise; a new popup is placed at the first free spot of a fixed search (up, then
  down, with 0, +1, -1... steps sideways), clamped to the screen. The search starts from the **clamped** spot: starting from the raw request made every "down" try clamp back onto the same place for a request above the screen (a test found it).
- **The width is estimated, not measured** (characters x font x a roomy factor), because measuring TextMeshPro would mean generating the mesh before placing. A PlayMode test measures the real renderer bounds of every popup, every frame of a chain of five Clean Cuts, and fails on any overlap
  and on a real width above the estimate at rest.
- **A popup ends by shrinking, not by fading.** Fading text needs a vertex colour change every frame (a TextMeshPro mesh rebuild and garbage); scale is a transform change and allocates nothing.
- **The Clean Cut glint is a sprite that travels with the cut**, not a shine on the cut face of the halves. The halves share material and mesh across fruit and a per-cut face shader would break batching and instancing. The glint is a white four-point star, rotated along the swipe, sized by the fruit, flying with the fruit's own velocity and gravity for 0.35 s. Honest deviation from "a bright shine on the cut face".
- **Text allocates a little.** TextMeshPro makes garbage per text change and each popup sets its text, so popups add to Day 7's known problem. It is recorded, measured in a test, and the allocation tests that must be zero run with the popups off (`QuietScene`).

### Pause (a Day 7 playtest fix)

- `RunState.Paused`. `RunController.Pause()` (only from Running) saves the clock's scale, sets it to 0 and switches the blade off, so nothing flies, spawns, is cut or counts, and the trail does not draw; `Resume()` puts the scale back; `ReturnToMenu()` from a pause resumes first and then ends the run as a quit, so a best score is kept.
- **Back now pauses during play** (and resumes in the pause). Day 7's rule, "during play it does nothing", existed only because there was no pause; the Day 7 tests that asserted it were changed on purpose.
- **The pause screen is its own panel** (`UiPanel.Pause`, one panel per state still holds), so the HUD is hidden while paused. A dim sheet, PAUSED, RESUME and MENU.
- **A swipe that starts on the pause button is still lost.** The blade ignores a touch that starts on something the pointer can hit, so a button is a press. It is small and in a corner; kept by design.
- `Time.timeScale` is still never touched: pausing is the gameplay clock's scale.

### QA fixes (before the merge)

- **A paused game does not close a chain.** The presenter skips the swipe-end and timeout checks while the run is Paused (not "while not counting": in the Ending state a chain may still close and show its word). The pending swipe-end stays set until play carries on, so the chain is announced once, after the resume, where its popup can be shown.
- **Popups wait while paused**, so a word is not seen rising over the pause card. They run on real time otherwise, as before, so a hit-stop still does not freeze them.
- **The run pauses when the app goes to the background and never resumes by itself.** `OnApplicationPause(true)` calls `Pause()`, which only acts from Running. Coming back shows the pause card and the player chooses. Focus events are not used: the Editor and some phones lose focus for reasons that are not leaving the game.

### Setup and tests

- **The UI parts of Day 8 are in `UiBuilder`**, not in a second pass: the gauge, the pause panel and the Game Over breakdown are part of Day 7's prefabs, and a later Day 7 run must not undo them. `RunDay8` is `ScoringBuilder` and `UiBuilder` together.
- **Day 7's tests of scores changed where the swipe went through the middle of the apples.** Those swipes are now Clean Cuts and chains, worth more than 1 point. The UI tests that are about screens now swipe 0.3 above the centres (still a clean cut of the fruit, not a Clean Cut), and the run test checks the breakdown. The allocation test keeps the centred swipe on purpose,
  so Clean Cuts, PERFECT EDGE and the streak are in the path that must allocate nothing.
- **The glint is a placeholder picture** made by code like every other picture, in `ScoringTextureGenerator`.

## Phase 1 review (end of Day 7)

Phase 1 was the loop: launch, blade, cut, bombs, Freshness, score, menus, an APK. It is all there and tested. It has not been played on a phone.

### What is solid

- **Pure logic with tests around it.** Freshness, slow motion, spawn rules, the score pipeline, the panel map, back rules, count-up, safe area, the
  build version and signing are plain C# with no engine types in their logic, and each has its own tests, including failure cases.
- **Events and pools.** One typed bus, no singletons beyond `GameManager` and `ServiceLocator`, everything in play comes from a pool, and `ReleaseAll`
  plus the "twenty runs, no drift" test mean a restart never leaks and never reloads the scene.
- **The allocation tests.** Every system that runs per frame has one, and they have already found three real things (TextMeshPro per text change, PrimeTween on a hidden target, a pool that was too small for two cuts at once).
- **Time.** All reads of `Time.unscaled*` are in `FrameTime` (audited by grep on Day 7: nothing else reads them), `Time.timeScale` is never touched, and tests run on exact frames.
- **Setup and tooling.** Every setup runs in batch mode, is idempotent (checked by hashing every asset twice), and the compile treats any warning in our code as an error.
- **Save.** A versioned file with a migration step that keeps what the player had, tested from a real v1 file.

### What is fragile

- **Two sources of truth for "where are we".** `GameManager.State` and `RunController.State` can disagree (Paused exists in one and not the other), and the router has a
  second path for a scene with no manager. Both paths are tested, but every new state has to be added in both.
- **`Gameplay` and `UI` know each other.** `FreshnessPresenter` hands to `LeafMeter` and `HudView` reads `RunController`, in one assembly. It compiles and is clear today. Phase 2 should
  put what the HUD needs behind the events (`ScoreChanged`, `FreshnessChanged`, `RunStarted`) and split the assembly.
- **Every Game-scene test needs `QuietScene`.** A new test that forgets it gets a menu in the way or a run that ends under it. It is documented and one call, but easy to miss.
- **TextMeshPro allocates on every text change** (about two small objects). The score changes on every cut and Freshness on every miss, so **this breaks "zero allocations per frame in play"
  for the HUD**. It is once per event, not per frame, and may be Editor only, but it is unchecked on a phone. The likely fix is a small digit renderer made of pre-built sprites.
- **`TemporarySpawner` is still the Day 3 rhythm** (a launch every 0.8 s) until the wave design on Day 9. Pace and difficulty are not designed yet.
- **No pause.** The pause button is a placeholder and Back does nothing during play, so a player cannot leave a run except by losing it.
- **Setup order matters.** Day 7 needs Day 6's scene objects and Day 6 no longer makes the meter. Each setup throws a clear message if its input is missing, but a fresh project needs them in order.
- **The save writes on the main thread** when a run ends. It is a small file, but nobody has timed it on a phone.
- **Every feel number is a guess.** Freeze, stun, shake, drains, refills, bomb chance, punch size, count-up time, button delay, leaf lean: none has been felt on a device.

### Refactors done now

- Deleted `RunController`'s temporary auto-start and its test workarounds; a run starts from the Play button (or `StartRun`).
- Moved every HUD piece out of `FreshnessPresenter` into `LeafMeter`; the presenter has the rules and the music only.
- One place hides the panels for game tests (`QuietScene.HideUi`) and one shows them (`GameSceneDriver.ShowUi`).
- `RunController.ReturnToMenu` makes Retry and Menu one call each, and `RunResult` carries what the game over screen needs.
- Audited `Time` reads (clean) and checked the canvas, event system and raycast flags with EditMode tests so the blade can't lose swipes to a label.

### To do before Phase 2

- Split the HUD from gameplay by events only, then into its own assembly.
- A real pause (state, button, Back) and the `GameManager`/run state sharing one definition.
- A non-allocating number renderer, or proof from a phone that TextMeshPro's garbage doesn't matter.
- Put a `LoadViaGameManager` helper into `GameSceneDriver` (the UI tests build it themselves) and give the runs a result builder (`RunResult.From`) so `RunController.Finish` shrinks.
- Play it on a phone and write down which numbers are wrong.
