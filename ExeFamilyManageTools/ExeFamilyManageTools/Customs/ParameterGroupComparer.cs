using Autodesk.Revit.DB;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeFamilyManageTools.Customs
{
    internal class ParameterGroupComparer : IComparer<FamilyParameter>
    {
        private int GetI(FamilyParameter par)
        {
            int i;
            switch (par.Definition.ParameterGroup)
            {
                case BuiltInParameterGroup.PG_COUPLER_ARRAY:
                    i = 0;
                    break;
                case BuiltInParameterGroup.PG_TEXT:
                    i = 1;
                    break;
                case BuiltInParameterGroup.PG_DATA:
                    i = 2;
                    break;
                case BuiltInParameterGroup.PG_IDENTITY_DATA:
                    i = 3;
                    break;
                default: 
                    i = 4;
                    break;
            }
            return i;
        }

        public int Compare(FamilyParameter par1, FamilyParameter par2)
        {
            int i1 = GetI(par1);
            int i2 = GetI(par2);
            return i1.CompareTo(i2);
        }
    }
}
