using System;
using System.IO;
using Microsoft.Xna.Framework;
using Xunit;

namespace SolsDawn.Tests;

[Collection("Library")]
public sealed class CameraTests : IDisposable
{
    private const float Extent = 100f;
    private const float Dt = 0.1f;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "solsdawn-" + Guid.NewGuid().ToString("N"));

    public CameraTests() => Library.Initialize(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static T Axis<T>(T axis) where T : CameraAxis
    {
        axis.FinishMargin = 10;
        CategorySystem.Bind(axis);
        var adsr = MovementTests.Put<MarginAdsr, MarginAdsr>(axis.Movement, m =>
        {
            m.ControlledMargin = 20;
            m.PeakMargin = 50;
        });
        MovementTests.Put<ToEcho, IAdsrModel>(adsr.Attack);
        MovementTests.Put<ToEcho, IAdsrModel>(adsr.Decay);
        MovementTests.Put<ToEcho, IAdsrModel>(adsr.Release);
        MovementTests.PutTurn<ToEcho, ToEcho>(adsr.Turn, 0f, 0f);
        return axis;
    }

    private static float Step(CameraAxis model, ref CameraAxisState state, float c, ref float p, float dp)
    {
        p += dp;
        return CameraController.Step(model, ref state, c, p, dp, Extent, Dt);
    }

    private static AdsrPhase Phase(CameraAxisState state) => (AdsrPhase)state.Memory.Phase;

    [Fact]
    public void CAM20_FollowMovesByTheAdsrMarginAndFinishesByFinishMargin()
    {
        var follow = Axis(new Follow());
        var state = new CameraAxisState();
        var p = 0f;

        var c = Step(follow, ref state, 0f, ref p, 10f);
        Assert.Equal(AdsrPhase.Attack, Phase(state));
        Assert.Equal(0.5f, c, 3);

        c = Step(follow, ref state, c, ref p, 10f);
        Assert.Equal(AdsrPhase.Decay, Phase(state));
        Assert.Equal(0.89f, c, 3);

        c = Step(follow, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Sustain, Phase(state));
        Assert.Equal(1.2722f, c, 3);

        c = Step(follow, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Release, Phase(state));
        Assert.Equal(1.2722f, c, 3);

        c = Step(follow, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Idle, Phase(state));
        Assert.Equal(1.459478f, c, 3);
    }

    [Fact]
    public void CAM22_AReversalRunsTheTurn()
    {
        var follow = Axis(new Follow());
        var state = new CameraAxisState();
        var p = 0f;

        var c = Step(follow, ref state, 0f, ref p, 10f);
        c = Step(follow, ref state, c, ref p, 10f);
        c = Step(follow, ref state, c, ref p, -10f);
        Assert.Equal(AdsrPhase.TurnRelease, Phase(state));
        Assert.Equal(0.89f, c, 3);

        c = Step(follow, ref state, c, ref p, -10f);
        Assert.Equal(AdsrPhase.TurnAttack, Phase(state));
        Assert.Equal(0.8455f, c, 3);
    }

    [Fact]
    public void CAM21_ForwardLeadsByDeltaAlongTheInput()
    {
        var forward = Axis(new Forward { Delta = 10 });
        var state = new CameraAxisState();
        var p = 0f;

        var c = Step(forward, ref state, 0f, ref p, 10f);
        Assert.Equal(1f, c, 3);

        c = Step(forward, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Decay, Phase(state));
        Assert.Equal(1.38f, c, 3);

        c = Step(forward, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Release, Phase(state));
        Assert.Equal(1.38f, c, 3);

        c = Step(forward, ref state, c, ref p, 0f);
        Assert.Equal(AdsrPhase.Idle, Phase(state));
        Assert.Equal(1.4662f, c, 3);

        c = Step(forward, ref state, c, ref p, -10f);
        Assert.Equal(AdsrPhase.Attack, Phase(state));
        Assert.Equal(0.89289f, c, 3);
    }

    private const float FocusDt = 0.5f;
    private static readonly Vector2 Before = new(0f, 0f);
    private static readonly Vector2 Axes = new(7f, 7f);

    private static FocusPoint Point(float x, float y, int priority = 0, bool enabled = true) =>
        new() { Position = new Vector2(x, y), RadiusX = 10f, RadiusY = 5f, Priority = priority, Enabled = enabled };

    private static Vector2 Focus(Vector2 p, params FocusPoint[] points) => Focus(new Vector2(100f), p, points);

    private static Vector2 Focus(Vector2 margin, Vector2 p, params FocusPoint[] points) =>
        CameraController.Focus(new FocusPointSet { Points = [..points] }, margin, Before, Axes, p, FocusDt);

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
        Assert.Equal(new Vector2(3f, 0.5f), Focus(new Vector2(100f, 50f), new Vector2(4f, 0f), Point(8f, 4f)));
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
