using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;

namespace RevitOSA.ExeFamilyManageTools.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class CreateNegativeParValueAbility : IExternalCommand
    {
        private string _parName;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            /*if (inputData.Doc.IsFamilyDocument)
            {
                _parName = Interaction.InputBox("Введите имя параметра:");
                FamilyManager fm = inputData.Doc.FamilyManager;

                FamilyParameter fPar = fm.Parameters.OfType<FamilyParameter>().ToList().Find(p => p.Definition.Name == _parName);
                if (fPar == null) { fPar = fm.AddParameter(_parName, BuiltInParameterGroup.PG_GEOMETRY, ParameterType.Length, );

            }*/

            return Result.Succeeded;
        }
    }
}
