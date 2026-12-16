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

