using System.Reflection;

var coreLib = typeof(object).Assembly;
var counterType = coreLib.GetType("InstructionCounterCoreLib.GlobalCounterContainer")
    ?? throw new InvalidOperationException("Brak GlobalCounterContainer w System.Private.CoreLib.");

var getCounter = counterType
    .GetMethod("GetCounter", BindingFlags.Public | BindingFlags.Static)!
    .CreateDelegate<Func<long>>();

var resetCounter = counterType
    .GetMethod("ResetCounter", BindingFlags.Public | BindingFlags.Static)!
    .CreateDelegate<Action>();

if (args is ["--external", var dllPath, var typeName, var methodName])
{
    RunExternalWorkload(dllPath, typeName, methodName);
}
else
{
    RunCoreLibWorkload();
}

void RunCoreLibWorkload()
{
    long atStartup = getCounter();
    resetCounter();
    _ = getCounter();

    resetCounter();
    long afterReset = getCounter();

    long delta100 = MeasureCoreLib(100);
    long delta1000 = MeasureCoreLib(1000);

    Console.WriteLine($"STARTUP={atStartup}");
    Console.WriteLine($"AFTER_RESET={afterReset}");
    Console.WriteLine($"DELTA_100={delta100}");
    Console.WriteLine($"DELTA_1000={delta1000}");
}

long MeasureCoreLib(int iterations)
{
    bool dummy = false;
    resetCounter();

    for (int i = 1; i <= iterations; i++)
    {
        dummy ^= string.IsNullOrEmpty("abc");
        _ = Math.Abs(-i);
    }

    long result = getCounter();
    if (dummy) Console.Write("");
    return result;
}

void RunExternalWorkload(string path, string fullTypeName, string targetMethod)
{
    long atStartup = getCounter();
    
    var asm = Assembly.LoadFrom(path);
    var type = asm.GetType(fullTypeName, throwOnError: true)!;
    var method = type.GetMethod(targetMethod, BindingFlags.Public | BindingFlags.Static)
        ?? throw new MissingMethodException(fullTypeName, targetMethod);

    var workload = method.CreateDelegate<Func<int, long>>();

    resetCounter();
    long firstCounterMethodInvoke = getCounter();
    
    // Rozgrzewka JIT przed pomiarem (żeby kompilacja metody nie wywoływała CoreLib w trakcie testu)
    resetCounter();
    _ = workload(1);
    long warmup = getCounter();
    
    resetCounter();
    _ = workload(1);
    long afterWarmup = getCounter();

    resetCounter();
    long afterReset = getCounter();
    resetCounter();
    long result100 = workload(100);
    long delta100 = getCounter();

    resetCounter();
    long result1000 = workload(1000);
    long delta1000 = getCounter();

    Console.WriteLine($"STARTUP={atStartup}");
    Console.WriteLine($"FIRST_COUNTER_METHOD_INVOKE={firstCounterMethodInvoke}");
    Console.WriteLine($"WARMUP={warmup}");
    Console.WriteLine($"AFTER_WARMUP={afterWarmup}");
    Console.WriteLine($"AFTER_RESET={afterReset}");
    Console.WriteLine($"DELTA_100={delta100}");
    Console.WriteLine($"DELTA_1000={delta1000}");
}