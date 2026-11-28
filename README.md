# ECHO ISLAND — original first-person exploration adventure

**Genre:** atmospheric exploration / environmental puzzle adventure  
**Platform:** Windows 10/11, x64  
**Engine:** Unity 6 (6000.0.30f1)  
**Language:** Russian UI and story  
**Status:** playable vertical-slice source project; Windows executable must be built in Unity Editor.

## The game

The island has lost its voice. Explore a floating ruin above a deep sea, find memory fragments, awaken three ancient light sources, and use a resonance pulse to reveal a hidden bridge to the final gate.

This is an original game concept and implementation. It does not use the characters, levels, code, art, names, UI, or proprietary assets of SHRED A BILL or any other commercial game.

## Gameplay

- First-person movement: WASD, mouse look, Shift to sprint, Space to jump.
- Q sends a resonance pulse that reveals hidden bridge stones for a short time.
- E collects memory fragments and activates the ancient shrines you are looking at.
- Restore three shrines to unlock the final gate.
- Find up to seven memory fragments to discover the island's story.
- Pause with Esc. Shrine and memory progress is saved locally.

## Open the project

1. Clone or download this repository.
2. In Unity Hub choose **Add > Add project from disk** and select the repository folder.
3. Open the project in Unity 6. Wait for scripts to compile.
4. The editor setup creates Assets/Scenes/EchoIsland.unity automatically. If it does not, use **ECHO ISLAND > Generate or Repair Game Scene**.
5. Open Assets/Scenes/EchoIsland.unity and press **Play**.

## Build the Windows game

In Unity use **ECHO ISLAND > Build Windows 64-bit**. The build is created at:

Builds/Windows/EchoIsland.exe

The Windows executable is not committed to Git because it is generated output and includes Unity runtime files.

## Art and licensing

The island now combines original procedural ruins and gameplay props with seven imported Kenney Nature Kit 3D models (oak, palm and pine trees, detailed bush, rock, grass and flower). The source models are CC0 1.0 and their source/license are recorded in `Assets/Art/Nature/LICENSE.md`. The project uses Unity glTFast to import GLB models directly in the Editor. Procedural surface textures, fog, sky atmosphere, soft shadows and anti-aliasing are configured by the game. Official license references:
- [Poly Haven — CC0 asset license](https://polyhaven.com/license)
- [Kenney — game asset license FAQ](https://kenney.nl/support)

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look |
| Shift | Sprint |
| Space | Jump |
| Q | Resonance pulse |
| E | Interact / collect |
| Esc | Pause |

## Project layout

- Assets/Scripts/EchoIslandGame.cs — world generation, game loop, interactions, HUD, player controller, shrines, memory fragments, hidden bridge.
- Assets/Editor/EchoIslandProjectSetup.cs — scene generation and Windows build command.
- Assets/Scenes/ — generated playable scene.
- Packages/manifest.json — Unity package manifest.
- ProjectSettings/ProjectVersion.txt — Unity editor version.

## Current limitations

This is a playable prototype / vertical slice, not a finished commercial release. It currently has one compact island level, stylized environment with imported CC0 nature assets, no voice acting, no voice acting, and no prebuilt .exe. The scene and Windows build are generated locally by Unity.
