# Wickwarden

A first-person horde shooter about keeping one candle lit. By day you shop, set traps and plan. At night the Hollow come out of the woods, climb the walls and try to put the Great Candle out.

![A night in the village](Docs/night.jpg)

Made in Unity 6, with models built and rigged in Blender. It renders at low resolution on purpose.

## What is in it

- The village: six nights, seven kinds of Hollow and the Gloom King at the end. Beat him, climb the tower and raise the flag, or keep going for as long as you last.
- The Old Wood, which opens once the village is safe: a woodcutters' camp with its own nights, Briars that come in packs, moths that fly over your walls, and the Antlered One.
- Nine weapons with three upgrades each, bombs and four traps.
- Forty skills to pick from as you level up, and 24 relics to find.
- Five wardens with their own start, 27 achievements and a book that fills in as you meet things.
- You can climb anything you can see the top of. So can they.
- English and Spanish, keyboard and gamepad, and options for text contrast, field of view, shake and sprint.

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Traps in front of the gate](Docs/traps.jpg) |
| ![The peddler](Docs/shop.jpg) | ![Level up](Docs/level-up.jpg) |

![The Gloom King](Docs/gloom-king.jpg)

| | |
|---|---|
| ![The Old Wood by day](Docs/old-wood.jpg) | ![The Antlered One](Docs/antlered-one.jpg) |

## Controls

| | Keyboard and mouse | Gamepad |
|---|---|---|
| Move, look | WASD, mouse | Sticks |
| Fire, reload | Left click, R | Right trigger, X |
| Jump and climb | Space | A |
| Sprint | Shift | Left stick click |
| Bomb, shove | G, V | Left bumper, right stick click |
| Use | E | X |
| Your warden | Tab | Select |
| Pause | Esc | Start |

Number keys or the wheel change weapon.

## Running it

Open the project with Unity 6000.3.15f1, load `Assets/Wickwarden/Scenes/Village.unity` and press Play. `Wickwarden > Build Windows` makes a build.

The rules live in `Scripts/Core`, with no Unity types in them, and have their own tests in the Test Runner.

## Next

Mines, cemetery and cathedral, with their own Hollow and bosses.
