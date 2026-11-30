using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using Volo.Abp.DependencyInjection;

namespace Nexus.ViewModels;

public sealed class ViewModelConventionalRegistrar : DefaultConventionalRegistrar
{
    protected override bool IsConventionalRegistrationDisabled(Type type) =>
        !type.IsAssignableTo<IViewModel>() || base.IsConventionalRegistrationDisabled(type);

    protected override List<Type> GetExposedServiceTypes(Type type)
    {
        var exposedServiceTypes = base.GetExposedServiceTypes(type);

        var typeInfo = type.GetTypeInfo();
        var viewModelInterfaces = typeInfo.ImplementedInterfaces.Where(x =>
            x.IsAssignableTo<IViewModel>()
        );
        var viewModelBaseClasses = typeInfo
            .GetBaseClasses(typeof(ObservableObject))
            .Where(x => x.IsAssignableTo<IViewModel>());

        return
        [
            .. exposedServiceTypes
                .Concat(viewModelBaseClasses)
                .Concat(viewModelInterfaces)
                .Distinct(),
        ];
    }
}
