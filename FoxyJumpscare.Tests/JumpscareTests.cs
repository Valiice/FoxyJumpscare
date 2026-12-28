using FoxyJumpscare.Core;
using Xunit;

namespace FoxyJumpscare.Tests;

public class JumpscareTests
{
    private const int FrameCount = 14;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(32, 0)]
    [InlineData(34, 1)]
    [InlineData(450, 13)]
    [InlineData(467, null)]
    [InlineData(5000, null)]
    public void FrameFollowsElapsedTimeAndEndsAfterTheLast(int elapsedMs, int? expected) =>
        Assert.Equal(expected, JumpscareAnimation.FrameAt(TimeSpan.FromMilliseconds(elapsedMs), FrameCount));

    [Fact]
    public void NothingPlaysWhileFramesAreNotLoaded() =>
        Assert.Null(JumpscareAnimation.FrameAt(TimeSpan.Zero, frameCount: 0));

    [Theory]
    [InlineData(1000, "16 min")]
    [InlineData(10000, "2 h 46 min")]
    [InlineData(50000, "13 h 53 min")]
    public void AverageWaitIsReadable(int odds, string expected) =>
        Assert.Equal(expected, JumpscareOdds.DescribeAverageWait(odds));
}
