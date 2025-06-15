using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreMain.Caching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace RevitOSA.TestDrive.Revit
{
    [Transaction(TransactionMode.Manual)]
    public class Command12 : IExternalCommand
    {
        private int successContainerCount;
        private int failureContainerCount;
        private int successGroupCount;
        private int failureGroupCount;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            InputData inputData = new(commandData);
            List<RebarContainer> containers = [.. new FilteredElementCollector(inputData.Doc).OfClass(typeof(RebarContainer)).Cast<RebarContainer>()];
            List<GroupType> groups = [.. new FilteredElementCollector(inputData.Doc).OfClass(typeof(GroupType)).Cast<GroupType>()];
            if (containers.Count == 0 & groups.Count == 0)
            {
                message = "Проект не содержит ни арматурных контейнеров, ни групп. Команда отменена.";
                return Result.Failed;
            }

            successContainerCount = 0;
            failureContainerCount = 0;
            successGroupCount = 0;
            failureGroupCount = 0;

            using (Transaction tx = new(inputData.Doc, "RevitOSA: Замена старых ссылок на новые"))
            {
                tx.Start();

                foreach (RebarContainer container in containers)
                {
                    Parameter par = container.GetParameters("1Пп_Обозначение контейнера").FirstOrDefault();
                    if (par != null)
                    {
                        string oldSheetReference = par.AsString();
                        if (oldSheetReference != null && oldSheetReference.Contains("48/21-6-"))
                        {
                            string newSheetReference = oldSheetReference.Replace("48/21-6-", "66/22-");
                            par.Set(newSheetReference);
                            successContainerCount++;
                        }
                        else failureContainerCount++;
                    }
                    else failureContainerCount++;
                }

                foreach (GroupType group in groups)
                {
                    Parameter par = group.GetParameters("1П_Обозначение").FirstOrDefault();
                    if (par != null)
                    {
                        string oldSheetReference = par.AsString();
                        if (oldSheetReference != null && oldSheetReference.Contains("48/21-6-"))
                        {
                            string newSheetReference = oldSheetReference.Replace("48/21-6-", "66/22-");
                            par.Set(newSheetReference);
                            successGroupCount++;
                        }
                        else failureGroupCount++;
                    }
                    else failureGroupCount++;
                }

                tx.Commit();
            }
            MessageBox.Show("Обработано: " + successContainerCount + " контейнеров,\nНеобработано: " + failureContainerCount + " контейнеров.\n\n" +
                            "Обработано: " + successGroupCount + " групп,\nНеобработано: " + failureGroupCount + " групп.", "RevitOSA");


            return Result.Succeeded;
        }
    }
}
