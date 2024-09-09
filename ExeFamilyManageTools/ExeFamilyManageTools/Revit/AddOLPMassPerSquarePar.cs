using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreSettings.ResourcesOLP;
using RevitOSA.ExeFamilyManageTools;
using RevitOSA.ExeFamilyManageTools.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using UIFramework;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;

namespace RevitOSA.ExeFamilyManageTools
{
    
    [Transaction(TransactionMode.Manual)]
    public class AddOLPMassPerSquarePar : IExternalCommand
    {
        
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {

#if R2023 || R2024 || R2025
            message = "Данной версией REVIT команда не поддерживается";
            return Result.Failed;
#else
            InputData inputData = new(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                DefinitionFile spf = inputData.Doc.Application.OpenSharedParameterFile();
                List<ExternalDefinition> defs = [];
                foreach (DefinitionGroup gr in spf.Groups) defs.AddRange(gr.Definitions.Cast<ExternalDefinition>());

                List<string> massNames = [nameof(OLP_MassPerSquare), nameof(ADSK_MassPerLength), nameof(p_Mass)];
                List<string> guidStrs = [OLP_MassPerSquare, ADSK_MassPerLength, p_Mass];
                List<ExternalDefinition> massDefs = (from guidStr in guidStrs 
                                                     select defs.Find(def => def.GUID.ToString() == guidStr)).ToList();

                FamilyManager fm = inputData.Doc.FamilyManager;

                using (Transaction tx = new(inputData.Doc, "Корректировка параметров массы"))
                {
                    tx.Start();

                    if (fm.get_Parameter("Материал_Плотность") == null)
                    {
                        FamilyParameter par = fm.AddParameter("Материал_Плотность", BuiltInParameterGroup.PG_MATERIALS, ParameterType.MassDensity, false);
                        fm.SetFormula(par, "7850");
                    }

                    for (int i = 0; i<massDefs.Count; i++)
                    {
                        ExternalDefinition def = massDefs[i];
                        if (def != null)
                        {
                            FamilyParameter massPar = fm.get_Parameter(def);
                            if (massPar != null)
                            {
                                /*fm.ReplaceParameter(massPar, "temp", BuiltInParameterGroup.PG_DATA, massPar.IsInstance);
                                FamilyParameter tempPar = fm.get_Parameter("temp");
                                inputData.Doc.Regenerate();
                                fm.ReplaceParameter(tempPar, massDefs[i], BuiltInParameterGroup.PG_DATA, massPar.IsInstance);*/
                            }

                            else
                                fm.AddParameter(def, BuiltInParameterGroup.PG_DATA, true);
                        }
                        else if (message != null) message = $"Следующие параметры не найдены в текущем файле общих параметров:\n\n{massNames[i]}\n";
                        else message += $"{massNames[i]}\n";
                    }

                    tx.Commit();

                    if (string.IsNullOrEmpty(message)) return Result.Succeeded;
                    else return Result.Failed;
                }
            }

            else
            {
                message = "Активный документ не является семейством";
                return Result.Failed;
            }
#endif
        }
    }
}
