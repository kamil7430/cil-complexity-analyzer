using CilInjection.Core.Abstractions;

namespace CilInjection.Tests.Infrastructure.Fakes;

internal class TestableBaseStrategy : BaseInjectionStrategyWithRuntime<IFakeHandle>
{
    public TestableBaseStrategy(byte[] baseDllBytes, IWeaver? weaver = null) 
        : base(baseDllBytes, weaver ?? new FakeWeaver())
    {
    }

    protected override IFakeHandle CreateHandleInstance()
    {
        return new FakeHandle();
    }
}