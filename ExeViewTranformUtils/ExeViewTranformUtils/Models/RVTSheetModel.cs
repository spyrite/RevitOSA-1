using Autodesk.Revit.DB;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeViewTranformUtils.Models
{
    public class RVTSheetModel : BindableBase
    {
        public ViewSheet RVTSheet;

        private Document _doc;
        private string _name;
        public string Name { get => _name; }

        private string _pathName;
        public string PathName
        {
            get => _pathName;
            set => SetProperty(ref _pathName, value);
        }
        private RVTSheetModel _sourceSheet;
        public RVTSheetModel SourceSheet
        {
            get => _sourceSheet;
            set
            {
                if (SetProperty(ref _sourceSheet, value))
                    PathName = _sourceSheet.RVTSheet.Document.PathName;
            }   
        }

        public RVTSheetModel(ViewSheet rvtSheet) 
        {
            RVTSheet = rvtSheet;
            _doc = rvtSheet.Document;
            _name = rvtSheet.Title;
        }

        public List<RVTViewModel> GetLegendModels()
        {
            List<RVTViewModel> legendDatas = [];
            List<Viewport> legendViewports = (from vp in new FilteredElementCollector(_doc, RVTSheet.Id).OfClass(typeof(Viewport)).Cast<Viewport>()
                                              where (_doc.GetElement(vp.ViewId) as View).ViewType == Autodesk.Revit.DB.ViewType.Legend
                                              select vp).ToList();
            foreach (Viewport vp in legendViewports) legendDatas.Add(new RVTViewModel(vp));

            return legendDatas;
        }
    }
}
