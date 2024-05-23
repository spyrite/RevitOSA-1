using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using RevitOSA.CoreResponding;
using ricaun.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace RevitOSA.Initialize
{
    [AppLoader]
    public class App : IExternalApplication
    {
        internal static Dictionary<NotificationName, FailureDefinitionId> UserNotificationIds { get; private set; }
        public static readonly string ThisAssemblyPath = Assembly.GetExecutingAssembly().Location;


        public static List<PushButton> InitializeButtons { get; set; }

        private RibbonPanel ribbonPanel;
        public Result OnStartup(UIControlledApplication application)
        {
            ribbonPanel = application.CreatePanel("RevitOSA");
            InitializeButtons = new List<PushButton> 
            {
                ribbonPanel.CreatePushButton<TurnOn>(),
                ribbonPanel.CreatePushButton<TurnOff>()
            };
            InitializeButtons[0].SetLargeImage("Resources/Revit_Off.png");
            InitializeButtons[1].SetLargeImage("Resources/Revit_On.ico");
            InitializeButtons[0].ItemText = "Вкл.";
            InitializeButtons[1].ItemText = "Выкл.";
            InitializeButtons[0].Visible = true;
            InitializeButtons[1].Visible = false;

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            ribbonPanel?.Remove();
            return Result.Succeeded;
        }
    }

    public static class Responder
    {
        public static void RaiseNotification(Document doc, NotificationName notificationName,
            List<ElementId> failingElemIds1, List<ElementId> failingElemIds2)
        {
            FailureMessage fm = new FailureMessage(App.UserNotificationIds[notificationName]);
            if (failingElemIds1 != null && failingElemIds1.Count > 0)
            {
                if (failingElemIds1.Count == 1) fm.SetFailingElement(failingElemIds1.First());
                else fm.SetFailingElements(failingElemIds1);

                if (failingElemIds2 != null && failingElemIds2.Count > 0)
                {
                    if (failingElemIds2.Count == 1) fm.SetAdditionalElement(failingElemIds2.First());
                    else fm.SetFailingElements(failingElemIds2);
                }
            }
            doc.PostFailure(fm);
        }
    }
    public static class Handlers
    {
        internal static void RebarShapesAndContainers(object sender, FamilyLoadingIntoDocumentEventArgs e)
        {
            Document currentDoc = e.Document;
            Family existFam = (from elem in new FilteredElementCollector(currentDoc).OfClass(typeof(Family))
                               where elem.Name == e.FamilyName
#if R2024 || R2025
                               && (elem as Family).FamilyCategory.BuiltInCategory == BuiltInCategory.OST_RebarShape
#else
                               && (BuiltInCategory)(elem as Family).FamilyCategory.Id.IntegerValue == BuiltInCategory.OST_RebarShape
#endif
                               select elem as Family).FirstOrDefault();

            if (existFam != null)
            {
                FilteredElementCollector collector = new FilteredElementCollector(currentDoc).OfClass(typeof(RebarContainer));
                List<RebarContainer> rcs = new List<RebarContainer>();
                foreach (Element elem in collector)
                {
                    RebarContainer rc = elem as RebarContainer;
                    for (int i = 0; i < rc.ItemsCount; i++)
                    {
                        RebarShape shape = currentDoc.GetElement((rc.GetItem(i).RebarShapeId)) as RebarShape;
                        if (shape.Name == e.FamilyName) { rcs.Add(rc); break; }
                    }
                }
                if (rcs.Count > 0)
                {
                    TaskDialogResult result = TaskDialog.Show("ВНИМАНИЕ",
                        "Обновление семейства формы арматурного стержня '" + e.FamilyName + "' приведёт к удалению контейнеров в количестве: " + rcs.Count.ToString() + " шт. Продолжить?",
                        TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No, TaskDialogResult.No);
                    if (result == TaskDialogResult.No) e.Cancel();
                }
            }
        }

        internal static void MoveViewPortLableToTopCenter(object sender, DocumentChangedEventArgs e)
        {
            Document doc = e.GetDocument();
            FilteredElementCollector collector = new FilteredElementCollector(doc, e.GetAddedElementIds()).OfClass(typeof(Viewport));
            if (collector.Count() > 0)
            {
                using (Transaction tx = new Transaction(doc))
                {
                    tx.Start("Корректировка положения заголовка вида на листе");
                    foreach (Element elem in collector)
                    {
                        Viewport vp = elem as Viewport;
                        Outline box = vp.GetBoxOutline();
                        double L = box.MaximumPoint.X - box.MinimumPoint.X;
                        double H = box.MaximumPoint.Y - box.MinimumPoint.Y;
#if R2024 || R2025
                        vp.LabelOffset = new XYZ(L / 2, H / 2, 0);
#endif
                    }
                    tx.Commit();
                }
            }
        }

        /*internal static void RibbonStructureTab_DefaultPanelsVisibility(object sender, ApplicationInitializedEventArgs e)
        {
            ComboBox comboBox = Application.StructureRibbonTabComboBoxes[RibbonTabComboBoxNames.StructureSwitch];
            if (!string.IsNullOrEmpty(Default.structureTab_Switch_Position))
                comboBox.Current = (from item in comboBox.GetItems()
                                    where item.Name == Default.structureTab_Switch_Position
                                    select item).FirstOrDefault();
            else comboBox.Current = comboBox.GetItems().FirstOrDefault();
            RibbonStructureTab_SwitchPanelsVisibility(comboBox, null);
        }*/

        /*internal static void RibbonStructureTab_SwitchPanelsVisibility(object sender, ComboBoxCurrentChangedEventArgs e)
        {
            string itemName;
            if (e != null) itemName = e.NewValue.Name;
            else itemName = (sender as ComboBox).Current.Name;

            switch (itemName)
            {
                case "ComboBox_Switch_Reinforcement":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Drawings":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Transfer":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = false;
                    break;
                case "ComboBox_Switch_Modelling":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = false;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = true;
                    break;
                case "ComboBox_Switch_All":
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab1_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab2_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab3_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab4_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab5_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab6_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab8_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab9_Name].Visible = true;
                    Application.StructureRibbonTabPanels[RibbonPanel_Tab10_Name].Visible = true;
                    break;
            }
            Default.structureTab_Switch_Position = itemName;
            Default.Save();
        }*/
    }

}