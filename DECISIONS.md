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
- **The cost of the first play** of each burst is described in PROGRESS under Known bugs.

### MeshHalver

- **Vertices within a tiny distance of the plane are moved onto it.** The built-in sphere's equator is about 1e-9 off
  the plane, and cutting there made slivers of triangles that broke the cut face's orientation.
- **The cut face is the last submesh,** with its own vertices (so its normal is the plane's) and UVs fitted to the
  outline's bounds, so a round flesh picture always meets the edge.
- **A mesh and a plane that don't meet give no halves.** The tool says so, and the setup refuses to continue.

### Tests

- **Gravity decides what a test can check.** A fruit held still with no gravity gives halves that never fall off the
  screen, so the tests that need halves to leave (500 slices, the real arc) use a fruit that is dropped or thrown.
- **The allocation test plays every burst once first,** for the reason in PROGRESS.
