using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace SolsDawn.Engine;

public sealed class Clip
{
    public Clip(string asset)
    {
        Asset = asset;
    }

    public string Asset { get; }
    public Vector2 FrameSize { get; init; } = new(64, 64);
    public int Row { get; init; }
    public int First { get; init; }
    public int Count { get; init; }
    public float Fps { get; init; } = 12;
    public bool Loop { get; init; } = true;
    public Vector2? Pivot { get; init; }
    public float PixelsPerUnit { get; init; } = 64;

    private Texture2D? _texture;
    private int _loadedCount;

    internal Texture2D Texture
    {
        get
        {
            if (_texture is null)
                Load();
            return _texture!;
        }
    }

    internal int FrameCount
    {
        get
        {
            if (Count > 0)
                return Count;
            if (_texture is null)
                Load();
            return _loadedCount;
        }
    }

    internal float Duration => FrameCount / Fps;

    internal int CountFor(int textureWidth) => Count > 0 ? Count : textureWidth / (int)FrameSize.X - First;

    internal string? Check(int textureWidth, int textureHeight)
    {
        var width = (int)FrameSize.X;
        var height = (int)FrameSize.Y;
        if (width <= 0 || height <= 0)
            return "frame size must be positive";
        if (Fps <= 0)
            return "Fps must be positive";
        if (Row < 0 || First < 0 || Count < 0)
            return "Row, First and Count can't be negative";
        var count = CountFor(textureWidth);
        if (count <= 0)
            return "no frames";
        if ((First + count) * width > textureWidth || (Row + 1) * height > textureHeight)
            return $"frames are outside the {textureWidth}x{textureHeight} texture";
        return null;
    }

    internal int FrameAt(float time)
    {
        var count = FrameCount;
        var frame = (int)MathF.Floor(time * Fps);
        return Loop ? frame % count : Math.Min(frame, count - 1);
    }

    internal Rectangle Source(int frame)
    {
        var width = (int)FrameSize.X;
        var height = (int)FrameSize.Y;
        return new Rectangle((First + frame) * width, Row * height, width, height);
    }

    internal Matrix Local(bool flipX)
    {
        var pivot = Pivot ?? FrameSize / 2;
        var flip = flipX ? -1 : 1;
        return Matrix.CreateScale(flip * FrameSize.X / PixelsPerUnit, -FrameSize.Y / PixelsPerUnit, 1) *
               Matrix.CreateTranslation(-flip * pivot.X / PixelsPerUnit, pivot.Y / PixelsPerUnit, 0);
    }

    private void Load()
    {
        Texture2D texture;
        try
        {
            texture = GameplayAPI.Content.Load<Texture2D>("Content/" + Asset);
        }
        catch (ContentLoadException e)
        {
            throw Log.Graphics.FatalException($"Clip asset {Asset} can't be loaded: {e.Message}");
        }

        if (Check(texture.Width, texture.Height) is { } error)
            throw Log.Graphics.FatalException($"Clip {Asset}: {error}");

        _loadedCount = CountFor(texture.Width);
        _texture = texture;
    }
}
