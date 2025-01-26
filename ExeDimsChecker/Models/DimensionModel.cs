using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace RevitOSA.ExeDimsChecker.Models
{
    public class DimensionModel
    {
        public readonly ElementId Id;
        public readonly int IdIntValue; 
        public readonly List<XYZ> LeaderEndPositions;
        public readonly List<XYZ> TextPositions;

        public DimensionModel(Dimension dimension)
        {
            Id = dimension.Id;
            IdIntValue = dimension.Id.IntegerValue;
            if (dimension.Segments != null)
            {
                LeaderEndPositions = (from seg in dimension.Segments.Cast<DimensionSegment>()
                                      select seg.LeaderEndPosition).ToList();
                TextPositions = (from seg in dimension.Segments.Cast<DimensionSegment>()
                                 select seg.TextPosition).ToList();
            }
        }
    }
}
