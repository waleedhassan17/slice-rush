# Originality log

Slice Rush shares a genre with Fruit Ninja, but nothing else. This file records anything that could come
close, and what we did to keep it different.

| Day | Element | Risk | What we do instead |
|---|---|---|---|
| 2 | Blade trail | Any slicing game shows a trail behind the finger, and Fruit Ninja's blades are well known | Our own shader and shape: a citrus glow from yellow through orange to magenta with a round, glowing tip. No blade design, name or colour scheme is taken from Fruit Ninja |
| 3 | Fruit thrown up from below the screen in arcs, sometimes in groups | This is the core of the genre, and Fruit Ninja is the best-known example | Our arcs come from our own solver: a peak band measured against the screen height, a cap on sideways speed, and the safe area. There is no "combo" text or sound for groups, and no fruit art, launch sounds or screen-shaking from the original. The placeholder is an orange ball with a green block. The temporary 0.8 s rhythm is replaced on Day 9 by our own wave design |
| 4 | Fruit that falls apart in two halves with a spray of juice | This is the core of the genre, and Fruit Ninja is the best-known example | The halves come from our own `MeshHalver`, which cuts a mesh by a plane and fills the cut with a flat face for the flesh. Both faces turn toward the camera on a tilt we chose. The juice is our own particles with a soft dot and a small shader. There is no slash image, no splat sprite, no slice sound, no "combo" text and no screen flash. Hit-stop is off by default |
