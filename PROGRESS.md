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
- Day 2 work order.
- Audio and haptics are silent stand-ins until their own days.
