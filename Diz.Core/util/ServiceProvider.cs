using System;
using System.Linq;
using LightInject;

namespace Diz.Core.util;

public static class Service
{
    private static IServiceContainer _serviceContainerInst; 
    public static IServiceContainer Container
    {
        get
        {
            _serviceContainerInst ??= new ServiceContainer(new ContainerOptions
            {
                EnablePropertyInjection = false,
            });
            return _serviceContainerInst;
        }
    }
}