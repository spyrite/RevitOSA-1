using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.Forms.TaskDialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RevitOSA.ExeViewTranformUtils
{
    [Transaction(TransactionMode.Manual)]
    public class PerformSheetsCreation : IExternalCommand
    {
        private DialogResult formResult;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            using (HowManySheetsCreateForm form = new HowManySheetsCreateForm(inputData.Doc)) formResult = form.ShowDialog();

            if (formResult == DialogResult.OK)
            {
                if (SheetDesign.SheetCreator.NewSheetNumbers.Count > 0)
                    using (Transaction tx = new Transaction(inputData.Doc))
                    {
                        tx.Start("Создание новых листов");
                        SheetDesign.SheetCreator.CreateAmount(inputData.Doc);
                        tx.Commit();
                    }

                if (SheetDesign.SheetCreator.FailedSheetNumbers.Count > 0)
                {
                    string failedNumbersAsString = string.Join("; ", SheetDesign.SheetCreator.FailedSheetNumbers);
                    message = "Не удалось создать некоторые листы. Следующие номера листов уже существуют в текущем проекте:\n" + failedNumbersAsString;
                    return Result.Failed;
                }
                else return Result.Succeeded;
            }
            else return Result.Cancelled;
        }
    }
}
