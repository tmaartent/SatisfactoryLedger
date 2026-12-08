namespace SatisfactoryLedger.World.Tests;

public class PipeTestWorldTests
{
    [Theory]
    [InlineData("OF 0")]
    [InlineData("OF 2")]
    [InlineData("OF 4")]
    [InlineData("OF 8")]
    [InlineData("OF 13")]
    [InlineData("VOP")]
    public void An_overflow_build_s_sign_finds_its_pipe_network(string sign)
    {
        Assert.NotEmpty(PipeTestWorld.Network(sign));
    }
}
