using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools
{
    [Transaction(TransactionMode.Manual)]
    public class AdaptFamily : IExternalCommand
    {
        private Dictionary<string, string> renamedPars;
        private List<string> unsharedPars;
        private Dictionary<string, string> removedSPEs;
        private List<string> removedItems;
        private FamilyParametersData familyParametersData;
        private ElementId referencePlaneLinePatternElementId;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new InputData(commandData);
            if (inputData.Doc.IsFamilyDocument)
            {
                FamilyDocumentCache mainFDocCache = new FamilyDocumentCache(inputData.Doc);

                /*mainFDocCache.GetSubComponentFamilyDocsCache();
                foreach (FamilyDocumentCache fDocCache in mainFDocCache.SubComponentFamilyDocsCache)
                {
                    AdaptUtils.UnshareFamilySharedParameters(fDocCache);
                    fDocCache.Doc.LoadFamily(fDocCache.OwnerFamilyDocs[0], new FamilyLoadOptions());
                }*/

                using (Transaction tx = new Transaction(inputData.Doc))
                {
                    FailureHandlingOptions failureHandlingOptions = tx.GetFailureHandlingOptions();
                    failureHandlingOptions.SetForcedModalHandling(false);
                    tx.SetFailureHandlingOptions(failureHandlingOptions);

                    tx.Start("RevitOSA: Адаптация активного файла-семейства");

                    //AdaptUtils.AdaptFamilySharedParameters(inputData.Doc, out renamedPars, out unsharedPars);
                    //AdaptUtils.AddFamilyStandardParameters(mainFDocCache);
                    AdaptUtils.ReplaceRefPlaneLinePatternElementByDash4(inputData.Doc, out referencePlaneLinePatternElementId);

                    inputData.Doc.Regenerate();

                    tx.Commit();

                    //Сбор данных для очистки семейства вместе с вложенными семействами на всех уровнях происходит вне транзакции
                    familyParametersData = new FamilyParametersData(inputData.Doc);
                    //Очистка общих параметров использует собственные транзакции (содержатся внутри метода)
                    CleaningUtils.CleanFamilySharedParameterElements(familyParametersData, out removedSPEs);

                    tx.Start("RevitOSA: Очистка активного файла-семейства");

                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(Material), null, out removedItems);
                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(FillPatternElement), null, out removedItems);
                    CleaningUtils.DeleteFamilyContentAllItems(inputData.Doc, typeof(LinePatternElement), new List<ElementId> { referencePlaneLinePatternElementId }, out removedItems);
                    CleaningUtils.DeleteAllUnused(inputData.Doc);

                    tx.Commit();
                }
                return Result.Succeeded;
            }
            else
            {
                message = "Активный документ не является семейством. Команда отменена";
                return Result.Failed;
            }
        }
    }
}
