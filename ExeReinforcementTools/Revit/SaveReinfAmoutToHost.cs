using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class SaveReinfAmoutToHost : IExternalCommand
    {
        private List<Element> _selectedHosts;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (!inputData.SelectedElemIds.Any())
            {
                try
                {
                    _selectedHosts = [.. inputData.UISel.PickObjects(ObjectType.Element, new Host2SelectionFilter(), "Выберете арматурные \"хосты\"")
                        .Select(r => inputData.Doc.GetElement(r))];
                }
                catch { return Result.Cancelled; }
            }

            _selectedHosts = [.. inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id)).Where(elem => RebarHostData.IsValidHost(elem))];
            if (!_selectedHosts.Any())
            {
                message = "Не выбрано ни одного арматурного хоста. Команда отменена.";
                return Result.Cancelled;
            }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Вычисление объема армирования"))
            {
                tx.Start();

                foreach (Element elem in _selectedHosts)
                {
                    double reinfVolume = 0;
                    RebarHostData data = RebarHostData.GetRebarHostData(elem);
                    data.GetRebarsInHost().ToList().ForEach(r => reinfVolume += r.Volume);
                    data.GetRebarContainersInHost().ToList()
                        .ForEach(rc => Enumerable.Range(0, rc.ItemsCount).ToList()
                        .ForEach(i => reinfVolume += rc.GetItem(i).Volume));
                    data.GetAreaReinforcementsInHost().ToList()
                        .ForEach(ar => ar.GetRebarInSystemIds().ToList()
                        .ForEach(id => reinfVolume += (inputData.Doc.GetElement(id) as RebarInSystem).Volume));
                    data.GetPathReinforcementsInHost().ToList()
                        .ForEach(pr => pr.GetRebarInSystemIds().ToList()
                        .ForEach(id => reinfVolume += (inputData.Doc.GetElement(id) as RebarInSystem).Volume));

                    elem.LookupParameter("1Пп_Арм_Объем")?.Set(reinfVolume);
                }

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }

    public class Host2SelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem) => RebarHostData.IsValidHost(elem);
        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}
