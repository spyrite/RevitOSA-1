using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using Group = Autodesk.Revit.DB.Group;

namespace RevitOSA.TestDrive
{
    [Transaction(TransactionMode.Manual)]
    public class Command6 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            List<GroupType> groupTypes = new FilteredElementCollector(doc).OfClass(typeof(GroupType)).Cast<GroupType>().ToList();
            Dictionary<ElementId, List<Group>> recoverGroupDict = new Dictionary<ElementId, List<Group>>();

            using (TransactionGroup tg = new(doc, "RevitOSA: test"))
            {
                tg.Start();

                using (Transaction tx1 = new(doc, "RevitOSA: 1"))
                {
                    FailureHandlingOptions failureHandlingOptions = tx1.GetFailureHandlingOptions();
                    failureHandlingOptions.SetFailuresPreprocessor(new SupressWarnings());
                    tx1.SetFailureHandlingOptions(failureHandlingOptions);

                    tx1.Start();

                    foreach (GroupType groupType in groupTypes)
                    {
                        List<Group> groups = new FilteredElementCollector(doc).OfClass(typeof(Group)).Cast<Group>().Where(gr => gr.GetTypeId() == groupType.Id).ToList();
                        if (groups.Any())
                        {
                            Group groupToModify = groups.First();
                            groups.RemoveAt(0);

                            if (groups.Any())
                            {
                                GroupType tempGroupType = groupType.Duplicate(groupType.Name + "_temp") as GroupType;
                                foreach (Group group in groups) group.ChangeTypeId(tempGroupType.Id);
                                recoverGroupDict[groupType.Id] = groups;
                            }

                            FilteredElementCollector groupToModifyBeamsCol = new FilteredElementCollector(doc, groupToModify.GetMemberIds()).OfCategory(BuiltInCategory.OST_StructuralFraming);
                            foreach (Element beam in groupToModifyBeamsCol)
                            {
                                Parameter par = beam.get_Parameter(new Guid("8d057bb3-6ccd-4655-9165-55526691fe3a"));
                                par.Set(444);
                            }
                        }
                    }

                    tx1.Commit();
                }

                using (Transaction tx2 = new(doc, "RevitOSA: 2"))
                {
                    tx2.Start();

                    foreach (ElementId groupTypeId in recoverGroupDict.Keys)
                    {
                        ElementId tempGroupTypeId = recoverGroupDict[groupTypeId].First().GetTypeId();
                        foreach (Group group in recoverGroupDict[groupTypeId]) group.ChangeTypeId(groupTypeId);
                        doc.Delete(tempGroupTypeId);
                    }

                    tx2.Commit();
                }

                tg.Assimilate();
            }

            return Result.Succeeded;
        }
    }

    public class SupressWarnings : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();

            foreach (FailureMessageAccessor fail in failures)
                if (fail.GetSeverity() == FailureSeverity.Warning)
                    failuresAccessor.DeleteWarning(fail);

            return FailureProcessingResult.Continue;
        }
    }
}
