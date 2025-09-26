using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.ExeProjectTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class UngroupAll : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;


        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            List<Group> groups = [.. new FilteredElementCollector(_doc).OfClass(typeof(Group)).Cast<Group>()];
            if (groups.Any())
            {
                switch (TaskDialog.Show("RevitOSA: Разгруппирование", $"В активном файле проекта обнаружены экземлпяры групп в количестве: {groups.Count} ед. Все они будут разгруппированы. Желаете продолжить?", 
                    TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No))
                {
                    case TaskDialogResult.Yes:
                        using (Transaction tx = new(_doc, "RevitOSA: Разгруппирование"))
                        {
                            tx.Start();
                            foreach (Group group in groups) group.UngroupMembers();
                            tx.Commit();
                        }
                        break;
                    case TaskDialogResult.No:
                        break;
                }
            }

            else
            {
                TaskDialog.Show("RevitOSA: Разгруппирование", "В активном файле проекта экземлпяры групп не обнаружены. Команда отменена.");
            }

            return Result.Succeeded;
        }
    }
}
