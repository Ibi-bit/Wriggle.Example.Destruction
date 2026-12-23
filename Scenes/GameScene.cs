using System.Numerics;
using ImGuiNET;
using Raylib_cs;
using Wriggle.Core;
using Wriggle.Physics;
using Wriggle.VisualEffects;
using Wriggle.World;

namespace WriggleDestruction.Scenes;

public sealed class GameScene : Scene
{
    public override string Name => "Game";

    private const int WorldWidth = 1280;
    private const int WorldHeight = 720;
    private const float DefaultExplosionRadius = 90f;
    private const float DefaultExplosionForce = 900f;
    private const float DefaultGravity = 600f;

    // A stone bunker to listen from: its outside edges, wall thickness and floor height.
    private const int BunkerLeft = 800;
    private const int BunkerRight = 1040;
    private const int BunkerTop = 330;
    private const int BunkerFloor = 440;
    private const int BunkerWall = 20;
    private static readonly Vector2 ListenerStart = new(940f, 395f);

    private PhysicsWorld _world = null!;
    private SoundStage _stage = null!;
    private bool _showWaves = true;
    private readonly List<CircleBody> _balls = [];
    private readonly List<ExplosionEffect> _effects = [];
    private float _explosionRadius = DefaultExplosionRadius;
    private float _explosionForce = DefaultExplosionForce;
    private float _gravity = DefaultGravity;

    public override void OnEnter()
    {
        Controller.Rebind("explode", InputBinding.Mouse(MouseButton.Left));
        Controller.Rebind("spawn-ball", InputBinding.Mouse(MouseButton.Right));
        Controller.Rebind("reset", InputBinding.Keyboard(KeyboardKey.R));
        Controller.Rebind("shoot", InputBinding.Keyboard(KeyboardKey.F));
        Controller.Rebind("waves", InputBinding.Keyboard(KeyboardKey.V));
        Controller.Rebind("listen", InputBinding.Mouse(MouseButton.Middle));

        BuildWorld();
        _stage = new SoundStage(_world.Terrain, ListenerStart);
    }

    public override void Update(float dt)
    {
        float stepDt = Math.Clamp(dt, 0f, 1f / 30f);
        Vector2 mouse = Raylib.GetMousePosition();
        bool mouseOverUI = ImGui.GetIO().WantCaptureMouse;

        if (!mouseOverUI && Controller.WasPressed("explode"))
            Explode(mouse);
        if (!mouseOverUI && Controller.WasPressed("spawn-ball"))
            AddBall(mouse, Random.Shared.Next(12, 25));
        if (Controller.WasPressed("reset"))
            ResetWorld();
        if (!mouseOverUI && Controller.WasPressed("shoot"))
            _stage.Gunshot(mouse);
        if (!mouseOverUI && Controller.IsDown("listen"))
            _stage.MoveListener(mouse);
        if (Controller.WasPressed("waves"))
            _showWaves = !_showWaves;

        _world.Gravity = _gravity;
        _world.Step(stepDt);

        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            _effects[i].Update(stepDt);
            if (_effects[i].IsFinished)
            {
                _effects[i].Dispose();
                _effects.RemoveAt(i);
            }
        }

        for (int i = _balls.Count - 1; i >= 0; i--)
        {
            CircleBody ball = _balls[i];
            float margin = ball.Radius * 2f + 100f;
            if (ball.Position.Y > WorldHeight + margin
                || ball.Position.X < -margin
                || ball.Position.X > WorldWidth + margin)
            {
                _world.RemoveBody(ball);
                _balls.RemoveAt(i);
            }
        }
    }

    public override void Draw()
    {
        _world.Terrain.Draw();
        _world.Draw();
        if (_showWaves)
            _stage.DrawWaves();
        Raylib.DrawCircleV(_stage.Listener, 7f, Color.Yellow);
        Raylib.DrawText("you", (int)_stage.Listener.X - 15, (int)_stage.Listener.Y - 28, 18, Color.Yellow);
        foreach (ExplosionEffect effect in _effects)
            effect.Draw();

        const string controls = "Left click: explode   F: gunshot   Middle: move listener   Right click: ball   V: waves   R: reset";
        int controlsX = (Raylib.GetScreenWidth() - Raylib.MeasureText(controls, 20)) / 2;
        Raylib.DrawText(controls, controlsX, Raylib.GetScreenHeight() - 40, 20, Color.LightGray);

        string bodies = $"Bodies: {_world.BodyCount}";
        int bodiesX = Raylib.GetScreenWidth() - Raylib.MeasureText(bodies, 20) - 12;
        Raylib.DrawText(bodies, bodiesX, 12, 20, Color.White);

        if (_stage.Error is { } error)
            Raylib.DrawText(error, 12, 40, 18, Color.Orange);
    }

    public override void DrawDebugUI()
    {
        ImGui.SetNextWindowPos(new Vector2(12f, 200f), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("Destruction", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.SliderFloat("Explosion radius", ref _explosionRadius, 20f, 220f);
            ImGui.SliderFloat("Explosion force", ref _explosionForce, 0f, 2000f);
            ImGui.SliderFloat("Gravity", ref _gravity, 0f, 2000f);
            float volume = _stage.Volume;
            if (ImGui.SliderFloat("Volume", ref volume, 0f, 1.5f))
                _stage.Volume = volume;
        }
        ImGui.End();
    }

    public override void OnExit()
    {
        foreach (ExplosionEffect effect in _effects)
            effect.Dispose();
        _effects.Clear();
        _stage.Dispose();
        _world.Terrain.Unload();
    }

    private void BuildWorld()
    {
        _world = new PhysicsWorld(CreateTerrain()) { Gravity = _gravity };
        _balls.Clear();

        for (int i = 0; i < 6; i++)
        {
            float x = 140f + i * 200f;
            float y = SurfaceY((int)x) - 90f - (i % 3) * 55f;
            AddBall(new Vector2(x, y), 15f + (i % 3) * 5f);
        }
    }

    private void ResetWorld()
    {
        foreach (ExplosionEffect effect in _effects)
            effect.Dispose();
        _effects.Clear();
        _balls.Clear();
        _world.Terrain.Unload();

        _explosionRadius = DefaultExplosionRadius;
        _explosionForce = DefaultExplosionForce;
        _gravity = DefaultGravity;
        BuildWorld();
        _stage.UpdateWalls(_world.Terrain);
        _stage.MoveListener(ListenerStart);
    }

    private void Explode(Vector2 position)
    {
        new ExplosionAreaEffect(position, _explosionRadius, _explosionForce, 0f).ApplyEffect(_world);
        _effects.Add(new ExplosionEffect(position, _explosionRadius));
        // Open up the walls first, so the bang is heard through the hole it just made.
        _stage.UpdateWalls(_world.Terrain);
        _stage.Explosion(position);
    }

    private void AddBall(Vector2 position, float radius)
    {
        CircleBody ball = new(position, radius / 15f, radius, 0.5f);
        _balls.Add(ball);
        _world.AddBody(ball);
    }

    private static float SurfaceY(int x)
    {
        return WorldHeight * 0.62f
            + 65f * MathF.Sin(x * 0.006f)
            + 30f * MathF.Sin(x * 0.017f + 1.3f)
            + 12f * MathF.Sin(x * 0.041f + 0.5f);
    }

    private static void DrawBunker(ref Image image)
    {
        Color stone = new(150, 150, 160, 255);
        int width = BunkerRight - BunkerLeft;
        int height = BunkerFloor - BunkerTop;
        Raylib.ImageDrawRectangle(ref image, BunkerLeft, BunkerTop, width, BunkerWall, stone);
        Raylib.ImageDrawRectangle(ref image, BunkerRight - BunkerWall, BunkerTop, BunkerWall, height, stone);
        // Sealed, so what you hear changes a lot once you blow it open.
        Raylib.ImageDrawRectangle(ref image, BunkerLeft, BunkerTop, BunkerWall, height, stone);
    }

    private static Terrain CreateTerrain()
    {
        Image image = Raylib.GenImageColor(WorldWidth, WorldHeight, new Color(0, 0, 0, 0));
        Color grass = new(92, 168, 74, 255);
        Color dirt = new(124, 86, 58, 255);
        Color rock = new(72, 66, 80, 255);

        for (int x = 0; x < WorldWidth; x++)
        {
            // The ground is levelled under the bunker.
            int surface = x >= BunkerLeft && x < BunkerRight ? BunkerFloor : (int)SurfaceY(x);
            int grassEnd = Math.Min(WorldHeight, surface + 8);
            int dirtEnd = Math.Min(WorldHeight, surface + 55);
            Raylib.ImageDrawRectangle(ref image, x, surface, 1, grassEnd - surface, grass);
            if (dirtEnd > grassEnd)
                Raylib.ImageDrawRectangle(ref image, x, grassEnd, 1, dirtEnd - grassEnd, dirt);
            if (WorldHeight > dirtEnd)
                Raylib.ImageDrawRectangle(ref image, x, dirtEnd, 1, WorldHeight - dirtEnd, rock);
        }

        DrawBunker(ref image);

        // Terrain only gets a GPU texture when loaded via FromImage, so round-trip through a temp PNG.
        string path = Path.Combine(Path.GetTempPath(), $"wriggle_terrain_{Environment.ProcessId}.png");
        try
        {
            Raylib.ExportImage(image, path);
            return Terrain.FromImage(path);
        }
        finally
        {
            Raylib.UnloadImage(image);
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
