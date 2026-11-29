using Microsoft.Xna.Framework;
using Xunit;

namespace SolsDawn.Tests;

public sealed class CameraTests
{
    private const float Extent = 100f;
    private const int Idle = 10;

    private static float Step(CameraAxis model, ref CameraAxisState state, float c, ref float p, float dp)
    {
        p += dp;
        return CameraController.Step(model, Idle, ref state, c, p, dp, Extent);
    }

    [Fact]
    public void CAM20_IdleCatchesUpToThePlayer()
    {
        var follow = new Follow { Margin = 20, Catchup = 50 };
        var state = new CameraAxisState();
        var p = 10f;

        var c = Step(follow, ref state, 0f, ref p, 0f);
        Assert.False(state.Active);
        Assert.Equal(1f, c, 3);
    }

    [Fact]
    public void CAM21_FollowIsActiveOnlyOutsideTheMargin()
    {
        var follow = new Follow { Margin = 20, Catchup = 50 };
        var state = new CameraAxisState();
        var p = 29f;

        var c = Step(follow, ref state, 0f, ref p, 1f);
        Assert.True(state.Active);
        Assert.Equal(15f, c, 3);

        c = Step(follow, ref state, c, ref p, 0f);
        Assert.False(state.Active);
        Assert.Equal(16.5f, c, 3);
    }

    [Fact]
    public void CAM22_ForwardLeadsAlongTheHeadingAndEndsAfterTwoStillFrames()
    {
        var forward = new Forward { Margin = 20, Catchup = 50, Lead = 10 };
        var state = new CameraAxisState();
        var p = 29f;

        var c = Step(forward, ref state, 0f, ref p, 1f);
        Assert.True(state.Active);
        Assert.Equal(20f, c, 3);

        c = Step(forward, ref state, c, ref p, 0f);
        Assert.True(state.Active);
        Assert.Equal(30f, c, 3);

        c = Step(forward, ref state, c, ref p, -2f);
        Assert.True(state.Active);
        Assert.Equal(-1, state.Heading);
        Assert.Equal(24f, c, 3);

        c = Step(forward, ref state, c, ref p, 0f);
        c = Step(forward, ref state, c, ref p, 0f);
        Assert.False(state.Active);
        Assert.Equal(21.7f, c, 3);
    }

    [Fact]
    public void CAM22_ForwardDoesNotStartWhileStill()
    {
        var forward = new Forward { Margin = 20, Catchup = 50, Lead = 10 };
        var state = new CameraAxisState { Still = 2 };
        var p = 30f;

        Step(forward, ref state, 0f, ref p, 0f);
        Assert.False(state.Active);
    }

    private static readonly Vector2 Before = new(0f, 0f);
    private static readonly Vector2 Axes = new(7f, 7f);

    private static FocusPoint Point(float x, float y, int priority = 0, bool enabled = true) =>
        new() { Position = new Vector2(x, y), RadiusX = 10f, RadiusY = 5f, Priority = priority, Enabled = enabled };

    private static Vector2 Focus(Vector2 p, params FocusPoint[] points) => Focus(new Vector2(50f), p, points);

    private static Vector2 Focus(Vector2 catchup, Vector2 p, params FocusPoint[] points) =>
        CameraController.Focus(new FocusPointSet { Points = [..points] }, catchup, Before, Axes, p);

    [Fact]
    public void CAM30_AxisStepsStandOutsideEveryEnabledPoint()
    {
        var p = new Vector2(20f, 0f);
        Assert.Equal(Axes, Focus(p));
        Assert.Equal(Axes, Focus(p, Point(0f, 0f), Point(20f, 6f), Point(20f, 0f, enabled: false)));
    }

    [Fact]
    public void CAM30_InsideUsesTheEllipse()
    {
        Assert.NotEqual(Axes, Focus(new Vector2(10f, 0f), Point(0f, 0f)));
        Assert.NotEqual(Axes, Focus(new Vector2(0f, 5f), Point(0f, 0f)));
        Assert.Equal(Axes, Focus(new Vector2(8f, 4f), Point(0f, 0f)));
    }

    [Fact]
    public void CAM31_StepsFromBeforeTheAxesToHalfwayBetweenPlayerAndPoint()
    {
        Assert.Equal(new Vector2(3f, 0.5f), Focus(new Vector2(50f, 25f), new Vector2(4f, 0f), Point(8f, 4f)));
    }

    [Fact]
    public void CAM31_HighestPriorityWins()
    {
        var p = new Vector2(0f, 0f);
        Assert.Equal(new Vector2(2f, 0f), Focus(p, Point(1f, 0f), Point(8f, 0f, priority: 1)));
    }

    [Fact]
    public void CAM31_TieGoesToNearestThenEarlier()
    {
        var p = new Vector2(0f, 0f);
        Assert.Equal(new Vector2(0.5f, 0f), Focus(p, Point(8f, 0f), Point(2f, 0f)));
        Assert.Equal(new Vector2(-1f, 0f), Focus(p, Point(-4f, 0f), Point(4f, 0f)));
    }
}
