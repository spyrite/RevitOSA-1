using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#if COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;
#else
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
#endif

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction (TransactionMode.Manual)]
    public class RaiseOLPFamilyVersion : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);

            if (inputData.Doc.IsFamilyDocument)
            {
                FamilyManager fm = inputData.Doc.FamilyManager;
                FamilyParameter famVarsionPar = fm.get_Parameter(new Guid(OLP_FamVersion));
                double value = double.Parse(famVarsionPar.Formula);

                using (Transaction tx = new Transaction(inputData.Doc, "RevitOSA: Повышение версии семейства"))
                {
                    tx.Start();

                    fm.SetFormula(famVarsionPar, (value + 1).ToString());

                    tx.Commit();
                }
            }

            return Result.Succeeded;
        }
    }
}
