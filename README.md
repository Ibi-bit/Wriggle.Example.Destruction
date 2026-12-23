# Wriggle Destruction

![Destruction example](screenshot.png)

[![Video: bangs heard from a sealed bunker, before and after blowing a hole in it](media/destruction.png)](media/destruction.mp4)

▶ [Watch with sound](media/destruction.mp4): bangs heard from a sealed bunker, before and after blowing a hole in it.

A small destructible-terrain sandbox example for [Wriggle](https://github.com/Ibi-bit/Wriggle).

It teaches the **Sound** module (the terrain is the walls: bangs are muffled through stone, travel round corners, and come through clearly once you blow a hole), the **Physics** module (hilly pixel terrain, gravity, `CircleBody` balls, and `ExplosionAreaEffect` carving and radial impulses) and the **VisualEffects** module (`ExplosionEffect`).

You start as the yellow listener inside a sealed stone bunker. Blow something up outside, then blow a hole in the wall and do it again.

Open [Scenes/GameScene.cs](Scenes/GameScene.cs) first: it contains the sandbox. [Scenes/SoundStage.cs](Scenes/SoundStage.cs) connects it to the sound.

## Controls

- Left click: explode (carves terrain and pushes balls)
- F: fire a gunshot at the mouse
- Middle mouse (hold): move the listener
- V: show or hide the sound waves
- Right click: spawn a ball
- R: reset
- ImGui window: explosion radius, force, gravity and volume sliders

Sound is tested on Linux x64 only.

## Run

```bash
git clone --recurse-submodules https://github.com/Ibi-bit/Wriggle.Example.Destruction.git
cd Wriggle.Example.Destruction
dotnet run
```

New to Wriggle? See the [Wriggle wiki](https://github.com/Ibi-bit/Wriggle/wiki).
