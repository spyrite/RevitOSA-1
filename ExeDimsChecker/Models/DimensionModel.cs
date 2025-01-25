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
        public readonly int IdIntValue; 
        public readonly List<XYZ> LeaderEndPositions; 

        public DimensionModel(Dimension dimension)
        {
            IdIntValue = dimension.Id.IntegerValue;
            LeaderEndPositions = (from seg in dimension.Segments.Cast<DimensionSegment>()
                                 select seg.LeaderEndPosition).ToList();
        }
    }
}
