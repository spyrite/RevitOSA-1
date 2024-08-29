using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeFamilyManageTools.ViewModels;
using RevitOSA.ExeFamilyManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class BatchFamilyHandling : IExternalCommand
    {
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        internal static BatchFamilyHandlingVM ViewModel;
        internal static BatchFamilyHandlingWindow View;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            App = commandData.Application.Application;
            Doc = commandData.Application.ActiveUIDocument.Document;

            View = new BatchFamilyHandlingWindow();
            ViewModel = View.DataContext as BatchFamilyHandlingVM;
            try
            {
                View.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Ошибка запуска", ex.StackTrace);
                return Result.Failed;
            }
        }
    }
}
