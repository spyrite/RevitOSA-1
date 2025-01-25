using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace RevitOSA.ExeTagsCopier
{
    public struct TargetTagData
    {
        public Reference Ref;
        public View View;
        public IndependentTagCache Cache;
    }

    [Transaction(TransactionMode.Manual)]
    public class CopyTagsFromViewToView : IExternalCommand
    {
        private Dictionary<UV, IndependentTagCache> _sourceTagCacheDict;
        private List<TargetTagData> _targetTagDatas;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elementSet)
        {
            InputData inputData = new(commandData);

            _sourceTagCacheDict = new Dictionary<UV, IndependentTagCache>();
            FilteredElementCollector sourceCollector = new FilteredElementCollector(inputData.Doc, inputData.View.Id).OfClass(typeof(IndependentTag));
            
            foreach (IndependentTag sourceTag in sourceCollector.Cast<IndependentTag>())
            {
                IndependentTagCache sourceTagCache = new IndependentTagCache(sourceTag);
                _sourceTagCacheDict.Add(sourceTagCache.RefXY, sourceTagCache);
            }

            List<string> targetViewNames =
            [
                "КЖ1_Схема закладных вертикальных элементов_Этаж 4",
                "КЖ1_Схема закладных вертикальных элементов_Этаж 7",
                "КЖ1_Схема закладных вертикальных элементов_Этаж 9",
                "КЖ1_Схема закладных вертикальных элементов_Этаж 10",
                "КЖ1_Схема закладных вертикальных элементов_Этаж 16",
                "КЖ1_Схема закладных вертикальных элементов_Этаж 17",
            ];

            List<ViewPlan> targetViews = (from view in new FilteredElementCollector(inputData.Doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>()
                                          where targetViewNames.Contains(view.Name)
                                          select view).ToList();

            _targetTagDatas = new List<TargetTagData>();
            foreach (View targetView in targetViews) 
            {
                FilteredElementCollector groupCollector = new FilteredElementCollector(inputData.Doc, targetView.Id).OfClass(typeof(Group));
                foreach (Group targetGroup in groupCollector.Cast<Group>())
                {
                    XYZ origin = (targetGroup.Location as LocationPoint).Point;
                    UV refXY = new(origin.X, origin.Y);
                    foreach (UV sourceRefXY in _sourceTagCacheDict.Keys)
                    {
                        if (sourceRefXY.IsAlmostEqualTo(refXY))
                        {
                            TargetTagData targetTagData = new TargetTagData
                            {
                                Ref = new Reference(targetGroup),
                                View = targetView,
                                Cache = _sourceTagCacheDict[sourceRefXY]
                            };
                            _targetTagDatas.Add(targetTagData);
                            break;
                        }
                    }
                }
            }

            using (Transaction tx = new Transaction(inputData.Doc)) 
            {
                FailureHandlingOptions failureOpt = tx.GetFailureHandlingOptions();
                failureOpt.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(failureOpt);

                tx.Start("RevitOSA: Копирование марок с вида на вид");

                foreach (TargetTagData targetTagData in _targetTagDatas) 
                {
                    IndependentTag newTag = IndependentTag.Create(inputData.Doc, targetTagData.Cache.TagType.Id, targetTagData.View.Id, targetTagData.Ref,
                                                                  targetTagData.Cache.HasLeader, targetTagData.Cache.Orientation, 
                                                                  targetTagData.Cache.InsertPoint);

                    if (targetTagData.Cache.HasLeader)
                    {
                        newTag.HasLeader = true;
                        newTag.LeaderEndCondition = LeaderEndCondition.Free;
                        newTag.TagHeadPosition = targetTagData.Cache.HeadPosition;
#if R2023 || R2024 || R2025
                        if (targetTagData.Cache.LeaderEnd != null) newTag.SetLeaderEnd(targetTagData.Ref, targetTagData.Cache.LeaderEnd);
                        if (targetTagData.Cache.LeaderElbow != null) newTag.SetLeaderElbow(targetTagData.Ref, targetTagData.Cache.LeaderElbow);
#else
                        if (targetTagData.Cache.LeaderEnd != null) newTag.LeaderEnd = targetTagData.Cache.LeaderEnd;
                        if (targetTagData.Cache.LeaderElbow != null) newTag.LeaderElbow = targetTagData.Cache.LeaderElbow;
#endif
                    }
                }

                tx.Commit();
            }

            return Result.Succeeded;
        }
    }
}
