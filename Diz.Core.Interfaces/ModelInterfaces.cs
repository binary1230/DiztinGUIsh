using System.Collections.Specialized;
using System.ComponentModel;
using Diz.Core.model;
using IX.Observable;

#if DIZ_3_BRANCH
// using Diz.Core.model.byteSources;
#endif

namespace Diz.Core.Interfaces
{
    public interface IInOutPointSettable
    {
        public void SetInOutPoint(int i, InOutPoint point);
        public void ClearInOutPoint(int i);
        
        void RescanInOutPoints();
    }
    
    public interface IInOutPointGettable
    {
        InOutPoint GetInOutPoint(int offset);   
    }

    public interface IRomByteFlagsGettable
    {
        int GetMxFlags(int i);
        bool GetMFlag(int i);
        bool GetXFlag(int i);

        int GetDataBank(int offset);
        int GetDirectPage(int offset);
        FlagType GetFlag(int offset);
    }

    public interface IRomByteFlagsSettable
    {
        void SetMxFlags(int i, int mx);
        void SetMFlag(int romOffset, bool value);
        void SetXFlag(int romOffset, bool value);

        void SetDataBank(int romOffset, int result);
        void SetDirectPage(int romOffset, int result);
        void SetFlag(int offset, FlagType flagType);
    }

    public interface IReadOnlyByteSource
    {
        byte? GetRomByte(int offset);
        int? GetRomWord(int offset);
        int? GetRomLong(int offset);
        int? GetRomDoubleWord(int offset);
    }

    public interface IRomMapProvider
    {
        RomMapMode RomMapMode { get; }
        RomSpeed RomSpeed { get; }
    }
    
    
    public interface IRomSize
    {
        int GetRomSize();
        int GetBankSize();
    }

    public interface ISnesBankInfo
    {
        int GetNumberOfBanks();
        string GetBankName(int bankIndex);
    }

    public interface IInstructionGettable
    {
        int GetInstructionLength(int offset);
        string GetInstruction(int offset);
    }
    
    public interface IMarkable
    {
        int Mark(Action<int> markAction, int offset, int count);
    }

    public interface IRomByteBase
    {
        byte Rom { get; set; }
        int Offset { get; }
    }

    // #if DIZ_3_BRANCH
    // public interface ICommentProvider
    // {
    //     Comment GetComment(int offset);
    // }
    //
    // public interface IAnnotationProvider
    // {
    //     public T GetOneAnnotationAtPc<T>(int pcOffset) where T : Annotation, new();   
    // }
    //
    // public interface IByteGraphProvider
    // {
    //     ByteEntry BuildFlatByteEntryForSnes(int snesAddress);
    //     ByteEntry BuildFlatByteEntryForRom(int snesAddress);
    // }
    // #endif
    //
    // public interface IReadOnlyLabels
    // {
    //     public IReadOnlyLabelProvider Labels { get; }
    // }

    public interface IData : 
        INotifyPropertyChanged,
        IReadOnlyByteSource,
        IRomMapProvider,
        IRomBytesProvider,
        IMarkable,
        IArchitectureSettable,
        IArchitectureGettable,
        ICommentTextProvider
    {
        IDataStoreProvider<IArchitectureApi> Apis { get; }
        IDataStoreProvider<IDataTag> Tags { get; }

        ILabelServiceWithTempLabels Labels { get; }
        
        // TODO: temp hack for serialization, do this better somehow.
        Dictionary<int, IAnnotationLabel> LabelsSerialization { get; }
        
        public ObservableDictionary<int, string> Comments { get; }
    }
    
    public interface ILabelService :
        ILabelProvider,
        IReadOnlyLabelProvider
    {
    }
    
    public interface ILabelServiceWithTempLabels : 
        ILabelService,
        ITemporaryLabelProvider
        
        // IAnnotationProvider
//         ,ICommentProvider,
//         IByteGraphProvider
// #endif
    {
        
    }
    
    // would love to redesign so we can get rid of this class and all this temporary label stuff.
    public interface ITemporaryLabelProvider
    {
        // add a temporary label which will be cleared out when we are finished the export
        // this should not add a label if a real label already exists.
        public void AddTemporaryLabel(int snesAddress, IAnnotationLabel label);
        public void ClearTemporaryLabels();
    }

    public interface IReadOnlySnesRom :
        IReadOnlyCpuOperableByteSource,
        // IReadOnlyByteSource,
        // ISnesAddressConverter, // probably remove for real
        IRomMapProvider,
        ICommentTextProvider,
        // ISnesIntermediateAddress, // probably remove for real
        #if DIZ_3_BRANCH
        // ICommentProvider, // TMP. need these back probably
        // IAnnotationProvider,
        // IByteGraphProvider,
        #endif
        IReadOnlyLabels,
        IReadOnlySnesRomBase
    {
    }
    
    
    public static class DataExtensions
    {
        public static T? GetApi<T>(this IData @this) where T : class, IArchitectureApi => 
            @this.Apis.Get<T>();
        public static T? GetTag<T>(this IData @this) where T : class, IDataTag => 
            @this.Tags.Get<T>();
    }
    
    public interface ISnesCachedVerificationInfo
    {
        public string InternalRomGameName { get; set; }
        public uint InternalCheckSum { get; set; }
    }
    
    public interface IDataStoreProvider<T> : IEnumerable<T> where T : class
    {
        bool AddIfDoesntExist(T type);
        TSearchFor Get<TSearchFor>() where TSearchFor : class, T;
    }
    
    // // API for a specific architecture API (like SNES, genesis, etc)
    public interface IArchitectureApi
    {
        
    }
    
    public interface IDataTag
    {
        
    }
    
    public interface ISnesIntermediateAddress
    {
        int GetIntermediateAddressOrPointer(int offset);
        int GetIntermediateAddress(int offset, bool resolve = false);
        bool IsMatchingIntermediateAddress(int intermediateAddress, int addressToMatch);
    }

    
    public interface IReadOnlySnesRomBase : 
        ISnesAddressConverter,
        ISnesIntermediateAddress,
        IRomSize,
        IRomByteFlagsGettable,
        IInOutPointGettable,
        IInstructionGettable
    {
    }
    
    public interface ISnesAddressConverter
    {
        int ConvertPCtoSnes(int offset);
        int ConvertSnesToPc(int offset);
    }
    
    
    public interface IArchitectureGettable 
    {
        public Architecture GetArchitecture(int i);
    }
    
    public interface IArchitectureSettable 
    {
        public void SetArchitecture(int i, Architecture arch);
    }
    
    
    public interface ISnesRomByte : INotifyPropertyChanged
    {
        byte DataBank { get; set; }
        int DirectPage { get; set;}
        bool XFlag { get; set;}
        bool MFlag { get; set;}
        FlagType TypeFlag { get; set; }
        Architecture Arch { get; set; }
        InOutPoint Point { get; set; }
    }
    
    public interface IRomByte : 
        IRomByteBase, 
        ISnesRomByte // eventually, need to get the ISnesRomByte out of here.
    {
        public ReaderWriterLockSlim Lock { get; }
        public bool EqualsButNoRomByte(IRomByte other);
    }
    
    public interface IRomBytes<out T> : IEnumerable<T>, INotifyCollectionChanged, INotifyPropertyChanged 
        where T : IRomByte 
    {
        void Clear();
        
        public IRomByte this[int i] { get; }
        
        int Count { get; }
        bool SendNotificationChangedEvents { get; set; }
        void SetBytesFrom(IReadOnlyList<byte> copyFrom, int dstStartingOffset);
    }
    
    public interface IRomBytesProvider
    {
        public IRomBytes<IRomByte> RomBytes { get; }
        
        byte[] GetRomBytes(int pcOffset, int count); // not quite sure this belongs in this interface but
    }
    
    
    public static class RomBytesProviderExtension
    {
        // expensive and inefficient helper, don't use if you care about perf
        public static List<byte> CreateListRawRomBytes(this IEnumerable<IRomByte> romBytes) =>
            romBytes.Select(x => x.Rom).ToList();
    }


    public interface IDataManager : INotifyPropertyChanged
    {
        
    }

    public interface IDizObservable<T> : ICollection<T>, INotifyCollectionChanged, INotifyPropertyChanged
    {
        
    }
    
    public interface IDizObservableList<T> : IDizObservable<T>
    {
        
    }
}