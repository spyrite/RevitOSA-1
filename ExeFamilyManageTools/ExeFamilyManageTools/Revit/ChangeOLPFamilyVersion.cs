using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Async;
using RevitOSA.CoreMain.Caching;
using RevitOSA.ExeFamilyManageTools.ViewModels;
using RevitOSA.ExeFamilyManageTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class ChangeOLPFamilyVersion : IExternalCommand
    {
        public static UIApplication UIApp;
        public static UIDocument UIDoc;
        public static Autodesk.Revit.ApplicationServices.Application App;
        public static Document Doc;

        private static FamilyManager _fm;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            //Инициализация
            UIApp = commandData.Application;
            UIDoc = commandData.Application.ActiveUIDocument;
            App = commandData.Application.Application;
            Doc = commandData.Application.ActiveUIDocument.Document;

            if (!Doc.IsFamilyDocument)
            {
                new MessageView("Повышение/понижение версии семейства", "Активный документ не является семейством. Выполнение команды невозможно.", 170, 350, ButtonsVisibility.Ok).ShowDialog();
                return Result.Cancelled;
            }

            RevitTask.Initialize(UIApp);
            _fm = Doc.FamilyManager;

            try
            {
                new ChangeOLPFamilyVersionView(new ChangeOLPFamilyVersionVM(App, Doc)).Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Ошибка запуска", ex.StackTrace);
                return Result.Failed;
            }
        }

        public static Result ChangeFamilyVersion(string mode, out double currentVersion)
        {
            FamilyParameter famVarsionPar = _fm.get_Parameter(Guid.Parse(OLP_FamVersion));
            currentVersion = double.Parse(famVarsionPar?.Formula);
            switch (mode)
            {
                case "Up":
                    currentVersion ++;
                    break;
                case "Down":
                    currentVersion --;
                    break;
            }

            using (Transaction tx = new(Doc, "RevitOSA: Изменить версию семейства"))
            {
                tx.Start();

                _fm.SetFormula(famVarsionPar, currentVersion.ToString());

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }
}
