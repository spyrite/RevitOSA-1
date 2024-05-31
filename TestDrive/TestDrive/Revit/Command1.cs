using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command1 : IExternalCommand
    {       
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new InputData(commandData);

            string matName = "55_ПВХ Ø50_ГОСТ 19034-82";

            List<string> matNames = (from mat in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Material)).Cast<Material>()
                                     select mat.Name).ToList();

            Material material = (from mat in new FilteredElementCollector(inputData.Doc).OfClass(typeof(Material)).Cast<Material>()
                                 where mat.Name == matName
                                 select mat).FirstOrDefault();

            if (material != null) 
            {
                using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Тестовый процесс"))
                {
                    tx.Start();

                    //material.get_Parameter(new Guid(p_Material_Name)).Set(matName.Split('_').Last().Replace(":", ""));
                    material.get_Parameter(new Guid(p_Material_Name)).Set("Трубка 305 ТВ-40, 50");

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }
}
