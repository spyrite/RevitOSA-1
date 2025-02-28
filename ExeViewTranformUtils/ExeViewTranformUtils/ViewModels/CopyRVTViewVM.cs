using System;
using System.Collections;
using System.Collections.Generic;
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
    public class CopyRVTViewVM : BindableBase
    {
        //Сведения
        public string ProjectName { get => $"Активный документ: {CopyFromLinkToDoc.Doc.Title}"; }
        public string UserName { get => $"Пользователь: {CopyFromLinkToDoc.App.Username}"; }

        public List<Document> RVTLinks { get => CopyFromLinkToDoc.RVTLinks; }


        private Document _selectedRVTLinkDoc;
        public Document SelectedRVTLinkDoc 
        {
            get => _selectedRVTLinkDoc;
            set => SetProperty(ref _selectedRVTLinkDoc, value);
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

        public List<ViewPlan> SelectedRVTViews;

        public CopyRVTViewVM() 
        {
            _selectedRVTLinkDoc = RVTLinks.First();
        }

        public ICommand CopyViewsCommand { get => new DelegateCommand<object>(CopyViews); }
        private void CopyViews(object selectedItems)
        {
            SelectedRVTViews = ((IList)selectedItems).Cast<RVTViewModel>().Select(vm => vm.RVTView).ToList();
            CopyFromLinkToDoc.CopyViewPlans();
        }
    }
}
