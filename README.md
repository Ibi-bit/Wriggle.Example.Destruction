# Wriggle Destruction

![Destruction example](screenshot.png)

A small destructible-terrain sandbox example for [Wriggle](https://github.com/Ibi-bit/Wriggle).

It teaches the **Physics** module (hilly pixel terrain, gravity, `CircleBody` balls, and `ExplosionAreaEffect` carving and radial impulses) and the **VisualEffects** module (`ExplosionEffect`).

Open [Scenes/GameScene.cs](Scenes/GameScene.cs) first: it contains the whole sandbox.

## Controls

- Left click: explode (carves terrain and pushes balls)
- Right click: spawn a ball
- R: reset
- ImGui window: explosion radius, force and gravity sliders

## Run

```bash
git clone --recurse-submodules https://github.com/Ibi-bit/Wriggle.Example.Destruction.git
cd Wriggle.Example.Destruction
dotnet run
```

New to Wriggle? See the [Wriggle wiki](https://github.com/Ibi-bit/Wriggle/wiki).
