using Autodesk.Revit.DB;
using Microsoft.Xaml.Behaviors.Core;
using Prism.Commands;
using Prism.Mvvm;
using Revit.Async;
using RevitOSA.CoreSettings.ResourcesFP;
using RevitOSA.ExeTransferTools.Models;
using RevitOSA.ExeTransferTools.Revit;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace RevitOSA.ExeTransferTools.ViewModels
{
    public enum WorkMode
    {
        CopyCIs,
        CopyGroups,
    }

    public class CopyRVTElemsVM : BindableBase
    {
        //Константы
        const string helpURL = "https://docs.google.com/document/u/0/";

        //Сведения
        public string ProjectName { get => CopyCIsFromDocToDoc.Doc.Title; }
        public string UserName { get => CopyCIsFromDocToDoc.App.Username; }

        private WorkMode _mode;
        public WorkMode Mode
        {
            get => _mode;
            set => SetProperty(ref _mode, value);
        }

        //Связи
        public List<Document> RVTLinks { get => CopyCIsFromDocToDoc.RVTLinks; }

        private Document _selectedRVTLinkDoc;
        public Document SelectedRVTLinkDoc
        {
            get => _selectedRVTLinkDoc;
            set
            {
                if (SetProperty(ref _selectedRVTLinkDoc, value))
                    SourceCIFams = GetSourceCIFams();
            } 
        }


        //Таблица
        private ObservableCollection<RVTCIFamModel> _sourceCIFams;
        public ObservableCollection<RVTCIFamModel> SourceCIFams
        {
            get => _sourceCIFams;
            set => SetProperty(ref _sourceCIFams, value);
        }

        private ObservableCollection<RVTCIFamModel> _selectedSourceCIFams;
        public ObservableCollection<RVTCIFamModel> SelectedSourceCIFams
        {
            get => _selectedSourceCIFams;
            set => SetProperty(ref _selectedSourceCIFams, value);
        }

        private RVTCIFamModel _selectedSourceCIFam;
        public RVTCIFamModel SelectedSourceCIFam
        {
            get => _selectedSourceCIFam;
            set => SetProperty(ref _selectedSourceCIFam, value);
        }

        public List<RVTCIFamModel> CIFamsToCopy;

        //Конструктор
        public CopyRVTElemsVM() 
        {
            _selectedRVTLinkDoc = RVTLinks.First();
            _sourceCIFams = GetSourceCIFams();
            CIFamsToCopy = [];
        }

        //Встроенные методы
        private ObservableCollection<RVTCIFamModel> GetSourceCIFams()
        {
            ObservableCollection<RVTCIFamModel> sourceCIFams = [];
            List<Family> fams = new FilteredElementCollector(_selectedRVTLinkDoc).OfClass(typeof(Family))
                                                                                .Cast<Family>()
                                                                                .Where(fam => FamilyNamePrefixes.Structure_CI.Split(' ').Any(prefix => fam.Name.Contains(prefix)))
                                                                                .OrderBy(fam => fam.Name)
                                                                                .ToList();
            foreach (Family fam in fams) sourceCIFams.Add(new RVTCIFamModel(fam));
            return sourceCIFams;
        }


        //Команды
        public ICommand CopyElemsCommand => new DelegateCommand(CopyElems);
        private async void CopyElems()
        {
            foreach (RVTCIFamModel famModel in SourceCIFams)
                

            await RevitTask.RunAsync((uiApp) =>
            {
                try 
                {
                    switch (Mode)
                    {
                        case WorkMode.CopyCIs: CopyCIsFromDocToDoc.CopyCIs(); break;
                        case WorkMode.CopyGroups: break;
                    }
                }
                catch { }
            });
        }
    }
}
