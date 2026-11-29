using System;
using System.Collections;
using System.Reflection;
using ImGuiNET;
using Microsoft.Xna.Framework;

namespace SolsDawn.Engine;

internal static class WorldEditor
{
    private const int Segments = 48;
    private const float Layer = 100f;
    private const float Thickness = 0.05f;

    private static readonly Color PointColor = Color.Gold;
    private static readonly Color DisabledColor = Color.Gray * 0.5f;
    private static readonly Color SelectedColor = Color.Cyan;

    private static readonly FieldInfo FocusField = typeof(CameraSpecs).GetField(nameof(CameraSpecs.Focus))!;
    private static readonly FieldInfo SetField = typeof(CameraFocus).GetField(nameof(CameraFocus.Set))!;
    private static readonly FieldInfo PointsField = typeof(FocusPointSet).GetField(nameof(FocusPointSet.Points))!;

    public static bool Open;

    private static FocusPointSet? _set;
    private static int _selected = -1;
    private static bool _dragging;

    public static void Update()
    {
        var set = Set();
        if (!Open || !Editable())
            return;

        var click = GameplayAPI.Input.EditorClick;
        var pick = Pick(set, click.WorldPosition);
        if (click.Pressed.HasFlag(MouseButton.Left))
            _selected = pick;

        if (click.Pressed.HasFlag(MouseButton.Right) && pick >= 0)
        {
            Change(s => s.Points.RemoveAt(pick));
            if (_selected == pick)
                _selected = -1;
            else if (_selected > pick)
                _selected--;
        }
    }

    public static void Draw()
    {
        if (!Open)
            return;

        var set = Set();
        for (int i = 0; i < set.Points.Count; i++)
        {
            var point = set.Points[i];
            DrawEllipse(point, i == _selected ? SelectedColor : point.Enabled ? PointColor : DisabledColor);
        }

        ImGui.SetNextWindowSize(new System.Numerics.Vector2(360, 220), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("World Editor", ref Open))
        {
            if (!Editable())
                ImGui.TextUnformatted("Focus point set is missing");
            else
                DrawEditor();
        }

        ImGui.End();
    }

    private static void DrawEditor()
    {
        ImGui.Button("Place point");
        if (ImGui.BeginDragDropSource())
        {
            ImGui.SetDragDropPayload("FocusPoint", IntPtr.Zero, 0);
            ImGui.TextUnformatted("Place point");
            ImGui.EndDragDropSource();
            _dragging = true;
        }
        else if (_dragging && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            _dragging = false;
            if (!ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow))
                Place();
        }

        ImGui.Separator();
        if (_selected < 0 || SetEdit() is not { } edit)
        {
            ImGui.TextUnformatted("No point selected");
            return;
        }

        ImGui.PushID(_selected);
        if (AutoInspector.DrawFields(_set!.Points[_selected], edit.Container(PointsField).Element(_selected)))
            _set = Current();
        ImGui.PopID();
    }

    private static void Place()
    {
        var template = LevelRunner.Camera.GetActiveInstance().Focus.Template;
        var point = new FocusPoint
        {
            RadiusX = template.RadiusX,
            RadiusY = template.RadiusY,
            Priority = template.Priority,
            Enabled = template.Enabled,
            Position = GameplayAPI.Input.EditorClick.WorldPosition
        };
        if (Change(s => s.Points.Add(point)))
            _selected = _set!.Points.Count - 1;
    }

    private static bool Change(Action<FocusPointSet> change)
    {
        if (SetEdit() is not { } edit)
            return false;
        edit.Edit(change);
        _set = Current();
        return true;
    }

    private static FocusPointSet Current() => LevelRunner.Camera.GetActiveInstance().Focus.Set.GetActiveInstance();

    private static FocusPointSet Set()
    {
        var set = Current();
        if (set != _set)
        {
            _set = set;
            _selected = -1;
        }

        return set;
    }

    private static bool Editable() =>
        !LevelRunner.Camera.IsMissingModel && !LevelRunner.Camera.GetActiveInstance().Focus.Set.IsMissingModel;

    private static ModelEdit? SetEdit()
    {
        if (!Editable())
            return null;

        foreach (var entry in Library.GetAllModels())
        {
            if (entry.Instance is { } instance && Find(ModelEdit.ForModel(entry), instance, LevelRunner.Camera) is { } camera)
                return camera.Container(FocusField).Slot(SetField);
        }

        return null;
    }

    private static ModelEdit? Find(ModelEdit edit, object target, object slot)
    {
        foreach (var field in CategoryRegistry.GetPublicFields(target.GetType()))
        {
            var value = field.GetValue(target);
            if (ReferenceEquals(value, slot))
                return edit.Slot(field);
            if (value is null or ICategorySlot or string or IEnumerable || !field.FieldType.IsClass)
                continue;
            if (Find(edit.Container(field), value, slot) is { } found)
                return found;
        }

        return null;
    }

    private static int Pick(FocusPointSet set, Vector2 p)
    {
        var pick = -1;
        for (int i = 0; i < set.Points.Count; i++)
        {
            if (CameraController.Inside(set.Points[i], p) &&
                (pick < 0 || Vector2.DistanceSquared(set.Points[i].Position, p) < Vector2.DistanceSquared(set.Points[pick].Position, p)))
                pick = i;
        }

        return pick;
    }

    private static void DrawEllipse(FocusPoint point, Color color)
    {
        var previous = point.Position + new Vector2(point.RadiusX, 0f);
        for (int i = 1; i <= Segments; i++)
        {
            var angle = i * MathHelper.TwoPi / Segments;
            var current = point.Position + new Vector2(point.RadiusX * MathF.Cos(angle), point.RadiusY * MathF.Sin(angle));
            Game.Painter.FillLine(Layer, previous, current, Thickness / 2, color);
            previous = current;
        }
    }
}
