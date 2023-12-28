using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Forms;
using Diz.Controllers.interfaces;
using Diz.Core.model;
using DiztinGUIsh.util;
using DynamicData;
using IX.Observable;

namespace DiztinGUIsh.window
{
    public partial class StartForm : Form, IStartFormViewer
    {
        public StartForm()
        {
            InitializeComponent();
        }

        public string PromptForOpenFile()
        {
            var openProjectFile = new OpenFileDialog
            {
                Filter = "DiztinGUIsh Project Files|*.diz;*.dizraw|All Files|*.*",
            };
            return openProjectFile.ShowDialog() != DialogResult.OK ? "" : openProjectFile.FileName;
        }

        public event EventHandler<ProjectOpenEventArgs> ProjectOpenRequested;
        public void BindLoadedProjectsToList(SourceCache<Project, string> loadedProjects)
        {
            // we might be able to extract/simplifuy this.
            var loadedProjectsList = new BindingList<Project>();
            var subscription = loadedProjects.Connect()
                // .ObserveOn(new SynchronizationContextScheduler(SynchronizationContext.Current)) 
                .Subscribe(changes =>
                {
                    foreach(var change in changes)
                    {
                        if(change.Reason is ChangeReason.Add or ChangeReason.Update)
                        {
                            loadedProjectsList.Add(change.Current);
                        }
                    }
                });

            var bindingSource = new BindingSource { DataSource = loadedProjectsList };
            comboBox1.DataSource = bindingSource;
            comboBox1.DisplayMember = "Session.ProjectFileName"; // Project.Session.ProjectFileName
            comboBox1.ValueMember = "Session.ProjectFileName";
        }

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var filename = PromptForOpenFile();
            if (string.IsNullOrEmpty(filename))
                return;

            ProjectOpenRequested?.Invoke(this, new ProjectOpenEventArgs {
                Filename = filename,
            });
        }

        private void newViewToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ProjectOpenRequested?.Invoke(this, new ProjectOpenEventArgs {
                OpenLast = true
            });
        }

        private void button1_Click(object sender, EventArgs e)
        {
            
        }

        private void btnCloseSelectedProject_Click(object sender, EventArgs e)
        {

        }

        private void StartForm_Load(object sender, EventArgs e)
        {
        }
    }
}