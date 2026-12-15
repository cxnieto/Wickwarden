# Wickwarden

Top-down twin-stick arena game in Unity. You are a little candle warden keeping the Great Candle alive in a crypt while shades pour in through four gates.

- Crawlers go for whoever is closest, moths fly straight at the candle, spitters keep their distance and lob bile, brutes soak up sparks.
- Every fifth wave the Gloom King shows up, fires rings of bile and calls in more crawlers.
- Shades drop wax. Between waves you spend it at the candle on hotter sparks, faster fire, speed, health, piercing shots or mending the candle.

Hold ten waves to win, then keep going for an endless night. If the warden falls or the candle goes out, the run is over.

## Controls

- WASD or left stick: move
- Mouse or right stick: aim
- Hold left click or RT: shoot (the right stick also fires when pushed)
- Space, right click or LB: dash (brief invulnerability)
- Esc or Start: pause

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Wickwarden/Scenes/Crypt.unity` and press Play.
`Wickwarden > Build Scene` rebuilds the crypt and `Wickwarden > Build Windows` makes a build. The tests cover wave makeup, scaling and upgrade costs. In the editor, F5 jumps to the first boss wave.
