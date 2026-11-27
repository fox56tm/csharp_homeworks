using System.Diagnostics;
using System.Reflection;
using TestApp.Attributes;

namespace TestApp.Core;

public class Runner
{
    private readonly IPrinter _printer;
    private readonly object _printerLock = new();

    public Runner() : this(new ConsolePrinter())
    {
    }

    public Runner(IPrinter printer)
    {
        _printer = printer;
    }

    public void RunTests(IEnumerable<Type> addInTypes)
    {
        var testClasses = addInTypes.ToArray();
        var runs = testClasses.Select(testClass => Task.Run(() => RunTests(testClass))).ToArray();

        Task.WhenAll(runs).GetAwaiter().GetResult();
    }

    private void RunTests(Type testClass)
    {
        var oneTimeSetUps = GetMethods<OneTimeSetUpAttribute>(testClass);
        var setUps = GetMethods<SetUpAttribute>(testClass);
        var tests = GetMethods<TestAttribute>(testClass);
        var tearDowns = GetMethods<TearDownAttribute>(testClass);
        var oneTimeTearDowns = GetMethods<OneTimeTearDownAttribute>(testClass);

        InvokeAll(null, oneTimeSetUps);
        try
        {
            foreach (var test in tests)
            {
                RunTest(testClass, test, setUps, tearDowns);
            }
        }
        finally
        {
            InvokeAll(null, oneTimeTearDowns);
        }
    }

    private void RunTest(Type testClass, MethodInfo test, MethodInfo[] setUps, MethodInfo[] tearDowns)
    {
        var attribute = test.GetCustomAttribute<TestAttribute>();
        if (attribute?.Ignore != null)
        {
            lock (_printerLock)
            {
                Console.WriteLine($"{testClass.Name}.{test.Name}: skipped ({attribute.Ignore})");
            }
            return;
        }

        var instance = Activator.CreateInstance(testClass);
        InvokeAll(instance, setUps);
        try
        {
            RunAndPrintTest(testClass, test, attribute, instance);
        }
        finally
        {
            InvokeAll(instance, tearDowns);
        }
    }

    private void RunAndPrintTest(Type testClass, MethodInfo test, TestAttribute? attribute, object? instance)
    {
        TargetInvocationException? failure = null;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test.Invoke(instance, null);
        }
        catch (TargetInvocationException ex)
        {
            failure = ex;
        }
        finally
        {
            stopwatch.Stop();
        }

        lock (_printerLock)
        {
            if (failure is null)
            {
                _printer.PrinTestsWhithoutExceptions(testClass, test, attribute, stopwatch);
            }
            else
            {
                _printer.PrinTestsWithExceptions(testClass, test, attribute, stopwatch, failure);
            }
        }
    }

    private static MethodInfo[] GetMethods<TAttribute>(Type testClass) where TAttribute : Attribute
    {
        return testClass.GetMethods()
            .Where(method => method.IsDefined(typeof(TAttribute)))
            .ToArray();
    }

    private static void InvokeAll(object? target, IEnumerable<MethodInfo> methods)
    {
        foreach (var method in methods)
        {
            method.Invoke(target, null);
        }
    }
}
