using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class ActivateFamily : IExternalCommand
    {
        private List<ElementId> _activatedFams;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (inputData.SelectedElemIds.Any())
            {
                _activatedFams = [];
                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    Element elem = inputData.Doc.GetElement(id);
                    if (elem is FamilyInstance)
                    {
                        Family fam = (inputData.Doc.GetElement(elem.GetTypeId()) as FamilySymbol).Family;
                        if (!_activatedFams.Contains(fam.Id))
                        {
                            foreach (ElementId symId in fam.GetFamilySymbolIds())
                            {
                                FamilySymbol sym = inputData.Doc.GetElement(symId) as FamilySymbol;
                                if (!sym.IsActive) sym.Activate();
                            }
                            _activatedFams.Add(fam.Id);
                        }
                    }
                }
            }

            return Result.Succeeded;
        }
    }
}
