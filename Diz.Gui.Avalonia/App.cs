using System.Reflection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Diz.Controllers.services;
using Diz.Core.util;
using Diz.Gui.Avalonia.Views;
using ReactiveUI;
using Splat;

namespace Diz.Gui.Avalonia
{
    public class App : Application
    {
        public App()
        {
            // TODO: pick a lane. these are two independent DI injection systems, we need to settle on just one.
            // for demo, it's ok though.
            Locator.CurrentMutable.RegisterViewsForViewModels(Assembly.GetCallingAssembly());
        }
        
        public override void Initialize()
        {
            Service.Container.RegisterFrom<DizControllersCompositionRoot>();
            
            // AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow
                {
                    DataContext = new MainWindowViewModel(),
                };
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}