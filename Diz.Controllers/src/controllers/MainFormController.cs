// note: a lot of stuff in here was moved in the Diz2 branch into a new ProjectController
// we probably should mirror that here. a lot of this stuff isn't specific to the "main form".

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Diz.Controllers.interfaces;
using Diz.Controllers.util;
using Diz.Core.commands;
using Diz.Core.export;
using Diz.Core.Interfaces;
using Diz.Core.model;
using Diz.Core.model.byteSources;
using Diz.Core.model.snes;
using Diz.Core.serialization;
using Diz.Core.util;
using Diz.Cpu._65816;
using Diz.Import.bizhawk;
using Diz.Import.bsnes.tracelog;
using Diz.Import.bsnes.usagemap;
using Diz.LogWriter;
using Diz.LogWriter.util;

namespace Diz.Controllers.controllers
{
    public class MainFormControllerFactory : IControllerFactory
    {
        // temp, need to implement all this
        public ILogCreatorSettingsEditorController GetAssemblyExporterSettingsController()
        {
            throw new NotImplementedException();
        }

        public IImportRomDialogController GetImportRomDialogController()
        {
            throw new NotImplementedException();
        }

        public ILargeFilesReaderController GetLargeFileReaderProgressController()
        {
            throw new NotImplementedException();
        }
    }
    
    public class MainFormController : IMainFormController, INotifyPropertyChangedExt
    {
        public IProjectView ProjectView { get; set; }
        public IViewFactory ViewFactory { get; }
        
        private FlagType currentMarkFlag = FlagType.Data8Bit;
        private int selectedSnesOffset;
        public ILongRunningTaskHandler.LongRunningTaskHandler TaskHandler => ProgressBarJob.RunAndWaitForCompletion;

        public event EventHandler Closed;
        
        // TODO: need to think about routing this, because in Diz2.0, this is wrapped by MarkHistoryPoint().
        //       maybe even consider removing this via dataGridEditorForm.SelectOffset() instead, remove this property.  
        //      also in Diz3 we can have multiple windows open so, this needs to track the state of THIS window.
        public int SelectedSnesOffset
        {
            get => selectedSnesOffset;
            set
            {
                if (!this.SetField(ref selectedSnesOffset, value))
                    return;
                
                // this needs to come from somewhere.
                // probably need to change the things calling this property to instead call a function that can take one of these.
                var reason = new ISnesNavigation.HistoryArgs {Description = "Placeholder TODO"};
                
                dataGridEditorForm.SelectOffset(selectedSnesOffset, reason);
            }
        }
        
        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Data Data => Project?.Data;

        public event IProjectController.ProjectChangedEvent ProjectChanged;

        private readonly IDataGridEditorForm dataGridEditorForm;
        private readonly IControllerFactory controllerFactory;

        // TODO: there's a lot to pull in / integrate / extract to Diz 2.0 branch's ProjectController class.
        public MainFormController(
            IDataGridEditorForm view,
            IControllerFactory controllerFactory
            )
        {
            Debug.Assert(view != null);
            dataGridEditorForm = view;
            
            this.controllerFactory = controllerFactory;
            dataGridEditorForm.MainFormController = this;
            dataGridEditorForm.Closed += OnClosed;
        }
        
        private void OnClosed(object sender, EventArgs e) => Closed?.Invoke(this, e);
        
        public void Show() => dataGridEditorForm.Show();

        public Project Project { get; set; }

        public bool MoveWithStep { get; set; } = true;

        public FlagType CurrentMarkFlag
        {
            get => currentMarkFlag;
            set
            {
                currentMarkFlag = value;
            }
        }

        // there's probably better ways to handle this.
        // probably replace with a UI like "start task" and "stop task"
        // so we can flip up a progress bar and remove it.
        public void DoLongRunningTask(Action task, string description = null)
        {
            if (dataGridEditorForm.TaskHandler != null)
                dataGridEditorForm.TaskHandler(task, description, ViewFactory.GetProgressBarView());
            else
                task();
        }

        public void OpenProject(string filename)
        {
            new ProjectOpenerGuiController { Handler = this }
                .OpenProject(filename);
        }
        
        public void OnProjectOpenSuccess(string filename, Project project)
        {
            SetProject(filename, project);
        }

        public void SetProject(string filename, Project project)
        {
            Project = project;
            Project.PropertyChanged += Project_PropertyChanged;
            
            ProjectChanged?.Invoke(this, new IProjectController.ProjectChangedEventArgs
            {
                ChangeType = IProjectController.ProjectChangedEventArgs.ProjectChangedType.Opened,
                Filename = filename,
                Project = project,
            });
        }

        public void OnProjectOpenWarning(string warnings) => 
            dataGridEditorForm.OnProjectOpenWarning(warnings);

        public void OnProjectOpenFail(string fatalError) => 
            dataGridEditorForm.OnProjectOpenFail(fatalError);

        public string AskToSelectNewRomFilename(string error) => 
            dataGridEditorForm.AskToSelectNewRomFilename("Error", $"{error} Link a new ROM now?");

        public Project OpenProject(string filename, bool showPopupAlertOnLoaded)
        {
            return new ProjectOpenerGuiController { Handler = this }
                .OpenProject(filename);
        }

        private void Project_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            // TODO: use this to listen to interesting change events in Project/Data
            // so we can react appropriately.
        }

        public void SaveProject(string filename)
        {
            DoLongRunningTask(delegate { new ProjectFileManager().Save(Project, filename); },
                $"Saving {Path.GetFileName(filename)}...");
        }

        public void ImportBizHawkCdl(string filename)
        {
            BizHawkCdlImporter.Import(filename, Project.Data.GetSnesApi());

            ProjectChanged?.Invoke(this, new IProjectController.ProjectChangedEventArgs()
            {
                ChangeType = IProjectController.ProjectChangedEventArgs.ProjectChangedType.Imported,
                Filename = filename,
                Project = Project,
            });
        }
        
        private IImportRomDialogController SetupImportController(IProjectView projectView)
        {
            // let the user select settings on the GUI
            // var importController = new ImportRomDialogController {View = projectView.GetImportView()};
            var importController = controllerFactory.GetImportRomDialogController();
            importController.View.Controller = importController;
            return importController;
        }
        
        public bool ImportRomAndCreateNewProject(string romFilename)
        {
            var importController = SetupImportController(dataGridEditorForm);
            var importSettings = importController.PromptUserForImportOptions(romFilename);
            
            if (importSettings != null)
            {
                CloseProject();

                // actually do the import
                ImportRomAndCreateNewProject(importSettings);
                return true;
            }

            return false;
        }

        private void ImportRomAndCreateNewProject(ImportRomSettings importSettings)
        {
            throw new NotImplementedException("use new loader from Diz2");
            
            // older way:
            // var project = ImportUtils.ImportRomAndCreateNewProject(importSettings);
            // OnProjectOpenSuccess(project.Session?.ProjectFileName, project);
        }

        public void WriteAssemblyOutput()
        {
            WriteAssemblyOutput(Project.LogWriterSettings);
        }

        private void WriteAssemblyOutput(LogWriterSettings settings, bool showProgressBarUpdates = false)
        {
            var lc = new LogCreator
            {
                Settings = settings,
                Data = new LogCreatorByteSource(Project.Data),
            };

            LogCreatorOutput.OutputResult result = null;
            DoLongRunningTask(() => result = lc.CreateLog(), "Exporting assembly source code...");

            ProjectView.OnExportFinished(result);
        }

        public void UpdateExportSettings(LogWriterSettings selectedSettings) =>
            Project.LogWriterSettings = selectedSettings;

        public void MarkProjectAsUnsaved()
        {
            // eventually set this via INotifyPropertyChanged or similar,
            // instead of having to do it manually
            if (Project?.Session != null)
                Project.Session.UnsavedChanges = true;
        }

        public long ImportBsnesUsageMap(string fileName)
        {
            if (!RomDataPresent())
                return 0L;
            
            var linesModified = BsnesUsageMapImporter.ImportUsageMap(File.ReadAllBytes(fileName), Project.Data.GetSnesApi());

            if (linesModified > 0)
                MarkProjectAsUnsaved();

            return linesModified;
        }


        public long ImportBsnesTraceLogs(string[] fileNames)
        {
            var importer = new BsnesTraceLogImporter(Project.Data.GetSnesApi());

            // TODO: differentiate between binary-formatted and text-formatted files
            // probably look for a newline within 80 characters
            // call importer.ImportTraceLogLineBinary()

            var largeFilesReader = controllerFactory.GetLargeFileReaderProgressController();

            // caution: trace logs can be gigantic, even a few seconds can be > 1GB
            // inside here, performance becomes critical.
            largeFilesReader.Filenames = new List<string>(fileNames);
            largeFilesReader.LineReadCallback = line => importer.ImportTraceLogLine(line);
            largeFilesReader.Run();

            if (importer.CurrentStats.NumRomBytesModified > 0)
                MarkProjectAsUnsaved();

            return importer.CurrentStats.NumRomBytesModified;
        }

        public long ImportBsnesTraceLogsBinary(IEnumerable<string> filenames)
        {
            if (!RomDataPresent())
                return 0L;
            
            var importer = new BsnesTraceLogImporter(Project.Data.GetSnesApi());

            foreach (var file in filenames)
            {
                using Stream source = File.OpenRead(file);
                const int bytesPerPacket = 22;
                var buffer = new byte[bytesPerPacket];
                int bytesRead;
                while ((bytesRead = source.Read(buffer, 0, bytesPerPacket)) > 0)
                {
                    Debug.Assert(bytesRead == 22);
                    importer.ImportTraceLogLineBinary(buffer);
                }
            }

            return importer.CurrentStats.NumRomBytesModified;
        }

        public void CloseProject()
        {
            if (Project == null)
                return;

            ProjectChanged?.Invoke(this, new IProjectController.ProjectChangedEventArgs()
            {
                ChangeType = IProjectController.ProjectChangedEventArgs.ProjectChangedType.Closing
            });

            Project = null;
        }

        public int MarkMany(MarkCommand.MarkManyProperty markProperty, int markStart, object markValue, int markCount)
        {
            if (!RomDataPresent())
                return -1;
            
            var snesApi = Project?.Data?.GetSnesApi();
            if (snesApi == null)
                return -1;
            
            var destination = markProperty switch
            {
                MarkCommand.MarkManyProperty.Flag => snesApi.MarkTypeFlag(markStart, (FlagType) markValue, markCount),
                MarkCommand.MarkManyProperty.DataBank => snesApi.MarkDataBank(markStart, (int) markValue, markCount),
                MarkCommand.MarkManyProperty.DirectPage => snesApi.MarkDirectPage(markStart, (int) markValue, markCount),
                MarkCommand.MarkManyProperty.MFlag => snesApi.MarkMFlag(markStart, (bool) markValue, markCount),
                MarkCommand.MarkManyProperty.XFlag => snesApi.MarkXFlag(markStart, (bool) markValue, markCount),
                MarkCommand.MarkManyProperty.CpuArch => snesApi.MarkArchitecture(markStart, (Architecture) markValue, markCount),
                _ => -1
            };

            MarkProjectAsUnsaved();

            return destination;
        }

        private bool RomDataPresent() => Project?.Data?.GetRomSize() > 0;

        public void Step(int offset)
        {
            if (!RomDataPresent()) 
                return;
            
            MarkProjectAsUnsaved();
            SelectedSnesOffset = Step(offset, false);
        }

        public void StepIn(int offset)
        {
            if (!RomDataPresent()) 
                return;
            
            MarkProjectAsUnsaved();
            SelectedSnesOffset = Step(offset, true);
        }

        private int Step(int offset, bool branch)
        {
            return Project?.Data?.GetSnesApi()?.Step(offset, branch, false, offset - 1) ?? 0;
        }

        public void AutoStepSafe(int offset)
        {
            if (!RomDataPresent()) 
                return;
            
            MarkProjectAsUnsaved();
            
            var destinationOffset = Project?.Data?.GetSnesApi()?.AutoStepSafe(offset) ?? 0;

            if (MoveWithStep) 
                SelectedSnesOffset = destinationOffset;
        }

        public void AutoStepHarsh(int offset)
        {
            if (!RomDataPresent()) 
                return;
            
            if (!dataGridEditorForm.PromptHarshAutoStep(offset, out var newOffset, out var count))
                return;

            MarkProjectAsUnsaved();
            
            var destinationOffset = Project.Data.GetSnesApi().AutoStepHarsh(newOffset, count);

            if (MoveWithStep) 
                SelectedSnesOffset = destinationOffset;
            // dataGridEditorForm.SelectOffset(destinationOffset, new ISnesNavigation.HistoryArgs {Description = "AutoStep (Harsh)"});
            
            // UpdateUi_TimerAndPercent();
        }

        public void Mark(int offset)
        {
            if (!RomDataPresent())
                return;
            
            MarkProjectAsUnsaved();
            var newOffset = Project?.Data?.GetSnesApi()?.MarkTypeFlag(
                offset, CurrentMarkFlag, RomUtil.GetByteLengthForFlag(CurrentMarkFlag)) ?? -1;
            
            if (newOffset != -1)
                SelectedSnesOffset = newOffset;
        }
        
        private int FindIntermediateAddress(int offset)
        {
            if (!RomDataPresent() || Project?.Data == null)
                return -1;

            var ia = Project.Data.GetSnesApi()?.GetIntermediateAddressOrPointer(offset) ?? -1;
            if (ia < 0)
                return -1;

            return Project.Data.ConvertSnesToPc(ia);
        }

        private bool FindUnreached(int offset, bool end, bool direction, out int unreached)
        {
            unreached = -1;
            if (!RomDataPresent() || Project?.Data == null)
                return false;
            
            var size = Project.Data.GetRomSize();
            unreached = end ? (direction ? 0 : size - 1) : offset;

            if (direction)
            {
                if (!end)
                    while (unreached < size - 1 && IsUnreached(unreached))
                        unreached++;
                
                while (unreached < size - 1 && IsReached(unreached)) 
                    unreached++;
            }
            else
            {
                if (unreached > 0) 
                    unreached--;
                
                while (unreached > 0 && IsReached(unreached)) 
                    unreached--;
            }

            while (unreached > 0 && IsUnreached(unreached - 1)) 
                unreached--;

            return IsUnreached(unreached);
        }

        private bool IsReached(int offset)
        {
            return Project?.Data?.GetSnesApi().GetFlag(offset) != FlagType.Unreached;
        }

        private bool IsUnreached(int offset)
        {
            return Project?.Data?.GetSnesApi().GetFlag(offset) == FlagType.Unreached;
        }

        public void MarkMany(int offset, MarkCommand.MarkManyProperty whichIndex)
        {
            if (!RomDataPresent()) 
                return;
            
            var markCmd = dataGridEditorForm.PromptMarkMany(offset, whichIndex);
            if (markCmd == null)
                return;

            var destination = MarkMany(markCmd.Property, markCmd.Start, markCmd.Value, markCmd.Count);

            if (MoveWithStep && destination != -1)
                SelectedSnesOffset = destination;
        }

        public void GoToIntermediateAddress(int offset)
        {
            if (!RomDataPresent())
                return;
            
            var snesOffset = FindIntermediateAddress(offset);
            if (snesOffset == -1)
                return;
            
            SelectedSnesOffset = snesOffset;
        }

        public void OnUserChangedSelection(ByteEntry newSelection)
        {
            // when user clicks on a new row in the child data grid editor, this fires
            SelectedSnesOffset = newSelection.ParentIndex;
        }

        private bool IsOffsetInRange(int offset)
        {
            if (!RomDataPresent())
                return false;
            
            return offset >= 0 && offset < Project?.Data?.GetRomSize();
        }

        public void GoTo(int offset)
        {
            if (IsOffsetInRange(offset))
                SelectedSnesOffset = offset;
            else
                dataGridEditorForm.ShowOffsetOutOfRangeMsg();
        }

        public void GoToUnreached(bool end, bool direction)
        {
            if (!FindUnreached(SelectedSnesOffset, end, direction, out var unreached))
                return;

            SelectedSnesOffset = unreached;
        }
    
        public void SetDataBank(int romOffset, int result)
        {
            Data?.GetSnesApi()?.SetDataBank(romOffset, result);
        }
    
        public void SetDirectPage(int romOffset, int result)
        {
            Data?.GetSnesApi()?.SetDirectPage(romOffset, result);
        }
    
        public void SetMFlag(int romOffset, bool value)
        {
            Data?.GetSnesApi()?.SetMFlag(romOffset, value);
        }
    
        public void SetXFlag(int romOffset, bool value)
        {
            Data?.GetSnesApi()?.SetXFlag(romOffset, value);
        }

        public void ToggleMFlag(int offset)
        {
            var snesData = Data?.GetSnesApi();
            snesData?.SetMFlag(offset, snesData.GetMFlag(offset));
        }

        public void ToggleXFlag(int offset)
        {
            var snesData = Data?.GetSnesApi();
            snesData?.SetXFlag(offset, snesData.GetXFlag(offset));
        }

        public void ImportLabelsCsv(ILabelEditorView labelEditor, bool replaceAll)
        {
            var importFilename = labelEditor.PromptForCsvFilename();
            if (string.IsNullOrEmpty(importFilename))
                return;

            var errLine = 0;
            try
            {
                Data.Labels.ImportLabelsFromCsv(importFilename, replaceAll, ref errLine);
                labelEditor.RepopulateFromData();
            }
            catch (Exception ex)
            {
                labelEditor.ShowLineItemError(ex.Message, errLine);
            }
        }
    }
}