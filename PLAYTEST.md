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

## Day 2

There is nothing to slice yet. These checks are about how the blade looks and feels. They take about
ten minutes. Start from `Boot.unity` each time.

1. **Swipe:** press Play, hold the left mouse button and move quickly. A yellow trail should follow the
   pointer, thin out, turn orange and pink, and fade within a fifth of a second.
2. **Re-touch:** swipe on the left, let go, then quickly swipe on the right. No line may join the two.
   Try this at least ten times.
3. **Curves and corners:** draw fast circles and zigzags. Curves should look round, with no gaps.
4. **Stop:** swipe, then hold the pointer still. The trail should shrink to nothing without flickering.
5. **Debug view:** while playing, select **Gameplay > Blade** in the Hierarchy and tick
   **Blade Debug Draw**. Turn on **Gizmos** in the Game view. Text at the top left shows samples, speed
   and cutting. Red lines mark what cut: a fast swipe draws them and a slow drag doesn't. With a mouse,
   expect no more than one sample per frame while moving.
6. **Touch in the Editor:** stop, switch the Game view to **Simulator**, and press Play. Swiping should
   work the same.

**On a phone, once there is a build:** does the trail keep up with your finger? Does a normal flick
always cut, and a slow drag never? With the debug view on, does the counter go above 1 in a fast swipe?

To tune the feel, change `Assets/_Project/ScriptableObjects/BladeSettings.asset` while playing. Start
with **Min Cut Speed** and **Trail Lifetime**. Changes to this asset stay after you stop.
