using JetBrains.Annotations;
using LightInject;
using Diz.Controllers.interfaces;
using Diz.Core.model.byteSources;
using Diz.Cpu._65816;
using DiztinGUIsh.util;
using DiztinGUIsh.window;
using DiztinGUIsh.window.dialog;
using DiztinGUIsh.window.usercontrols;
using Diz.Core.services;
using Diz.Core.util;

namespace DiztinGUIsh;

public static class DizAppServices
{
    public static IServiceFactory CreateServiceFactoryAndRegisterTypes()
    {
        var serviceProvider = DizServiceProvider.CreateServiceContainer();
        RegisterDizUiServices(serviceProvider);
        
        return serviceProvider;
    }

    public static void RegisterDizUiServices(IServiceRegistry serviceRegistry)
    {
        // register services in any Diz*dll's present
        DizCoreServicesDllRegistration.RegisterServicesInDizDlls(serviceRegistry);

        // alternatively, we can be explicit like below, no DLL scanning required
        // serviceProvider.RegisterFrom<DizCoreServicesCompositionRoot>();
        // serviceProvider.RegisterFrom<DizCpu65816ServiceRoot>();
        // serviceProvider.RegisterFrom<DizControllersCompositionRoot>();
        // serviceProvider.RegisterFrom<DizWinformsCompositionRoot>();

        // scan ourselves last
        serviceRegistry.RegisterFrom<DizUiCompositionRoot>();
    }
}

[UsedImplicitly] public class DizUiCompositionRoot : ICompositionRoot
{
    public void Compose(IServiceRegistry serviceRegistry)
    {
        serviceRegistry.RegisterSingleton<IDizApplication, DizApplication>();
        serviceRegistry.Register<IProgressView, ProgressDialog>();
        serviceRegistry.Register<IMarkManyView<ISnesData>, MarkManyView<ISnesData>>();
        serviceRegistry.Register(
            typeof(IDataSubsetRomByteDataGridLoader<,>), 
            typeof(DataSubsetRomByteDataGridLoader<,>)
        );

        serviceRegistry.Register<IBytesGridViewer<ByteEntry>, DataGridEditorControl>();
        serviceRegistry.Register<IDataGridEditorForm, DataGridEditorForm>();

        serviceRegistry.Register<IStartFormViewer, StartForm>("StartForm");
            
        serviceRegistry.Register<IDataGridEditorForm, DataGridEditorForm> ("DataGridForm");
    }
}