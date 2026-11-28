using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DynamicProxy;
using Volo.Abp.Uow;

namespace Nexus.DynamicProxy;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(UnitOfWorkInterceptor), typeof(IAbpInterceptor))]
public class NexusUnitOfWorkInterceptor : UnitOfWorkInterceptor
{
    public NexusUnitOfWorkInterceptor(IServiceScopeFactory serviceScopeFactory)
        : base(serviceScopeFactory) { }

    public override async Task InterceptAsync(IAbpMethodInvocation invocation)
    {
        if (invocation.Method.Name.Equals("Dispose"))
        {
            await invocation.ProceedAsync();
            return;
        }

        await base.InterceptAsync(invocation);
    }
}
