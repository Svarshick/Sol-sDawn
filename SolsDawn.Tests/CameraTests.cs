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
}
