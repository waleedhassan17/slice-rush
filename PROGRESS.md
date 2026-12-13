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
