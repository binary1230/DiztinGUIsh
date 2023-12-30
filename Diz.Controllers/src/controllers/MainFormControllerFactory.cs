using System;
using Diz.Controllers.interfaces;
using Diz.Controllers.util;

namespace Diz.Controllers.controllers;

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