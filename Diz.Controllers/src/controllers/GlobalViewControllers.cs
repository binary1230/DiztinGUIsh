using System;
using System.Collections.Generic;
using System.IO;
using Diz.Controllers.interfaces;
using Diz.Core.model;
using Diz.Core.util;
using LightInject;

namespace Diz.Controllers.controllers
{
    public interface IControllersManager : IProjectOpenRequester, IRootControllerProvider
    {
        public event EventHandler AllFormsClosed;
    }

    public interface IRootControllerProvider
    {
        void ShowNewStartForm(IProjectsManager projectsManager);
        void ShowNewProjectEditorForm(Project project);
    }
    
    public class ControllersManager : IControllersManager
    {
        public List<IFormController> Controllers { get; } = new();
        public event EventHandler AllFormsClosed;
        public event EventHandler<ProjectOpenEventArgs> ProjectOpenRequested;

        private void TrackFormController(IFormController controller)
        {
            Controllers.Add(controller);
            controller.Closed += OnControllerClosed;
        }

        private void OnControllerClosed(object sender, EventArgs e)
        {
            Controllers.RemoveAll(c => ReferenceEquals(c, sender));
            if (Controllers.Count == 0)
                AllFormsClosed?.Invoke(this, new EventArgs());
        }
        
        private void RegisterAndShowController(IFormController controller)
        {
            TrackFormController(controller);
            controller.Show();
        }
        
        #region Public GUI methods, for opening new types of forms etc
        
        public void ShowNewProjectEditorForm(Project project)
        { 
            if (project == null)
                throw new InvalidDataException("project must not be null");
            
            void BeforeFormShow(IMainFormController controller) => 
                controller.SetProject(project.Session?.ProjectFileName ?? "", project);
            
            ShowNewProjectEditorForm(BeforeFormShow);
        }

        public void ShowNewStartForm(IProjectsManager projectsManager)
        {
            var startFormController = Service.Container.GetInstance<IStartFormController>();
            startFormController.ProjectManager = projectsManager;
            
            // controller.View.ProjectOpenRequested += (sender, e) => ProjectOpenRequested?.Invoke(sender, e);
            if (ProjectOpenRequested != null)
                startFormController.View.ProjectOpenRequested += ProjectOpenRequested;
            
            RegisterAndShowController(startFormController);
        }

        public void ShowNewProjectEditorForm(Action<IMainFormController> beforeShow = null)
        {
            var controller = Service.Container.GetInstance<IMainFormController>();
            beforeShow?.Invoke(controller);
            RegisterAndShowController(controller);
        }
        
        #endregion
    }
}