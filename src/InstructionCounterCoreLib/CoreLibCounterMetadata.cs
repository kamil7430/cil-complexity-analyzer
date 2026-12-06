using Mono.Cecil;

namespace InstructionCounterCoreLib;

public static class CoreLibCounterMetadata
{
    public static Type TemplateType => typeof(GlobalCounterContainer);
    public static string TargetNamespace => typeof(GlobalCounterContainer).Namespace ?? "CilInjection.Counter";
    public static string TargetTypeName => nameof(GlobalCounterContainer);
    public static string FieldName => nameof(GlobalCounterContainer.Counter);
    public static string GetCounterMethodName => nameof(GlobalCounterContainer.GetCounter);
    public static string ResetCounterMethodName => nameof(GlobalCounterContainer.ResetCounter);

    /// <summary>
    /// Stała referencja do pola GlobalCounterContainer.Counter w System.Private.CoreLib.
    /// </summary>
    public static FieldReference CounterFieldReference { get; } = CreateCounterFieldReference();

    private static FieldReference CreateCounterFieldReference()
    {
        var coreLibName = typeof(object).Assembly.GetName();
        var coreLibScope = new AssemblyNameReference(coreLibName.Name, coreLibName.Version)
        {
            PublicKeyToken = coreLibName.GetPublicKeyToken(),
            Culture = coreLibName.CultureName ?? string.Empty
        };

        var declaringTypeRef = new TypeReference(
            TargetNamespace,
            TargetTypeName,
            module: null,
            scope: coreLibScope,
            valueType: false);

        using var helperModule = ModuleDefinition.CreateModule("CoreLibRefHelper", ModuleKind.Dll);
        var int64TypeRef = helperModule.TypeSystem.Int64;

        return new FieldReference(FieldName, int64TypeRef, declaringTypeRef);
    }
}
