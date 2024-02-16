using Autodesk.Revit.DB;
using RevitOSA.Caching.ElementCaching;
using RevitOSA.Caching.GeometryCaching;
using RevitOSA.FunctionalBase.Docs;
using RevitOSA.FunctionalBase.Tools;
using RevitOSA.ProgrammingServices;
using RevitOSA.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using static RevitOSA.Resources.RevitParameters;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TrackBar;
using Document = Autodesk.Revit.DB.Document;
using ReinfSettings = RevitOSA.Properties.Reinforcement;

namespace RevitOSA.FunctionalBase.SteelDetails
{
    #region Creation
    public static class ConcreteInsertsCreator
    {
        private struct CICreationData
        {
            public XYZ Origin;
            public FamilySymbol Type;
            public Attachment Attachment;
            public RebarHostCache HostCache;
        }

        private struct CIGroupCheckData
        {
            public double XSummary;
            public double ZSummary;
            public double SolidsVolumeSummary;
            public GroupType GroupType;
            public Group Group;
            public XYZ Origin;
            public XYZ Normal;
            public Line Axis;
#pragma warning disable CS0649 // Полю "ConcreteInsertsCreator.CIGroupCheckData.HostFace" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
            public PlanarFace HostFace;
#pragma warning restore CS0649 // Полю "ConcreteInsertsCreator.CIGroupCheckData.HostFace" нигде не присваивается значение, поэтому оно всегда будет иметь значение по умолчанию null.
        }

        private static Document doc;
        private static FamilySymbol ciType1;
        private static FamilySymbol ciType2;
        private static List<ElementId> createdIds;
        private static ViewPlan pView;
        private static List<CIGroupCheckData> existCIGroupCDs;
        //private static List<CIGroupCheckData> createdCIGroupCDs;

        public static List<ElementId> CreateForWall(RebarHostCache hostCache)
        {
            createdIds = new List<ElementId>();
            doc = hostCache.Elem.Document;
            pView = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewPlan))
                     where !(elem as ViewPlan).IsTemplate
                     select elem as ViewPlan).First();

            List < Document > docs = new List<Document> { doc };
            List<Document> linkDocs = (from link in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance))
                                       where (link.Name.Contains("АР") || link.Name.Contains("АС")) && (link as RevitLinkInstance).GetLinkDocument() != null
                                       select (link as RevitLinkInstance).GetLinkDocument()).ToList();
            docs.AddRange(linkDocs);

            hostCache.Geom.GetSolidData();
            hostCache.GetPartitionIds(docs);
            hostCache.GetPartitionAttachments(docs);
            //hostCache.GetLintelAttachments(docs);

            if (hostCache.PartitionAttachments != null)
            {
                //createdCIGroupCDs = new List<CIGroupCheckData>();
                foreach (Attachment att in hostCache.PartitionAttachments)
                {
                    List<CICreationData> ciCDs = new List<CICreationData>();
                    double t = Math.Round(att.PCache.Geom.Dims.T * 304.8);
                    GetCIType1(t);
                    if (ciType1 != null)
                    {
                        List<XYZ> aproxCI1Points = hostCache.GetPartitionCIOrigins(att);
                        if (aproxCI1Points != null && aproxCI1Points.Count > 0)
                        {
                            List<XYZ> insertCI1Points = new List<XYZ>();
                            foreach (XYZ point in aproxCI1Points)
                            {
                                IntersectionResult proj = att.Face.Project(point);
                                if (proj != null) insertCI1Points.Add(proj.XYZPoint);
                            }
                            foreach (XYZ point in insertCI1Points) ciCDs.Add(new CICreationData { Origin = point, Type = ciType1, Attachment = att, HostCache = hostCache });
                        }
                    }

                    if (att.LintelOrigins != null && att.LintelOrigins.Count > 0)
                    {
                        GetCIType2(t);
                        if (ciType2 != null)
                        {
                            foreach (XYZ lintelOrigin in att.LintelOrigins)
                            {
                                IntersectionResult proj = att.Face.Project(lintelOrigin);
                                if (proj != null)
                                {
                                    XYZ point = proj.XYZPoint;
                                    List<Plane> unboundFaces = (from plane in hostCache.Geom.UnboundFaces.Sides
                                                                where !plane.Normal.IsAlmostEqualTo(att.Face.FaceNormal) && !plane.Normal.IsAlmostEqualTo(-att.Face.FaceNormal)
                                                                select plane).ToList();
                                    List<double> dsts = new List<double>();
                                    foreach (Plane unboundFace in unboundFaces)
                                    {
                                        unboundFace.Project(point, out UV uv, out double dst);
                                        dsts.Add(Math.Round(dst * 304.8));
                                    }
                                    double minDst = dsts.Min();
                                    double Bci = BCI(ciType2);
                                    if (minDst < Bci / 2)
                                    {
                                        Plane unboundFace = unboundFaces[dsts.IndexOf(minDst)];
                                        point -= unboundFace.Normal * (Bci / 2 - minDst) / 304.8;
                                    }

                                    CICreationData ciCD = new CICreationData { Origin = point, Type = ciType2, Attachment = att, HostCache = hostCache };
                                    ciCDs = RemoveIntersectedMembersFromCICDs(ciCDs, ciCD);
                                    ciCDs.Add(ciCD);
                                }
                            }
                        }
                    }

                    if (ciCDs.Count > 1)
                    {
                        Group ciGroup = CreateCIGroup(ciCDs);
                        createdIds.Add(ciGroup.Id);
                    }
                    else if (ciCDs.Count == 1)
                    {
                        FamilyInstance ci = CreateSingleCI(ciCDs.First().Type, ciCDs.First().Origin, att, hostCache);
                        createdIds.Add(ci.Id);
                    }
                }
            }

            /*if (hostCache.LintelAttachments != null)
            {
                foreach (Attachment att in hostCache.LintelAttachments)
                {
                    double t = Math.Round(att.PCache.Geom.Dims.T * 304.8);
                    GetCIType2(t);
                    if (ciType2 != null)
                    {
                        IntersectionResult proj = att.Face.Project(att.Origin);
                        if (proj != null)
                        {
                            XYZ point = proj.XYZPoint;
                            List<Plane> unboundFaces = (from plane in hostCache.Geom.UnboundFaces.Sides
                                                        where !plane.Normal.IsAlmostEqualTo(att.Face.FaceNormal) && !plane.Normal.IsAlmostEqualTo(-att.Face.FaceNormal)
                                                        select plane).ToList();
                            List<double> dsts = new List<double>();
                            foreach (Plane unboundFace in unboundFaces)
                            {
                                UV uv;
                                double dst;
                                unboundFace.Project(point, out uv, out dst);
                                dsts.Add(Math.Round(dst * 304.8));
                            }
                            double minDst = dsts.Min();
                            double Bci = BCI(ciType2);
                            if (minDst < Bci / 2)
                            {
                                Plane unboundFace = unboundFaces[dsts.IndexOf(minDst)];
                                point = point - unboundFace.Normal * (Bci / 2 - minDst) / 304.8;
                            }
                            FamilyInstance ci = InsertSingleCI(ciType2, point, att, hostCache.Elem);
                            MatchSingleCIToCIGroup(ci);
                        }
                    }
                }
            }*/


            return createdIds;
        }

        public static void DeleteNonusedCIGroupTypes(Document doc)
        {
            List<ElementId> ciGroupToDeleteIds = (from elem in new FilteredElementCollector(doc).OfClass(typeof(GroupType))
                                                  where (elem as GroupType).Name.Contains("ГЗД-") && (elem as GroupType).Groups.IsEmpty
                                                  select elem.Id).ToList();
            doc.Delete(ciGroupToDeleteIds);
        }
        public static void SetCIGroupParameters(Group group, RebarHostCache hostCache)
        {
            doc = group.Document;
            group.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(WorksetAssistant.GetOrCreateUserWorksetIntId(doc, RevitWorksets.RC_WallsAndColumns_CIs));

            Level baseLevel = doc.GetElement(hostCache.Geom.LvlIds.Base) as Level;
            group.get_Parameter(BuiltInParameter.GROUP_LEVEL).Set(baseLevel.Id);

            XYZ groupOrigin = (group.Location as LocationPoint).Point;
            double offset = groupOrigin.Z - baseLevel.Elevation;
            group.get_Parameter(BuiltInParameter.GROUP_OFFSET_FROM_LEVEL).Set(offset);


            if (group.get_Parameter(new Guid(p_Dims_Height)) != null)
            {
                List<Element> groupMembers = (from id in @group.GetMemberIds()
                                              select doc.GetElement(id)).ToList();
                double H = GetCIGroupOrigin(groupMembers).Z - hostCache.Geom.Origins.CenterMiddleBottom.Z;
                group.get_Parameter(new Guid(p_Dims_Height)).Set(H);
            }

            ElementParametersAssistant.InheritValuesFromHost(hostCache.Elem, group, true);
        }

        private static double BCI(FamilySymbol ciType)
        {
            string name = ciType.get_Parameter(BuiltInParameter.SYMBOL_FAMILY_NAME_PARAM).AsString();
            switch (name)
            {
                case ("Зд-1.1"): return 200;
                case ("Зд-1.2"): return 100;
                case ("Зд-1.3"): return 70;
                case ("Зд-2.12"): return 200;
                case ("Зд-2.13"): return 100;
                case ("Зд-2.14"): return 70;
            }
            return 0;
        }
        private static bool CIGroupTypeLegacy(Group currentCIGroup)
        {
            CIGroupCheckData currentCIGroupCD = GetCIGroupCheckData(currentCIGroup, true);
            foreach (CIGroupCheckData existCIGroupCD in existCIGroupCDs)
            {
                bool condition1 = currentCIGroupCD.XSummary == existCIGroupCD.XSummary;
                bool condition2 = currentCIGroupCD.ZSummary == existCIGroupCD.ZSummary;
                bool condition3 = currentCIGroupCD.SolidsVolumeSummary == existCIGroupCD.SolidsVolumeSummary;
                if (condition1 && condition2 && condition3)
                {
                    ElementId groupTypeToDeleteId = currentCIGroup.GroupType.Id;
                    currentCIGroup.GroupType = existCIGroupCD.GroupType;
                    doc.Delete(groupTypeToDeleteId);
                    doc.Regenerate();

                    CIGroupCheckData updatedCurrentCIGroupCD = GetCIGroupCheckData(currentCIGroup, false);
                    ElementTransformUtils.MoveElement(doc, currentCIGroup.Id, currentCIGroupCD.Origin - updatedCurrentCIGroupCD.Origin);

                    double angle = updatedCurrentCIGroupCD.Normal.AngleOnPlaneTo(currentCIGroupCD.Normal, currentCIGroupCD.Axis.Direction);
                    ElementTransformUtils.RotateElement(doc, currentCIGroup.Id, currentCIGroupCD.Axis, angle);
                    doc.Regenerate();

                    return true;
                }
            }
            return false;
        }
        private static void GetCIType1(double t)
        {
#pragma warning disable CS0618 // Тип или член устарел
            List<FamilySymbol> ciTypes = (from id in (doc.GetElement(new ElementId(ReinfSettings.Default.ci_Family_IntId)) as Family).GetFamilySymbolIds()
                                          select doc.GetElement(id) as FamilySymbol).ToList();
#pragma warning restore CS0618 // Тип или член устарел
            if (200 <= t && t <= 250)
            {
                ciType1 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-1.1"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            else if (100 <= t && t <= 120)
            {
                ciType1 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-1.2"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            else if (60 <= t && t <= 90)
            {
                ciType1 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-1.3"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            if (!ciType1.IsActive) ciType1.Activate();
        }
        private static void GetCIType2(double t)
        {
#pragma warning disable CS0618 // Тип или член устарел
            List<FamilySymbol> ciTypes = (from id in (doc.GetElement(new ElementId(ReinfSettings.Default.ci_Family_IntId)) as Family).GetFamilySymbolIds()
                                          select doc.GetElement(id) as FamilySymbol).ToList();
#pragma warning restore CS0618 // Тип или член устарел
            if (200 <= t && t <= 250)
            {
                ciType2 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-2.12"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            else if (100 <= t && t <= 120)
            {
                ciType2 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-2.13"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            else if (60 <= t && t <= 90)
            {
                ciType2 = (from sym in ciTypes
                           where sym.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString() == "Зд-2.14"
                           select sym as FamilySymbol).ToList().FirstOrDefault();
            }
            if (!ciType2.IsActive) ciType2.Activate();
        }
        private static CIGroupCheckData GetCIGroupCheckData(Group gr, bool calculateSolidsVolumeSummary)
        {
            List<Element> grMemebers = (from id in gr.GetMemberIds()
                                        select doc.GetElement(id)).ToList();

            ReferencePlane rp = grMemebers.Find(elem => elem is ReferencePlane) as ReferencePlane;

            XYZ origin = GetCIGroupOrigin(grMemebers);
            XYZ pathDir = rp.Direction.CrossProduct(rp.Normal);

            CIGroupCheckData ciGroupCD = new CIGroupCheckData()
            {
                XSummary = 0,
                ZSummary = 0,
                SolidsVolumeSummary = 0,
                GroupType = gr.GroupType,
                Group = gr,
                Origin = origin,
                Normal = rp.Normal,
                Axis = Line.CreateBound(origin, origin + pathDir * 100 / 304.8)
            };
            foreach (Element elem in grMemebers)
            {
                if (elem is FamilyInstance && (elem as FamilyInstance).SuperComponent == null)
                {
                    FamilyInstance ci = elem as FamilyInstance;
                    ciGroupCD.XSummary += Math.Round(((ci.Location as LocationPoint).Point.X - origin.X) * 304.8);
                    ciGroupCD.ZSummary += Math.Round(((ci.Location as LocationPoint).Point.Z - origin.Z) * 304.8);
                    if (calculateSolidsVolumeSummary)
                    {
                        Solid solid = GeometryTools.GetClonedSolidForComplicateFI(ci);
                        if (solid != null) ciGroupCD.SolidsVolumeSummary += Math.Round(solid.Volume * Math.Pow(304.8, 3));
                    }
                }
            }

            return ciGroupCD;
        }
        private static XYZ GetCIGroupOrigin(List<Element> groupMembers)
        {
            List<FamilyInstance> cis = (from elem in groupMembers
                                        where elem is FamilyInstance && (elem as FamilyInstance).SuperComponent == null
                                        select elem as FamilyInstance).ToList();
            cis = cis.OrderBy(ci => Math.Round((ci.Location as LocationPoint).Point.Z * 304.8)).ToList();
            XYZ origin = ((cis.First().Location) as LocationPoint).Point;
            return origin;
        }

        private static FamilyInstance CreateSingleCI(FamilySymbol type, XYZ insertPoint, Attachment att, RebarHostCache hostCache)
        {
            FamilyInstance ci = doc.Create.NewFamilyInstance(att.Face.Reference, insertPoint, att.PCache.Geom.Dirs.Y, type);
            doc.Regenerate();
            ci.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(WorksetAssistant.GetOrCreateUserWorksetIntId(doc, RevitWorksets.RC_WallsAndColumns_CIs));
            if (ci.get_Parameter(new Guid(p_Dims_Height)) != null)
            {
                double H = (ci.Location as LocationPoint).Point.Z - hostCache.Geom.Origins.CenterMiddleBottom.Z;
                ci.get_Parameter(new Guid(p_Dims_Height)).Set(H);
            }

            ElementParametersAssistant.InheritValuesFromHost(hostCache.Elem, ci, true);
            return ci;
        }
        private static FamilyInstance CreateSingleCI(FamilySymbol type, XYZ insertPoint, Attachment att, Element host, ReferencePlane rp)
        {
            FamilyInstance ci = doc.Create.NewFamilyInstance(rp.GetReference(), insertPoint, att.PCache.Geom.Dirs.Y, type);
            ci.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).Set(WorksetAssistant.GetOrCreateUserWorksetIntId(doc, RevitWorksets.RC_WallsAndColumns_CIs));
            ElementParametersAssistant.InheritValuesFromHost(host, ci, true);
            return ci;
        }


        private static Group CreateCIGroup(List<CICreationData> ciCDs)
        {
            ciCDs = ciCDs.OrderBy(ciCD => Math.Round(ciCD.Origin.Z * 304.8)).ToList();
            RebarHostCache hostCache = ciCDs[0].HostCache;
            Attachment att = ciCDs[0].Attachment;

            XYZ p0 = ciCDs[0].Origin;
            XYZ p1 = ciCDs[1].Origin;
            List<XYZ> points = new List<XYZ>
            {
                p0 - att.PCache.Geom.Dirs.Y * 150 / 304.8,
                p0 + att.PCache.Geom.Dirs.Y * 150 / 304.8,
                p1
            };

            ReferencePlane rp = doc.Create.NewReferencePlane2(points[0], points[1], points[2], pView);
            rp.Direction = att.Face.FaceNormal.CrossProduct(hostCache.Geom.Dirs.Z);
            doc.Regenerate();


            List<ElementId> groupMemberIds = new List<ElementId> { rp.Id };
            foreach (CICreationData ciCD in ciCDs)
            {
                FamilyInstance ci = CreateSingleCI(ciCD.Type, ciCD.Origin, att, hostCache.Elem, rp);
                groupMemberIds.Add(ci.Id);
            }

            Group group = doc.Create.NewGroup(groupMemberIds);
            ElementTransformUtils.MoveElement(doc, group.Id, p0);
            doc.Regenerate();

            UpdateExistCIGroupCheckData();
            if (!CIGroupTypeLegacy(group))
            {
                SetCIGroupMark(group);
                SetCIGroupTypeParameters(group);
                doc.Regenerate();
            }
            return group;
        }

        /*private static void MatchSingleCIToCIGroup(FamilyInstance ci)
        {
            Reference hostFaceRef = ci.HostFace;
            doc.Regenerate();
            foreach (CIGroupCheckData ciGroupCD in createdCIGroupCDs)
            {
                Reference ciGroupHostFaceRef = ciGroupCD.HostFace.Reference;
                if (hostFaceRef.EqualTo(ciGroupHostFaceRef))
                {
                    createdIds.Remove(ciGroupCD.Group.Id);
                    createdCIGroupCDs.Remove(ciGroupCD);

                    Group updatedGroup = RegroupWithNewMembers(ciGroupCD.Group, ciGroupCD.Origin, new List<ElementId> { ci.Id });
                    UpdateExistCIGroupCheckData();
                    if (!CIGroupTypeLegacy(updatedGroup))
                    {
                        SetCIGroupMark(updatedGroup);
                        SetCIGroupTypeParameters(updatedGroup);
                        doc.Regenerate();
                    }
                    CIGroupCheckData updatedCIGroupCD = GetCIGroupCheckData(updatedGroup, false);
                    updatedCIGroupCD.HostFace = ciGroupCD.HostFace;

                    createdIds.Add(updatedGroup.Id);
                    createdCIGroupCDs.Add(updatedCIGroupCD);
                    break;
                }
            }
        }*/
        /*private static Group RegroupWithNewMembers(Group sourceGroup, XYZ groupOrigin, List<ElementId> newMemberIds)
        {
            GroupType sourceGroupType = sourceGroup.GroupType;
            List<ElementId> groupMemberIds = sourceGroup.UngroupMembers().ToList();

            doc.Regenerate();
            List<ElementId> leftGroupIds = (from gr in sourceGroupType.Groups.Cast<Group>()
                                            select gr.Id).ToList();
            if (leftGroupIds.Contains(sourceGroup.Id)) leftGroupIds.Remove(sourceGroup.Id);
            if (leftGroupIds.Count == 0) doc.Delete(sourceGroupType.Id);
            doc.Regenerate();

            RemoveIntersectedMembersFromGroupMembers(groupMemberIds, newMemberIds);
            groupMemberIds.AddRange(newMemberIds);
            Group updatedGroup = doc.Create.NewGroup(groupMemberIds);
            doc.Regenerate();
            return updatedGroup;
        }*/
        /*private static List<ElementId> RemoveIntersectedMembersFromGroupMembers(List<ElementId> groupMemberIds, List<ElementId> ids)
        {
            List<ElementId> memberToDeleteIds = new List<ElementId>();
            foreach (ElementId id1 in ids)
            {
                FamilyInstance fi = doc.GetElement(id1) as FamilyInstance;
                Solid fiSolid = GeometryTools.GetClonedSolidForComplicateFI(fi);

                if (fiSolid != null)
                {
                    foreach (ElementId id2 in groupMemberIds)
                    {
                        Element elem = doc.GetElement(id2);
                        if (elem is FamilyInstance && id1 != id2)
                        {
                            FamilyInstance member = elem as FamilyInstance;
                            Solid memberSolid = GeometryTools.GetClonedSolidForComplicateFI(member);

                            if (memberSolid != null)
                            {
                                Solid checkSolid = BooleanOperationsUtils.ExecuteBooleanOperation(fiSolid, memberSolid, BooleanOperationsType.Intersect);
                                if (checkSolid != null && checkSolid.Volume > 0) memberToDeleteIds.Add(id2);
                            }
                        }
                    }
                }
            }
            foreach (ElementId id in memberToDeleteIds) groupMemberIds.Remove(id);
            return memberToDeleteIds;
        }*/

        private static List<CICreationData> RemoveIntersectedMembersFromCICDs (List<CICreationData> CICDs, CICreationData intersectingCICD)
        {
            List<CICreationData> ciCDsToDelete = new List<CICreationData>();
            using (SubTransaction subTx = new SubTransaction(doc))
            {
                subTx.Start();
                FamilyInstance intersectingCI = doc.Create.NewFamilyInstance(intersectingCICD.Attachment.Face.Reference, intersectingCICD.Origin, intersectingCICD.Attachment.PCache.Geom.Dirs.Y, intersectingCICD.Type);
                doc.Regenerate();
                Solid intersectingCISolid = GeometryTools.GetClonedSolidForComplicateFI(intersectingCI);

                if (intersectingCISolid != null) 
                {
                    foreach (CICreationData ciCD in CICDs)
                    {
                        FamilyInstance ci = doc.Create.NewFamilyInstance(ciCD.Attachment.Face.Reference, ciCD.Origin, ciCD.Attachment.PCache.Geom.Dirs.Y, ciCD.Type);
                        doc.Regenerate();
                        Solid ciSolid = GeometryTools.GetClonedSolidForComplicateFI(ci);
                        if (ciSolid != null)
                        {
                            Solid checkSolid = BooleanOperationsUtils.ExecuteBooleanOperation(intersectingCISolid, ciSolid, BooleanOperationsType.Intersect);
                            if (checkSolid != null && checkSolid.Volume > 0) ciCDsToDelete.Add(ciCD);                               
                        }
                    }
                }
                subTx.RollBack();
            }
            foreach (CICreationData ciCD in ciCDsToDelete) CICDs.Remove(ciCD);
            return CICDs;
        }

        private static void SetCIGroupMark(Group group)
        {
            string mark = "ГЗД-1";
            int i = 1;
            List<string> allGroupCIMarks = (from gt in new FilteredElementCollector(doc).OfClass(typeof(GroupType))
                                            where gt.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().Contains("ГЗД-")
                                            select gt.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString()).ToList();
            if (allGroupCIMarks.Count > 0)
                while (allGroupCIMarks.Contains(mark))
                {
                    mark = "ГЗД-" + i.ToString();
                    i++;
                }
            group.GroupType.Name = mark;
        }
        private static void SetCIGroupTypeParameters(Group group)
        {
            GroupType gt = doc.GetElement(group.GetTypeId()) as GroupType;
            string mark = gt.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString();
            gt.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK).Set(mark);
            if (gt.get_Parameter(new Guid(p_Identity_Name)) != null) gt.get_Parameter(new Guid(p_Identity_Name)).Set("Группа закладных деталей");
        }
        private static void UpdateExistCIGroupCheckData()
        {
            List<Group> groups = (from elem in new FilteredElementCollector(doc).OfClass(typeof(GroupType))
                                  where elem.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString().Contains("ГЗД-")
                                  select (elem as GroupType).Groups.Cast<Group>().First()).ToList();
            existCIGroupCDs = (from gr in groups select GetCIGroupCheckData(gr, true)).ToList();
        }
    }

    public static class FasteningsCreator
    {

    }

    public static class SteelFramingCreator
    {

    }
    #endregion
}
