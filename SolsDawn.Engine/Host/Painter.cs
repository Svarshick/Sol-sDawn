extern alias Extended;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using nkast.Aether.Physics2D.Collision.Shapes;
using Matrix3x2 = Extended::MonoGame.Extended.Matrix3x2;

namespace SolsDawn.Engine;

internal enum DrawKind : byte
{
    Circle,
    CircleBorder,
    Rectangle,
    Triangle,
    Line,
    Texture
}

internal struct DrawCommand
{
    public float Layer;
    public int Order;
    public DrawKind Kind;
    public Vector2 A;
    public Vector2 B;
    public Vector2 C;
    public float F0;
    public float F1;
    public Color Color;
    public Texture2D? Texture;
    public Matrix World;
    public Rectangle Source;
}

internal class Painter
{
    public const float DebugLayer = 1e6f;

    private static readonly Comparison<DrawCommand> ByLayer = (x, y) =>
    {
        var layer = x.Layer.CompareTo(y.Layer);
        return layer != 0 ? layer : x.Order.CompareTo(y.Order);
    };

    private readonly ShapeBatch? _shapeBatch;
    private readonly List<DrawCommand> _commands = new();

    public Painter(GraphicsDevice? graphicsDevice)
    {
        if (graphicsDevice is not null)
            _shapeBatch = new ShapeBatch(graphicsDevice);
    }

    internal ReadOnlySpan<DrawCommand> Sort()
    {
        var commands = CollectionsMarshal.AsSpan(_commands);
        commands.Sort(ByLayer);
        return commands;
    }

    internal void Clear() => _commands.Clear();

    public void DoDraws(Matrix view)
    {
        var batch = _shapeBatch ?? throw new InvalidOperationException("Painter has no graphics device");
        batch.Begin(view: view, samplerState: SamplerState.PointClamp, rasterizerState: RasterizerState.CullNone);
        foreach (ref readonly var c in Sort())
        {
            switch (c.Kind)
            {
                case DrawKind.Circle:
                    batch.FillCircle(c.A, c.F0, c.Color);
                    break;
                case DrawKind.CircleBorder:
                    batch.BorderCircle(c.A, c.F0, c.Color, c.F1);
                    break;
                case DrawKind.Rectangle:
                    batch.FillRectangle(c.A - c.B / 2, c.B, c.Color, rotation: c.F0);
                    break;
                case DrawKind.Triangle:
                    batch.FillTriangle(c.A, c.B, c.C, c.Color);
                    break;
                case DrawKind.Line:
                    batch.FillLine(c.A, c.B, c.F0, c.Color);
                    break;
                case DrawKind.Texture:
                    var w = c.World;
                    var s = c.Source;
                    batch.Draw(
                        c.Texture!,
                        new Matrix3x2(w.M11, w.M12, w.M21, w.M22, w.M41, w.M42),
                        new Matrix3x2(s.Width, 0, 0, s.Height, s.X, s.Y),
                        c.Color);
                    break;
            }
        }
        batch.End();
        Clear();
    }

    private void Add(DrawCommand command)
    {
        command.Order = _commands.Count;
        _commands.Add(command);
    }

    public void FillCircle(float layer, Vector2 center, float radius, Color color) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.Circle, A = center, F0 = radius, Color = color });

    public void BorderCircle(float layer, Vector2 center, float radius, Color color, float thickness) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.CircleBorder, A = center, F0 = radius, F1 = thickness, Color = color });

    public void FillRectangle(float layer, Vector2 center, Vector2 size, Color color, float rotation = 0) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.Rectangle, A = center, B = size, F0 = rotation, Color = color });

    public void FillTriangle(float layer, Vector2 a, Vector2 b, Vector2 c, Color color) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.Triangle, A = a, B = b, C = c, Color = color });

    public void FillLine(float layer, Vector2 a, Vector2 b, float radius, Color color) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.Line, A = a, B = b, F0 = radius, Color = color });

    public void DrawTexture(float layer, Texture2D texture, Matrix world, Rectangle source, Color mask) =>
        Add(new DrawCommand { Layer = layer, Kind = DrawKind.Texture, Texture = texture, World = world, Source = source, Color = mask });

    public void FillShape(float layer, Shape shape, Vector2 position, float rotation, Color color)
    {
        switch (shape)
        {
            case CircleShape circle:
                FillCircle(layer, position + circle.Position.Rotated(rotation), circle.Radius, color);
                break;
            case PolygonShape polygon:
                var vertices = polygon.Vertices;
                var first = position + vertices[0].Rotated(rotation);
                for (int i = 1; i < vertices.Count - 1; i++)
                    FillTriangle(layer, first, position + vertices[i].Rotated(rotation), position + vertices[i + 1].Rotated(rotation), color);
                break;
        }
    }

    public void BorderShape(float layer, Shape shape, Vector2 position, float rotation, Color color, float thickness)
    {
        switch (shape)
        {
            case CircleShape circle:
                BorderCircle(layer, position + circle.Position.Rotated(rotation), circle.Radius, color, thickness);
                break;
            case PolygonShape polygon:
                var vertices = polygon.Vertices;
                var previous = position + vertices[^1].Rotated(rotation);
                for (int i = 0; i < vertices.Count; i++)
                {
                    var current = position + vertices[i].Rotated(rotation);
                    FillLine(layer, previous, current, thickness / 2, color);
                    previous = current;
                }
                break;
            case EdgeShape edge:
                FillLine(layer, position + edge.Vertex1.Rotated(rotation), position + edge.Vertex2.Rotated(rotation), thickness / 2, color);
                break;
        }
    }
}
