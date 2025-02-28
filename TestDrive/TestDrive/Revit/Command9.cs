using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class Command9 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);

            if (!inputData.SelectedElemIds.Any()) { return Result.Cancelled; }

            List<FamilySymbol> syms = inputData.SelectedElemIds.Select(id => inputData.Doc.GetElement(id)).ToList().FindAll(elem => elem is FamilySymbol)
                .Cast<FamilySymbol>().ToList();

            if (syms.Count == 0) { return Result.Cancelled; }

            ElementId matId = new FilteredElementCollector(inputData.Doc).OfClass(typeof(Material)).Cast<Material>().ToList().Find(mat => mat.Name == "С245")?.Id;

            if (matId == null) { return Result.Cancelled; }

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Редактирование параметров типов"))
            {
                tx.Start();

                foreach (FamilySymbol sym in syms)
                {
                    if (sym.GetParameters("Материал пластин").Any()) sym.GetParameters("Материал пластин")[0].Set(matId);
                    if (sym.GetParameters("Материал уголков").Any()) sym.GetParameters("Материал уголков")[0].Set(matId);
                    if (sym.GetParameters("Материал стойки").Any()) sym.GetParameters("Материал стойки")[0].Set(matId);
                    if (sym.GetParameters("Материал подливки").Any()) sym.GetParameters("Материал подливки")[0].Set(matId);
                }

                tx.Commit();
            }

            

            return Result.Succeeded;
        }
    }
}
