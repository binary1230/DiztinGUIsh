using System;
using System.Diagnostics;
using System.IO;
using Diz.Core.model;
using Diz.Core.model.project;
// using Diz.Core.serialization.binary_serializer_old;
using Diz.Core.serialization.xml_serializer;
using Diz.Core.util;
using JetBrains.Annotations;

namespace Diz.Core.serialization
{
    public interface IAddRomDataCommand
    {
        public bool ShouldProjectCartTitleMatchRomBytes { get; set; }
        public ProjectXmlSerializer.Root? Root { get; set; }
        public Func<string, string>? GetNextRomFileToTry { get; set; }
        public IMigrationRunner? MigrationRunner { get; set; }

        public void TryReadAttachedProjectRom();
    }
    
    public class ProjectFileManager : IProjectFileManager
    {
        public Func<string, string> RomPromptFn { get; set; }

        public ProjectOpenResult Open(string filename)
        {
            Trace.WriteLine("Opening Project START");
            
            #if PROFILING
            using var profilerSnapshot = new ProfilerDotTrace.CaptureSnapshot();
            #endif

            var (serializer, xmlRoot, warning) = Deserialize(filename);
            // VerifyIntegrityDeserialized(xmlRoot); // enable for extra checking
            PostSerialize(filename, xmlRoot, serializer);

            Trace.WriteLine("Opening Project END");
            return new ProjectOpenResult
            {
                Root = xmlRoot,
                OpenResult =
                {
                    Warning = warning
                }
            };
        }

        private void PostSerialize(string filename, ProjectXmlSerializer.Root xmlRoot, ProjectSerializer serializer)
        {
            if (xmlRoot?.Project?.Data?.SnesAddressSpace != null || xmlRoot?.Project?.Session == null)
                throw new InvalidDataException(
                    "Internal error with deserialized data, either Project, Data, Session, or SnesAddressSpace failed to load correctly.");

            xmlRoot.Project.Session = new ProjectSession(xmlRoot.Project, filename)
            {
                ProjectFileName = filename
            };

            // at this stage, 'Data' is populated with everything EXCEPT the actual ROM bytes.
            // It would be easy to store the ROM bytes in the save file, but, for copyright reasons,
            // we leave it out.
            //
            // So now, with all our metadata loaded successfully, we now open the .smc file on disk
            // and marry the original rom's bytes with all of our metadata loaded from the project file.

            var romAddCmd = new AddRomDataCommand(xmlRoot)
            {
                GetNextRomFileToTry = RomPromptFn,
                MigrationRunner = serializer.MigrationRunner,
            };

            romAddCmd.TryReadAttachedProjectRom();
        }

        // private static void VerifyIntegrityDeserialized(ProjectXmlSerializer.Root xmlRoot)
        // {
        //     // var data = xmlRoot.Project.Data;
        //     // Debug.Assert(data.Labels != null && data.Comments != null);
        //     // Debug.Assert(data.RomBytes != null && data.RomBytes.Count > 0);
        // }

        private (ProjectSerializer serializer, ProjectXmlSerializer.Root xmlRoot, string warning) Deserialize(string filename)
        {
            var projectFileBytes = ReadProjectFileBytes(filename);
            var serializer = GetSerializerForFormat(projectFileBytes);
            var (xmlRoot, warning) = DeserializeWith(serializer, projectFileBytes);
            return (serializer, xmlRoot, warning);
        }

        private byte[] ReadProjectFileBytes(string filename)
        {
            var projectFileBytes = ReadAllBytes(filename);

            if (IsLikelyCompressed(filename))
                projectFileBytes = Util.TryUnzip(projectFileBytes);
            
            return projectFileBytes;
        }

        private ProjectSerializer GetSerializerForFormat(byte[] data)
        {
            #if false
            // obsolete binary loader, disabled for now. works just needs updating.
            // this is for only loading way old file formats. newer stuff should never save to this. 
            if (BinarySerializer.IsBinaryFileFormat(data))
                return new BinarySerializer();
            #endif

            return CreateProjectXmlSerializer();
        }

        protected virtual ProjectXmlSerializer CreateProjectXmlSerializer()
        {
            return new ProjectXmlSerializer();
        }

        private static bool IsLikelyCompressed(string filename) => 
            !Path.GetExtension(filename).Equals(".dizraw", StringComparison.InvariantCultureIgnoreCase);

        [CanBeNull]
        public string Save(Project project, string filename)
        {
            // Everything saves in XML format from here on out.
            // Binary format is deprecated.
            ProjectSerializer defaultSerializer = new ProjectXmlSerializer();
            try
            {
                // Everything saves in XML format from here on out.
                // Binary format is deprecated.
                Save(project, filename, defaultSerializer);
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
            
            return null;
        }

        private void Save(Project project, string filename, ProjectSerializer serializer)
        {
            var data = DoSave(project, filename, serializer);

            WriteBytes(filename, data);
            
            if (project.Session != null)
            {
                project.Session.UnsavedChanges = false;
                project.Session.ProjectFileName = filename;
            }
        }

        private byte[] DoSave(Project project, string filename, ProjectSerializer serializer)
        {
            var data = SerializeWith(project, serializer);

            if (IsLikelyCompressed(filename))
                data = Util.TryZip(data);

            return data;
        }

        #region Hooks
        protected virtual (ProjectXmlSerializer.Root xmlRoot, string warning) DeserializeWith(
            ProjectSerializer serializer, byte[] rawBytes
            ) => serializer.Load(rawBytes);

        protected virtual byte[] SerializeWith(Project project, ProjectSerializer serializer) => 
            serializer.Save(project);

        protected virtual byte[] ReadAllBytes(string filename) => 
            File.ReadAllBytes(filename);

        protected virtual void WriteBytes(string filename, byte[] data) => 
            File.WriteAllBytes(filename, data);

        #endregion
    }
    
    
    public interface IProjectFileManager
    {
        /// <summary>
        /// A function that the project file manager calls if it needs to ask the user
        /// to locate a ROM that matches a project file. If null, the check is skipped.
        /// </summary>
        Func<string, string>? RomPromptFn { get; set; }
    
        /// <summary>
        /// Open a file from disk
        /// </summary>
        /// <param name="filename"></param>
        /// <returns>Info about how it went, plus the data</returns>
        ProjectOpenResult Open(string filename);
    
        /// <summary>
        /// Save a project to disk
        /// </summary>
        /// <param name="project"></param>
        /// <param name="filename"></param>
        /// <returns>error msg. null if succeeded, otherwise a string with the error messages of why it can't open.</returns>
        string? Save(Project project, string filename);
    }
}
