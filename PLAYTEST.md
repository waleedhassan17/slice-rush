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


## Day 4

Slicing works now, so this is the first day you can play. The tests prove where the halves go and how they are turned,
but not how it looks, so this is mostly about looking. About fifteen minutes. Start from `Boot.unity` each time.

1. **Setup:** run **Slice Rush > Setup > Day 4**. It should finish without errors. Run it a second time: `git status`
   should show nothing new.
2. **Cut every way:** press Play and swipe through fruit sideways, up, down and diagonally, in both directions. Each
   fruit should split in two, along your swipe, and the halves should move apart at a right angle to it.
3. **The flesh:** while the halves fall, you should see the pale cut face of each, turned toward you. At no angle
   should you see the inside of the half as a hollow or the cut face facing away. Do they tumble in a way that looks
   natural, or too fast or too slow? (**Half Tilt** and **Half Tumble Speed** in `SliceSettings.asset`.)
4. **Taps and slow drags:** tap on a fruit, and drag over one slowly. Neither should cut it.
5. **Barely touching:** swipe so you only brush the edge of a fruit. It shouldn't cut. Swipe just inside the edge and
   it should.
6. **Fast and from the edge:** start a swipe on a fruit and drag out. It should cut. Enter a fruit and lift your finger
   inside. It should cut too.
7. **Several at once:** swipe through two or three fruit in one stroke. All should cut, none twice.
8. **Juice:** each cut should splash a puff, a spray along your swipe, and a few drops that fall. They are orange
   until Day 5. Is it too much, too little, or hard to see? (**Burst / Spray / Droplet Particles** in `SliceSettings`.)
9. **Halves can't be cut:** swipe through falling halves. Nothing should happen to them.
10. **Hit-stop:** tick **Hit Stop Enabled** in `SliceSettings.asset` and cut some fruit. There should be a tiny
    hitch in the fruit's movement at each cut but the trail should not stop. Is 30 ms (**Hit Stop Seconds**) too much?
    Leave it off if you don't like it.
11. **Pools:** under **Pools** in the Hierarchy, look at **Pool FruitHalf** (24) and **Pool JuiceBurst** (8). Cut fruit as fast as
    you can for twenty seconds. The Console should not say a pool "ran out of objects".
12. **Mesh tool:** select a mesh in the Project window, such as `PlaceholderFruit_Left`, and run **Slice Rush > Tools >
    Halve Selected Mesh**. It should save `_Left` and `_Right` next to it.

**On a phone, once there is a build:** does a quick flick always cut what you aimed at? Does a fruit ever cut when you
didn't touch it, or not cut when you clearly did? Does the juice shader look right on the phone?

The fastest things to change are in `Assets/_Project/ScriptableObjects/SliceSettings.asset`.

## Day 5: fruit variety

Run **Slice Rush > Setup > Day 5** if you haven't (it is safe to run again), open the **Game** scene and press Play.
Nothing about how this looks has been seen by eye yet, so please look closely.

1. **Eight fruit:** let it run until you've seen apple, orange, lemon, lime, watermelon, kiwi, plum and peach. Can you tell
   each one from its shape and colour alone, at the speed they fly? Is the lime too like the kiwi, or the plum too like the
   apple? (The skins and shapes are made in `Editor/FruitSpec.cs` and `FruitTextureGenerator.cs`.)
2. **Size:** switch on **Launch Debug Draw** (on GameplaySystems) and **Gizmos** to see each fruit's hit circle. Does every fruit look about
   the size of its circle? The lemon is narrower than its circle across the middle on purpose.
3. **Flesh:** cut one of each. The cut face should show seeds in the apple, segments in the orange, lemon and lime, a green
   ring and seeds in the kiwi, a stone in the plum and peach, and a red middle with black seeds in the watermelon. Are
   they readable at the speed they fall? Is the rind the right colour?
4. **Juice:** the burst should match the fruit's colour (orange for the orange, pale yellow for the lemon, red for the
   watermelon, and so on). Is the watermelon's bigger splash too much?
5. **Stains:** each cut should leave a stain on the background, just behind where you cut, tilted along your swipe, in
   the juice's colour, fading over about 3 seconds. Do they look like juice, or like blobs? Are they too big, too strong or
   too distracting? (**Splatter** numbers in `SliceSettings.asset`: **Cap** 24, **Fade Seconds** 3, **Start Alpha**,
   **Min Scale**, **Max Scale**.) Cut a lot quickly. There should never be more than 24, and the oldest should disappear first.
6. **The watermelon:** it should be the biggest, slightly slower and come up about half as often as the others. Does that
   feel right, or is it a nuisance?
7. **Stems:** watch a fruit with a stem (the apple, the plum) at the moment it is cut. The stem is on the top half, and may
   seem to jump. How bad is it?
8. **The catalog:** click `Assets/_Project/ScriptableObjects/FruitCatalog.asset` and press **Validate**. It should list each
   fruit's chance (about 13% each and 7% for the watermelon). Now clear the **Whole Mesh** of one fruit in the Project
   window and press Validate again: it should name the fruit and what is missing, and Play should refuse to start the
   spawner with one clear message in the Console. Put the mesh back afterwards.
9. **Weights:** set a fruit's **Spawn Weight** to 0 and it should never come up. Set it to 5 and it should be most of what
   you see. Change it back.
10. **Your own model (optional):** put a closed `.obj` or `.fbx` of a fruit in `Assets/_Project/Art/Fruits/Source`,
    run Setup > Day 5 and add the new `FruitData` if it isn't in the catalog already. Is it the right size? Does it
    cut cleanly?

**On a phone, once there is a build:** are 24 stains and the juice smooth at 60 frames a second? Does the first cut hitch?

The fastest things to change are the numbers in each `FruitData` (`Assets/_Project/ScriptableObjects/Fruits`) and in
`SliceSettings.asset`.


## Day 6: bombs and Freshness

Run **Slice Rush > Setup > Day 6** if you haven't (it is safe to run again), open the **Game** scene and press Play. A run starts
by itself. Nothing here has been seen by eye yet: all of it was checked by tests and by two screenshots in `Logs/`.

1. **The meter:** the Freshness bar is at the top centre, full, with its number. Let fruit fall. A small fruit (lime, kiwi, plum)
   should take 12, a medium one 18 and a watermelon 25. Does the loss read at a glance? Is the number too small?
2. **The puddle:** a missed fruit should leave a purple-pink puddle rising from the bottom edge where it fell, fading over a
   second. Does it look like a bruise or like a blob? Too strong, too quiet? (`SurvivalRules.asset`, **Puddle** numbers.)
3. **Chains:** cut three or more fruit in one swipe. Freshness should go up by 4 for each, with the first three paid when the
   third is cut. Two in a swipe gives nothing, and neither do three in separate swipes. Is this easy enough to do? Is 4 too stingy?
4. **Low Freshness:** let it fall below 25. The bar should swell and shrink and the number turn orange. (The music does not
   darken yet: there is no music, only the hook.) Does it feel urgent without being annoying?
5. **The bomb:** it should be a dark spiky pod with pale-tipped spikes and a pulsing yellow glow, with a little spark at the
   fuse. Can you tell it from the fruit at once at full speed? Turn the screen to greyscale (or squint): is it still the bomb?
6. **Cutting a bomb:** the game should freeze for a quarter of a second, a ring should spread, the screen should shake, an
   explosion should burst, and Freshness should drop by 45. The trail should go grey and cut nothing for 0.6 s, then come back.
   Try to cut fruit during the stun. Is the freeze too long, the shake too much, the stun fair?
7. **Game over:** miss fruit until Freshness is 0, or cut a bomb at 45 or less. The screen should fade to a brown tint over
   0.8 s, everything should hang still, and the run should end. Can you swipe during it? (You shouldn't be able to.)
   Is the sepia convincing, or just a brown film?
8. **Starting again:** while playing, select **Systems > Survival** in the Hierarchy, right-click the **Run Controller**
   header in the Inspector and pick **Start Run**: everything should clear and a new run begin without the scene reloading.
   **Reset Run** clears and waits, **End Run (Quit)** ends it. (There is no restart button until the menus.)
9. **Bomb frequency:** no bomb in the first 5 s and never two in one burst in the first 30 s. After that, about one launch in twelve.
   Too many? Too few? (`SurvivalRules.asset`, **Bombs**.)
10. **Rules asset:** open `Assets/_Project/ScriptableObjects/SurvivalRules.asset`, right-click its header and pick **Validate**: the
    Console should say the rules are fine. Change a drain to 50 and see how the game feels. Put it back.

**On a phone, once there is a build:** is the blast smooth at 60 frames a second? Does the shake make you feel ill? Can you
see the bomb's glow in sunlight?

The fastest things to change are the numbers in `Assets/_Project/ScriptableObjects/SurvivalRules.asset`.


## Day 7: the first playable

Run **Slice Rush > Setup > Day 7** if you haven't (it is safe to run again), open `Assets/_Project/Scenes/Boot.unity` and press Play: **always start
from Boot**. Nothing here has been seen by eye yet: it was all checked by tests, and nothing has run on a phone. Press **F3** at any time to show the
frame-rate readout.

1. **The menu:** the title, a green **PLAY SURVIVAL** button and your best score should be on screen, and nothing should be moving. Is it clear what to
   press? Is the title readable? Press Back (Escape) in the Editor: nothing should happen (it quits only on a phone).
2. **Play:** press the button. The score (top left) should read 0, with BEST under it, and a green leaf with 100 on a dark pill at the top right, next to a
   dim pause button. Does anything cover the play area? Is the score big enough to read at a glance?
3. **The score:** cut a fruit. The number should jump by 1 and swell for a quarter of a second. Cut three in one swipe: it should go up by 3. Does the
   punch feel good or fussy? Is it too big or too small? (`HudView`: strength 0.28, 0.28 s.)
4. **The leaf:** miss some fruit. The leaf should empty from the top, lean to the left and turn from green to a dry brown. At 24 or less the whole
   thing should swell and shrink. Can you see how fresh you are without reading the number? Does it look like a leaf or like a blob? Is the number on its pill readable?
5. **Game over:** let Freshness run out, or cut a bomb at 45 or less. The sepia fades in as before, then a card should scale in over the dimmed screen with
   **BOOM!** or **WILTED** at the top and the score counting up from 0 for about a second. Beat your best (the first run always does): a gold **NEW BEST** seal
   should pop on the corner when the count finishes. Do the fruit sliced, accuracy and time look right? Is the count too slow or too quick?
6. **The buttons:** press **RETRY** straight away: for half a second it should do nothing. After that it should start a fresh run: score 0, a full upright
   leaf, no leftover fruit. Does the half second feel like a bug or like protection? Press **MENU** instead: you should be back at the title, with the new best.
7. **Back (Escape):** at the menu it does nothing in the Editor. On the game over card it should go to the menu. During play it should do nothing at all.
8. **A worse run:** play badly on purpose. The card should show `BEST` and your old best, and no seal.
9. **Debug readout:** press F3. A bar at the top should show frames a second, the slowest frame and the 1% low. Press F3 again: it goes away.
10. **Quality:** is anything blurry, clipped or too close to an edge? Rotate the Game view to a very wide and a very tall shape: do the panels stay on screen?

**On a phone (the first APK):** install it with `adb install -r Builds/Android/SliceRush-*.apk`.
- Does it start in the menu and stay at **60 fps**? Show the readout with a **three-finger tap**: how low does the 1% low go, and when (first cut, a bomb, the game over)?
- Is the **Back button** right on your phone (menu leaves the app, game over goes to the menu, play ignores it)?
- Does the leaf, the score or the pause button sit under a notch or a rounded corner? (The panels fit the safe area.)
- Can your thumb reach the buttons on the card? Is the blade as good on glass as it was in the Editor?
- Does the first cut hitch? Does the first game over hitch (the save is written then)?
- Does a three-finger tap show the readout without also cutting something?

The fastest things to change are `HudView` (punch), `GameOverPanel` (count-up, card and button times) and `LeafMeter` (lean, colours, swell). All are serialized fields on the prefabs in `Assets/_Project/Prefabs/UI`.


## Day 8: scoring depth, popups, the streak and the pause

Run **Slice Rush > Setup > Day 8** if you haven't (it is safe to run again; it also brings the Day 7 interface up to date), open `Boot.unity` and press Play.
**Nothing here has been seen by eye**: popups, the glint, the gauge, the pause card and the breakdown were checked by tests only. The numbers are all starting values in
`Assets/_Project/ScriptableObjects/ScoringConfig.asset` (and the five `Popups/*.asset` styles). Press **F3** for the frame readout.

1. **A Slice Chain:** launch a few fruit in a row (or wait for a burst) and swipe through three or more in one go. A green **SLICE CHAIN x3 +3** should appear near the middle of the cuts
   when the swipe ends; five fruit says **x5 +8**. Is "+3 for three" worth the effort? Is the popup easy to read and not in the way? Does a 0.25 s window feel fair, or do you
   lose chains you thought you made? (`ScoringConfig` > Chain window.)
2. **A Clean Cut:** aim for the **middle** of a fruit. A cut that passes within 15% of the radius of the centre gets a small **CLEAN CUT** word, +3 and a bright white star where it was cut.
   Is it hard to hit on purpose? On a phone 15% of an apple is a few millimetres: it may be far too hard, and then raise the fraction (`Clean cut fraction`, try 0.25 to 0.3).
   Is the star too small, too bright, or invisible against a pale fruit?
3. **PERFECT EDGE:** make three Clean Cuts in a row (a cut that is not clean, a bomb or a new run starts the count over; a miss does not). **PERFECT EDGE** should appear and the next
   cut's number include +15. Does it feel earned, or does it never happen?
4. **No-Drop Streak:** play 15 seconds without missing or cutting a bomb. The small leaf under BEST should fill up and at 15 s say **x1.5**, and a **STREAK x1.5** word should appear
   at the top. Keep going: x2 at 30 s, x2.5 at 45 s and no more. Then miss a fruit: it should drop **one** step (x2.5 to x2), not to x1; a bomb drops another. Is 15 s the right
   time? Is it too easy to hold on to the top step? Does the leaf read at a glance, or do you need the number?
5. **Do the multiplier and the chain stack as you expect?** At x2, a chain of 3 with three Clean Cuts should be worth double the whole of it. Watch the score jump: is it
   obvious *why* it jumped that much?
6. **Popups:** do a big swipe through five fruit through their middles. You should get 12 words. **Do they overlap?** Do any land far from the fruit that earned them (the chain word may
   end up lower on the screen when the middle is crowded)? Is the punch (they swell and shrink in) too much? Do they stay up long enough to read? Look at the screen edges too.
7. **The pause:** press the **II** button at the top right (it works now). The game should stop dead: fruit hang in the air, the trail stops, a dim card says **PAUSED** with RESUME and
   MENU. RESUME carries on from the same frame, and the streak did not run while it was paused. MENU leaves the run (a best score reached is kept). Press **Back (Escape)** during play: it pauses.
   Press it again: it resumes. Is the pause screen too dim, too bright, in the way?
   **Pause in the middle of things (added by the QA pass):** swipe through three or more fruit and press **II** while your finger is still down (or straight after): any popup on screen
   should freeze where it is, and after RESUME the **SLICE CHAIN** word should appear then, not be lost. **Put the app in the background** (the home button, or lock the screen) during play, then
   come back: the PAUSED card should be waiting, and the game should not have run on. It should not resume by itself.
8. **Game over breakdown:** finish a run that had chains and clean cuts. The card is wider now and has a box on the right: **Fruit, Slice chains, Clean cuts, Streak bonus**, and the
   four numbers add up to the big score. Do the names make sense? Is the box too small or crowded?
9. **Calm mode (later):** the streak is off there by design; nothing to check yet.
10. **Quality:** is anything clipped at the top or the edges, blurry or hard to read in the sun?

**On a phone:** is it still 60 fps when twelve popups, five glints and a chain happen at once (show the readout with a three-finger tap)? Does the first big chain hitch (the popup
pool is built before play, but the text mesh is made on first use)? Is the pause button easy to hit and hard to press by accident? Does a swipe that starts on it (it is lost) bother you?

The fastest things to change are `ScoringConfig.asset` (the window, the table, the 15%, the 15 s and the steps, the per-mode switches), the five `Popup_*.asset` styles (colours,
size, punch, rise, life) and `PopupSystem` (padding).

