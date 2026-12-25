# HAZEBUSTER

A 2D top-down **action roguelite** about pushing back peatland haze. You play an Environmental Scientist Engineer with a Hydro-Cooling Backpack, putting out smouldering peat (*Gambut*) fires before the forest collapses.

| | |
| :--- | :--- |
| Genre | 2D action roguelite / survival, slanted orthographic camera (see [Camera perspective](#camera-perspective-slanted-orthographic-hell-maiden-style)) |
| Engine | Unity 6000.4.2f1 |
| Camera | Orthographic, tilted back 35 degrees by default (`CameraFollow`). Gameplay stays on the flat XY plane with Rigidbody2D |
| Render pipeline | Built-in (2D template). The URP package is **not** installed |
| Input | Input System 1.19.0 + legacy Input Manager (Active Input Handling = Both) |
| UI | uGUI with legacy `Text` |
| Code | C#, namespaces `HazeBuster.*` |
| Inspiration | *Everything is a Crab*, *Vampire Survivors*, *Nuclear Throne* |
| Design doc | [`HAZEBUSTER_GDD.md`](HAZEBUSTER_GDD.md) |

> **Status (13 Nov 2026): early prototype.** Most gameplay scripts exist, but the saved scene (`SampleScene`) now has the Player, ground, managers and HUD, and the boss and several prefabs are still missing. Parts of the GDD are not built yet. The world is now endless (see the World row below). Everything written from 2 Nov to 13 Nov 2026 (bug fixes, endless world, slanted camera, replaceable art, balance) **has not been compiled in Unity yet**: open the project, let it compile, and fix any console errors before building further. See [Known issues](#known-issues), [GDD coverage](#gdd-coverage), [Roadmap](#roadmap) and the [Progress log](#progress-log).

---

## Premise

Illegal slash-and-burn clearing and drought ignite subterranean fires in tropical peat swamp forests. The fires release toxic haze (PM2.5). You push the haze back, extinguish fire hazards, collect purified *Morning Dew*, and face the **Wildfire Nexus** boss before the ecosystem collapses.

## Core loop

```
Explore smoldering peatland (haze limits vision)
  -> extinguish fire hazards
  -> absorb Morning Dew (EXP)
  -> level up, pick 1 of 3 upgrades
  -> evolve your build (sprinklers, foam bombs, hydro-dash)
  -> survive escalating waves
  -> defeat the Wildfire Nexus boss
  -> spend Eco-Credits on permanent perks in the Peatland Rehabilitation Lab
```

## Controls

| Action | Input |
| :--- | :--- |
| Move | `W` `A` `S` `D` (or arrow keys) |
| Aim | Mouse cursor |
| Fire water | Hold left mouse button |
| Dash (invulnerable) | `Space`, `Left Shift` or right mouse button |
| Pause | `Esc` (level-up opens its own menu automatically) |

---

## Quick start (project as it stands today)

1. Open the folder in Unity Hub with editor **6000.4.2f1**. Let it compile and read the Console. The code has not been compiled since the 2 Nov 2026 changes.
2. The tags `Enemy` and `Hazard` are added automatically by `TagSetup` when Unity loads the scripts. If they are missing, run **HazeBuster > Ensure Required Tags**.
3. Run **HazeBuster > Generate Pixel Art Placeholders** to create the sprites in `Assets/Sprites`. It keeps files that already exist, so your own art is safe.
4. Build the player, prefabs and managers following [`UNITY_SETUP_GUIDE.md`](UNITY_SETUP_GUIDE.md) sections 4-6. Skip the 2D-light steps: they need URP, which this project does not have. Put the Player on the `Player` tag.
5. Run **HazeBuster > Create Complete Game UI & Level-Up Menu**.
6. Skip **HazeBuster > Build Arena Walls (60x60)** unless you want a closed arena. The world is endless, and those walls would stop the player from leaving the square.
7. Run **HazeBuster > Art > Set Up Replaceable Art**, then **HazeBuster > Balance > Apply Hell Maiden Starting Feel**, then save the scene (Ctrl+S). The first sizes every character to about 1 unit tall and creates the Art Library. The second sets speeds that fit that size. See [Replaceable art and scale](#replaceable-art-and-scale).
8. Press Play.

| Menu item | Tool | What it does |
| :--- | :--- | :--- |
| HazeBuster > Ensure Required Tags | `TagSetup` | Adds the `Enemy` and `Hazard` tags if they are missing. Also runs by itself on script reload |
| HazeBuster > Generate Pixel Art Placeholders | `PixelArtGenerator` | Writes 11 placeholder PNGs and sets Point filter / no compression |
| HazeBuster > Create Complete Game UI & Level-Up Menu | `UISetupTool` | Builds the HUD and the 3-card level-up modal |
| HazeBuster > Build Arena Walls (60x60) | `ArenaSetupTool` | Adds four invisible box-collider walls, sized from `ArenaBounds.halfSize`. Only for a closed arena: they stop the player leaving the square |

---

## Project structure

```
Assets/
  Editor/             ArenaSetupTool, ArtSetupTool, FeelSetupTool, PixelArtGenerator, SlantedPerspectiveTool, TagSetup, UISetupTool
  Prefabs/
    Enemies/          Ember, BurnedStump, Gambut
    Weapons/          WaterProjectile
    Resources/        DewPickup
  Scenes/             SampleScene (Player, ground, managers, HUD)
  Scripts/
    Art/              ArtLibrary, ArtSlot
    Boss/             FireBoss, FireProjectile
    Core/             GameManager, SoundManager
    Enemies/          EnemyBase, EmberEnemy, BurnedStumpEnemy, GambutEnemy, EnemySpawner
    Environment/      BurningGround, DewPickup, EnvironmentStreamer
    MetaProgression/  MetaProgressionManager
    Player/           PlayerController, PlayerHealth, PlayerExperience, PlayerVision, WaterTrail
    UI/               UIManager, UpgradeCardUI
    Upgrades/         UpgradeType, UpgradeData, UpgradeManager
    Utility/          ArenaBounds, CameraFollow, InfiniteGround, InputHelper, PlayerLocator, PoolManager,
                      SlantedPerspective, WorldScale
    Weapons/          WeaponBase, WaterGun, WaterProjectile, PeatSprinkler,
                      FoamBombLauncher, FoamBombProjectile, FoamPuddle
  Shaders/Resources/  HazeBusterSpriteBillboard (draws sprites upright for the slanted camera),
                      HazeBusterEndlessGround (the endless ground)
  Resources/          HazeBusterArt (the Art Library, created by HazeBuster > Art > Set Up Replaceable Art)
  Sprites/            11 generated placeholder PNGs
```

## How the systems work today

| System | Current behaviour |
| :--- | :--- |
| Run flow | `GameManager` states: Playing, LevelingUp, Paused, GameOver, Victory. `Time.timeScale` is 0 outside Playing. Boss triggers at `runDurationToBoss` (default 300 s). Retry reloads the scene. Every manager belongs to its scene, so a Retry starts completely fresh. Credits are paid out once per run. |
| Player | 100 HP, move speed 4.5 (set by the Feel tool), 1 s hurt invulnerability (separate from dash invulnerability). Dash: 1.5 s cooldown, speed 13 for 0.2 s, 1 charge. Movement uses `Rigidbody2D`. Not limited: the world is endless. |
| Experience | Dew tiers: small 1, medium 5, large 20 EXP. First level needs 6 EXP, then `round(previous x 1.3) + 3`. Pickup radius starts at 1.2. |
| Water Gun | 15 damage, 14 units/s, 2 shots/s, 12 degree fan spread, knockback 6. Droplets are pooled and reused. |
| Peat Sprinkler | Locked until chosen. 4 nozzles, 90 degrees/s, 8 damage. |
| Foam Bomb Mortar | Locked until chosen. 0.4 shots/s, impact 35, radius 3.5, puddle lasts 5 s. |
| Enemies | Ember 15 HP / speed 3 (4.2 before 13 Nov 2026, see [Scale and speeds](#scale-and-speeds)). Burned Stump 80 HP / 1.4 (drops 20 EXP). Gambut 45 HP / 2.0 (drops 5 EXP, leaves burning ground). Health is multiplied by `1 + 0.12 x minutes` at spawn. Enemies more than 35 units from the player are removed (the boss is not). |
| Boss | Wildfire Nexus, 1200 HP. Phases switch at 66 % and 33 % HP. Attacks: fireball nova, fireball barrage, ember summon, burning-ground patches. It spawns 9 units from the player in a random direction (on the roomier side while the arena is on). |
| Spawner | Interval goes 1.8 s to 0.35 s over the run. Under 30 % of the run: embers only. 30-65 %: embers and stumps. Over 65 %: all three. Up to 65 alive. Spawn points are on a ring around the player. An unassigned prefab falls back to an ember. |
| Upgrades | 19 built-in cards, 3 random per level-up, game pauses while choosing. If one pickup gives several levels, each level-up shows its own cards in turn. |
| Meta-progression | 6 permanent perks, 5 ranks each, costs 20 / 50 / 100 / 180 / 300, saved in `PlayerPrefs`. Credits = dew collected (+100 on victory). |
| UI | HUD (HP, EXP, level, timer, dash, dew) and level-up modal. `UIManager` has fields for the boss bar, game over, victory and shop panels, but no tool builds them yet. |
| World | Endless. `InfiniteGround` draws one flat surface that follows the middle of the camera view. The ground picture is placed by world position inside the `Endless Ground` shader, so it never slides, snaps or pops, and it repeats forever. It uses the picture in the Art Library, or a generated soft peat texture. `EnvironmentStreamer` builds props around the camera in 10 x 10 unit chunks and creates itself if the scene has none. Each chunk is generated from the world seed and its coordinates, so a place looks the same when you come back (the seed is random each run by default). Fires you put out leave a restored patch and fires that burn out leave a scorched patch. These marks are stored per chunk (40 per chunk, oldest dropped) and come back when the chunk loads again. Nothing is saved between runs. Placeholder props are generated until you fill the Art Library. Props are sized in character heights. |
| Audio | Procedural 8-bit sound effects, generated once and cached. No audio files needed. |

---

## Camera perspective: slanted orthographic (Hell Maiden style)

> **Status (12 Nov 2026): written, not compiled or play-tested.** Like the 2 Nov work, none of this has been through the Unity compiler. Open the project, let it compile, and read the Console before anything else.

### The reference: Hell Maiden

*Hell Maiden* (AstralShift, Windows, in development) is an action horde-survival deckbuilder inspired by Dante's Divine Comedy. [GamesRadar's preview](https://www.gamesradar.com/games/roguelike/dantes-inferno-with-90s-sailor-moon-aesthetics-got-me-to-play-this-vampire-survivors-like-demo-in-steam-next-fest-and-the-second-i-realized-it-was-a-deckbuilding-roguelike-with-hades-storytelling-i-couldnt-smash-the-wishlist-button-fast-enough) says you steer the hero from an isometric viewpoint while she attacks automatically about once a second. That is the same loop as HAZEBUSTER, drawn from a slanted camera instead of straight down.

**What more research found (13 Nov 2026):** a Steam review describes an isometric view with sprites "projected at an angle from the ground" and attacks that hover a little above the floor, and Steam tags it 2D, Pixel Graphics, Top-Down and Anime. Press coverage describes nostalgic 2000s-style pixel art with a modern finish. The exact camera angle is still not published, so the default tilt is now **35 degrees (a gentle slant)**, which was your choice. Tune `Tilt Angle` by eye.

### What this look is made of

This is my breakdown of the style, based on the description above and common practice for this kind of camera. It is not taken from Hell Maiden's files.

| Ingredient | What it does | Where |
| :--- | :--- | :--- |
| Orthographic camera tilted back | The ground is seen at a slant: squashed vertically by cos(tilt), but nothing shrinks with distance | `CameraFollow` |
| Gameplay stays flat | Movement, colliders, spawning and projectiles still work on the XY plane, so none of the game code had to change | (unchanged) |
| Upright sprites | Characters, enemies, pickups and props stand up and face the camera instead of being squashed with the ground. Done in a shader, so no object is ever rotated and Rigidbody2D, colliders and `flipX` keep working | `HazeBusterSpriteBillboard.shader`, `SlantedPerspective.MakeUpright` |
| Mouse aims at the ground | The cursor is projected onto the ground plane. `Camera.ScreenToWorldPoint` is wrong for a tilted camera | `SlantedPerspective.ScreenToGround` |
| Visible-ground maths | A tilted camera sees `orthographicSize / cos(tilt)` of ground vertically and looks at a point in front of itself, not at its own position. The endless ground and prop streamer use this | `VisibleHalfExtents`, `ViewCenterOnGround` |

### How to use it

1. Open the project in Unity 6000.4.2f1 and let it compile.
2. Press Play. The view is applied by itself: if the Main Camera has no `CameraFollow`, one is added when the scene loads.
3. Optional, to preview in the Scene without playing: **HazeBuster > Camera > Apply Slanted Orthographic View**. **HazeBuster > Camera > Reset To Flat 2D View** goes back. Characters only stand upright while playing, and the ground only exists while playing.
4. Tune on the camera's `CameraFollow` component. Changes made while playing apply immediately.

| Setting | Default | Notes |
| :--- | :-: | :--- |
| `Slanted View` | on | Off = the old flat top-down camera and normal sprites |
| `Tilt Angle` | 35 | Degrees away from straight down |
| `Yaw Angle` | 0 | Turn of the view around the vertical axis, -180 to 180. See [Rotating the view](#rotating-the-view-yaw-angle) |
| `Camera Distance` | 20 | Only has to keep the scene inside the clip planes |

| Tilt | Look | Ground squash (cos) |
| :-: | :--- | :-: |
| 0 | Flat top-down (old view) | 1.00 |
| 35 | Gentle slant (default) | 0.82 |
| 50 | 3/4 view | 0.64 |
| 60 | True 2:1 isometric ground | 0.50 |

At tilt 35, orthographic size 5 and a 16:9 window the camera sees about 17.8 x 12.2 ground units (flat view: 17.8 x 10), so you see more up and down.

### Rotating the view (Yaw Angle)

> **Status (26 Nov 2026): written, not compiled or play-tested.**

`Yaw Angle` on the Main Camera's `CameraFollow` turns the whole view around the vertical axis, next to `Tilt Angle`. It works at any tilt (even 0) as long as `Slanted View` is on, and it applies live while playing. 0 is exactly the old view. Positive turns the camera counter-clockwise seen from above, so the world appears to turn clockwise on screen.

| Part | What happens at a turned view |
| :--- | :--- |
| Controls | W, A, S, D follow the **screen**: W is always up the screen. Aiming (the cursor on the ground) and the dash fallback already worked at any angle |
| Ground | The endless ground surface turns with the camera, so it still covers the view exactly. The picture is placed by world position in the shader, so it just appears turned |
| Haze and rain | The haze quad turns the same way. The density map and the prop streamer use the bounding box of the turned view. The rain falls towards the bottom of the screen, not along world Y |
| Sprites | Characters, enemies, trees and props already face the camera through the billboard shader, so they stay upright. Sprite order follows the camera's depth, so it stays right |
| HUD arrow | Points the way you must walk on screen |
| Character flip | By which side of the **screen** the cursor is on |

New helpers in `SlantedPerspective`: `SetYaw`, `YawDegrees`, `CameraRightOnGround`, `CameraUpOnGround`, `ScreenToWorldDirection`, `WorldToScreenDirection`, `ViewYawDegrees`, `VisibleLocalHalfExtents` (the view's size along the screen's own axes). `VisibleHalfExtents` now returns the world-axis bounding box of the view: at yaw 0 it is the same number as before. Anything new that lays things out along the world X and Y axes around the view should use it, and anything that moves along the screen should use the screen helpers.

Things to know:
- **Flat 2D view (Slanted View off) has no yaw.** Ordinary sprites would turn with the camera, so the setting is ignored there.
- **At a large yaw you see a bigger bounding box of ground,** so a few more chunks of props load and the haze map covers more. It is cheap, but very large camera zoom plus a turned view loads the most.
- **Dew pops and foam bomb arcs hop along world Y,** so at a turned view they hop sideways on screen. This is the same art fix as noted under Arcs above (draw a separate height offset).
- **Tuning:** pick Tilt and Yaw first, then the camera `Size`. Compare the look with your reference and change one at a time. A yaw of 45 with a tilt of 50 gives the classic diagonal 3/4 view.

### What changed

| File | Change |
| :--- | :--- |
| `Utility/SlantedPerspective.cs` | New. Tilt state, ground maths, mouse-to-ground, upright-sprite helpers, adds `CameraFollow` to the main camera if missing |
| `Shaders/Resources/HazeBusterSpriteBillboard.shader` | New. Built-in pipeline sprite shader that faces the camera. Loaded from `Resources` so it is also in builds |
| `Editor/SlantedPerspectiveTool.cs` | New. The two **HazeBuster > Camera** menu items |
| `Utility/CameraFollow.cs` | Rewritten. Tilted orthographic follow, arena clamp measured on the visible ground, live tuning. `Offset` is now only used when Slanted View is off |
| `Utility/InfiniteGround.cs` | Rewritten again on 13 Nov 2026: a world-anchored endless surface (see Replaceable art and scale) |
| `Environment/EnvironmentStreamer.cs` | Chunks load around the visible ground. Props stand upright, ground marks stay flat |
| `Player/PlayerController.cs`, `Weapons/WaterGun.cs`, `Weapons/FoamBombLauncher.cs` | Aim and dash direction use the ground point under the cursor. The player is drawn upright |
| `Enemies/EnemyBase.cs`, `Environment/DewPickup.cs` | Enemies (and the boss) and dew are drawn upright |

### Things to know

- **Not compiled.** The shader was written by hand for the Built-in pipeline. If sprites turn pink or the Console shows a shader error, the shader is the first place to look.
- **Flat on purpose:** water droplets, fireballs, burning ground, foam puddles, the Hydro-Dash trail and ground marks stay lying on the ground. That is right for things that travel along or sit on the floor. The billboard shader ignores Z rotation, so do not use it on those.
- **Weapon sprites:** a sprite on the `WeaponMount` child would be drawn upright and would not turn to aim. No placeholder has one today. If you add one, keep it on the flat material or give it its own handling.
- **Pivots:** an upright sprite stands around its pivot, which is the object's position. With the usual centre pivot, a character's feet sit half a sprite below its collider centre. Setting the pivot to Bottom puts the feet on the collider, and is the better setup for this view.
- **Depth sorting:** Unity sorts by Order in Layer first, so props (Decor Sorting Order -5) always draw behind characters. For a character to walk behind a tree, give both the same Order in Layer. Equal-order sprites should then sort by depth, which here follows world Y. Check this in play.
- **Feel:** at the default tilt of 35, moving up and down covers 0.82 of the screen distance that moving sideways does, because the ground is foreshortened (0.64 at tilt 50). Enemies move in the same ground space, so the game stays consistent.
- **Spawn ring:** `EnemySpawner.spawnRadius` is 12. At the default tilt of 35 the corners of the view are about 10.8 units from the centre at 16:9, so enemies appear off screen. At tilt 50 the corners are about 11.8, so raise it to about 13 on the EnemySpawner component if enemies pop in.
- **Arcs:** the foam bomb arc and the dew pop hop along world Y, which on a tilted ground reads as moving over the floor rather than rising. This is an art fix for later (draw a separate height offset).
- **Lighting:** the limited-vision light still needs URP 2D lights and is not part of this change.

### Next steps

1. Open Unity, let it compile, and fix any Console errors from the new scripts or the shader.
2. Play: check that the aim hits the cursor, nothing looks squashed, and there is no seam or gap at the edge of the ground when you walk far in every direction.
3. Compare with Hell Maiden screenshots and tune `Tilt Angle` and the Main Camera's `Size` (smaller = bigger characters). Character size now comes from the Art Library, so run the two menu items in Quick start step 7 first.
4. Feet pivots and a soft oval contact shadow are options in the Art Library now. Still to do: matching Order in Layer for depth sorting.

---

## Replaceable art and scale

> **Status (13 Nov 2026): written, not compiled or play-tested.** Run the two menu items in Quick start step 7 after the project compiles.

### What was wrong

- **Two scales were mixed.** The sprites import at 100 pixels per unit, so the player was 0.16 units tall (collider 0.04, speed 1). But many numbers assume a character about 1 unit tall: ember collider 0.5, magnet radius 3, spawn ring 10, steam burst 2.5. An Ember chasing a body six times smaller than the game expects felt far too fast.
- **Enemy numbers were ignored.** Ember, Burned Stump, Gambut and the boss forced their speed, health and damage in `Start()` on every spawn. The Inspector values did nothing (your Ember prefab said speed 0.1 and the game used 4.2). They now come from the prefab, and a constructor supplies the starting values for a brand-new enemy.
- **The ground could pop and shimmer.** The old ground was a tiled sprite of 16 pixel tiles that jumped in chunk steps. At a slant, tiny pixels sampled at fractions of a pixel shimmer, and each jump could flip a row of pixels.

### The fixes

| Part | What it does |
| :--- | :--- |
| `Art/ArtLibrary.cs` | One asset, `Assets/Resources/HazeBusterArt.asset`, where all the art and sizes live: one slot per character, pickup and projectile, plus ground, props and ground marks |
| `Art/ArtSlot.cs` | On each prefab and on the Player. Looks up its slot, swaps in your sprite (or animation frames), scales it to the slot's World Height, optionally fits the hitbox and adds a soft contact shadow |
| `Utility/WorldScale.cs` | Measures the player's height. The ground tile, the props and the ground marks are sized in multiples of it, so they stay in proportion with the characters |
| `Utility/InfiniteGround.cs` + `Endless Ground` shader | One flat surface that follows the middle of the view. The picture is placed by world position in the shader, so it cannot slide, snap or pop. Mip maps and anisotropic filtering keep it calm at a slant |
| `Editor/ArtSetupTool.cs` | **HazeBuster > Art > Set Up Replaceable Art**: creates the library, adds the slots to the prefabs and the Player. Safe to re-run |
| `Editor/FeelSetupTool.cs` | **HazeBuster > Balance > Apply Hell Maiden Starting Feel**: asks first, then writes the speeds below |

### How to replace a placeholder

1. Run **HazeBuster > Art > Set Up Replaceable Art** once. It selects `HazeBusterArt`.
2. Drag your sprite into that character's slot. Any image size works.
3. Optional per slot: `World Height` (0 keeps the placeholder's height), `Anchor` (Feet puts the bottom centre on the ground point), `Hitbox Radius`, `Contact Shadow`, and `Animation` frames with `Frames Per Second`.
4. Press Play. A slot with no sprite keeps its placeholder, so you can replace things one at a time.

**Ground:** make a seamless tileable picture (for example 1024 x 1024), select it in the Project window, run **HazeBuster > Art > Prepare Selected Texture As Ground**, then drag it into `Ground Texture`. `Ground Tile In Characters` sets how many character heights one repeat covers. `Ground Variation` lays a slow light and dark pattern over it to hide the repeat.

**Props and marks:** fill `Props`, `Restored Mark` and `Scorched Mark`. Props stand upright with their bottom edge on the ground. Marks lie flat. Their sizes are set on the `EnvironmentStreamer` in character heights.

**Import settings for HD art:** the default sprite import (Bilinear filter) is fine. Pixels per unit no longer matters, because every sprite is scaled to a World Height. `PixelArtGenerator` only touches the files it writes, and it keeps files that already exist.

### Scale and speeds

Starting World Heights (units): Player 1, Ember 0.75, Burned Stump 1.2, Gambut 1.1, Boss 2.6, Dew 0.45, Water droplet 0.4. Hitbox radius: Player 0.28, Ember 0.3, Stump 0.5, Gambut 0.45. At the camera's default `Size` 5 the player is about a tenth of the screen height.

| | Move speed | Health | Contact damage |
| :--- | :--- | :--- | :--- |
| Player | 4.5 (dash 13) | 100 | |
| Ember | 3.0 | 15 | 10 |
| Gambut | 2.0 | 45 | 18 |
| Burned Stump | 1.4 | 80 | 25 |

The ratio matters more than the numbers: the Player is fastest, the Ember (fast swarmer) is about two thirds of the Player, the Gambut about half, the Stump about a third. Health, damage and dew drops are the values the enemies were really using before, so only the Ember's speed (4.2 to 3.0) and the Player's speed change the game. Bigger characters on screen: make the Main Camera's `Size` smaller.

### Things to know

- The ground, props and shadows only exist while playing.
- The prefab numbers now count. If an enemy feels wrong, change its Inspector values. The old test values on the prefabs (Ember speed 0.1, damage 2, health 30) are replaced when you run the Feel tool. Until then they are what the game uses.
- Prefabs that do not exist yet (boss, fire projectile, foam bomb, foam puddle, burning ground) get an Art Slot when you re-run the setup tool after making them. Their World Heights are 0 or a guess until you set them.
- Animation is a simple loop of frames per slot. Separate idle, walk and hurt states are not built.

## Secondary weapons, after-effects and pacing

> **Status (13 Nov 2026): written, not compiled or play-tested.** Reload `SampleScene` if Unity asks, since this edit changed values in the scene file.

| Problem | Cause | Fix |
| :--- | :--- | :--- |
| Peat Sprinkler and Foam Mortar never fire, even after their cards and upgrades | In the saved scene both components on `WeaponMount` are **switched off**, and a disabled component never runs `Update`. The unlock card only set `isUnlocked`, never switched the component on. Both were also saved as already unlocked | `UpgradeManager` now locks and switches both off at the start of a run, and the unlock cards set `isUnlocked` and `enabled`. Their upgrade cards only appear after the unlock |
| Foam puddles stay forever, deal no damage and are the wrong size | The `FoamBombPuddle` prefab has no `FoamPuddle` script, so nothing initialised or removed it. The script also scaled the collider by the sprite scale, which would have made the hit area huge | `FoamBombProjectile` adds the script when it is missing and destroys the puddle after `duration + 1 s` as a safety net. `FoamPuddle` sizes the picture and the hit area to `Blast Radius`. Puddle duration is 4 s (was 5) |
| Burning ground lingers | Lifetime was 12 s and each Gambut dropped a patch every 1.8 s, so about 7 patches per Gambut at once | Lifetime 6 s (script and prefab). Gambut drops one every 3.5 s (script and prefab) |
| Enemies ramp up too fast | The scene had `runDurationToBoss` at 100 s, and the spawn rate and enemy mix follow that clock: stumps at 30 s, all three types at 65 s, 60 alive by the end | Boss at 600 s. 12 s with no enemies. The spawn rate and the enemy cap now rise on an eased curve (slow start, `rampExponent` 1.8). Spawn interval 3.0 s down to 0.7 s, cap 6 rising to 45, enemy HP growth 8 % per minute (was 12 %), Stumps from 35 % and Gambut from 70 % of the run. Spawn ring 13 (was 10: at the scene's camera tilt of 50 the screen corners are about 11.8 away, so enemies could appear on screen) |

New `EnemySpawner` settings under **Gentle Start**: `Grace Period Seconds`, `Ramp Exponent`, `Starting Enemy Cap`. The values that were saved in the scene (intervals, cap, run length) were changed in the scene itself, so check them on the `_GameManagers` object.

Note: the Main Camera in the scene has `Tilt Angle` saved as **50**, so the camera section's default of 35 only applies to a new `CameraFollow`. Change it on the camera if you want 35.

## Haze mechanic (Step 1: Transboundary Haze)

> **Status (19 Nov 2026): written, not compiled or play-tested.** Open the project, let it compile, and read the Console. The two new shaders are the first suspects if anything turns pink.

### What it is

Haze is now a **zone event**, the main hazard of a run. The endless world is cut into big zones (48 units). Each zone repeats its own cycle: **Forecast** (the air turns murky, harmless) then **Active** (thick haze) then **Clearing**. The zone around the world origin always gets an event at 45 s, so the first run meets one. Nothing is stored: events come from the world seed and the zone's coordinates.

The whole system **creates itself** when a scene with a Player loads (`HazeSystem` makes a `_HazeSystem` object). No scene work, no menu item.

### How it plays

| Part | What happens |
| :--- | :--- |
| Exposure meter | Thick haze fills it (about 10 s in the thickest haze), clean air empties it. Haze under density 0.30 is harmless, so the forecast is a warning only |
| Penalties | From about 20 % full the vision circle shrinks (down to half). From about 55 % you slow down (down to 75 %). At 100 % the suit loses 4 HP/s until the meter drops |
| Dash | The meter does not move while you dash, and the drain pauses |
| Safe points | While an event is active each zone has 2 spots of clean air with a cyan glow. Standing in one uses it up: it shrinks from 5.6 to 1.2 character heights and is gone after about 10 s (`Drain Per Second` 0.10), so nobody can camp one spot. It stays gone until its event ends (`Regrow Per Second` 0), and new ones appear in new places every cycle |
| Wind-blocking hollows | Patches where the haze is thinner. Read the smoke to find them. They are not real props yet |
| Foam Bomb, Peat Sprinkler | Wash the haze away: the foam puddle clears a pocket 1.3 x its radius for its whole life, the sprinkler clears a 3.2-unit circle that follows you. The Water Gun does not |
| Respirator Filter Mask | New level-up card (3 ranks, 20 % slower exposure each) |
| HUD | A bar at the bottom centre with a status line ("Haze front approaching (12s)", "TRANSBOUNDARY HAZE - find clean air"), and an arrow to the nearest safe point while you are in danger |
| Enemies | Fade to a faint ember glow in thick haze or outside the vision circle (barely seen, still visible). Avoid / absorb behaviour is Step 3 |

### How it is drawn

A flat quad on the ground follows the camera and draws the haze with a procedural shader: drifting, domain-warped noise placed by world position (so it never slides), softly banded for a painted look. It sits at sorting order -2: above the ground and props, below the characters. `HazeZoneField` fills a small 64 x 64 density map around the camera every frame (thickness in red, safe-point glow in green) and the shader reads it. The texels are locked to a world grid, so the picture never swims.

The same shader also draws the **vision circle** (the halo lamp): near the player the haze is thinner, outside the circle the world is dark. This replaces the URP Light2D idea, so the haze works on the Built-in pipeline. `PlayerVision.currentVisionRadius` (and the Halogen High-Beam upgrade) now drives it.

Enemies are drawn after the overlay, so a second shader (`Sprite Billboard Haze`) fades them using the same map.

### Files

| File | Role |
| :--- | :--- |
| `Shaders/Resources/HazeBusterHaze.shader` | The haze overlay and vision circle |
| `Shaders/Resources/HazeBusterSpriteBillboardHaze.shader` | Upright sprite shader with the haze fade, used by enemies. A copy of the Billboard shader, kept separate so a mistake only affects enemies |
| `Haze/HazeSystem.cs` | Creates everything by itself, owns the enemy material and the neutral shader globals |
| `Haze/HazeZoneField.cs` | Zones, event cycles, safe points, hollows, density at a point, the density map |
| `Haze/HazeClearer.cs` | Clear pockets from the Foam Bomb and the Sprinkler |
| `Haze/HazeExposure.cs` | The meter, the penalties, the mask |
| `Haze/HazeOverlay.cs` | The quad, the density map texture, the look settings |
| `Haze/HazeHud.cs` | The bar, the status line and the arrow. Builds its own canvas |
| Edited | `PlayerHealth` (`TakeEnvironmentDamage`: no hurt flash, no 1 s protection), `PlayerController` (`speedMultiplier`), `PlayerVision` (`EffectiveRadius`), `EnemyBase` (haze look), `FoamPuddle`, `PeatSprinkler`, `UpgradeType` and `UpgradeManager` (Respirator Filter Mask) |

### Tuning (everything is in the Inspector of `_HazeSystem` while playing)

- **Too dark or too foggy:** `HazeOverlay` > `Outside Darkness` (0.5), `Haze Max Opacity` (0.88), `Vision Haze Clear` (0.6). Set `Outside Darkness` to 0 to see the haze alone.
- **Look:** colours, `Noise Scale`, `Noise Strength`, `Wind`, `Stylize`, `Bands`.
- **Event rhythm:** `HazeZoneField` > `First Event Delay`, cycle lengths, `Event Chance`, forecast, active and clearing seconds. Switch `Random Seed` off to get the same world every run (set `Seed`).
- **Difficulty:** `HazeExposure` > `Fill Per Second`, `Recover Per Second`, `Drain Per Second`, the two minimum multipliers.
- **Enemy fade:** the `Sprite Billboard Haze` material values (`Min Visibility`, `Min Alpha`, `Glow Strength`). The material is created at runtime, so change the defaults at the top of that shader file.

### Things to know

- **Not compiled.** If sprites stay normal and the Console says a shader was not found, the shader failed to compile. Open it in the Project window to see the error. Enemies then keep their normal look.
- **Always-on darkness.** Outside the vision circle the world is dark even with no event (Outside Darkness 0.5). That is the GDD's limited vision, but it makes the whole game darker than before, so tune it first.
- **Hollows are invisible rules, not props.** Tying them to trees and rocks from `EnvironmentStreamer` comes with Acid Rain, which needs real shelter.
- **Dew and projectiles** are drawn above the haze, so they stay visible. Burning ground and ground marks sit under it and get fogged.
- **Boss:** it uses the enemy fade too. Phase 2's "Haze Smother" is not connected to this system yet.
- **Safe points move.** They are placed again every cycle and vanish when their event fades, so the player cannot camp one for the whole run.

### Next (Step 3)

3. **Enemies:** Embers avoid the haze, Gambut and Burned Stumps feed on it (stronger, faster) and hunt you inside it. Boss Phase 2 hooks into the haze.

## Acid rain mechanic (Step 2)

> **Status (26 Nov 2026): written, not compiled or play-tested.** Open the project, let it compile, and read the Console first. Acid rain was added on top of the haze system above, so the haze notes about the shaders and setup apply here too.

### What it is

Acid rain is the second zone event. A zone now hosts **either** a haze **or** an acid rain in each cycle, never both (`Rain Share` 0.4 = 40 % of events are rain). It uses the same Forecast, Active, Clearing cycle and the same warning HUD. The zone around the world origin gets a haze first (45 s) and a guaranteed acid rain in its next cycle (about 3 to 6 minutes in), so every run meets both. Next to a zone of the other kind the two fade into each other at the border.

### How it plays

| Part | What happens |
| :--- | :--- |
| Forecast | Clouds gather and a light drizzle starts (12 s). Harmless: it stays under the Acid Soak threshold of 0.30 |
| Acid Soak meter | A separate bar. Rain on you fills it (about 8 s in a downpour), cover empties it fast (0.4 per second) |
| Penalties | From about 20 % full the water tank corrodes: weapons fire slower (down to 65 %). From about 55 % you slow down (down to 80 %). At 100 % the suit loses 4 HP/s until the meter drops. Dashing pauses the meter and the drain, like the smog meter |
| Shelter trees | Trees give cover in a dry, shaded circle (canopy radius 2 character heights). A tree takes the rain off you completely at its foot and less towards the edge. The shaded circle is always drawn, so you can find cover before it rains |
| Tree wear | While you shelter under a tree in the rain it corrodes and turns sickly yellow. After about 15 s of use in total it collapses into a stump with no cover. A collapsed tree stays collapsed for the run |
| Shelter siege | After 4 s under cover, the enemies find you: extra enemies spawn in a ring 7.5 units around the tree, every 3 s at first and every 0.9 s after 14 more seconds, up to 10 at once. Leaving cover runs the siege timer down (2 per second) |
| HUD | A second bar (Acid Soak) stacks above the smog bar when both show. The status line says what to do: "Acid rain gathering (12s)", "ACID RAIN - take cover under a tree", "Under cover - the tree is corroding (62%)", "THEY'VE FOUND YOU - break out of cover!", "The shelter collapsed - find another tree!". A lime arrow points to the nearest healthy tree while you are in the rain |
| Rain look | Procedural: a green-grey sky tint, two depths of falling streaks, splash rings on the ground. None falls under a tree |

### Trees

Trees are placed from the world seed in 14-unit cells (55 % of cells have one), so a tree is always in the same place and nothing is stored. They exist all the time, so the forest is part of the world, and only the cells near the player are drawn. Trees have **no collider**: the player and enemies walk through them. They are drawn between the props and the haze, so haze and rain fall over them.

**Your own art:** drag a tree sprite and a stump sprite into the Art Library (`HazeBusterArt`) under **Shelter trees (acid rain cover)**. Until then, generated pixel-art placeholders are used. Run **HazeBuster > Art > Set Up Replaceable Art** if the library does not exist yet. Sprites are scaled to a height in character heights (`ShelterTreeField` > `Height In Characters`), so any pixel size works.

### Files

| File | Role |
| :--- | :--- |
| `Haze/ShelterTreeField.cs` | New. Seeded trees, cover queries, wear and collapse, placeholder art |
| `Haze/AcidRainExposure.cs` | New. The Acid Soak meter, penalties, tree wear and the siege |
| `Haze/HazeZoneField.cs` | Rewritten. Event types (haze or rain), rain strength at a point, density map channels B (rain) and A (tree cover) |
| `Haze/HazeHud.cs` | Rewritten. Two bars, a status line for both events, the arrow for safe points and trees |
| `Haze/HazeOverlay.cs` | New rain look settings (colour, tint, speed, density, slant) |
| `Haze/HazeSystem.cs` | Also creates the tree field and the Acid Soak meter |
| `Shaders/Resources/HazeBusterHaze.shader` | Rewritten with the rain layer, tree shade and no-rain-under-canopy |
| `Enemies/EnemySpawner.cs` | New `SpawnEnemyAt` and `SpawnSiegeEnemy`. Siege enemies count towards the normal enemy cap while alive, so regular spawns pause a little during a siege |
| `Player/PlayerController.cs` | New `rainSpeedMultiplier` (kept separate from the smog `speedMultiplier`, they multiply) |
| `Weapons/WeaponBase.cs` | New `corrosionMultiplier`, applied to every weapon's fire rate |
| `Art/ArtLibrary.cs` | New `shelterTree` and `collapsedTree` slots |

### Tuning (the Inspector of `_HazeSystem` while playing)

- **How often it rains:** `HazeZoneField` > Acid rain > `Rain Share`, forecast, active and clearing seconds. `Guarantee First Rain` off removes the guaranteed one.
- **How hard it hurts:** `AcidRainExposure` > `Fill Per Second`, `Recover Per Second`, `Drain Per Second`, `Min Fire Rate Multiplier`, `Min Speed Multiplier`.
- **How much cover there is:** `ShelterTreeField` > `Tree Chance`, `Cell Size`, `Canopy Radius`, `Life Seconds`.
- **How hard the siege is:** `AcidRainExposure` > Shelter siege: grace, ramp, the two intervals, `Siege Radius`, `Siege Max Enemies`.
- **Look:** `HazeOverlay` > Acid rain look.

### Things to know

- **Not compiled.** If the rain never shows, the haze shader failed to compile: select it in the Project window to read the error.
- **No colliders on trees.** Enemies walk through them, and the siege only comes from the spawner. Real obstacles would need colliders and enemy pathing.
- **Rain does not weaken fire enemies yet.** Rain and enemy interaction, like the haze one, is part of Step 3.
- **The Respirator Filter Mask does not help against acid.** A matching acid-proof upgrade is not built yet.
- **Event borders:** at the edge between a haze zone and a rain zone both fade out together, so there is a calm strip in between.
- **The first guaranteed rain** starts at a random time inside the origin zone's second cycle (about 150 to 210 s in, up to about 6 minutes). Set `First Event Delay` and the cycle lengths if you want it earlier.

## Known issues

Numbers come from the 1 Nov 2026 audit and are kept stable so other notes can refer to them.

### Fixed on 2 Nov 2026 (written, not yet compiled or play-tested)

| # | What changed |
| :-: | :--- |
| 1 | Enemy health scaling works. The spawner now sets `EnemyBase.healthMultiplier`, and each enemy applies it at the end of its own `Start()` through `FinalizeHealth()`. |
| 3 | `Assets/Editor/TagSetup.cs` adds the `Enemy` and `Hazard` tags automatically. |
| 4 | `DontDestroyOnLoad` is gone from `MetaProgressionManager`. `GameManager`, `SoundManager`, `MetaProgressionManager`, `UpgradeManager` and `UIManager` are scene-scoped singletons: the newest one wins, and each clears its static `Instance` when destroyed. `UIManager` unsubscribes from events. Victory and game over can pay credits only once. |
| 5 | The move-speed and dash-cooldown upgrades call `PlayerController.ApplyMetaBonuses()` instead of resetting to base values. A line in `PlayerController.Start()` that wiped the Lab dash-cooldown bonus right after it was applied was also removed (not in the original list). |
| 6 | Level-ups are queued. Each one shows its own 3 cards, and play resumes after the last. If no upgrade is left to offer, play resumes instead of showing an empty menu. |
| 7 | Dash and hurt invulnerability are separate flags. `PlayerHealth.isInvulnerable` is now read-only, and the dash uses `SetDashInvulnerable(bool)`. |
| 9 | `SoundManager` builds each procedural clip once, reuses it, and destroys the clips with the manager. |

Also found and fixed while working (not in the original list):

- A dew pickup could be counted twice in one frame (double EXP). It now has a `collected` guard.
- Two shots landing in the same frame could kill one enemy twice (double dew, and a double boss victory). `EnemyBase` now has an `isDead` guard, and a dead enemy no longer deals contact damage.
- The boss was removed when the player got more than 35 units away, so a run could not be won. The boss now sets `despawnWhenFar = false`.
- The spawner silently skipped a wave when a prefab was not assigned. It now falls back to an ember, and warns in the Console if the boss prefab is missing.
- Part of #13: `PlayerLocator` finds the player once, so enemies, pickups and the spawner no longer call `FindGameObjectWithTag` each. `PoolManager` reuses water droplets (Water Gun and Peat Sprinkler) and boss fireballs instead of creating and destroying them.

### Still open

| # | Severity | Where | Problem |
| :-: | :--- | :--- | :--- |
| 2 | High | Scene and prefabs | The saved scene has the Player, ground, managers and HUD, but there are no FireBoss, FireProjectile, BurningGround, FoamBomb or FoamPuddle prefabs. Without a boss prefab the boss never spawns, so a run cannot be won. |
| 8 | Medium | Sprite import | Fix written 13 Nov 2026, needs the two menu items run. Sprites import at 100 pixels per unit, so the player is 0.16 units tall while many numbers in the game assume about 1. The Art Library's World Height now sizes every character, and its Hitbox Radius resizes the circle collider. |
| 10 | Medium | `WaterTrail`, `FoamPuddle` | The Hydro-Dash puddle has no sprite, so it is invisible. `FoamPuddle.slowMultiplier` is never applied. |
| 11 | Low | `FoamBombLauncher` | `Vector3.zero` means "no target", so a target at the origin is ignored. Physics queries run every frame and allocate. |
| 12 | Low | Various | Dash covers 3.2 units (GDD: 4.5). Three Turbo Turbine ranks stack to about 20 / 36 / 49 % (GDD: 20 / 40 / 60 %). Default run is 300 s (GDD: 10-15 min). `Esc` pauses but there is no pause menu. |
| 13 | Low | Performance | Water droplets and boss fireballs are pooled now, but enemies and dew are still instantiated and destroyed. Enemies still use `OnTriggerStay2D`, which fires a lot in swarms. |

## GDD coverage

| GDD section | Status | Notes |
| :--- | :--- | :--- |
| 3.1 Controls | Done | `Esc` pauses, but no pause menu is shown. |
| 3.2 Dash base and invulnerability | Partial | Invulnerability now works (item 7 fixed). Distance is 3.2 units, not 4.5 (item 12). |
| 3.2 Hydro-Dash, Steam Burst, Double Tank, Turbo Turbine | Partial | Steam Burst and extra charges work. Trail is invisible. Turbine stacking differs. |
| 4 Smoky ambience and vision circle | Done (new, not compiled) | The haze overlay shader draws the dark ambience and the vision circle. No URP needed. See [Haze mechanic](#haze-mechanic-step-1-transboundary-haze). |
| 4 Glow and crackle outside the vision circle | Partial | Enemies glow faintly as embers outside the circle. No crackle sound. |
| 4 High-Beam Halogen | Done (new, not compiled) | The radius upgrade now changes the visible circle. |
| 4 Thermal Visor, Fog Penetrator | Missing | |
| 5 Water Gun: fire rate, multi-shot, size, pierce | Done | Multi-shot adds one stream per rank rather than the 1, 2, 3, 5 table. |
| 5 Water Gun: Water Pressure | Missing | Velocity and knockback are not upgradable. |
| 5 Peat Sprinkler | Partial | Unlock and nozzle count work. Rotation speed, radius and Cooling Mist are missing. |
| 5 Foam Bomb | Partial | Unlock and radius work. Puddle duration and Foam Potency are missing. |
| 5 Vision Light | Partial | Radius only. Intensity and Stun Flash are missing. |
| 6.1 Small Ember | Partial | Zig-zag movement works. Pack spawning does not. |
| 6.2 Burned Stump | Partial | The smoke puff does not push the vision light inward. |
| 6.3 Gambut Monster | Partial | Drops burning ground. No underground, surfacing or spark-spitting behaviour. |
| 6.4 Wildfire Nexus | Partial | Three HP-based phases. No fire-breath beam, Phase 2 does not dim vision, Phase 3 is not sector-based. No prefab. |
| 7 Meta-progression | Partial | Six perks and saving work. No Lab screen. Per-rank values differ from the GDD. |

## Roadmap

A full overhaul was started on 1 Nov 2026. The audit is finished and the Foundation step is written. **Nothing has been compiled in Unity yet.**

- [x] Audit the project against the GDD
- [x] Foundation (written, not yet compiled)
  - [x] Shared arena bounds: `ArenaBounds` is 60 x 60 and is used by the player clamp, the spawner and the wall tool. Since 2 Nov 2026 (not compiled) the arena is switched OFF by default so the world is endless. The arena code stays for a closed boss fight: while it is on, shots end at the edge, the camera keeps its view inside, and the player is clamped
  - [x] Cached sound effects
  - [x] Run and save lifecycle fixes
  - [x] Object pooling for the high-volume projectiles: water droplets (Water Gun and Peat Sprinkler) and boss fireballs use `PoolManager`. Enemies and dew are still created and destroyed. They appear only a few per second, so extra reset code is not worth it until profiling shows a need
- [ ] Player and weapons: one stat calculation for meta plus run bonuses, dash charges, every GDD weapon, vision and dash upgrade path
- [ ] Enemies: GDD behaviours, data-driven wave timeline, difficulty scaling, three-phase boss
- [ ] Upgrades: ranks, weighted rolls, evolutions, reroll, polished 3-card menu, pause screen showing the current build
- [ ] Meta-progression: Eco-Research Lab screen, JSON save, GDD perk values
- [x] Haze, Step 1 (written 19 Nov 2026, not compiled): procedural haze shader and vision circle without URP, zone events, exposure meter, safe points, foam and sprinkler clearing, mask upgrade, HUD, enemy fade. Acid Rain (Step 2) was written on 26 Nov 2026 (see its section). Still to do: enemy avoid and absorb behaviour (Step 3), Thermal Visor and Fog Penetrator
- [ ] Environment (partly done): streamed props and remembered marks are written (2 Nov 2026, not compiled). Still to do: drifting ash, caps on hazards and dew
- [ ] One-click "Build Complete Game" editor tool (tags, prefabs, scene, UI)
- [ ] Final checks and updated setup guide

### Next step

1. Open the project in Unity, let it compile, and fix any Console errors. `UISetupTool` and `PixelArtGenerator` were not opened this session. If one of them reports an error, look for a use of the removed `PlayerHealth.isInvulnerable` setter.
2. Play-test the pooled projectiles once a scene exists: droplets and fireballs should fire, hit, pierce and expire as before. A reused projectile keeps nothing from its last flight because `Initialize()` resets it. If a droplet or fireball prefab later gets a trail or particle child, clear it when the object is reused. Pooling enemies would need their stat setup and `FinalizeHealth()` moved out of `Start()`, which does not run again on reuse.
3. Re-run **HazeBuster > Create Complete Game UI & Level-Up Menu** once, then save the scene (Ctrl+S). This repairs the Level-Up menu in `SampleScene`. Then level up and check that the 3 cards appear and that clicking one resumes the game.
4. Play-test the endless world (2 Nov 2026, not compiled). Walk far in one direction and come back: the ground must never show a seam or an edge, and the props must be exactly where you left them. Remembered marks only appear once a `BurningGround` prefab exists (open issue 2), because that is what leaves them. Tune `EnvironmentStreamer` in the Inspector (chunk size, props per chunk, prop height in character heights) and assign your own sprites to Decor Sprites. The arena code (`ArenaBounds.enabled`) is kept for a future closed boss fight.
5. The scene now has a Player, ground, managers and HUD, but no boss, FireProjectile, BurningGround, FoamBomb or FoamPuddle prefabs (open issue 2). Consider the one-click "Build Complete Game" tool next.
6. Run the two menu items from Quick start step 7, save the scene, and play. Judge the size and the speeds by eye. Sizes live in the Art Library (World Height), speeds live in the Inspector of the Player and the enemy prefabs, and the camera zoom is the Main Camera's `Size`.

### Progress log

| Date | Step | State |
| :--- | :--- | :--- |
| 1 Nov 2026 | Audit against the GDD. Added `ArenaBounds.cs` | Done |
| 2 Nov 2026 | Foundation (bug fixes, arena clamping, projectile pooling). New: `Editor/TagSetup.cs`, `Utility/PlayerLocator.cs`, `Utility/PoolManager.cs`. Rewritten: `Core/SoundManager.cs`, `Enemies/EnemyBase.cs`, `Enemies/EnemySpawner.cs`, `Player/PlayerHealth.cs`, `Weapons/WaterProjectile.cs`, `Boss/FireProjectile.cs`. Edited: `Core/GameManager.cs`, `MetaProgression/MetaProgressionManager.cs`, `Upgrades/UpgradeManager.cs`, `UI/UIManager.cs`, `Player/PlayerController.cs`, `Environment/DewPickup.cs`, `Enemies/EmberEnemy.cs`, `Enemies/BurnedStumpEnemy.cs`, `Enemies/GambutEnemy.cs`, `Boss/FireBoss.cs`, `Weapons/WaterGun.cs`, `Weapons/PeatSprinkler.cs`, `Utility/ArenaBounds.cs`, `Editor/ArenaSetupTool.cs` | Written. Compiled in Unity on 23 Dec 2026 with no errors (only deprecation warnings) |
| 24 Dec 2026 | DOTween pass (DOTween is installed in `Assets/Plugins/Demigiant/DOTween`). Replaced hand-written coroutine animations with tweens: `EnemyBase` hurt flash, `DewPickup` arc-hop, `PlayerHealth` hurt pulse, `BurningGround` cool and fade, `FoamPuddle` expand and fade, `WaterTrail` fade. UI: `UpgradeCardUI` pop-in and hover (unscaled time), `UIManager` smooth health and EXP bars and a level-text punch | Written. Compiles with no errors. **Not play-tested** |
| 2 Nov 2026 | Arena code finished, then made optional. Edited: `Weapons/WaterProjectile.cs` and `Boss/FireProjectile.cs` (shots end at the arena edge while the arena is on), `Utility/CameraFollow.cs` (new `clampToArena`, only acts while the arena is on) | Written, **not compiled** |
| 2 Nov 2026 | Endless world, after the ground stopped following the player. New: `Environment/EnvironmentStreamer.cs` (chunked props, remembered marks, creates itself if the scene has none). Rewritten: `Utility/InfiniteGround.cs` (follows the camera, sizes itself to the view, locked to the world tile grid; the earlier `fitToArena` option is gone). Edited: `Utility/ArenaBounds.cs` (off by default), `Environment/BurningGround.cs` (leaves restored or scorched marks), `Enemies/EnemySpawner.cs` (boss spawn direction) | Written, **not compiled** |
| 2 Nov 2026 | Level-up cards never appeared and the game stayed paused. Cause: `UISetupTool` made plain Transforms instead of RectTransforms, so it crashed at `Cards_Container` before building the 3 cards or wiring `UIManager.levelUpPanel` and `upgradeCards`. Fixed in `Editor/UISetupTool.cs` (every UI object gets a RectTransform; safe to re-run to repair the scene; also fixes the stretched backdrop, the health and EXP bar fills and the text sizes). Safety nets: `UI/UIManager.cs` and `Upgrades/UpgradeManager.cs` now log a red error and auto-pick the first upgrade if the menu is missing, so the game can never freeze | Written, **not compiled**. The scene still needs the tool re-run |
| 13 Nov 2026 | Hell Maiden look, replaceable art, scale and enemy numbers. New: `Art/ArtLibrary.cs`, `Art/ArtSlot.cs`, `Utility/WorldScale.cs`, `Shaders/Resources/HazeBusterEndlessGround.shader`, `Editor/ArtSetupTool.cs`, `Editor/FeelSetupTool.cs`. Rewritten: `Utility/InfiniteGround.cs` (world-anchored endless surface instead of a tiled sprite, which could pop and shimmer). Edited: `Utility/CameraFollow.cs` (default tilt 35), `Environment/EnvironmentStreamer.cs` (props and marks sized in character heights, props stand on their feet, reads the Art Library), `Editor/PixelArtGenerator.cs` (no longer overwrites existing files or touches your own art's import settings), `Enemies/EmberEnemy.cs`, `BurnedStumpEnemy.cs`, `GambutEnemy.cs`, `Boss/FireBoss.cs` and `EnemyBase.cs` (speed, health and damage were forced in `Start()` on every spawn, so Inspector changes did nothing; they now come from the prefab) | Written, **not compiled**. Needs the two menu items run |
| 13 Nov 2026 | Secondary weapons, after-effects and pacing. Edited: `Upgrades/UpgradeManager.cs` (weapons locked and switched off at the start, unlock cards switch them on), `Weapons/FoamBombProjectile.cs` (adds the missing `FoamPuddle`), `Weapons/FoamPuddle.cs` (size and hit area), `Environment/BurningGround.cs` and its prefab (lifetime 6 s), `Enemies/GambutEnemy.cs` and `Gambut.prefab` (drop every 3.5 s), `Enemies/EnemySpawner.cs` (grace period, eased ramp, enemy cap), `Scenes/SampleScene.unity` (run length 600 s, spawn numbers, spawn ring 13, puddle 4 s) | Written, **not compiled** |
| 19 Nov 2026 | Haze mechanic Step 1 (Transboundary Haze). New: `Haze/` (6 scripts), `Shaders/Resources/HazeBusterHaze.shader`, `HazeBusterSpriteBillboardHaze.shader`. Edited: `Player/PlayerHealth.cs`, `PlayerController.cs`, `PlayerVision.cs`, `Enemies/EnemyBase.cs`, `Weapons/FoamPuddle.cs`, `PeatSprinkler.cs`, `Upgrades/UpgradeType.cs`, `UpgradeManager.cs` | Written, **not compiled** |
| 26 Nov 2026 | Acid rain, Step 2. New: `Haze/ShelterTreeField.cs`, `Haze/AcidRainExposure.cs`. Rewritten: `Haze/HazeZoneField.cs` (event types, rain channels), `Haze/HazeHud.cs` (two bars), `Shaders/Resources/HazeBusterHaze.shader` (rain layer). Edited: `Haze/HazeOverlay.cs`, `Haze/HazeSystem.cs`, `Enemies/EnemySpawner.cs`, `Player/PlayerController.cs`, `Weapons/WeaponBase.cs`, `Art/ArtLibrary.cs`. (Camera yaw is a separate entry below.) Also earlier on 20 Nov: safe points now shrink and run out while you stand in them (`Haze/HazeZoneField.cs`) | Written, **not compiled** |
| 26 Nov 2026 | Camera yaw (rotation of the slanted view). Edited: `Utility/SlantedPerspective.cs` (yaw state, screen and world direction helpers, `VisibleLocalHalfExtents`, `VisibleHalfExtents` is now the world-axis bounding box, `ViewYawDegrees`), `Utility/CameraFollow.cs` (`Yaw Angle`), `Utility/InfiniteGround.cs` (surface turns with the view), `Haze/HazeOverlay.cs` (quad turns, map uses the bounding box, `_HazeView` global), `Haze/HazeSystem.cs`, `Shaders/Resources/HazeBusterHaze.shader` (rain falls towards the screen bottom), `Haze/HazeHud.cs` (arrow in camera space), `Player/PlayerController.cs` (screen-relative WASD, flip by screen side) | Written, **not compiled** |

| 25 Dec 2026 | Boss and end screens. New: `Boss/BossCutscene.cs`, `Boss/BossEffects.cs`, `UI/CutsceneOverlay.cs`, `UI/EndScreen.cs`, `UI/MainMenu.cs`, `UI/RuntimeUI.cs`, `Scenes/MainMenu.unity` (first in Build Profiles). Rewritten: `Boss/FireBoss.cs`. Edited: `Utility/CameraFollow.cs` (`Shake`, `FocusOn`, `ReleaseFocus`), `Core/GameManager.cs` (new `Cutscene` state, `GoHome()`), `Enemies/EnemyBase.cs` (`immuneToKnockback`), `Boss/FireProjectile.cs`, `UI/UIManager.cs`, `Prefabs/Enemies/Boss/BOSS.prefab` | Compiles with no errors. Boss spawn, intro and death start and run without errors, but the full scenes were **not watched** (the editor ran too slowly when driven remotely) |

**Boss (25 Dec 2026).** Intro: the game freezes, black bars slide in, the camera glides to the boss, the ground rumbles, the boss rises, the name banner slams in with a big shake, then control returns (Space or click skips). The boss is 1.7x larger (`sizeMultiplier`), has 3500 HP, speed 0.9, contact damage 55, fireballs 1.8x larger doing 35 (nova) and 45 (barrage), and cannot be knocked back. Heavy attacks punch its body and shake the camera. Death: a chain of explosions, a huge blast and white flash, then the fire goes out (charred grey, steam, nearby flames and fireballs extinguished) before it fades and VICTORY shows. The boss prefab now has its fireball, burning-ground and ember prefabs assigned, and the stray `FireProjectile` component is removed (its collider is explicitly a trigger).

**End screens.** `EndScreen` shows GAME OVER or VICTORY with Restart and Home buttons (keys R and H). `Home` loads the `MainMenu` scene (Play and Quit buttons). The old `gameOverPanel` and `victoryPanel` fields in `UIManager` are now unused.

| 25 Dec 2026 | Boss fireballs can no longer be shot down (`Boss/FireProjectile.cs`: water passes through; only the boss death scene extinguishes them). Upgrade ranks. New: `Upgrades/UpgradeRank.cs`, `UpgradeRankStyle.cs`, `UpgradeRankLibrary.cs`, `UpgradeRankRules.cs`, `UpgradeOffer.cs`, `Editor/UpgradeRankAssetTool.cs`, assets in `Resources/UpgradeRanks/` and `Resources/HazeBusterUpgradeRanks.asset`. Rewritten: `UI/UpgradeCardUI.cs`. Edited: `Upgrades/UpgradeManager.cs` (offers, `RollRank`, `ApplySelectedUpgrade(UpgradeOffer)`), `Upgrades/UpgradeData.cs` (`canHaveRank`, `autoDescribe`), `UI/UIManager.cs` | Compiles with no errors. A level-up was triggered in play mode and the cards showed their rank labels, colours and scaled text |

**Upgrade ranks (25 Dec 2026).** Each offered card rolls Common, Uncommon, Rare, Epic or Legendary. Every rank is its own asset in `Assets/Resources/UpgradeRanks/` (`Rank_Common.asset` ... `Rank_Legendary.asset`), held by `Assets/Resources/HazeBusterUpgradeRanks.asset`. On each asset you can change: roll weight (default 60 / 25 / 10 / 4 / 1), effect multiplier (1 / 1.25 / 1.5 / 2 / 3), background sprite and colour, frame sprite or outline colour and thickness, label, title and description colours, glow (sprite, colour, size, pulse), hover size, and a decoration prefab placed on top of the card. Missing assets fall back to built-in looks; **HazeBuster > Create Upgrade Rank Assets** recreates any that are missing and never overwrites yours. Unlock cards (weapons, dash evolutions) and the +1 dash charge are always Common. Whole-number effects (streams, pierce, nozzles) are rounded, and Respirator Mask and Dash Cooldown are capped. Built-in card text is rewritten with the scaled numbers; upgrade assets with hand-written text get a "Rank bonus" line. `UpgradeManager.enableRanks` turns the system off.

Planned approach for the rest: distance-based hit detection instead of physics callbacks, pooled projectiles, enemies and pickups, and one place that combines base, meta and run stat bonuses.

## Documents

| File | Purpose |
| :--- | :--- |
| [`HAZEBUSTER_GDD.md`](HAZEBUSTER_GDD.md) | Game design document (source of truth) |
| [`UNITY_SETUP_GUIDE.md`](UNITY_SETUP_GUIDE.md) | Manual scene, prefab and manager setup. Assumes URP, which is not installed |
| [`NEXT_STEPS_UPGRADE_MENU.txt`](NEXT_STEPS_UPGRADE_MENU.txt) | Level-up menu and tuning notes. Its boss timeline (5:00) differs from the GDD (10:00 or 15:00) |
