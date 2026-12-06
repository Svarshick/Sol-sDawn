using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Xna.Framework;
using Xunit;
using static SolsDawn.Engine.GameplayAPI;

namespace SolsDawn.Tests;

public sealed class PainterTests
{
    [Fact]
    public void ANM02_SortsByLayerThenCallOrder()
    {
        var painter = new Painter(null);
        painter.FillCircle(2, new Vector2(1, 0), 1, Color.Red);
        painter.FillCircle(1, new Vector2(2, 0), 1, Color.Red);
        painter.FillCircle(2, new Vector2(3, 0), 1, Color.Red);
        painter.FillCircle(1, new Vector2(4, 0), 1, Color.Red);
        painter.FillCircle(-5, new Vector2(5, 0), 1, Color.Red);

        var order = painter.Sort().ToArray().Select(c => c.A.X).ToArray();

        Assert.Equal(new float[] { 5, 2, 4, 1, 3 }, order);
    }

    [Fact]
    public void ANM03_CommandsKeepTheValuesOfTheCall()
    {
        var painter = new Painter(null);
        var polygon = Shapes.Rectangle(2, 2);
        painter.BorderShape(0, polygon, Vector2.Zero, 0, Color.Red, 0.1f);
        var before = painter.Sort().ToArray();

        polygon.Vertices[0] = new Vector2(100, 100);

        Assert.Equal(before, painter.Sort().ToArray());
    }

    [Fact]
    public void ANM04_RecordingAReusedBufferAllocatesNothing()
    {
        var painter = new Painter(null);
        Frame(painter);

        var allocated = GC.GetAllocatedBytesForCurrentThread();
        Frame(painter);

        Assert.Equal(allocated, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void Frame(Painter painter)
    {
        for (var i = 0; i < 200; i++)
        {
            painter.FillCircle(i % 7, Vector2.Zero, 1, Color.Red);
            painter.FillLine(i % 3, Vector2.Zero, Vector2.One, 1, Color.Red);
        }
        painter.Sort();
        painter.Clear();
    }
}

public sealed class ClipTests
{
    [Fact]
    public void ANM21_FramesGoLeftToRightInTheRow()
    {
        var clip = new Clip("a") { FrameSize = new Vector2(32, 16), Row = 2, First = 1, Count = 3 };

        Assert.Equal(new Rectangle(32, 32, 32, 16), clip.Source(0));
        Assert.Equal(new Rectangle(96, 32, 32, 16), clip.Source(2));
    }

    [Fact]
    public void ANM20_ZeroCountTakesTheRestOfTheRow()
    {
        Assert.Equal(4, new Clip("a").CountFor(256));
        Assert.Equal(3, new Clip("a") { First = 1 }.CountFor(256));
        Assert.Equal(2, new Clip("a") { Count = 2 }.CountFor(256));
    }

    [Theory]
    [InlineData(0, 0, 0, 12f, 64, 64, null)]
    [InlineData(0, 4, 0, 12f, 256, 64, "no frames")]
    [InlineData(0, 0, 5, 12f, 256, 64, "outside")]
    [InlineData(1, 0, 0, 12f, 256, 64, "outside")]
    [InlineData(0, 0, 0, 0f, 256, 64, "Fps")]
    public void ANM22_CheckFindsBadClips(int row, int first, int count, float fps, int width, int height, string? error)
    {
        var result = new Clip("a") { Row = row, First = first, Count = count, Fps = fps }.Check(width, height);

        if (error is null)
            Assert.Null(result);
        else
            Assert.Contains(error, result);
    }

    [Theory]
    [InlineData(true, 0.25f, 1)]
    [InlineData(true, 0.75f, 0)]
    [InlineData(false, 0.75f, 2)]
    [InlineData(false, 5f, 2)]
    public void ANM44_FrameOfTime(bool loop, float time, int frame) =>
        Assert.Equal(frame, new Clip("a") { Count = 3, Fps = 4, Loop = loop }.FrameAt(time));

    [Fact]
    public void ANM23_EveryGameplayClipFitsItsAsset()
    {
        var clips = typeof(SolsDawn.Gameplay.Main).Assembly.GetTypes()
            .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(f => f.FieldType == typeof(Clip))
            .Select(f => (Field: $"{f.DeclaringType!.Name}.{f.Name}", Clip: (Clip)f.GetValue(null)!))
            .ToList();
        var assets = Path.Combine(RepositoryRoot(), "SolsDawn.Content", "Assets");

        Assert.NotEmpty(clips);
        foreach (var (field, clip) in clips)
        {
            var path = Path.Combine(assets, clip.Asset + ".png");
            Assert.True(File.Exists(path), $"{field}: {path} does not exist");
            var header = File.ReadAllBytes(path).AsSpan(16, 8);
            var width = BinaryPrimitives.ReadInt32BigEndian(header);
            var height = BinaryPrimitives.ReadInt32BigEndian(header[4..]);
            Assert.True(clip.Check(width, height) is null, $"{field}: {clip.Check(width, height)}");
        }
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "SolsDawn.Content")))
                return dir.FullName;
        }
        throw new DirectoryNotFoundException("SolsDawn.Content not found above the test binaries");
    }
}

[Collection("Combat")]
public sealed class SpriteTests
{
    private static readonly Clip Loop3 = new("a") { Count = 3, Fps = 4 };
    private static readonly Clip Once3 = new("b") { Count = 3, Fps = 4, Loop = false };
    private static readonly Clip Once2 = new("c") { Count = 2, Fps = 4, Loop = false };

    internal static void Step(params Component[] components)
    {
        Time.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(0.25)));
        foreach (var component in components)
            component.Update();
    }

    internal static void InJob(Action body)
    {
        ExceptionDispatchInfo? failure = null;
        var job = Scope(() =>
        {
            try
            {
                body();
            }
            catch (Exception e)
            {
                failure = ExceptionDispatchInfo.Capture(e);
            }
        });
        job.Kill();
        failure?.Throw();
    }

    private static async Job Scope(Action body)
    {
        body();
        await NextFrame();
    }

    private static async Job Holder(Action body)
    {
        body();
        while (true)
            await NextFrame();
    }

    private static int Frame(Sprite sprite) => sprite.Shown.Clip.FrameAt(sprite.Shown.Time);

    [Fact]
    public void ANM44_SpeedScalesTimeAndIsNeverNegative() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Loop3, 0);
        sprite.Speed = 2;
        Step(sprite);
        Assert.Equal(2, Frame(sprite));

        sprite.Speed = -1;
        Assert.Equal(0, sprite.Speed);
        Step(sprite);
        Assert.Equal(2, Frame(sprite));
    });

    [Fact]
    public void ANM45_PlayRestartsOnlyAnotherClip() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Loop3, 0);
        Step(sprite);
        sprite.Play(Loop3);
        Assert.Equal(1, Frame(sprite));

        sprite.Play(Once3);
        Assert.Equal(0, Frame(sprite));
        Step(sprite);
        sprite.Restart();
        Assert.Equal(0, Frame(sprite));
    });

    [Fact]
    public void ANM46_FinishedFiresOncePerPlay() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Once3, 0);
        var fired = 0;
        sprite.Finished.OnFire(() => fired++);

        Step(sprite);
        Step(sprite);
        Assert.Equal(0, fired);
        Step(sprite);
        Step(sprite);
        Assert.Equal(1, fired);

        sprite.Play(Once2);
        Step(sprite);
        Step(sprite);
        Step(sprite);
        Assert.Equal(2, fired);
    });

    [Fact]
    public void ANM47_OverrideEndsWhenItFinishesAndOwnClipWaits() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Loop3, 0);
        Step(sprite);
        sprite.Override(Once2);
        Assert.Same(Once2, sprite.Shown.Clip);

        Step(sprite);
        Assert.Same(Once2, sprite.Shown.Clip);
        Step(sprite);
        Assert.Same(Loop3, sprite.Shown.Clip);
        Assert.Equal(1, Frame(sprite));
    });

    [Fact]
    public void ANM47_OverrideEndsWithItsJob() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Loop3, 0);
        var owner = Holder(() => sprite.Override(Once3));
        Assert.Same(Once3, sprite.Shown.Clip);

        owner.Kill();

        Assert.Same(Loop3, sprite.Shown.Clip);
    });

    [Fact]
    public void ANM47_NewOverrideReplacesTheOld() => InJob(() =>
    {
        var sprite = Visuals.Sprite(CreateObject(), Loop3, 0);
        sprite.Override(Once3);
        sprite.Override(Once2);
        Assert.Same(Once2, sprite.Shown.Clip);
    });
}

[Collection("Combat")]
public sealed class HierarchyTests
{
    [Fact]
    public void ANM30_ParentKeepsTheLocalTransform()
    {
        var parent = new GameObject();
        var child = new GameObject();
        parent.Transform.Position = new Vector2(10, 0);
        child.Transform.Position = new Vector2(1, 0);

        child.Parent = parent;

        Assert.Equal(new Vector2(1, 0), child.Transform.Position);
        Assert.Equal(new Vector2(11, 0), child.Transform.WorldPosition);
        Assert.Contains(child, parent.Children);
        parent.Destroy();
    }

    [Fact]
    public void ANM31_DestroyingAParentDestroysItsDescendants()
    {
        var parent = new GameObject();
        var child = new GameObject { Parent = parent };
        var grandchild = new GameObject { Parent = child };

        parent.Destroy();

        Assert.True(child.IsDestroyed);
        Assert.True(grandchild.IsDestroyed);
    }

    [Fact]
    public void ANM32_DetachKeepsTheWorldPose()
    {
        var parent = new GameObject();
        parent.Transform.Position = new Vector2(10, 0);
        parent.Transform.Rotation = MathF.PI / 2;
        var child = new GameObject { Parent = parent };
        child.Transform.Position = new Vector2(1, 0);

        child.Detach();
        parent.Destroy();

        Assert.Null(child.Parent);
        Assert.False(child.IsDestroyed);
        Assert.Equal(10, child.Transform.Position.X, 4);
        Assert.Equal(1, child.Transform.Position.Y, 4);
        Assert.Equal(MathF.PI / 2, child.Transform.Rotation, 4);
        child.Destroy();
    }

    [Fact]
    public void ANM33_DestroyedChildLeavesItsParentInCleanup()
    {
        var parent = new GameObject();
        var child = new GameObject { Parent = parent };

        child.Destroy();
        Assert.Contains(child, parent.Children);
        GameObjectPool.Update();

        Assert.Empty(parent.Children);
        Assert.Null(child.Transform.Parent);
        parent.Destroy();
    }

    [Fact]
    public void ANM34_InvalidParentsThrow()
    {
        var parent = new GameObject();
        var child = new GameObject { Parent = parent };
        var dead = new GameObject();
        dead.Destroy();

        Assert.ThrowsAny<Exception>(() => parent.Parent = parent);
        Assert.ThrowsAny<Exception>(() => parent.Parent = child);
        Assert.ThrowsAny<Exception>(() => child.Parent = dead);
        parent.Destroy();
    }
}

[Collection("Combat")]
public sealed class TraceTests
{
    private static async Job Holder(Action body)
    {
        body();
        while (true)
            await NextFrame();
    }

    private static void InLevel(Action<Job> body)
    {
        ExceptionDispatchInfo? failure = null;
        var level = Holder(() => { });
        LevelRunner.LevelJob = level;
        try
        {
            using (JobContext.Use(level))
                body(level);
        }
        catch (Exception e)
        {
            failure = ExceptionDispatchInfo.Capture(e);
        }
        finally
        {
            level.Kill();
            LevelRunner.LevelJob = null;
        }
        failure?.Throw();
    }

    [Fact]
    public void ANM50_TraceOutlivesItsCreatorButNotTheLevel()
    {
        GameObject? trace = null;
        InLevel(level =>
        {
            var creator = Holder(() => trace = TraceOwner.Create(Vector2.Zero, 0, 1));
            creator.Kill();
            Assert.False(trace!.IsDestroyed);

            level.Kill();
            Assert.True(trace.IsDestroyed);
        });
    }

    [Fact]
    public void ANM50_NoTraceWithoutALevel()
    {
        LevelRunner.LevelJob = null;
        Assert.Null(TraceOwner.Create(Vector2.Zero, 0, 1));
    }

    [Fact]
    public void ANM51_TraceFadesAlphaThenDestroys() => InLevel(_ =>
    {
        var trace = TraceOwner.Create(Vector2.Zero, 0, 1)!;
        var visual = Visuals.Shape(trace, Shapes.Circle(1), new Color(10, 20, 30, 200), 0);
        var fade = trace.GetComponent<Fade>();

        SpriteTests.Step(fade);
        Assert.Equal(new Color(10, 20, 30, 150), visual.Color);
        SpriteTests.Step(fade);
        SpriteTests.Step(fade);
        Assert.False(trace.IsDestroyed);
        SpriteTests.Step(fade);
        Assert.True(trace.IsDestroyed);
    });

    [Fact]
    public void ANM51_NoTraceForZeroDuration() => InLevel(_ =>
        Assert.Null(TraceOwner.Create(Vector2.Zero, 0, 0)));

    [Fact]
    public void ANM54_FadeHandsTheObjectAndItsChildrenToTheLevel() => InLevel(level =>
    {
        GameObject? go = null;
        GameObject? child = null;
        GameObject? parent = null;
        var creator = Holder(() =>
        {
            parent = CreateObject(new Vector2(5, 0));
            go = CreateObject();
            go.Parent = parent;
            child = CreateObject();
            child.Parent = go;
        });

        Traces.Fade(go!, 1);
        creator.Kill();

        Assert.True(parent!.IsDestroyed);
        Assert.False(go!.IsDestroyed);
        Assert.False(child!.IsDestroyed);
        Assert.Null(go.Parent);
        Assert.Equal(new Vector2(5, 0), go.Transform.Position);

        level.Kill();
        Assert.True(go.IsDestroyed);
        Assert.True(child.IsDestroyed);
    });
}
