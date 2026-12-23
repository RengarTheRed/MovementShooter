# Movement Shooter
A short first-person shooter about momentum. You're a super-guard who wakes up on a space station overrun by aliens. Clear it room by room with wall running, crouch sliding and a pair of space guns, then beat the alien leader on the bridge.

Everything you see (the station, the three alien species, the guns, the effects and the display typeface) is original and generated from the scripts in `ArtSource/`, so the project opens and plays without any paid art packs. The level was built as a greybox first, and that greybox is still there underneath: it does all the collision and navigation, and the art is dressed over the top of it.

## Running it
1. Open the project folder with **Unity 6000.7 LTS** (or newer) in Unity Hub.
2. Open `Assets/Scenes/Game.unity` and press Play. It is the only scene, and it is already in the build settings.

The project uses **URP** (Universal Render Pipeline), so it builds for desktop and for the **Web**.

## Web build
1. **File > Build Profiles**, pick **Web**, press **Switch Platform**, then **Build** into a folder such as `Builds/Web` (`Builds/` is gitignored).
2. Upload the *contents* of that folder (`index.html`, `Build/`, `TemplateData/`) to your site, e.g. into `/movement-shooter/`, and link to its `index.html`. You can also embed it in another page with an `<iframe src="/movement-shooter/index.html" width="1280" height="720" allow="fullscreen; gamepad">`.
3. The files are gzip-compressed with a decompression fallback, so they run on any static host with no server configuration. Opening `index.html` straight from disk won't work: browsers need it served over http(s). To test locally, run `python3 -m http.server` in the build folder and open http://localhost:8000.

In the browser: click the game to capture the mouse; **Esc** releases it and pauses. Fullscreen is in **Options**. There is no Quit button on the Web.

## Controls
| Action | Keyboard / Mouse | Gamepad |
| --- | --- | --- |
| Move | WASD / arrows | Left stick |
| Look | Mouse | Right stick |
| Jump / wall jump | Space | A |
| Sprint (toggle, stops when you stop) | Left Shift | L3 |
| Crouch / slide (while running) | Left Ctrl / C | B |
| Fire | LMB | RT |
| Zoom (sniper) | RMB | LT |
| Switch weapon | Tab / Q / 1 / 2 / scroll | Y |
| Throw gun (instant reload on hit) | F / MMB | LB |
| Interact | E | X |
| Pause | Esc / P | Start |

## The game
The station is linear, as in the design doc:

1. **Cryo Bay (tutorial).** Open your pod, jump, slide under a bulkhead, then shoot the damaged door panel. A chest-high barrier teaches ledge grabs, and a corridor with a missing floor teaches wall running.
2. **Crew Quarters.** First encounter: two waves of melee aliens.
3. **Maintenance Shaft.** Easy puzzle: platform and wall run across a pit to reach the door switch.
4. **Hangar.** Hard encounter: gunner aliens on catwalks plus melee aliens, with explosive barrels.
5. **Reactor.** A vertical climb around a glowing core. A jump pad throws you onto the first ledge, a wall run along the blue panel reaches Relay A, and stepping stones lead to a ledge facing Relay B on the core, which you shoot. Powering both relays wakes a second jump pad that launches you to the top gantry; cross the core bridges to the exit. Every ledge is a checkpoint, and falling into the coolant only sends you back to the last one.
   After the Reactor, a steep **chute** lets you slide down at full speed into the Bridge.
6. **Bridge.** Boss fight. The alien leader is shielded while its minions live, the minions keep respawning through portals, and its railgun has a slow-tracking laser telegraph.
7. **Command.** Use the dashboard to win. The results screen shows a rank (S/A/B/C, from time and deaths), your time, kills, deaths and a split for each room. Your best time is saved locally.

A full run takes about five minutes. Each room opens with a title card, and the music crossfades into a combat track whenever enemies are active.

Mechanics:
- **Momentum.** Speed carries through the air and bleeds off slowly on the ground. Moving fast reduces the damage you take by up to 40%, speeds up ammo regeneration and widens the FOV.
- **Wall running.** Titanfall-style, on any wall. You can't zoom while wall running or sliding.
- **Ledge grab.** Jump into a ledge up to about 2 m above your feet while holding forward and you mantle onto it.
- **Slope sliding.** Sliding down a slope speeds you up instead of slowing you down.
- **Jump pads.** Launch you along a fixed arc to a target; some only power on once a room is solved.
- **Weapons.** An automatic plasma rifle whose orbs bounce off walls, and a hitscan rail sniper. There is no reload key: ammo regenerates when you stop firing, and throwing your gun into an alien refills everything at once.
- **Pickups.** Health, infinite ammo and invincibility. Enemies drop them sometimes; minions in the boss room drop them more often.
- **Checkpoints.** One sits before each room. Falling into a pit costs no health; you fade back to the last checkpoint. Puzzle rooms have extra checkpoints mid-climb.
- **Feedback.** Kills give a hit-stop, debris, a kill marker and a sound; the boss dies in slow motion. Attacking melee aliens glow during their wind-up, and dead aliens burn away. Landings dip the camera, and the guns sway and flash. Zooming the rail sniper looks through a proper scope.
- **Options.** Sensitivity, FOV, volume, difficulty (scales the damage you take), invert Y and fullscreen. Options are saved.

### Changes from the design doc
- Player-controlled gravity direction was dropped, as already planned. The low-gravity zones and moving platforms that the Reactor used to have were removed in favour of jump pads, wall runs and ledge grabs.
- Rifle orbs don't hurt the player.
- There is no minimap. The HUD shows health, ammo, crosshair, a momentum meter, the objective, a boss bar and a low-health vignette. The health and ammo panels fade back when you're out of combat.
- The PlayFab cloud leaderboard was removed. A local best time replaces it.

## Project layout
```
Assets/Scenes/Game.unity       the game: level, player, UI, cameras, lights (everything is in the scene)
Assets/Scenes/Game/            baked NavMesh, lightmaps, light probes and reflection probes
Assets/Art/                    models, textures, materials and shaders (see "Art pipeline")
Assets/Editor/                 the tools that import the art and dress the scene, prefabs and UI
ArtSource/                     Blender / Python scripts that generate the art
Assets/Prefabs/                Player, enemies, portal, pickups, door, switch, barrel, projectile/FX
Assets/Materials/Greybox/      the original greybox materials (still on the hidden greybox meshes)
Assets/Audio/Sfx/              synthesized sound effects and the two music loops (WAV)
Assets/Audio/Ambience/         looping room sounds, placed by the Dress Level tool
Assets/Settings/               URP pipeline asset + renderer, post-processing profile (bloom, tonemapping, vignette, colour grading)
Assets/Input/GameControls      input actions (Gameplay map) - rebind keys here
Assets/Scripts/Core            game flow, settings, input access, audio, spawnable-prefab list, FX
Assets/Scripts/Player          movement, look, health/interaction, weapons, gun throw
Assets/Scripts/Enemies         melee / gun / boss AI (NavMesh), portals
Assets/Scripts/Level           station, rooms, doors, switches, targets, pickups, checkpoints, jump pads, volumes
Assets/Scripts/UI              HUD, menus, menu camera fly-through
```

### Scene structure
- **Game**: `GameManager` (flow; references the station, player, menus and menu camera), `GameAssets` (prefabs spawned at runtime: enemies, portal, drops, projectiles, FX, debris), `Sfx` (clips + 24 audio voices) and `Music` (ambient and combat loops, crossfaded).
- **Station**: one child per room, in play order along +Z. The `Station` component lists the rooms, checkpoints, player spawn and the menu fly-through shots, and carries the `NavMeshSurface`.
  - Each room has a `Room` / `CombatRoom` / `PuzzleRoom` / `BossRoom` component. Its `Exit Door` unlocks when it's completed, and a `RoomTrigger` child activates it.
  - Combat rooms list their waves in the inspector; each spawn is a `Spawns/WaveN_Type` transform you can move (its forward is the facing). Gizmos show them.
  - Switches and shoot targets have `Unlocks Door`, `Counts Towards` (a puzzle room) and `Hint` fields.
  - Jump pads have a `Target` transform and an `Apex Height`; the gizmo draws the launch arc. Set `Requires Room` to keep a pad offline until that room is complete.
- **Player**: prefab instance at the spawn.
- **PostProcessVolume**: global volume using `Settings/PostProcessProfile` (bloom makes the glow strips read).
- **MenuCamera**, **HUD**, **Menus** (buttons call `Menus.On...` methods) and **EventSystem**.

After moving level geometry, select **Station** and press **Bake** on its `NavMeshSurface`, then run **Station > Rebuild Everything** so the art and lighting follow it.

- Sounds are assigned on the `Sfx` component of the **Game** object; the rifle uses `Audio/GunFireSound.wav`.
- The Web uses at most 8 lights per object, so keep rooms to a handful of real-time lights each. Room lighting is baked.

## Art pipeline
The greybox objects keep their colliders, positions and components, but their renderers are off. Each room has an `Art` child holding what you see. The tools in the **Station** menu rebuild it, and every one is safe to run again:

| Menu item | What it does |
| --- | --- |
| Dress Prefabs | puts the models, materials and effects on the player's guns, aliens, doors, switches, pickups, portals and projectiles |
| Dress Level | rebuilds every room's `Art` child, its ambient effects and sounds (steam, embers, reactor hum) and the per-room culling. Bake the lighting afterwards: rebuilt pieces lose their lightmaps |
| Bake Lighting | places the lamps and probes and bakes the lightmaps (about two minutes) |
| Skin UI | restyles the HUD, menus and door signs |
| Rebuild Everything | all of the above, in order |

These tools overwrite what they generate, so hand edits inside an `Art` child are lost on the next Dress Level. Put your own props somewhere else in the room.

To change the art itself (needs Blender 5, and Python 3 with numpy and Pillow):
- **Models:** edit `ArtSource/blender/*.py`, then run `ArtSource/build.sh` (or `ArtSource/build.sh Crate` for matching models only, or `ArtSource/build.sh creatures` for the aliens). Unity re-imports the FBX files by itself.
- **Textures, sky and UI sprites:** `python3 ArtSource/make_textures.py`
- **Room ambience** (reactor hum, lava, vents, electrical buzz): `python3 ArtSource/make_audio.py`. Volumes and ranges are in `StationAmbience.cs`.
- **Display font:** `python3 ArtSource/make_font.py`, then delete `Assets/UI/Fonts/StationDisplay SDF.asset` and run **Station > Skin UI**.
- **Lightmap size:** a fresh bake writes about 90 MB of lightmaps. `ArtSource/blender/compress_lightmaps.py` cleans up speckles and shrinks them to about 16 MB. After a bake, before committing, run `blender -b -P ArtSource/blender/compress_lightmaps.py -- Assets/Scenes/Game`.

Room colours are a palette per room (`StationDresser.cs`), and all station surfaces share one shader, `Station/Surface`, which picks its colour from the palette. To replace an alien or a gun with your own model, swap it on the prefab as usual and stop running Dress Prefabs.

`RoomCuller` on the **Station** turns off the art of rooms you can't see, to keep draw calls down.

## Credits
Code is made purely by me with some inspiration from Tutorials / ChatGPT / Googling solutions to problems.

### Tools Used
- Unity 6 LTS (originally Unity 2023.1)
- Blender (models, rigs and animation, driven by the scripts in `ArtSource/`)
- Claude Code (art scripts, scene dressing, lighting, effects and UI skin)
- JetBrains Rider
- VS Code
- Google Docs (Game Design Document)
- Trello (Project Management)

### Assets
- Courier Prime Font [^1]
- Station Display font, station models, aliens, weapons and textures: original, made for this game
- Mixamo animations [^2] are still in `Assets/Animations/Enemies/Melee`, but the game no longer uses them

The original version used the Synty Sci-Fi Space Pack, Behavior Designer and PlayFab. None of these are needed any more. The old Synty-based scene is still in the git history (commit `fcfc32d`).

[^1]: Google Fonts page for Courier Prime https://fonts.google.com/specimen/Courier+Prime
[^2]: Mixamo https://www.mixamo.com
