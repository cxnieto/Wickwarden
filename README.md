# Wickwarden

A first-person horde shooter about keeping one candle lit. By day you shop, set traps and plan. At night the Hollow come out of the woods, climb the walls and try to put the Great Candle out.

[**Download for Windows**](https://github.com/cxnieto/Wickwarden/releases/latest): unzip it and open the game, there is nothing to install.

![A night in the village](Docs/night.jpg)

Made in Unity 6, with models built and rigged in Blender. It renders at low resolution on purpose.

## What is in it

- Five places with six nights each: the village, an old wood, a mine, a graveyard on a hill and the cathedral where the first candle was lit. Each one has its own people, its own music and somebody in charge of it.
- Fourteen kinds of Hollow. Some climb, some fly, some dig, some have to be put down twice.
- Three other ways to play: an endless night, a Night of the Day that is the same for everybody, and the five bosses in a row.
- Nine weapons with three upgrades each, bombs and four traps.
- Forty skills to pick from as you level up, and 24 relics to find.
- Five wardens with their own start, 40 achievements, 35 letters and a book that fills in as you meet things.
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
| ![The Foreman and his shift](Docs/foreman.jpg) | ![The Sexton on the hill](Docs/sexton.jpg) |

![The First Keeper in the cathedral](Docs/first-keeper.jpg)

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

Number keys or the wheel change weapon. Every key can be changed in Options.

## Running it

Open the project with Unity 6000.3.15f1, load `Assets/Wickwarden/Scenes/Game.unity` and press Play. Opening one of the five places and pressing Play works too. `Wickwarden > Build Windows` makes a build.

- `Scenes`: one scene per place, plus `Game`, which stays loaded and brings the others in and out.
- `Data`: one asset per weapon, Hollow, skill, relic, trap, warden and place. Damage, prices and the light of each place are changed there.
- `Prefabs`: everything that stands, walks, flies or gets picked up.
- `Scripts/Core`: the rules, with no Unity types in them. They and the scenes have tests in the Test Runner.

After moving things around in a place, `Wickwarden > Bake Ground` redraws the paths and the shade under them.
