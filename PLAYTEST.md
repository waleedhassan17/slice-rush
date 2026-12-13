# Playtest

## Day 1

There is no gameplay yet. These checks confirm the foundation works on your computer. They take
about five minutes.

1. **Open the project** in Unity 6000.7.0f1. The Console should show no errors and no warnings
   from `Assets/_Project`.
2. **Boot:** open `Assets/_Project/Scenes/Boot.unity` and press Play. The Hierarchy should switch to
   the Game scene within a second or two. You should see a plain dark blue screen, with
   **GameManager** listed under DontDestroyOnLoad.
3. **Play again:** stop and press Play a second time. It should behave the same, with no errors.
4. **Screen shapes:** open `Game.unity`. In the Game view, try 16:9, 19.5:9 and 20:9 landscape. The
   blue should fill the screen with no gaps at the edges.
5. **Setup menu:** run **Slice Rush > Setup > Day 1**. It should finish without errors, and
   `git status` should show nothing new.

If something looks wrong, note which step it was and copy the first red line from the Console.
