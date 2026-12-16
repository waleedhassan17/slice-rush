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

## Day 3

Fruit launches now. These checks are about how it looks and feels, and take about ten minutes. Start from
`Boot.unity` each time.

1. **Setup:** run **Slice Rush > Setup > Day 3**. It should finish without errors. Run it a second time:
   `git status` should show nothing new.
2. **Launching:** press Play. Orange balls should fly up from below the screen about once a second, sometimes two or
   three together. Each should rise in a smooth arc, peak between a little over half way up and near the top of the
   screen (55 to 85 percent of its height), and fall back out of the bottom. None should leave through the left or right side.
3. **Spin and size:** each ball should turn, which you can see from the small green block on it. Sizes should
   differ a little, and the directions of spin should be mixed.
4. **Screen shapes:** in the Game view, try 16:9, 20:9 and 4:3. The arcs should always stay inside the sides.
5. **Pools:** in the Hierarchy, look under **Pools > Pool Fruit**. There should be 24 balls, and the ones in the air
   are the active ones. The Console should not say a pool "ran out of objects".
6. **Gameplay speed:** while playing, select **Systems > GameplaySystems** and drag **Scale** on **Gameplay Clock**.
   0.25 should be slow motion. 0 should freeze the balls in mid air. The blade trail should still behave normally,
   because it doesn't use gameplay time. Put it back to 1.
7. **Debug view:** while playing, tick **Launch Debug Draw** on the same object and turn on **Gizmos** in the Game
   view. You should see a green frame (the area a launch may use), two yellow lines (the band the peaks fall in), a
   cyan arc and a small circle at the peak for each ball, and a red circle the size of each ball. A magenta
   square should stay inside its ball all the way along. Text at the top left, under the blade's, shows how many
   are in play.
8. **Repeatable runs:** set **Seed** on `TemporarySpawnerSettings` to 5 and press Play twice. The first few launches
   should be the same both times. Set it back to 0.

**On a phone, once there is a build:** are the arcs long enough to swipe at comfortably? Is one launch a second too
quick or too slow? Do three at once look fair? Does a fruit ever launch under the notch?

To tune it, change `Assets/_Project/ScriptableObjects/LaunchSettings.asset` while playing. Start with **Gravity**
(lower is floatier, and gives more time to swipe), **Min/Max Apex Fraction** and **Max Horizontal Speed**. The timing
of launches is in `TemporarySpawnerSettings.asset`. The number of fruit made in advance is in `PoolConfig.asset`.

