


using System.Reactive.Disposables;
using ReactiveUI;

public class ViewModel : ReactiveObject, IActivatableViewModel
{
    public ViewModel()
    {
        this.WhenActivated(disposables =>
        {
            /* Handle activation */
            Disposable
                .Create(() => { /* Handle deactivation */ })
                .DisposeWith(disposables);
        });
    }

    public ViewModelActivator Activator { get; } = new();
}

public class MainWindowViewModel : ViewModel
{
    
}



/*#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Diz.Controllers.controllers;
using Diz.Controllers.interfaces;
using Diz.Controllers.util;
using Diz.Core.model;
using Diz.Core.model.byteSources;
using Diz.Core.util;
using JetBrains.Annotations;
using LightInject;
using ReactiveUI;
using Splat;

namespace Diz.Gui.Avalonia.ViewModels
{
    public class AppViewModel : ViewModelBase
    { 
        public string Greeting => "Welcome to Avalonia!";

        public object? ButtonClicked { get; set; }

        public string ButtonText => "Go";
        // {
        //     get => buttonText;
        //     set => this.RaiseAndSetIfChanged(ref buttonText, value);
        // }
        
        private int startingRomOffset;
        public int StartingRomOffset
        {
            get => startingRomOffset;
            set => this.RaiseAndSetIfChanged(ref startingRomOffset, value);
        }

        private readonly ObservableAsPropertyHelper<IEnumerable<ByteEntryDetailsViewModel>?> byteEntries;

        // We also declare this property
        // to be the result of an Observable (i.e. its value is derived from 
        // some other property)
        private readonly ObservableAsPropertyHelper<bool> isAvailable;
        public bool IsAvailable => isAvailable.Value;
        
        public AppViewModel()
        {
            byteEntries = this
                .WhenAnyValue(x => x.StartingRomOffset)
                .Throttle(TimeSpan.FromMilliseconds(800))
                .DistinctUntilChanged()
                // .Where( x=> x != -1)
                .SelectMany(SearchByteEntries)
                .ObserveOn(RxApp.MainThreadScheduler)
                .ToProperty(this, x => x.ByteEntries);

            // _searchResults = this
            //     .WhenAnyValue(x => x.SearchTerm)
            //     .Throttle(TimeSpan.FromMilliseconds(800))
            //     .Select(term => term?.Trim())
            //     .DistinctUntilChanged()
            //     .Where(term => !string.IsNullOrWhiteSpace(term))
            //     .SelectMany(SearchNuGetPackages)
            //     .ObserveOn(RxApp.MainThreadScheduler)
            //     .ToProperty(this, x => x.SearchResults);
            
            //  FlagType.Operand}
            
            isAvailable = this
                .WhenAnyValue(x => x.ByteEntries)
                .Select(byteEntryViewModels => byteEntryViewModels != null)
                .ToProperty(this, x => x.IsAvailable);
        }

        public IEnumerable<ByteEntryDetailsViewModel>? ByteEntries => byteEntries.Value;
        
        private async Task<IEnumerable<ByteEntryDetailsViewModel>?> SearchByteEntries(
            int startRomOffset, CancellationToken token)
        {
            var loader = Service.Container.GetInstance<ISampleProjectLoader>("SampleProjectLoader");
            if (loader == null)
                return null;
            
            var project = await Task.Run(loader.GetSampleProject, token);
            // var (startRomOffset, count) = range;
            
            return project?.Data?.RomByteSource.Bytes
                .Skip(startRomOffset)
                .Take(1)
                .Select(x => new RomByteRowBase {ByteEntry = x})
                .Select(x => new ByteEntryDetailsViewModel(x));

            /*
            var providers = new List<Lazy<INuGetResourceProvider>>();
            providers.AddRange(Repository.Provider.GetCoreV3()); // Add v3 API support
            var packageSource = new PackageSource("https://api.nuget.org/v3/index.json");
            var source = new SourceRepository(packageSource, providers);
            ILogger logger = NullLogger.Instance;

            var filter = new SearchFilter(false);
            var resource = await source.GetResourceAsync<PackageSearchResource>().ConfigureAwait(false);
            var metadata = await resource.SearchAsync(term, filter, 0, 10, logger, token).ConfigureAwait(false);
            return metadata.Select(x => new NugetDetailsViewModel(x));#1#
        }
    }
    
    

    public class ByteEntryDetailsViewModel : ViewModelBase
    {
        private readonly RomByteRowBase byteEntry;

        public ByteEntryDetailsViewModel(RomByteRowBase byteEntry)
        {
            this.byteEntry = byteEntry;
            SetComment = ReactiveCommand.Create((string comment) =>
            {
                this.byteEntry.Comment = comment;
            });
        }

        [PublicAPI] public ReactiveCommand<string, Unit> SetComment { get; }

        public string Label => byteEntry.Label;
        public string Comment => byteEntry.Comment;
        public string Offset => byteEntry.Offset;
        public char AsciiCharRep => byteEntry.AsciiCharRep;
        public string NumericRep => byteEntry.NumericRep;
        public string Point => byteEntry.Point;
        public string Instruction => byteEntry.Instruction;
    }
}*/