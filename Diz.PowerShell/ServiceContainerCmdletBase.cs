using System.ComponentModel;
using System.Management.Automation;
using Diz.Core.util;
using LightInject;

namespace Diz.PowerShell;

public abstract class ServiceContainerCmdletBase : PSCmdlet
{
    protected IServiceContainer? ServiceContainer { get; private set; }
    
    protected override void BeginProcessing()
    {
        ServiceContainer ??= Service.Container;
    }

    protected override void EndProcessing()
    {
        ServiceContainer?.Dispose();
        ServiceContainer = null;
    }
}