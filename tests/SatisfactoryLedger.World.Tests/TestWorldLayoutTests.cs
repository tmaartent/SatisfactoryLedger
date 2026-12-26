namespace SatisfactoryLedger.World.Tests;

public sealed class TestWorldLayoutTests
{
    [Fact]
    public void Tests_on_two_threads_never_share_a_layout()
    {
        Assert.NotSame(TruckTestWorld.Layout, OnAnotherThread(() => TruckTestWorld.Layout));
        Assert.NotSame(RailTestWorld.Layout, OnAnotherThread(() => RailTestWorld.Layout));
    }

    [Fact]
    public void One_test_gets_the_same_layout_each_time()
    {
        Assert.Same(TruckTestWorld.Layout, TruckTestWorld.Layout);
        Assert.Same(RailTestWorld.Layout, RailTestWorld.Layout);
    }

    private static T OnAnotherThread<T>(Func<T> ask)
    {
        T? answer = default;
        Thread thread = new(() => answer = ask());
        thread.Start();
        thread.Join();
        return answer!;
    }
}
