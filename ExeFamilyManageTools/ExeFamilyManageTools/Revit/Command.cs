using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeFamilyManageTools;
using RevitOSA.ExeFamilyManageTools.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ExeFamilyManageTools
{
    
    [Transaction(TransactionMode.Manual)]
    public class Command : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            List<Element> selectedElems = (from id in inputData.SelectedElemIds
                                          select inputData.Doc.GetElement(id)).ToList();

            MainWindowVM vm = new MainWindowVM(selectedElems);
            MainWindow wnd = new MainWindow();
            wnd.DataContext = vm;
            wnd.ShowDialog();

            return Result.Succeeded;
        }
    }
}
