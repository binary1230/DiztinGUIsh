using System;
using Diz.Controllers.interfaces;
using Diz.Core.commands;
using Diz.Core.model;
using Diz.LogWriter;

namespace Diz.Controllers.controllers
{
    public interface IMainGridWindowView : IProjectView, IFormViewer
    {
    
    }
    
    public interface ILongRunningTaskHandler
    {
        public delegate void LongRunningTaskHandler(Action task, string description, IProgressView progressView);
        LongRunningTaskHandler TaskHandler { get; }
    }

    public interface IProjectView : ILongRunningTaskHandler, ISnesNavigation
    {
        Project Project { get; set; }
        void OnProjectOpenFail(string errorMsg);
        // void OnProjectSaved(); // TODO: Diz3 implement
        void OnExportFinished(LogCreatorOutput.OutputResult result);
        
        string AskToSelectNewRomFilename(string promptSubject, string promptText);
        void OnProjectOpenWarning(string warningMsg);
        MarkCommand PromptMarkMany(int offset, MarkCommand.MarkManyProperty whichIndex);
        void ShowOffsetOutOfRangeMsg();
    }

    public interface ISnesNavigation
    {
        public class HistoryArgs
        {
            public string Description { get; set; }
            public string Position { get; set; }
        }
        
        /// <summary>
        /// Select a PC offset
        /// </summary>
        /// <param name="pcOffset">PC [not SNES] offset</param>
        /// <param name="historyArgs">if non-null, record this event in the project history</param>
        void SelectOffset(int pcOffset, HistoryArgs historyArgs = null);
    }
}
