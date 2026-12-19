using System.Diagnostics;
using System.Reflection;
using TestApp.Attributes;

namespace TestApp.Tests.Infrastructure;

internal sealed class RecordingPrinter : IPrinter
{
    public List<PrinterCall> WithoutExceptionCalls { get; } = new();

    public List<PrinterCall> WithExceptionCalls { get; } = new();

    public IEnumerable<PrinterCall> Calls => WithoutExceptionCalls.Concat(WithExceptionCalls);

    public void PrinTestsWhithoutExceptions(MemberInfo method, MemberInfo test, TestAttribute? attribute, Stopwatch stopwatch)
    {
        WithoutExceptionCalls.Add(new PrinterCall(method, test, attribute, null));
    }

    public void PrinTestsWithExceptions(MemberInfo method, MemberInfo test, TestAttribute? attribute, Stopwatch stopwatch, TargetInvocationException ex)
    {
        WithExceptionCalls.Add(new PrinterCall(method, test, attribute, ex));
    }
}

internal sealed record PrinterCall(MemberInfo Method, MemberInfo Test, TestAttribute? Attribute, TargetInvocationException? Exception);

internal sealed class ConcurrencyDetectingPrinter : IPrinter
{
    private int _activeCalls;
    private volatile bool _overlapped;

    public bool Overlapped => _overlapped;

    public void PrinTestsWhithoutExceptions(MemberInfo method, MemberInfo test, TestAttribute? attribute, Stopwatch stopwatch)
    {
        Enter();
    }

    public void PrinTestsWithExceptions(MemberInfo method, MemberInfo test, TestAttribute? attribute, Stopwatch stopwatch, TargetInvocationException ex)
    {
        Enter();
    }

    private void Enter()
    {
        if (Interlocked.Increment(ref _activeCalls) > 1)
        {
            _overlapped = true;
        }
        Thread.Sleep(20);
        Interlocked.Decrement(ref _activeCalls);
    }
}
