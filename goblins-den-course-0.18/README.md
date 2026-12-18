# Goblins' Den — C# conversion

A C# port of the Goblins' Den course project from Gamedev Tavern. The original scenes, models, animations, sounds, shaders, input bindings, and game mechanics are retained. All 48 GDScript files have been replaced by C# scripts.

Requires **Godot 4.6.1 .NET** (the standard Godot build cannot execute C#) and the **.NET 8 SDK**. Open `project.godot`, build the C# project, then press F6 on a scene or F5 to play the game. `GoblinsDen.sln` can also be opened in a C# IDE.

```sh
dotnet build GoblinsDen.sln
godot --editor --path .
```

Controls: WASD to move, Shift to run, Space to jump, E to pick up, F to kick/open doors, left mouse to attack/throw carried furniture, right mouse to block, R to throw a weapon or restart after death.

## Verification

From this directory:

```sh
python3 tests/run_checks.py
# Linux: also test the actual OpenGL renderer through Xvfb/Mesa
python3 tests/run_checks.py --rendered
```

Use `--godot /path/to/Godot` if the .NET executable is not named `godot`. In an offline environment, use `--package-source /path/to/GodotSharp/Tools/nupkgs`; these packages ship with the Godot .NET download. Otherwise NuGet access is required for the first build.

The runner checks serialized resource paths and exported node bindings, builds Debug and ExportRelease with warnings treated as errors, imports assets, opens the room/door editor tools, runs integration checks inside Godot, and launches the main scene. Integration checks cover all game scenes, custom resource data, health/durability, equipment, player/enemy states, movement, HUD signals, hit stop, projectiles, traps, doors, keys, death, and repeated restarts. Godot can log runtime errors and still return exit code zero, so the runner checks its logs too. Logs are saved to `tests/results/`.

## Port details

Exported C# properties use PascalCase; scenes and resources have matching property names and NodePaths. Custom data resources use `[GlobalClass]`, and the door/room editor helpers retain `[Tool]`. Autoloads expose `Instance`, and signals use Godot C# events. State data remains reference counted.

C# event handlers disconnect when a state or scene exits. Internal state transitions defer until the current callback finishes, avoiding changes to a node while it enters the tree. Physics callbacks defer projectile collision-object changes. Spawn transforms are assigned relative to the level before projectile `_Ready` runs. These adaptations preserve the gameplay while respecting Godot's C# and physics lifecycle.

Small correctness fixes included during the port: the health HUD receives damage notifications after health changes; sleeping projectiles convert to pickups only once; freed pickups are not highlighted; restarts clear key icons; editor setters tolerate exports that have not been assigned yet; a goblin texture references its source PNG rather than an editor cache file; navigation waits for the map to synchronize.

Automated checks do not establish identical visual appearance, audio quality, or game feel to the tutorial. A complete interactive playthrough remains useful for those aspects.

Forced `--quit-after` shutdowns intermittently reported fire/boiling WAV playback resources still in use in this sandbox. World teardown explicitly stops and detaches audio streams; integration checks that remove the world and allow subsequent frames to run shut down cleanly. The runner treats shutdown leak diagnostics as failures and still runs the remaining smoke checks. Software OpenGL also reports that V-Sync is unavailable under Xvfb. Neither check establishes real-device audio quality.

## Recorded validation

Validated with Godot 4.6.1 .NET, .NET SDK 8.0.428, and Mesa llvmpipe on Linux:

- Debug and ExportRelease compile with zero warnings/errors.
- All 52 game scenes load and instantiate.
- 76 integration assertions pass in headless and software OpenGL runs.
- Room and door editor scenes load with their C# tool scripts.
- Serialized references resolve, and no `.gd` scripts or references remain.
- Headless and rendered main-scene smoke tests pass on the final run.
- The rendered test saves `tests/results/gameplay.png` for visual inspection.
- Final runner result: all checks passed; `tests/results/summary.log` records the stages.

See the forced-shutdown caveat above. Standalone packaged exports and a complete manual playthrough were not validated.
