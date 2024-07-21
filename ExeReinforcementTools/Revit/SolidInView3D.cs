using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;

namespace RevitOSA.ExeReinforcementTools
{
    [Transaction(TransactionMode.Manual)]
    public class SolidInView3D : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
#if R2024 || R2025

#else
            InputData inputData = new InputData(commandData);

            if (inputData.View is View3D)
            {
                using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Отображение 3D арматуры как тела"))
                {
                    tx.Start();

                    foreach (Rebar rebar in new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(Rebar)))
                    {
                        rebar.SetSolidInView(inputData.View as View3D, true);
                    }

                    tx.Commit();
                } 
            }
#endif

            return Result.Succeeded;
        }
    }
}
