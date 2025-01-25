using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools
{
    [Transaction(TransactionMode.Manual)]
    public class RebarContainerToAssembly : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.SelectedElemIds.Count == 0) try { SetElemIds.RebarContainerByUser(inputData); } catch { return Result.Cancelled; }
            AssemblyTools.UpdateExistAssemblyTypeList(inputData.Doc);
            List<AssemblyInstance> ais = new List<AssemblyInstance>();

            using (Transaction tx = new Transaction(inputData.Doc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Перевод арматурных контейнеров");

                foreach (ElementId id in inputData.SelectedElemIds)
                {
                    ElementId newId = RebarContainerAssistant.RebarContainerToAssembly(inputData.Doc, id, true, true, out string failureMessage);
                    if (!string.IsNullOrEmpty(failureMessage))
                    {
                        if (string.IsNullOrEmpty(message)) message = "Не удалось создать сборки для следующих элементов:\n\n";
                        message += "Элемент " + id.ToString() + ": " + failureMessage + "\n";
                        elements.Insert(inputData.Doc.GetElement(id));
                    }
                    else ais.Add(inputData.Doc.GetElement(newId) as AssemblyInstance);
                }

                tx.Commit();

                tx.Start("RevitOSA: Переименование новых сборок");

                foreach (AssemblyInstance ai in ais)
                {
                    Element host = inputData.Doc.GetElement(ai.GetMemberIds().First());
                    if (host is DirectShape)
                    {
                        RebarHostCache rHC = new RebarHostCache(host);
                        AssemblyType at = inputData.Doc.GetElement(ai.GetTypeId()) as AssemblyType;
                        AssemblyTools.SetATName(at, rHC);
                        AssemblyTools.SetATParameters(at, rHC);
                    }
                }

                tx.Commit();
            }

            if (!string.IsNullOrEmpty(message)) return Result.Failed;
            else
            {
                inputData.UISel.SetElementIds((from ai in ais
                                               select ai.Id).ToList());
                return Result.Succeeded;
            }
        }
    }
}
