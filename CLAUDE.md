# Slice Rush — project rules for Claude Code

## The game
Slice Rush (code name only; the store name is chosen on Day 29) is an ORIGINAL mobile fruit-slicing arcade game in the genre of Fruit Ninja.
Never use Fruit Ninja's name, characters, art, sounds, fonts, UI layouts or text, or
its signature designs: three-strike X marks, Classic/Arcade/Zen rules and timings,
Freeze/Frenzy/Double Points bananas, the mash-it pomegranate, random +10 criticals,
"N Fruit Combo" text, slice-a-ring menus, ninja/dojo/sensei themes. When a design
feels close to the original, change it and log the difference in ORIGINALITY.md.
Players swipe to slice fruit launched from below the screen. Bombs punish. Modes:
Survival (Freshness meter), Rush (time attack, Charms), Calm (no clock, Flow score), plus later
Daily Challenge and Missions.

## Tech stack
- Unity 6.7 LTS, URP, C# only. Android first (landscape, IL2CPP, ARM64), iOS later.
- New Input System (EnhancedTouch on device, mouse in Editor). TextMeshPro. PrimeTween (OpenUPM, zero-allocation tweens).
- Unity Test Framework: EditMode tests for logic, PlayMode tests for gameplay.
- Target 60 fps on a 4 GB RAM Android phone. Zero GC allocations per frame in play.

## Unity command line (the Editor must be closed)
- UNITY = path in .claude/unity-path.txt (for example
  "C:/Program Files/Unity/Hub/Editor/6000.7.xf1/Editor/Unity.exe").
- Compile check:  "$UNITY" -batchmode -nographics -projectPath . -quit -logFile Logs/compile.log
- EditMode tests: "$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/edit.xml -logFile Logs/edit.log
- PlayMode tests: same with -testPlatform PlayMode and Logs/play.xml
- Run a setup method: "$UNITY" -batchmode -nographics -projectPath . -executeMethod SliceRush.EditorTools.DaySetup.RunDayN -quit -logFile Logs/setup.log
- After every run, read the log and fix every error and warning you caused.

## Architecture
- Folders: Assets/_Project/{Scripts,Editor,Prefabs,ScriptableObjects,Scenes,Art,Audio,UI,Tests}.
- Assembly definitions: SliceRush.Runtime, SliceRush.Editor, SliceRush.Tests.EditMode,
  SliceRush.Tests.PlayMode.
- Namespaces: SliceRush.Core, .Gameplay, .UI, .Audio, .Data, .Services, .EditorTools.
- Data lives in ScriptableObjects. Pure logic (scoring, combos, lives, difficulty,
  economy) lives in plain C# classes with no UnityEngine dependency where possible.
- Systems talk through a typed EventBus or C# events. No FindObjectOfType or
  GetComponent in Update. No singletons except GameManager and ServiceLocator.
- Everything spawned during play comes from object pools.
- GameManager state machine: Boot, Menu, Playing, Paused, GameOver.

## Editor automation (important)
I do as little manual Editor work as possible. For anything that needs prefabs,
scenes, materials, ScriptableObject assets or UI, write an Editor script under
Assets/_Project/Editor that creates or updates it idempotently (safe to run twice)
and expose it as menu item "Slice Rush/Setup/Day N" plus a static RunDayN() method
for batch mode. Use placeholder primitives and generated materials when art is missing.

## Daily Protocol (follow it every session)
1. Read PROGRESS.md and DECISIONS.md. Run the compile check and all tests first; fix
   anything broken before starting new work.
2. Make a plan that maps every deliverable in today's work order to files and tests.
3. Build deliverables in order. After EACH one: compile check, run tests, fix errors.
4. Write the Editor setup script for the day and run it in batch mode.
5. Write all tests the work order asks for, plus any you think are missing.
6. Self-review the diff: leaks from unsubscribed events, pooled objects not reset,
   allocations in Update, magic numbers that belong in a ScriptableObject.
7. Do not stop until every Definition of Done item is checked. If you are truly blocked,
   write why in PROGRESS.md under Blocked and continue with the next item.
8. Update PROGRESS.md (Done, Known bugs, Next) and DECISIONS.md (choices and why).
9. Write a PLAYTEST.md section for today: what I should test by hand in the Editor.
10. git add, commit "day-NN: <summary>", tag day-NN.

## Style
- Complete files only. XML doc comments on public APIs. [SerializeField] private fields.
- Tunable numbers go in ScriptableObjects or a const block with a comment.
- Never delete or rewrite existing features unless the work order says so.
