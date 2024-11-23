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

            Dictionary<string, string> matNames = new Dictionary<string, string>()
            {
                { "30_Гидроизоляция_Праймер ТЕХНОНИКОЛЬ №01", "Праймер битумный ТЕХНОНИКОЛЬ №01" },
                { "30_Гидроизоляция_Мембрана ПЛАНТЕР Д", "Геосинтетическая мембрана ПЛАНТЕР Д" },
                { "30_Гидроизоляция_Мастика ТЕХНОНИКОЛЬ №21", "Мастика кровельная и гидроизоляционная ТЕХНОНИКОЛЬ №21" },
                { "30_Гидроизоляция_Лента PLANTERBAND DUO", "Лента самоклеящаяся PLANTERBAND DUO" },
                { "90_Прочее_ПВХ D50", "ПВХ ⌀50"}
            };

            List<Material> materials = new FilteredElementCollector(inputData.Doc).OfClass(typeof(Material)).Cast<Material>().ToList().FindAll(m => matNames.Keys.Contains(m.Name));
            
            if (materials.Any()) 
            {
                using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Тестовый процесс"))
                {
                    tx.Start();

                    foreach (Material mat in materials) mat.get_Parameter(new Guid(p_Material_Name)).Set(matNames[mat.Name]);
                    //material.get_Parameter(new Guid(p_Material_Name)).Set(matName.Split('_').Last().Replace(":", ""));

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }
}
