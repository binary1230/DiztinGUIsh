using System;
using System.Linq;
using LightInject;

namespace Diz.Core.util;




public static class DizServiceProvider
{
    // Thou shalt not create a global instance of this class, for verily thine unit tests.....
    // 
    // Don't cache this. Use IServiceContainer first thing at app startup to register services.
    // Then cast it down only to IServiceFactory and don't register anything after the first class is used.
    public static IServiceContainer CreateServiceContainer()
    {
        var containerOptions = new ContainerOptions
        {
            EnablePropertyInjection = false,
        };
        return new ServiceContainer(containerOptions);
    }   
}


// OLDER VERSION: remove and use DizServiceProvider.CreateServiceContainer() instead
public static class Service
{
    private static ServiceContainer _serviceContainerInst; 
    public static ServiceContainer Container => 
        _serviceContainerInst ??= CreateServiceContainer();

    private static ServiceContainer CreateServiceContainer()
    {
        return new(
            new ContainerOptions
            {
                EnablePropertyInjection = false
            });
    }
    //     
    // // dont use this anymore
    // [Obsolete]
    // public static void Register(Type klass, Type iface)
    // {
    //     // this may not be the most safe implementation. ok for now.
    //     Container.RegisterAssembly(klass.Assembly, 
    //         (serviceType, implementingType) => 
    //             !serviceType.IsClass && implementingType.GetInterfaces().Contains(iface));   
    // }
}