using Autodesk.Revit.DB;
using RevitOSA.CoreMain.Caching;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.ViewModels
{
    public class MainWindowVM : BindableBase
    {
        public List<ViewSheetCache> Sheets { get; private set; }

        public MainWindowVM(List<Element> selectedElems) 
        {
            foreach (Element elem in selectedElems)
            {
                switch (elem.GetType().Name)
                {
                    case "ViewSheet":
                        if (Sheets == null) Sheets = new List<ViewSheetCache>();
                        Sheets.Add(new ViewSheetCache(elem as ViewSheet));
                        break;
                    default:
                        break;
                }
            }
        }
    }
}
