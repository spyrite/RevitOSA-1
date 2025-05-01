using Microsoft.Xaml.Behaviors.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Autodesk.Revit.DB;
using Prism.Commands;
using Prism.Mvvm;
using Revit.Async;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeViewTranformUtils.Models;

namespace RevitOSA.ExeViewTranformUtils.ViewModels
    
{
    public enum WorkMode
    {
        CopyViewPlans,
        CopyViewSections,
        CopyLegends
    }
     
    public class CopyRVTViewVM : BindableBase
    {
        //Сведения
        public string ProjectName { get => $"Активный документ: {CopyFromLinkToDoc.Doc.Title}"; }
        public string UserName { get => $"Пользователь: {CopyFromLinkToDoc.App.Username}"; }

        private WorkMode _mode;
        public WorkMode Mode
        {
            get => _mode;
            set => SetProperty(ref _mode, value);
        }

        //Связи
        public List<Document> RVTLinks { get => CopyFromLinkToDoc.RVTLinks; }

        private Document _selectedRVTLinkDoc;
        public Document SelectedRVTLinkDoc 
        {
            get => _selectedRVTLinkDoc;
            set
            {
                if (SetProperty(ref _selectedRVTLinkDoc, value))
                    SourceLinkSheets = new FilteredElementCollector(_selectedRVTLinkDoc).OfClass(typeof(ViewSheet))
                                                                    .Cast<ViewSheet>()
                                                                    .Where(view => !view.IsTemplate)
                                                                    .OrderBy(view => view.Name)
                                                                    .Select(view => new RVTSheetModel(view))
                                                                    .ToList();
            }

        }

        public List<RVTViewModel> RVTLinkViewPlans
        {
            get => new FilteredElementCollector(_selectedRVTLinkDoc).OfClass(typeof(ViewPlan))
                                                                    .Cast<ViewPlan>()
                                                                    .Where(view => !view.IsTemplate)
                                                                    .OrderBy(view => view.Name)
                                                                    .Select(view => new RVTViewModel(view))
                                                                    .ToList();
        }

        private List<RVTSheetModel> _sourceLinkSheets;
        public List<RVTSheetModel> SourceLinkSheets
        {
            get => _sourceLinkSheets;
            set => SetProperty(ref _sourceLinkSheets, value);
        }
            
        public List<ViewPlan> SelectedRVTLinkViews;


        //Текущий документ

        private static List<ViewSheet> _selectedRVTSheets = new FilteredElementCollector(CopyFromLinkToDoc.Doc, CopyFromLinkToDoc.SelectedIds).OfClass(typeof(ViewSheet))
                                                                                                            .Cast<ViewSheet>()
                                                                                                            .Where(view => !view.IsTemplate)
                                                                                                            .OrderBy(view => view.Name)
                                                                                                            .ToList();

        private ObservableCollection<RVTSheetModel> _selectedTargetSheets;
        public ObservableCollection<RVTSheetModel> SelectedTargetSheets
        {
            get => _selectedTargetSheets;
            set => SetProperty(ref _selectedTargetSheets, value);
        }

        private RVTSheetModel _selectedTargetSheet;
        public RVTSheetModel SelectedTargetSheet
        {
            get => _selectedTargetSheet;
            set => SetProperty(ref _selectedTargetSheet, value);
        }

        //Конструкторы
        public CopyRVTViewVM() 
        {
            _selectedRVTLinkDoc = RVTLinks.First();
            _sourceLinkSheets = new FilteredElementCollector(_selectedRVTLinkDoc).OfClass(typeof(ViewSheet))
                                                                    .Cast<ViewSheet>()
                                                                    .Where(view => !view.IsTemplate)
                                                                    .OrderBy(view => view.SheetNumber)
                                                                    .Select(view => new RVTSheetModel(view))
                                                                    .ToList();
            _selectedTargetSheets = new ObservableCollection<RVTSheetModel>();
            foreach (ViewSheet viewSheet in _selectedRVTSheets) _selectedTargetSheets.Add(new RVTSheetModel(viewSheet));
        }

        //Команды
        public ICommand CopyViewsCommand { get => new DelegateCommand<object>(CopyViews); }
        private void CopyViews(object selectedItems)
        {
            switch (this.Mode)
            {
                case WorkMode.CopyViewPlans:
                    SelectedRVTLinkViews = ((IList)selectedItems).Cast<RVTViewModel>().Select(vm => vm.RVTViewPlan).ToList();
                    CopyFromLinkToDoc.CopyViewPlans();
                    break;
                case WorkMode.CopyLegends:
                    CopyFromLinkToDoc.CopyViewLegends();
                    break;
            }
            
        }

        public ICommand RemoveViewLegendCommand { get => new DelegateCommand(RemoveViewLegends); }

        private void RemoveViewLegends()
        {
            CopyFromLinkToDoc.RemoveViewLegends();
        }
    }
}
