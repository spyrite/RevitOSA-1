using Autodesk.Revit.DB;
using System;

namespace RevitOSA.ExeFamilyManageTools.Customs
{
    public static class XYZExtensions
    {
        public static XYZ ABS(this XYZ vec) => new(Math.Abs(vec.X), Math.Abs(vec.Y), Math.Abs(vec.Z));

        public static double Multiply(XYZ vec1, XYZ vec2) => vec1.X * vec2.X + vec1.Y * vec2.Y + vec1.Z * vec2.Z;

        public static XYZ Multiply2(this XYZ vec1, XYZ vec2) => new (vec1.X * vec2.X, vec1.Y * vec2.Y, vec1.Z * vec2.Z);

        public static XYZ ProjectOnPlane(this XYZ sourcePoint, Plane plane)
        {
            plane.Project(sourcePoint, out UV uv, out double _);
            return plane.Origin + uv.U * plane.XVec + uv.V * plane.YVec;
        }
        public static XYZ ProjectOnPlane(this XYZ sourcePoint, Plane plane, double angle, XYZ offsetDir)
        {
            plane.Project(sourcePoint, out UV uv, out double dst);
            return plane.Origin + uv.U * plane.XVec + uv.V * plane.YVec + dst * Math.Tan(angle) * offsetDir;
        }
    }
}
