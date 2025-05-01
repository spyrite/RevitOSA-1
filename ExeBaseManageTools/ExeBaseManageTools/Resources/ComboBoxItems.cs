using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeBaseManageTools.Resources
{
    public class ComboBoxItems
    {
        public static Dictionary<string, string> DecimalSeparators = new Dictionary<string, string>()
        {
            {".", "."},
            {",", ","},
        };
   
        public Dictionary<string, string> GetDecimalSeporators() => DecimalSeparators;
    }
}
