using System.Diagnostics;
using Diz.Core;
using Diz.Core.Interfaces;
using Diz.Core.model;
using Diz.Core.model.snes;
using Diz.Core.serialization;
using Diz.Core.util;

namespace Diz.Cpu._65816;

public class SnesSampleRomDataFactory : ISampleDataFactory
{
    private readonly IDataFactory dataFactory;
    public SnesSampleRomDataFactory(IDataFactory dataFactory)
    {
        this.dataFactory = dataFactory;
    }
    
    public static string GetSampleUtf8CartridgeTitle() => "｢ﾎ｣ abcｦｧｨ TEST123"; // don't pad here;
    
    public Data Create()
    {
        var data = dataFactory.Create();
    
        // TODO: eventually, replace this padding mess by just using a new layer of ROM bytes that is size 0x8000
        var (originalUnpaddedSize, sampleRomByteSource) = SampleRomByteSource.Create();
        
        data.Tags.AddIfDoesntExist(new SampleDataGenerationTag
        {
            OriginalRomSizeBeforePadding = originalUnpaddedSize
        });
        
        data.PopulateFromRom(sampleRomByteSource, RomMapMode.LoRom, RomSpeed.FastRom);
            
        // another way shown below for adding comments/labels shown below.
        // you can also directly add them to Bytes above as annotations.
        new Dictionary<int, string>
            {
                {0x808000 + 0x03, "this sets FastROM"},
                {0x808000 + 0x0F, "direct page = $2100"},
                {0x808000 + 0x21, "clear APU regs"},
                {0x808000 + 0x44, "this routine copies Test_Data to $7E0100"}
            }
            .ForEach(kvp =>
                data.AddComment(kvp.Key, kvp.Value)
            );

        new Dictionary<int, Label>
            {
                {0x808000 + 0x00, new Label {Name = "Emulation_RESET", Comment = "Sample emulation reset location"}},
                {0x808000 + 0x0A, new Label {Name = "FastRESET", Comment = "Sample label"}},
                {0x808000 + 0x32, new Label {Name = "Test_Indices"}},
                {0x808000 + 0x3A, new Label {Name = "Pointer_Table"}},
                {0x808000 + 0x44, new Label {Name = "First_Routine"}},
                {0x808000 + 0x5B, new Label {Name = "Test_Data", Comment = "Pretty cool huh?"}}
            }
            .ForEach(kvp =>
                data.Labels.AddLabel(kvp.Key, kvp.Value)
            );

        // if not working, something has gone wrong with the dependency injection loading, probably the order
        var snesApi = data.GetSnesApi();
        Debug.Assert(snesApi != null);
        
        // inject the game name into the bytes
        // This is a UTF8 string that needs to be converted to
        // ShiftJIS (Ascii w/some japanese chars) encoding.
        snesApi.SetCartridgeTitle(GetSampleUtf8CartridgeTitle());
        snesApi.FixChecksum();

        return data;
    }

    // return a simple, minimal import settings for the Sample rom data, for use
    // with test methods. does not generate interrupt vector table stuff, nor 
    // initial labels.
    public static ImportRomSettings CreateRomImportSettingsForSampleRom()
    {
        return new()
        {
            RomFilename = "diz-sample-rom.smc", 
            RomBytes = SampleRomByteSource.CreateJustRawBytes(), 
            RomMapMode = RomMapMode.LoRom,
        };
    }

    // create a super-minimal sample project with our sample ROM loaded into it
    // there's a bunch of ways to do this now, this is just one.
    // no interrupt vectors or default labels will be added.
    public static Project CreateSampleProject()
    {
        var settings = CreateRomImportSettingsForSampleRom();
            
        var project = new Project
        {
            AttachedRomFilename = settings.RomFilename,
            Data = new Data(),
        };
            
        var mapping = RomUtil.CreateRomMappingFromRomRawBytes(
            settings.RomBytes,
            settings.RomMapMode, 
            settings.RomSpeed);
            
        project.Data.SnesAddressSpace.ChildSources.Add(mapping);
            
        return project;
    }
}