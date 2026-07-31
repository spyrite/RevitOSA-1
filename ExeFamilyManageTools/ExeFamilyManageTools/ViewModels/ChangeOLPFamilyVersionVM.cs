using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using Prism.Commands;
using Prism.Mvvm;
using Revit.Async;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using RevitOSA.ExeFamilyManageTools.Revit;

using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using Application = Autodesk.Revit.ApplicationServices.Application;

namespace RevitOSA.ExeFamilyManageTools.ViewModels
{
    public enum Mode
    {
        Up,
        Down
    }

    public class ChangeOLPFamilyVersionVM : BindableBase
    {
        private Application _app;
        private Document _doc;

        public ChangeOLPFamilyVersionVM(Application app, Document doc)
        {
            _app = app;
            _doc = doc;

            _familyVersion = double.Parse(_doc.FamilyManager.get_Parameter(Guid.Parse(OLP_FamVersion)).Formula);
        }


        public string ProjectName { get => _doc.Title; }
        public string UserName { get => _app.Username; }

        private double _familyVersion;
        public double FamilyVersion { get => _familyVersion; set => SetProperty(ref _familyVersion, value); }

        private DelegateCommand<string> changeFamilyVersionCommand;
        public ICommand ChangeFamilyVersionCommand => changeFamilyVersionCommand ??=
            new DelegateCommand<string>(mode => _ = ExecuteChangeFamilyVersionAsync(mode));

        private async Task ExecuteChangeFamilyVersionAsync(string mode)
        {
            try
            {
                // RevitTask.RunAsync гарантирует выполнение в главном потоке Revit
                await RevitTask.RunAsync(uiapp =>
                {
                    ChangeOLPFamilyVersion.ChangeFamilyVersion(mode, out _familyVersion);
                });

                // После await мы автоматически в контексте UI WPF
                OnPropertyChanged(new System.ComponentModel.PropertyChangedEventArgs(nameof(FamilyVersion)));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
