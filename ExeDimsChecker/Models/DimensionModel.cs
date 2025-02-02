using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace RevitOSA.ExeScheduleTools.Models
{
    public class DimensionModel
    {
        public readonly ElementId Id;
        public readonly List<XYZ> TextPositions;

        public DimensionModel(Dimension dimension)
        {
            Id = dimension.Id;

            try
            {
                if (dimension.NumberOfSegments == 0)
                {
                    TextPositions = [dimension.TextPosition];
                }

                else if (dimension.NumberOfSegments > 0)
                {
                    TextPositions = (from seg in dimension.Segments.Cast<DimensionSegment>()
                                     select seg.TextPosition).ToList();
                }
            }

            catch { }
        }
    }
}
