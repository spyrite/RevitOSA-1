using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeViewTranformUtils.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class TurnOnOffViewFiltersTemporary : IExternalCommand
    {
        private UIDocument _uidoc;
        private Document _doc;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            _uidoc = commandData.Application.ActiveUIDocument;
            _doc = _uidoc.Document;

            View view = _uidoc.ActiveView;

            if (!view.CanEnableTemporaryViewPropertiesMode())
            {
                message = "Для данного вида не могут быть включены/выключены свойства временного вида. Команда отменена.";
                return Result.Cancelled;
            }

            using (Transaction tx = new(_doc, "RevitOSA: Применение свойств временного вида"))
            {
                tx.Start();

                if (view.IsTemporaryViewPropertiesModeEnabled())
                    view.EnableTemporaryViewPropertiesMode(ElementId.InvalidElementId);

                else
                {


                    view.EnableTemporaryViewPropertiesMode(view.Id);
                    view.GetFilters().ToList().ForEach(id => view.SetFilterVisibility(id, true));
                }

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }
}
