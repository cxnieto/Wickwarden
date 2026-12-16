# Wickwarden

First-person horde shooter in Unity with a low-res horror look. By day you spend wax at the Great Candle. By night the Hollow walk into the village and try to put it out.

- Shamblers go for the candle, runners and leapers come for you, spitters keep their distance and brutes soak up shots.
- Headshots do double damage. The pistol and shotgun share the same box of shot; the snuffer needs none.
- On nights five and ten the Gloom King shows up. He slams, calls in more shamblers and fires a beam you can break by putting a house between you.

Survive ten nights to win, then keep going for as long as you can. The run ends if you fall or the candle goes out.

## Controls

- WASD and mouse: move and look
- Left click: fire, R: reload
- 1, 2, 3 or wheel: pistol, shotgun (once bought), snuffer
- G: bomb
- Shift: sprint, Space: jump
- E: shop (day, near the candle), F: begin the night
- Esc: pause

A gamepad works too: B opens the shop next to the candle, and the night starts from its menu.

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Wickwarden/Scenes/Village.unity` and press Play.
`Wickwarden > Build Scene` rebuilds the village and `Wickwarden > Build Windows` makes a build. The tests cover night makeup, shop prices, stat scaling and terrain height.

In the editor, during the night: F5 jumps to night five, F6 toggles invulnerability, F7 clears the Hollow around the King.
