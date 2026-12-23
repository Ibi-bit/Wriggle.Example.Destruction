using System.Numerics;
using Raylib_cs;
using Wriggle.Sound;
using Wriggle.World;

namespace WriggleDestruction.Scenes;

/// <summary>
/// Turns the destructible terrain into walls for Wriggle.Sound and plays the bangs.
/// Positions passed in are world pixels; the sound grid works in tiles.
/// </summary>
public sealed class SoundStage : IDisposable
{
    private const int TilePixels = 10; // one tile is 12.5 cm of sound

    private readonly int _tilesX, _tilesY;
    private readonly bool[,] _walls;
    private readonly SoundWorld _sound;
    private readonly SoundBank _bank;
    private readonly int _gunshot, _explosion;
    private readonly uint[] _wavePixels;
    private readonly Texture2D _waves;
    private int _waveVersion;

    public Vector2 Listener { get; private set; }
    public string? Error => _sound.Error ?? _bank.LoadError;

    public float Volume
    {
        get => _sound.Output.Volume;
        set => _sound.Output.Volume = value;
    }

    public SoundStage(Terrain terrain, Vector2 listener)
    {
        (_tilesX, _tilesY) = (terrain.W / TilePixels, terrain.H / TilePixels);
        _walls = new bool[_tilesX, _tilesY];
        for (int y = 0; y < _tilesY; y++)
            for (int x = 0; x < _tilesX; x++)
                _walls[x, y] = IsWall(terrain, x, y);

        Listener = listener;
        _sound = new SoundWorld(_walls, listener / TilePixels);
        _sound.SetListener(listener / TilePixels, 0f);

        _bank = new SoundBank(_sound.Solver,
            Path.Combine(AppContext.BaseDirectory, "Content", "audio"),
            Path.Combine(AppContext.BaseDirectory, "sounds")); // drop files here to load them too
        _gunshot = _bank.Find("gunshot");
        _explosion = _bank.Find("explosion");
        _bank.SetLoudnessDb(_gunshot, 32f); // loud enough to overload the "microphone"
        _bank.SetLoudnessDb(_explosion, 24f);

        _wavePixels = new uint[_sound.Solver.Width * _sound.Solver.Height];
        Image blank = Raylib.GenImageColor(_sound.Solver.Width, _sound.Solver.Height, Color.Blank);
        _waves = Raylib.LoadTextureFromImage(blank);
        Raylib.UnloadImage(blank);
    }

    public void MoveListener(Vector2 position)
    {
        Listener = position;
        _sound.SetListener(position / TilePixels, 0f);
    }

    public void Gunshot(Vector2 position) =>
        _sound.PlayRaw(_bank.OneShot(_gunshot), position / TilePixels, _bank.Gain(_gunshot));

    // The explosion is already as dense as it should be, so no extra saturation.
    public void Explosion(Vector2 position) =>
        _sound.PlayRaw(_bank.OneShot(_explosion, saturate: false), position / TilePixels, _bank.Gain(_explosion));

    /// <summary>Tells the sound which tiles changed. Call after the terrain has been carved.</summary>
    public void UpdateWalls(Terrain terrain)
    {
        List<WallEdit> edits = [];
        for (int y = 0; y < _tilesY; y++)
            for (int x = 0; x < _tilesX; x++)
            {
                bool wall = IsWall(terrain, x, y);
                if (wall == _walls[x, y]) continue;
                _walls[x, y] = wall;
                edits.Add(new WallEdit(x, y, wall ? 1f : 0f));
            }
        if (edits.Count > 0) _sound.SetWalls(edits);
    }

    /// <summary>A tile is a wall when at least half of its pixels are solid.</summary>
    private static bool IsWall(Terrain terrain, int tileX, int tileY)
    {
        int solid = 0;
        for (int y = 0; y < TilePixels; y++)
            for (int x = 0; x < TilePixels; x++)
                if (terrain.IsSolid(tileX * TilePixels + x, tileY * TilePixels + y))
                    solid++;
        return solid * 2 >= TilePixels * TilePixels;
    }

    /// <summary>Draws the low-frequency wave simulation over the world.</summary>
    public void DrawWaves()
    {
        if (_sound.Output.TryGetImage(ref _waveVersion, _wavePixels))
            Raylib.UpdateTexture(_waves, _wavePixels);
        Raylib.DrawTexturePro(_waves,
            new Rectangle(0, 0, _waves.Width, _waves.Height),
            new Rectangle(0, 0, _tilesX * TilePixels, _tilesY * TilePixels),
            Vector2.Zero, 0f, new Color(255, 255, 255, 150));
    }

    public void Dispose()
    {
        _bank.Dispose();
        _sound.Dispose();
        Raylib.UnloadTexture(_waves);
    }
}
