using CilInjection.Core.Abstractions;
using CilInjection.Core.Tests.Infrastructure.Fakes;

namespace CilInjection.Core.Tests.Infrastructure.Fakes;

public class FakeStrategy() : BaseInjectionStrategy(new FakeWeaver());

public class FakeStrategyWithRuntime : BaseInjectionStrategyWithRuntime<IFakeHandle>
{
    public FakeStrategyWithRuntime(byte[] baseDllBytes) 
        : base(baseDllBytes, new FakeWeaver())
    {
    }

    protected override IFakeHandle CreateHandleInstance()
    {
        return new FakeHandle();
    }
}
