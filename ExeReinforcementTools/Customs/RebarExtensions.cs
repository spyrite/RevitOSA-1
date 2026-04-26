using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.ExeReinforcementTools.Customs
{
    public static class RebarExtensions
    {
        //Метод помимо целеового действия выполняет проверку:
        //все ли ручки стержня, которые были привязаны к защитному слою,
        //удалось перепривязать перевязать к граням хоста
        public static bool SwitchAllHandlesToFixedDistanceToHostFace (this Rebar rebar)
        {
            bool allDone = true;
            RebarConstraintsManager conMan = rebar.GetRebarConstraintsManager();
            foreach (RebarConstrainedHandle hand in conMan.GetAllConstrainedHandles())
            {
                RebarConstraint currentConstraint = conMan.GetCurrentConstraintOnHandle(hand);
                if (currentConstraint.IsToCover())
                {
                    Reference currentReference = currentConstraint.GetTargetHostFaceReference();
                    RebarConstraint newConstarint = conMan.GetConstraintCandidatesForHandle(hand).FirstOrDefault(c => c.IsFixedDistanceToHostFace() 
                    && c.GetTargetHostFaceReference().EqualTo(currentReference));

                    if (newConstarint != null) conMan.SetPreferredConstraintForHandle(hand, newConstarint);
                    else allDone = false;
                }
            }
            return allDone;
        }
    }
}
