using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class Command13 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;
            ElementId currentId = new(30008683);
            Element elem = doc.GetElement(currentId);

            while (elem == null & currentId.IntegerValue > 0)
            {
                currentId = new ElementId(currentId.IntegerValue + 1);
                elem = doc.GetElement(currentId);
            }

            if (elem != null) MessageBox.Show("Найден ближайший к 30008683 ID справа: " + elem.Id + "\n" + elem);
            else MessageBox.Show("Ближайший к 30008683 ID не найден");

            return Result.Succeeded;
        }
    }
}
