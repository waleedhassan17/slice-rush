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
