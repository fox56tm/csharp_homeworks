using TestApp.Attributes;

namespace TestApp.Tests.Fixtures;

public class PassingFixture
{
    [Test]
    public void Passes()
    {
    }
}

public class FailingFixture
{
    public static int TearDownCount { get; set; }

    [Test]
    public void Fails()
    {
        throw new InvalidOperationException("boom");
    }

    [TearDown]
    public void TearDown()
    {
        TearDownCount++;
    }
}

public class IgnoredFixture
{
    public static int InvocationCount { get; set; }

    [Test(Ignore = "known issue")]
    public void Skipped()
    {
        InvocationCount++;
    }
}

public class LifecycleFixture
{
    public static int OneTimeSetUpCount;

    public static int SetUpCount;

    public static int TearDownCount;

    public static int OneTimeTearDownCount;

    [OneTimeSetUp]
    public static void OneTimeSetUp()
    {
        Interlocked.Increment(ref OneTimeSetUpCount);
    }

    [SetUp]
    public void SetUp()
    {
        Interlocked.Increment(ref SetUpCount);
    }

    [Test]
    public void FirstTest()
    {
    }

    [Test]
    public void SecondTest()
    {
    }

    [TearDown]
    public void TearDown()
    {
        Interlocked.Increment(ref TearDownCount);
    }

    [OneTimeTearDown]
    public static void OneTimeTearDown()
    {
        Interlocked.Increment(ref OneTimeTearDownCount);
    }

    public static void Reset()
    {
        OneTimeSetUpCount = 0;
        SetUpCount = 0;
        TearDownCount = 0;
        OneTimeTearDownCount = 0;
    }
}

public class SecondLifecycleFixture
{
    [OneTimeSetUp]
    public static void OneTimeSetUp()
    {
        Interlocked.Increment(ref LifecycleFixture.OneTimeSetUpCount);
    }

    [SetUp]
    public void SetUp()
    {
        Interlocked.Increment(ref LifecycleFixture.SetUpCount);
    }

    [Test]
    public void FirstTest()
    {
    }

    [Test]
    public void SecondTest()
    {
    }

    [TearDown]
    public void TearDown()
    {
        Interlocked.Increment(ref LifecycleFixture.TearDownCount);
    }

    [OneTimeTearDown]
    public static void OneTimeTearDown()
    {
        Interlocked.Increment(ref LifecycleFixture.OneTimeTearDownCount);
    }
}

public static class ParallelClassFixtures
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);

    public static ManualResetEventSlim FirstStarted { get; private set; } = new();

    public static ManualResetEventSlim SecondStarted { get; private set; } = new();

    public static bool FirstObservedSecond { get; private set; }

    public static bool SecondObservedFirst { get; private set; }

    public static void Reset()
    {
        FirstStarted.Dispose();
        SecondStarted.Dispose();
        FirstStarted = new ManualResetEventSlim();
        SecondStarted = new ManualResetEventSlim();
        FirstObservedSecond = false;
        SecondObservedFirst = false;
    }

    public static void WaitForSecondFromFirst()
    {
        FirstStarted.Set();
        FirstObservedSecond = SecondStarted.Wait(WaitTimeout);
    }

    public static void WaitForFirstFromSecond()
    {
        SecondStarted.Set();
        SecondObservedFirst = FirstStarted.Wait(WaitTimeout);
    }
}

public class ParallelFirstFixture
{
    [Test]
    public void Test()
    {
        ParallelClassFixtures.WaitForSecondFromFirst();
    }
}

public class ParallelSecondFixture
{
    [Test]
    public void Test()
    {
        ParallelClassFixtures.WaitForFirstFromSecond();
    }
}

public class SequentialClassFixture
{
    public static int ActiveTests;

    public static int MaxActiveTests;

    [SetUp]
    public void SetUp()
    {
        UpdateMax(Interlocked.Increment(ref ActiveTests));
    }

    [Test]
    public void FirstTest()
    {
        Thread.Sleep(50);
    }

    [Test]
    public void SecondTest()
    {
        Thread.Sleep(50);
    }

    [TearDown]
    public void TearDown()
    {
        Interlocked.Decrement(ref ActiveTests);
    }

    public static void Reset()
    {
        ActiveTests = 0;
        MaxActiveTests = 0;
    }

    private static void UpdateMax(int value)
    {
        int observed;
        do
        {
            observed = MaxActiveTests;
            if (value <= observed)
            {
                return;
            }
        } while (Interlocked.CompareExchange(ref MaxActiveTests, value, observed) != observed);
    }
}
