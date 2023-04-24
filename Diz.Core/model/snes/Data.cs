using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;
using Diz.Core.export;
using Diz.Core.Interfaces;
using Diz.Core.model.byteSources;
using Diz.Core.util;
using IX.Observable;
using JetBrains.Annotations;

namespace Diz.Core.model.snes
{
    // old-style data container to phase out eventually.
    // right now this supports just 1 ByteSource that is a SNES address space with an attached Rom
    //
    // the underlying new ByteSource stuff it uses supports more, but right now, the rest of the app doesn't.
    // Data is the bridge between the old and new.
    public class Data : IData
        // ILogCreatorDataSource,   // OLD. belongs not here but on ISnesData now.  (backport from Diz2 main branch april 2023) 
        // ICpuOperableByteSource   // OLD. DONT USE ANYMORE. probably. (backport from Diz2 main branch april 2023)
    {
        // the parent of all our data, the SNES address space
        public ByteSource SnesAddressSpace { get; }

        #region Helper Access (Don't serialize)

        public IDataStoreProvider<IArchitectureApi> Apis { get; } = new DataStoreProvider<IArchitectureApi>();
        public IDataStoreProvider<IDataTag> Tags { get; } = new DataStoreProvider<IDataTag>();
        
        [XmlIgnore] public ILabelServiceWithTempLabels Labels { get; protected init; }
        public Dictionary<int, IAnnotationLabel> LabelsSerialization { get; }
        public ObservableDictionary<int, string> Comments { get; }
        
        // OLD stuff,moved to ILogCreatorDataSource/LogCreatorByteSource
        // [XmlIgnore] IReadOnlyLabelProvider IReadOnlyLabels.Labels => Labels;
        // [XmlIgnore] ITemporaryLabelProvider ILogCreatorDataSource.TemporaryLabelProvider => Labels;

        // cached access to stuff that livers in SnesAddressSpace. convenience only.
        [XmlIgnore] public ByteSource RomByteSource => 
            RomByteSourceMapping?.ByteSource;
        [XmlIgnore] public RegionMappingSnesRom RomMapping => 
            (RegionMappingSnesRom) RomByteSourceMapping?.RegionMapping;
        [XmlIgnore] public ByteSourceMapping RomByteSourceMapping =>
            SnesAddressSpace?.ChildSources
                ?.SingleOrDefault(map => 
                    map?.RegionMapping?.GetType() == typeof(RegionMappingSnesRom));
        
        [XmlIgnore] public RomMapMode RomMapMode => RomMapping?.RomMapMode ?? default;
        [XmlIgnore] public RomSpeed RomSpeed => RomMapping?.RomSpeed ?? default;
        
        // [XmlIgnore] private bool SendNotificationChangedEvents { get; set; } = true;
        
        // unsafe/quick helper method only, kind of dumb and will throw an exception if a byte is missing.
        // if you need to do anything important, use another method with safer access.
        [XmlIgnore] public byte this[int pcOffset]
        {
            get => (byte)RomByteSource.Bytes[pcOffset].Byte;
            set => RomByteSource.Bytes[pcOffset].Byte = value;
        }

        #endregion

        public Data()
        {
            SnesAddressSpace = RomUtil.CreateSnesAddressSpace();
            Labels = new LabelsServiceWithTemp(this);
        }

        // NOTE: specially named parameterized constructor for XML serializer
        [UsedImplicitly] 
        public Data(ByteSource snesAddressSpace)
        {
            SnesAddressSpace = snesAddressSpace;
        }

        public byte[] GetRomBytes(int pcOffset, int count)
        {
            var output = new byte[count];
            for (var i = 0; i < output.Length; i++)
                output[i] = GetRomByte(pcOffset + i) ?? 0;

            return output;
        }

        public int RomSettingsOffset => RomUtil.GetRomSettingOffset(RomMapMode);
        public int RomComplementOffset => RomSettingsOffset + 0x07; // 2 bytes - complement
        public int RomChecksumOffset => RomComplementOffset + 2; // 2 bytes - checksum
        
        public int CartridgeTitleStartingOffset => 
            RomUtil.GetCartridgeTitleStartingRomOffset(RomSettingsOffset);

        public string CartridgeTitleName =>
            RomUtil.GetCartridgeTitleFromBuffer(
                GetRomBytes(CartridgeTitleStartingOffset, RomUtil.LengthOfTitleName)
            );

        public uint RomComplement => (uint)(GetRomWord(RomComplementOffset) ?? 0);
        public uint RomChecksum => (uint)(GetRomWord(RomChecksumOffset) ?? 0);
        public uint RomCheckSumsFromRomBytes => (RomChecksum << 16) | RomComplement;
        
        // recalculates the checksum and then modifies the internal bytes in the ROM so it contains
        // the valid checksum in the ROM header.
        //
        // NOTE: this new checksum is [currently] never saved with the project file / serialized (since we don't
        // store the potentially copyrighted ROM bytes in the project file). it should just be used for
        // testing/verification purposes. (that is why this is protected, it's not part of the normal API)
        public void FixChecksum()
        {
            var rawRomBytesCopy = CreateListRawRomBytes();
            ChecksumUtil.UpdateRomChecksum(rawRomBytesCopy, RomMapMode, GetRomSize());
            RomByteSource.SetBytesFrom(rawRomBytesCopy);
        }

        // expensive and inefficient
        protected List<byte> CreateListRawRomBytes() =>
            RomByteSource.Bytes.Select(entry => entry?.Byte ?? 0).ToList();
        
        // looks at the actual bytes present in the ROM and calculates their checksum
        // this is unrelated to any stored/cached checksums in the Project file. 
        public ushort ComputeChecksum() => (ushort) ChecksumUtil.ComputeChecksumFromRom(CreateListRawRomBytes());
        public bool ComputeIsChecksumValid() =>
            ChecksumUtil.IsRomChecksumValid(CreateListRawRomBytes(), RomMapMode, GetRomSize());

        public int GetRomSize() => RomByteSource?.Bytes?.Count ?? 0;
        
        // -------------
        // probably can move some of this annotation stuff into ByteSource
        // -------------
        
        public T GetOneAnnotationAtPc<T>(int pcOffset) where T : Annotation, new()
        {
            var snesAddress = ConvertPCtoSnes(pcOffset);
            return SnesAddressSpace.GetOneAnnotation<T>(snesAddress);
        }

        public T GetOrCreateAnnotationAtPc<T>(int pcOffset) where T : Annotation, new()
        {
            var snesOffset = ConvertPCtoSnes(pcOffset);
            return _GetOrCreateAnnotation<T>(snesOffset).annotation;
        }
        
        private (T annotation, bool wasExisting) _GetOrCreateAnnotation<T>(int snesOffset) where T : Annotation, new()
        {
            var existing = SnesAddressSpace.GetOneAnnotation<T>(snesOffset);
            if (existing != null)
                return (existing, true);

            var newAnnotation = new T();

            // NOTE: for now, we add all annotations on the Snes Address space itself.
            // in the future, we might want to push them further down into nested ByteSource's like the 
            // ROM itself, or, the WRAM.  Especially useful because pushing something into a mirror WRAM region
            // will make the mirroring automagically work out nicely.
            SnesAddressSpace.AddAnnotation(snesOffset, newAnnotation);
            
            return (newAnnotation, false);
        }

        public FlagType GetFlag(int i) => GetOneAnnotationAtPc<MarkAnnotation>(i)?.TypeFlag ?? default;
        public void SetFlag(int i, FlagType flag) => GetOrCreateAnnotationAtPc<MarkAnnotation>(i).TypeFlag = flag;
        public Architecture GetArchitecture(int i) => GetOneAnnotationAtPc<OpcodeAnnotation>(i)?.Arch ?? default;
        public void SetArchitecture(int i, Architecture arch) => 
            GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i).Arch = arch;
        
        // TODO: check all GetOneAnnotationAtPc() for null before use.
        public InOutPoint GetInOutPoint(int i) => GetOneAnnotationAtPc<BranchAnnotation>(i)?.Point ?? default;
        public void SetInOutPoint(int i, InOutPoint point) => GetOrCreateAnnotationAtPc<BranchAnnotation>(i).Point |= point;
        public void ClearInOutPoint(int i)
        {
            var branchAnnotation = GetOneAnnotationAtPc<BranchAnnotation>(i);
            if (branchAnnotation != null)
                branchAnnotation.Point = 0;
        }

        public int GetDataBank(int i) => GetOneAnnotationAtPc<OpcodeAnnotation>(i)?.DataBank ?? default;
        public void SetDataBank(int i, int dBank) => GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i).DataBank = (byte)dBank;
        public int GetDirectPage(int i) => GetOneAnnotationAtPc<OpcodeAnnotation>(i)?.DirectPage ?? default;
        public void SetDirectPage(int i, int dPage) => GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i).DirectPage = 0xFFFF & dPage;
        public bool GetXFlag(int i) => GetOneAnnotationAtPc<OpcodeAnnotation>(i)?.XFlag ?? default;
        public void SetXFlag(int i, bool x) => GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i).XFlag = x;
        public bool GetMFlag(int i) => GetOneAnnotationAtPc<OpcodeAnnotation>(i)?.MFlag ?? default;

        public void SetMFlag(int i, bool m) => GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i).MFlag = m;
        public int GetMxFlags(int i)
        {
            var opcodeAnnotation = GetOneAnnotationAtPc<OpcodeAnnotation>(i);
            if (opcodeAnnotation == null)
                return 0;
            
            return (opcodeAnnotation.MFlag ? 0x20 : 0) | (opcodeAnnotation.XFlag ? 0x10 : 0);
        }
        public void SetMxFlags(int i, int mx)
        {
            var opcodeAnnotation = GetOrCreateAnnotationAtPc<OpcodeAnnotation>(i);
            opcodeAnnotation.MFlag = (mx & 0x20) != 0;
            opcodeAnnotation.XFlag = (mx & 0x10) != 0;
        }
        
        private static bool IsComment(Annotation annotation) => annotation.GetType() == typeof(Comment);
        
        public string GetCommentText(int snesAddress)
        {
            // option 1: use the comment text first
            var comment = GetComment(snesAddress);
            if (comment != null)
                return comment.Text;

            // if a real comment doesn't exist, try see if our label itself has a comment attached, display that.
            // TODO: this is convenient for display but might mess up setting. we probably should do this
            // only in views, remove from here.
            return Labels.GetLabelComment(snesAddress) ?? "";
        }
        
        public Comment GetComment(int snesAddress) => SnesAddressSpace.GetOneAnnotation<Comment>(snesAddress);

        // setting text to null will remove the comment instead of adding anything
        public void AddComment(int snesAddress, string commentTextToAdd, bool overwrite = false)
        {
            if (commentTextToAdd == null || overwrite)
            {
                SnesAddressSpace.RemoveAllAnnotationsAt(snesAddress, IsComment);
                if (commentTextToAdd == null)
                    return;
            }
            
            var existing = GetComment(snesAddress);
            if (existing != null) 
                return;
            
            SnesAddressSpace.AddAnnotation(snesAddress, new Comment {Text = commentTextToAdd});
        }

        // get the value of the byte at ROM index i
        // throws an exception if no byte present at that address
        public ByteEntry BuildFlatByteEntryForRom(int romOffset)
        {
            var snesAddress = ConvertPCtoSnes(romOffset);
            return SnesAddressSpace.BuildFlatByteEntryFor(snesAddress);
        }

        public byte? GetRomByte(int pcOffset)
        {
            // weird thing: even though we're asking for a byte from the ROM,
            // we should always access it via the top-level ByteSource which is the SNES address space.
            // so, convert to that, and access via that.
            return GetSnesByte(ConvertPCtoSnes(pcOffset));
        }
        
        public byte? GetSnesByte(int snesAddress)
        {
            return SnesAddressSpace.BuildFlatByteEntryFor(snesAddress)?.Byte;
        }

        public int? GetRomWord(int offset)
        {
            if (offset + 1 >= GetRomSize())
                return null;

            var rb1Null = GetRomByte(offset);
            var rb2Null = GetRomByte(offset + 1);
            if (!rb1Null.HasValue || !rb2Null.HasValue)
                return null;

            return rb1Null + (rb2Null << 8);
        }
        public int? GetRomLong(int offset)
        {
            if (offset + 2 >= GetRomSize()) 
                return null;

            var romWord = GetRomWord(offset);
            var rb3Null = GetRomByte(offset + 2);
            if (!romWord.HasValue || !rb3Null.HasValue)
                return null;
            
            return romWord + (rb3Null << 16);
        }
        
        public int? GetRomDoubleWord(int offset)
        {
            if (offset + 3 >= GetRomSize())
                return null;

            var romLong = GetRomLong(offset);
            var rb4Null = GetRomByte(offset + 3);
            if (!romLong.HasValue || !rb4Null.HasValue)
                return null;
            
            return romLong + (rb4Null << 24);
        }
        
        // NOTE: technically not always correct. banks wrap around so, theoretically we should check what operation
        // we're doing and wrap to the beginning of the bank. for now.... just glossing over it, bigger fish to fry.
        // "past me" apologizes to 'future you' for this if you got hung up here.
        //
        // returns null if out of bounds
        public byte? GetNextRomByte(int pcOffset)
        {
            var newOffset = pcOffset + 1;
            return newOffset >= 0 && newOffset < RomByteSource.Bytes.Count
                ? RomByteSource.Bytes[newOffset]?.Byte
                : null;
        }

        public int GetBankSize()
        {
            return RomUtil.GetBankSize(RomMapMode);
        }

        public ByteEntry BuildFlatByteEntryForSnes(int snesAddress)
        {
            return SnesAddressSpace?.BuildFlatByteEntryFor(snesAddress);
        }

        public int ConvertSnesToPc(int snesAddress)
        {
            return RomUtil.ConvertSnesToPc(snesAddress, RomMapMode, GetRomSize());
        }
        
        public int ConvertPCtoSnes(int pcOffset)
        {
            return RomUtil.ConvertPCtoSnes(pcOffset, RomMapMode, RomSpeed);
        }

        public int GetNumberOfBanks()
        {
            return RomByteSource.Bytes.Count / GetBankSize();
        }

        public string GetBankName(int bankIndex)
        {
            var bankSnesByte = GetSnesBankByte(bankIndex);
            return Util.NumberToBaseString(bankSnesByte, Util.NumberBase.Hexadecimal, 2);
        }

        private int GetSnesBankByte(int bankIndex)
        {
            var bankStartingPcOffset = bankIndex << 16;
            var bankSnesNumber = ConvertPCtoSnes(bankStartingPcOffset) >> 16;
            return bankSnesNumber;
        }

        #region Equality
        protected bool Equals(Data other)
        {
            return RomMapMode == other.RomMapMode && RomSpeed == other.RomSpeed && SnesAddressSpace.Equals(other.SnesAddressSpace);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            return obj.GetType() == GetType() && Equals((Data)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = (397) ^ (int)RomMapMode;
                hashCode = (hashCode * 397) ^ (int)RomSpeed;
                
                // TODO: udpate this.?
                
                return hashCode;
            }
        }


        public int Mark(Action<int> markAction, int offset, int count)
        {
            int i, size = GetRomSize();
            for (i = 0; i < count && offset + i < size; i++) 
                markAction(offset + i);
            
            return offset + i < size 
                ? offset + i 
                : size - 1;
        }

        #endregion

        // TODO: this needs to go. used for tests to load in fake byte data
        // instead of reading from disk. we need to change this to just intercept somewhere
        // in the loading pipeline instead of here.
        public virtual byte[] GetOverriddenRomBytes()
        {
            return null; // NOP
        }

        public event PropertyChangedEventHandler PropertyChanged;
        
        // this should probably go away, redundant / old.
        public IRomBytes<IRomByte> RomBytes { get; }
    }
}
