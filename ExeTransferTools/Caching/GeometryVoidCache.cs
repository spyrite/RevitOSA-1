using Autodesk.Revit.DB;
using RevitOSA.CoreMain.FB;
using RevitOSA.CoreMain.Assistants;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Line = Autodesk.Revit.DB.Line;
using Transform = Autodesk.Revit.DB.Transform;
using View = Autodesk.Revit.DB.View;
using Parameter = Autodesk.Revit.DB.Parameter;
using AnnSettings = RevitOSA.CoreSettings.Properties.Annotations;
using ReinfSettings = RevitOSA.CoreSettings.Properties.Reinforcement;
using ModelSettings = RevitOSA.CoreSettings.Properties.Modelling;
using Autodesk.Revit.DB.Architecture;
using static Autodesk.Revit.DB.SpecTypeId;
using RevitOSA.CoreMain.Caching;



#if COMPANY_FP
using RevitOSA.CoreSettings.ResourcesFP;
using static RevitOSA.CoreSettings.ResourcesFP.RevitParameters;

#elif COMPANY_FP
using static RevitOSA.CoreSettings.ResourcesOLP.RevitParameters;
using RevitOSA.CoreSettings.ResourcesOLP;

#else
#endif

namespace RevitOSA.ExeTransferTools.Caching
{
    public class GeometryVoidCache : GeometryFamilyInstanceCache
    {
        // Конструкторы
        public GeometryVoidCache(FamilyInstance inst, WallCache hostWallCache) : base(inst as Element)
        {
            List<object> preCalculations = new List<object>
            {
                inst.GetTransform().BasisX,
                inst.GetTransform().BasisY,
            };

            XYZ sourceOrigin = (inst.Location is LocationPoint ? (inst.Location as LocationPoint).Point : inst.GetTransform().Origin) - BasePoint.Position;
            Plane centerPlane = Plane.CreateByOriginAndBasis(hostWallCache.Geom.Origins.CenterStartBottom, hostWallCache.Geom.Dirs.X, hostWallCache.Geom.Dirs.Z);
            centerPlane.Project(sourceOrigin, out UV uv, out _);
            preCalculations.Add(centerPlane.Origin + centerPlane.XVec * uv.U + centerPlane.YVec * uv.V);

            if (inst.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM) != null)
                preCalculations.Add(inst.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM).AsDouble());
            else preCalculations.Add(0);


            Dirs = new Directions
            {
                X = preCalculations[0] as XYZ,
                Y = preCalculations[1] as XYZ,
                Z = (preCalculations[0] as XYZ).CrossProduct(preCalculations[1] as XYZ)
            };
            List<double> HB = new List<double>();

            BoundingBoxXYZ bbox = inst.get_BoundingBox(null);
            HB.Add(bbox.Max.Z - bbox.Min.Z);
            HB.Add(bbox.Max.Y - bbox.Min.Y);
            HB.Add(bbox.Max.X - bbox.Min.X);

            Dims = new ControlDimensions
            {
                H = HB[0],
                B = HB[1],
                L = HB[2],
                ZBot = (preCalculations[2] as XYZ).Z,
                ZTop = (preCalculations[2] as XYZ).Z + HB.First(),
                OffsetBot = (double)preCalculations[3],
                OffsetTop = (double)preCalculations[3] + HB.First()
            };

            Origins = new ControlPoints
            {
                CenterStartBottom = (preCalculations[2] as XYZ) - Dirs.X * Dims.L / 2,
                CenterMiddleBottom = preCalculations[2] as XYZ,
                CenterEndBottom = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2,
                CenterMiddleMiddle = (preCalculations[2] as XYZ) + Dirs.Z * Dims.H / 2,
                CenterStartTop = (preCalculations[2] as XYZ) - Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H,
                CenterMiddleTop = (preCalculations[2] as XYZ) + Dirs.Z * Dims.H,
                CenterEndTop = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H,
            };
        }

        public GeometryVoidCache(Wall wall, WallCache hostWallCache) : base(wall)
        {
            Plane centerPlane = Plane.CreateByOriginAndBasis(hostWallCache.Geom.Origins.CenterStartBottom, hostWallCache.Geom.Dirs.X, hostWallCache.Geom.Dirs.Z);
            centerPlane.Project(((wall.Location as LocationCurve).Curve as Line).GetEndPoint(0) - BasePoint.Position
                + wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble() * XYZ.BasisZ, out UV uv, out _);

            List<object> preCalculations =
            [
                ((wall.Location as LocationCurve).Curve as Line).Direction,
                wall.Orientation,
                centerPlane.Origin + centerPlane.XVec * uv.U + centerPlane.YVec * uv.V,
                wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble()
            ];


            Dirs = new Directions
            {
                X = preCalculations[0] as XYZ,
                Y = preCalculations[1] as XYZ,
                //Z = (preCalculations[0] as XYZ).CrossProduct(preCalculations[1] as XYZ)
                Z = XYZ.BasisZ
            };

            List<double> HB =
            [
                wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM).AsDouble(),
                hostWallCache.Geom.Dims.T,
                (wall.Location as LocationCurve).Curve.Length,
            ];

            Dims = new ControlDimensions
            {
                H = HB[0],
                B = HB[1],
                L = HB[2],
                ZBot = (preCalculations[2] as XYZ).Z,
                ZTop = (preCalculations[2] as XYZ).Z + HB.First(),
                OffsetBot = (double)preCalculations[3],
                OffsetTop = (double)preCalculations[3] + HB.First()
            };

            Origins = new ControlPoints
            {
                CenterStartBottom = preCalculations[2] as XYZ,
                CenterMiddleBottom = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2,
                CenterEndBottom = (preCalculations[2] as XYZ) + Dirs.X * Dims.L,
                CenterMiddleMiddle = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H / 2,
                CenterStartTop = (preCalculations[2] as XYZ) + Dirs.Z * Dims.H,
                CenterMiddleTop = (preCalculations[2] as XYZ) + Dirs.X * Dims.L / 2 + Dirs.Z * Dims.H,
                CenterEndTop = (preCalculations[2] as XYZ) + Dirs.X * Dims.L + Dirs.Z * Dims.H,
            };
        }

        public GeometryVoidCache(FamilyInstance voidElem, GeometryCache geomCache) : base(voidElem)
        {
            HostGeomCache = geomCache;
            GetSketchLines();
        }

        // Методы
        public List<PlanarFace> GetAttachedFaces(WallCache wallCache)
        {
            if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
            if (Solid == null) GetWallVoidSolid(wallCache);
            List<PlanarFace> attachedFaces = new List<PlanarFace>();

            foreach (PlanarFace face in Faces.FrontContour)
            {
                XYZ center = face.Evaluate(new UV(10 / 304.8, 10 / 304.8));
                Line cutLine = Line.CreateBound(center, center + face.FaceNormal.Normalize() * 10 / 304.8);
                List<Curve> spotLines = wallCache.Geom.Solid.IntersectWithCurve(cutLine, null).ToList();
                if (spotLines.Count == 0) attachedFaces.Add(face);
            }
            return attachedFaces;
        }
        public List<PlanarFace> GetBoundFaces(WallCache wallCache)
        {
            if (wallCache.Geom.Solid == null) wallCache.Geom.GetSolidData();
            if (Solid == null) GetWallVoidSolid(wallCache);
            List<PlanarFace> boundFaces = new List<PlanarFace>();

            foreach (PlanarFace voidFace in Faces.FrontContour)
            {
                XYZ center = voidFace.Evaluate(new UV(10 / 304.8, 10 / 304.8));
                foreach (PlanarFace hostFace in wallCache.Geom.Faces.FrontContour)
                {
                    IntersectionResult project = hostFace.Project(center);
#if R2024 || R2025
                    if (project != null && MathComparisonUtils.IsAlmostZero(project.Distance))
#else
                    if (project != null && project.Distance == 0)
#endif
                    {
                        boundFaces.Add(hostFace);
                        break;
                    }
                }
            }
            return boundFaces;
        }
        public double GetOffsetFromWallBottom()
        {
            double offset = 0;
            if (HostGeomCache != null) offset = Dims.ZBot - HostGeomCache.Dims.ZBot;
            return offset;
        }

        private void GetSketchLines()
        {
            XYZ p0 = Origins.CenterStartBottom + HostGeomCache.Dirs.Y * HostGeomCache.Dims.T / 2;
            XYZ p1 = p0 + HostGeomCache.Dirs.Z * Dims.H;
            XYZ p2 = Origins.CenterEndBottom + HostGeomCache.Dirs.Y * HostGeomCache.Dims.T / 2 + HostGeomCache.Dirs.Z * Dims.H;
            XYZ p3 = p2 - HostGeomCache.Dirs.Z * Dims.H;

            SketchLines = new List<Line>
            {
                Line.CreateBound(p0, p1),
                Line.CreateBound(p1, p2),
                Line.CreateBound(p2, p3),
                Line.CreateBound(p3, p0)
            };
        }

        // Свойства
        public GeometryCache HostGeomCache { get; private set; }
        public List<Line> SketchLines { get; private set; }

    }
}
