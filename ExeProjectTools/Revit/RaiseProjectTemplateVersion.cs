using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.ExeProjectTools.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.ExeProjectTools
{
    [Transaction(TransactionMode.Manual)]
    public class RaiseProjectTemplateVersion : IExternalCommand
    {
        UIDocument _uidoc;
        Document _doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            if (_doc.IsFamilyDocument)
            {
                message = "Данная команда не работает с семействами. Команда отменена.";
                return Result.Cancelled;
            }

            ProjectInfo projInfo = new FilteredElementCollector(_doc).OfClass(typeof(ProjectInfo)).FirstElement() as ProjectInfo;
            Parameter versionPar = projInfo.get_Parameter(Guid.Parse("0802d3ef-80af-42e7-a4eb-424951cf99c6"));

            if (versionPar == null)
            {
                message = "Не найден параметр, отвечающий за версию шаблона, в текущем проекте. Команда отменена.";
                return Result.Cancelled;
            }

            string newVersionValue = new RaiseProjectTemplateVersionView().ShowInputView();

            if (string.IsNullOrEmpty(newVersionValue))
            {
                message = "Некорректный ввод версии шаблона. Комнда отменена.";
                return Result.Cancelled;
            }

            using (Transaction tx = new(_doc, "RevitOSA: Повышение версии шаблона"))
            {
                tx.Start();

                try { versionPar.Set(newVersionValue); MessageBox.Show($"Версия шаблона повышена до {newVersionValue}"); tx.Commit(); }
                catch (Exception ex) { message = $"Не удалось повысить версию шаблона.\n\n {ex.Message}"; tx.RollBack(); }    
            }

            return Result.Succeeded;
        }
    }
}
