# Custom Story Maker

Build a 3D place, fill it with people, decide what happens, then play it. Everything is made inside the running app.

## Start

1. Open the project in **Unity 6000.7.1f1** (Unity 6.7).
2. Press **Play** (or `F9`).
3. Pick **Start from the sample** or **Start from a horror story** to see a finished story, or **New story**.

To make a standalone app: **Story Maker > Build for this computer...**

## What you can make

| | |
|---|---|
| **Places** | 24 furnished settings: haunted house, forest, rainy neon street, subway station, gas station, supermarket, hotel, hospital, city street, stormy penthouse, shooting range, space station, moon base and more. Pick one for a new scene (**...** > **New scene**) or drop it in from **Set pieces**. |
| **Land** | Shape the ground with brushes: raise, lower, smooth, flatten, slopes. Paint it, add water, or start from ready-made hills, mountains, a river valley, an island or dunes. Objects move with the ground. |
| **Buildings** | 114 shapes and 411 smaller set pieces: houses, castles, shop fittings, furniture, food, cigarettes (lit or unlit, with or without smoke), neon signs and holograms, horror props, vehicles, spacecraft, weapons, nature and fantasy props. Group shapes and save them as your own pieces. |
| **Characters** | Male and female base with real body proportions. Sliders, hair, clothes, a space suit, colours, plus any shape stuck to any body part. |
| **Weapons** | 21 ready-made guns, bows and blades. Change their damage, reach, ammo and sound, or build your own out of shapes (**Story** > **Weapons**). |
| **Fights** | Everyone has health. Characters can attack on sight, fight back, run away or help the player. "Try again" goes back to the last checkpoint. |
| **Horror** | A haunted house, a pale woman who hunts the player, creepy props, and a flashlight (**Story settings** > **Has a flashlight**): with it off, enemies notice the player from half as far. The horror story uses all of it. |
| **Sky** | Time of day, weather and fog, or open space with a planet of your choice. Each scene has its own gravity. |
| **Triggers** | Areas that run steps when the player walks in, leaves or presses E. Also timers, scene starts, conditions, and someone being hurt, defeated or shot at. |
| **Steps** | Dialogue, animations, characters appearing, spawning, moving, camera shots, weather, lightning, sounds, items, taking and giving health, attacks, explosions, boss bars and more. |
| **Cutscenes** | Take control of a camera and fly it: the move is recorded and plays back in the story. Put it in a **Cutscene** step to lock the controls and add black bars. |
| **Moving props** | Drive or fly any prop and it repeats what you did, such as a car driving by. Play it from a trigger with the **Recorded move** step, or let it loop by itself. Wheels and rotors turn. |
| **Driving** | Cars, trucks and vans can be driven: walk up and press E. Any prop can be made drivable, with its own top speed and motor sound. Stories can put the player at the wheel, check whether they are driving, and traffic waits for them. |
| **Choices** | Any number per dialogue. Each runs its own steps, can set off another trigger, and can have conditions. |
| **Extras** | Several scenes, variables, items, objectives, multiple endings, share codes, undo, autosave. |

## Controls

| Building | |
|---|---|
| Look / fly | Right-drag / right-drag + `WASD` |
| Move, rotate, scale | `W` `E` `R` |
| Place several | Hold `Shift` while clicking |
| Turn while placing | `R` |
| Group / ungroup | `Ctrl+G` / `Ctrl+Shift+G` |
| Edit one part of a group | Double-click it |
| See inside (hide roofs) | `T` |
| Play from start / from here | `F5` / `F6` |

| Shaping the land | |
|---|---|
| Start / stop | `L`, or **Land** in the toolbar |
| Use the brush | Drag |
| Pick a tool / brush size | `1`-`7` / `[` `]` |
| The opposite / smooth | Hold `Shift` / `Ctrl` |

| Recording a camera | |
|---|---|
| Start / stop | `R` |
| Look, move, up / down | Mouse, `WASD`, `E` / `Q` |
| Zoom | Scroll |
| Fast / slow | `Shift` / `C` |
| Leave without saving | `Esc` |

| Recording a prop | |
|---|---|
| Start / stop | `R` (stop back at the start to make a loop) |
| Drive: go, steer | `W` / `S`, `A` / `D` |
| Fly: move, up / down, turn it | `WASD`, `E` / `Q`, hold right mouse |
| Fast / slow | `Shift` / `C` |
| Leave without saving | `Esc` |

| Playing | |
|---|---|
| Move, run, jump | `WASD`, `Shift`, `Space` |
| Use | `E` |
| Flashlight, if you have one | `F` |
| First / third person | `V` |
| Attack / aim | Left mouse / right mouse |
| Pick a weapon / reload | `1`-`9` or `Q` / `R` |
| Pause | `Esc` |

| Driving | |
|---|---|
| Get in / out | `E` |
| Go, brake and reverse, steer | `W` / `S`, `A` / `D` |
| Handbrake | `Space` |

Gamepads work while playing.

## Code

`Assets/StoryMaker/`

- `Core`: story data, logic, meshes, sounds. No scene objects, covered by the tests.
- `App`: the 3D world, play mode, editor tools and interface (`App/UI`).
- `Tests`: run from **Window > General > Test Runner > EditMode**.

To add a new step, add one entry in `Core/ActionCatalog.cs` and one case in `App/PlaySession.cs`. Its settings appear in the editor by themselves.
