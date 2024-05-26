using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;

using DocSettings = RevitOSA.CoreSettings.Properties.Docs;

namespace RevitOSA.ExeTransferTools
{
    [Transaction(TransactionMode.Manual)]
    public class CopyGroupsFromDocToDoc : IExternalCommand
    {
        private Document _sourceDoc;
        private Document _tagetDoc;
        private CopyPasteOptions _opt;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);
            _sourceDoc = inputData.Doc;
            _opt = new CopyPasteOptions();

            List<GroupType> groupTypes = (from id in inputData.SelectedElemIds
                                         where _sourceDoc.GetElement(id) is GroupType
                                         select _sourceDoc.GetElement(id) as GroupType).ToList();

            List<ElementId> sourceGroupIds = (from groupType in groupTypes
                                              select groupType.Groups.Cast<Group>().FirstOrDefault().Id).ToList();

            string path = "D:\\Проектная работа\\Омск\\Изумрудный\\2 Проект\\01-21-3-КЖ.И.rvt";
            _tagetDoc = inputData.App.OpenDocumentFile(path);

            using (Transaction tx = new Transaction(_tagetDoc))
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                failureOpt.SetDelayedMiniWarnings(true);

                tx.Start("RevitOSA: Копирование групп из проекта в проект");

                List<ElementId> targetGroupIds = ElementTransformUtils.CopyElements(_sourceDoc, sourceGroupIds, _tagetDoc, null, _opt).ToList();

                Dictionary<string, Group> groupsDict = new Dictionary<string, Group>();
                Dictionary<string, AssemblyInstance> aisDict = new Dictionary<string, AssemblyInstance>();

                foreach (ElementId id in targetGroupIds)
                {
                    Group group = _tagetDoc.GetElement(id) as Group;
                    AssemblyInstance ai = GroupToAI(group);
                    if (ai != null)
                    {
                        groupsDict.Add(group.Name, group);
                        aisDict.Add(group.Name, ai);
                    }
                }

                tx.Commit();

                tx.Start("RevitOSA: Переименование сборок");

                foreach (string name in aisDict.Keys) aisDict[name].AssemblyTypeName = "КЖ1.И_" + name;

                tx.Commit();
            }

            return Result.Succeeded;
        }

        private AssemblyInstance GroupToAI(Group group)
        {
            AssemblyInstance ai = null;
            Document doc = group.Document;
            List<ElementId> memberIds = group.UngroupMembers().ToList();

            memberIds.RemoveAll(id => doc.GetElement(id) is ReferencePlane);

            List<ElementId> subMemberIds = new List<ElementId>();
            foreach (ElementId memberId in memberIds)
            {
                Element elem = doc.GetElement(memberId);
                if (elem is FamilyInstance)
                {
                    FamilyInstance fi = elem as FamilyInstance;
                    if (fi.GetSubComponentIds().Any()) subMemberIds.AddRange(memberIds);
                }
            }
            memberIds.AddRange(subMemberIds);

            if (memberIds.Any()) 
                ai = AssemblyInstance.Create(doc, memberIds, Category.GetCategory(doc, BuiltInCategory.OST_GenericModel).Id);

            return ai;
        }
    }
}
