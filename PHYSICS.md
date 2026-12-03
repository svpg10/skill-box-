# Skill Box rope motion

The desktop pin and rope are now one coupled position-based simulation. The former independent spring bounce and sliding rope anchor have been removed.

- 20 linked rope segments, with a fixed top attachment.
- A weighted pin body attached to the last segment; its rotation follows the simulated body position.
- Gravity, damping and distance constraints solved at a fixed 240 Hz, independent of the display rate.
- Mouse capture grabs the pin immediately. Dragging and release carry the measured pointer velocity; holding still before release adds no preset kick.
- Strong input is bounded, and extra constraint iterations keep the rope within the tested 2% link-extension tolerance.
- The solver sleeps once settled and wakes on interaction. The rope overlay covers its reachable envelope rather than the whole monitor.

Downward pulling adds a bounded extension to the shared rope length. On release, damped tension restores that length through the linked constraint solver, producing vertical recoil without moving the top attachment or changing the saved hanging height. The reachable overlay includes the full pull allowance.

Controls: pull down and release to bounce, drag/flick to play, Shift-drag to relocate the top anchor and set the hanging height, click to open the skill notebook, Shift+F9 to show/hide. The notebook still shows short skill summaries only.

The animated preview is rendered with the app's actual RopePhysics, CordDrawing and PendantArt classes. No independently keyframed bounce is used for the preview.

Verification.txt records 65 checks, including downward extension, recoil crossings, bounded link stretch and return to the original height, including fixed-anchor behavior, slack curvature, release momentum, held release without a fake impulse, 60/144 Hz equivalence, violent cursor movement, desktop contacts, sleep/wake and existing app flows. Native mouse input and Shell hotkey activation could not be exercised on the user's live desktop in this build session.

Behavior reference: https://github.com/santhoshjanan/Hangly and https://www.sharancreatedthis.in/products/hangly . This implementation was written for Skill Box using the public description of segmented rope physics.

