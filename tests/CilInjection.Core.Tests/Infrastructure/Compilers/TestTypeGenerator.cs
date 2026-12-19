namespace CilInjection.Core.Tests.Infrastructure.Compilers;

// Klasy wzorcowe,
public static class ValidCounterTemplate
{
    public static long Counter;
    public static long GetCounter() => Counter;
    public static void ResetCounter() => Counter = 0L;
}

#nullable disable
public static class InvalidExternalTemplate
{
    public static Uri UnsupportedExternalField;
}
#nullable restore

public static class TestTypeGenerator
{
    public static Type GetValidCounterType() => typeof(ValidCounterTemplate);

    public static Type GetInvalidExternalType() => typeof(InvalidExternalTemplate);
}