using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

using ComboBox = System.Windows.Forms.ComboBox;
using Control = System.Windows.Forms.Control;
using DocSettings = RevitOSA.Properties.Docs;
using DrawSettings = RevitOSA.Properties.Drawings;
using ScheduleSettings = RevitOSA.Properties.Schedules;

namespace RevitOSA.Forms.PrivateSettings
{
    public partial class ViewCreationSettingsForm : System.Windows.Forms.Form
    {
        private Dictionary<string, int> viewSectionTemplateDict;
        private Dictionary<int, string> viewSectionTemplateDictInversed;
        private Dictionary<string, int> viewScheduleTemplateDict;
        private Dictionary<int, string> viewScheduleTemplateDictInversed;
        private Dictionary<string, int> viewFamilyTypeDict;
        private Dictionary<int, string> viewFamilyTypeDictInversed;
        private Dictionary<string, int> graphicsStyleDict;
        private Dictionary<int, string> graphicsStyleDictInversed;
        private Dictionary<string, int> titleBlockTypeDict;
        private Dictionary<int, string> titleBlockTypeDictInversed;


        public ViewCreationSettingsForm(Document doc)
        {
            List<ViewSection> viewSectionTemplates = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSection))
                                           where (elem as ViewSection).IsTemplate
                                           select (elem as ViewSection)).ToList();
            List<ViewSchedule> viewScheduleTemplates = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule))
                                                      where (elem as ViewSchedule).IsTemplate
                                                      select (elem as ViewSchedule)).ToList();
            List<ViewFamilyType> viewFamilyTypes = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType))
                                                    where (elem as ViewFamilyType).ViewFamily == ViewFamily.Detail 
                                                    || (elem as ViewFamilyType).ViewFamily == ViewFamily.Section
                                                    select (elem as ViewFamilyType)).ToList();
            List<GraphicsStyle> graphStyles = (from elem in new FilteredElementCollector(doc).OfClass(typeof(GraphicsStyle))
                                               where (elem as GraphicsStyle).GraphicsStyleCategory.Parent != null
                                               && (elem as GraphicsStyle).GraphicsStyleCategory.Parent.BuiltInCategory == BuiltInCategory.OST_Lines
                                               && elem.Name.StartsWith("1П_")
                                               select elem as GraphicsStyle).ToList();
            List<FamilySymbol> titleBlockTypes = (from elem in new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_TitleBlocks)
                                                  select elem as FamilySymbol).ToList();

            viewSectionTemplateDict = new Dictionary<string, int>();
            viewSectionTemplateDictInversed = new Dictionary<int, string>();
            viewScheduleTemplateDict = new Dictionary<string, int>();
            viewScheduleTemplateDictInversed = new Dictionary<int, string>();
            viewFamilyTypeDict = new Dictionary<string, int>();
            viewFamilyTypeDictInversed = new Dictionary<int, string>();
            graphicsStyleDict = new Dictionary<string, int>();
            graphicsStyleDictInversed = new Dictionary<int, string>();
            titleBlockTypeDict = new Dictionary<string, int>();
            titleBlockTypeDictInversed = new Dictionary<int, string>();

            InitializeComponent();

            viewSectionTemplateDict.Add("<нет>", -1);
            viewSectionTemplateDictInversed.Add(-1, "<нет>");
            viewScheduleTemplateDict.Add("<нет>", -1);
            viewScheduleTemplateDictInversed.Add(-1, "<нет>");
            viewFamilyTypeDict.Add("<нет>", -1);
            viewFamilyTypeDictInversed.Add(-1, "<нет>");
            graphicsStyleDict.Add("<нет>", -1);
            graphicsStyleDictInversed.Add(-1, "<нет>");
            titleBlockTypeDict.Add("<нет>", -1);
            titleBlockTypeDictInversed.Add(-1, "<нет>");
            comboBox1.Items.Add("<нет>");
            comboBox2.Items.Add("<нет>");
            comboBox3.Items.Add("<нет>");
            comboBox4.Items.Add("<нет>");
            comboBox5.Items.Add("<нет>");
            comboBox6.Items.Add("<нет>");
            comboBox7.Items.Add("<нет>");
            comboBox8.Items.Add("<нет>");
            comboBox9.Items.Add("<нет>");
            comboBox11.Items.Add("<нет>");
            comboBox10.Items.Add("<нет>");

            foreach (ViewSection template in viewSectionTemplates)
            {
#pragma warning disable CS0618 // Тип или член устарел
                viewSectionTemplateDict.Add(template.Name, template.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                viewSectionTemplateDictInversed.Add(template.Id.IntegerValue, template.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox1.Items.Add(template.Name);
                comboBox3.Items.Add(template.Name);
            }
            foreach (ViewSchedule template in viewScheduleTemplates)
            {
#pragma warning disable CS0618 // Тип или член устарел
                viewScheduleTemplateDict.Add(template.Name, template.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                viewScheduleTemplateDictInversed.Add(template.Id.IntegerValue, template.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox5.Items.Add(template.Name);
                comboBox6.Items.Add(template.Name);
                comboBox7.Items.Add(template.Name);
                comboBox8.Items.Add(template.Name);
                comboBox9.Items.Add(template.Name);
            }
            foreach (ViewFamilyType vft in viewFamilyTypes)
            {
                if (!viewFamilyTypeDict.ContainsKey(vft.Name))
                {
#pragma warning disable CS0618 // Тип или член устарел
                    viewFamilyTypeDict.Add(vft.Name, vft.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                    viewFamilyTypeDictInversed.Add(vft.Id.IntegerValue, vft.Name);
#pragma warning restore CS0618 // Тип или член устарел
                    comboBox2.Items.Add(vft.Name);
                    comboBox4.Items.Add(vft.Name);
                }
            }
            foreach (GraphicsStyle graphStyle in graphStyles)
            {
#pragma warning disable CS0618 // Тип или член устарел
                graphicsStyleDict.Add(graphStyle.Name, graphStyle.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                graphicsStyleDictInversed.Add(graphStyle.Id.IntegerValue, graphStyle.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox11.Items.Add(graphStyle.Name);
            }
            foreach (FamilySymbol titleBlockType in titleBlockTypes)
            {
                string name = titleBlockType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString();
#pragma warning disable CS0618 // Тип или член устарел
                if (!titleBlockTypeDict.Keys.Contains(name))
                {
                    titleBlockTypeDict.Add(name, titleBlockType.Id.IntegerValue);
                    titleBlockTypeDictInversed.Add(titleBlockType.Id.IntegerValue, name);
                }
                    
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел

                
#pragma warning restore CS0618 // Тип или член устарел
                comboBox10.Items.Add(name);
            }

            //Вертикальный разрез
            textBox1.Text = DrawSettings.Default.vertViewSectionOffset_Side.ToString();
            textBox2.Text = DrawSettings.Default.vertViewSectionOffset_Bot.ToString();
            textBox3.Text = DrawSettings.Default.vertViewSectionOffset_Top.ToString();
            textBox4.Text = DrawSettings.Default.vertViewSectionOffset_Front.ToString();
            textBox5.Text = DrawSettings.Default.vertViewSectionOffset_Rear.ToString();
            if (viewSectionTemplateDictInversed.ContainsKey(DrawSettings.Default.vertViewSectionTemplate_IntId)) comboBox1.SelectedItem = viewSectionTemplateDictInversed[DrawSettings.Default.vertViewSectionTemplate_IntId];
            if (viewFamilyTypeDictInversed.ContainsKey(DrawSettings.Default.vertViewSectionType_IntId)) comboBox2.SelectedItem = viewFamilyTypeDictInversed[DrawSettings.Default.vertViewSectionType_IntId];
            checkBox1.Checked = DrawSettings.Default.vertViewSectionAllow_AdjustGrids;
            checkBox2.Checked = DrawSettings.Default.vertViewSectionAllow_CreateCITags;
            checkBox3.Checked = DrawSettings.Default.vertViewSectionAllow_AdjustRebarPresentation;
            checkBox4.Checked = DrawSettings.Default.vertViewSectionAllow_CreateViewBorders;
            checkBox9.Checked = DrawSettings.Default.vertViewSectionAllow_Creation;
            foreach (Control control in groupBox1.Controls) if (control != checkBox9) control.Enabled = checkBox9.Checked;

            //Горизонтальный разрез
            textBox6.Text = DrawSettings.Default.horizViewSectionOffset_Side.ToString();
            textBox7.Text = DrawSettings.Default.horizViewSectionOffset_Bot.ToString();
            textBox8.Text = DrawSettings.Default.horizViewSectionOffset_Top.ToString();
            textBox10.Text = DrawSettings.Default.horizViewSectionOffset_Rear.ToString();
            textBox12.Text = DrawSettings.Default.horizViewSectionOffset_Front1.ToString();
            textBox13.Text = DrawSettings.Default.horizViewSectionOffset_Front2.ToString();
            textBox14.Text = DrawSettings.Default.horizViewSectionOffset_Front3.ToString();
            if (viewSectionTemplateDictInversed.ContainsKey(DrawSettings.Default.horizViewSectionTemplate_IntId)) comboBox3.SelectedItem = viewSectionTemplateDictInversed[DrawSettings.Default.horizViewSectionTemplate_IntId];
            if (viewFamilyTypeDictInversed.ContainsKey(DrawSettings.Default.horizViewSectionType_IntId)) comboBox4.SelectedItem = viewFamilyTypeDictInversed[DrawSettings.Default.horizViewSectionType_IntId];
            checkBox5.Checked = DrawSettings.Default.horizViewSectionAllow_AdjustGrids;
            checkBox6.Checked = DrawSettings.Default.horizViewSectionAllow_CreateCITags;
            checkBox7.Checked = DrawSettings.Default.horizViewSectionAllow_ReplaceGridBubblesByAnnotations;
            checkBox8.Checked = DrawSettings.Default.horizViewSectionAllow_CreateViewBorders;
            checkBox10.Checked = DrawSettings.Default.horizViewSectionAllow_Creation1;
            checkBox11.Checked = DrawSettings.Default.horizViewSectionAllow_Creation2;
            checkBox12.Checked = DrawSettings.Default.horizViewSectionAllow_Creation3;
            bool contolsEnabled = checkBox10.Checked == true || checkBox11.Checked == true || checkBox12.Checked == true;
            foreach (Control control in groupBox2.Controls)
                if (control != checkBox10 && control != checkBox11 && control != checkBox12)
                    control.Enabled = contolsEnabled;

            //Спецификации
            if (viewScheduleTemplateDictInversed.ContainsKey(ScheduleSettings.Default.rebarScheduleTemplate_IntId)) comboBox5.SelectedItem = viewScheduleTemplateDictInversed[ScheduleSettings.Default.rebarScheduleTemplate_IntId];
            else comboBox5.SelectedItem = "<нет>";
            if (viewScheduleTemplateDictInversed.ContainsKey(ScheduleSettings.Default.containerScheduleTemplate_IntId)) comboBox6.SelectedItem = viewScheduleTemplateDictInversed[ScheduleSettings.Default.containerScheduleTemplate_IntId];
            else comboBox6.SelectedItem = "<нет>";
            if (viewScheduleTemplateDictInversed.ContainsKey(ScheduleSettings.Default.ciScheduleTemplate_IntId)) comboBox7.SelectedItem = viewScheduleTemplateDictInversed[ScheduleSettings.Default.ciScheduleTemplate_IntId];
            else comboBox7.SelectedItem = "<нет>";
            if (viewScheduleTemplateDictInversed.ContainsKey(ScheduleSettings.Default.materialScheduleTemplate_IntId)) comboBox8.SelectedItem = viewScheduleTemplateDictInversed[ScheduleSettings.Default.materialScheduleTemplate_IntId];
            else comboBox8.SelectedItem = "<нет>";
            if (viewScheduleTemplateDictInversed.ContainsKey(ScheduleSettings.Default.itemScheduleTemplate_IntId)) comboBox9.SelectedItem = viewScheduleTemplateDictInversed[ScheduleSettings.Default.itemScheduleTemplate_IntId];
            else comboBox9.SelectedItem = "<нет>";
            if (graphicsStyleDictInversed.ContainsKey(ScheduleSettings.Default.scheduleBorderLineStyle_IntId)) comboBox11.SelectedItem = graphicsStyleDictInversed[ScheduleSettings.Default.scheduleBorderLineStyle_IntId];
            else comboBox11.SelectedItem = "<нет>";
            if (comboBox5.SelectedItem.ToString() == "<нет>")
            {
                checkBox13.Checked = false;
                checkBox13.Enabled = false;
            }
            else
            {
                checkBox13.Checked = ScheduleSettings.Default.scheduleAllow_MarkingSimpleLineRebars;
                checkBox13.Enabled = true;
            }

            //Листы
            if (titleBlockTypeDictInversed.ContainsKey(DrawSettings.Default.user_TitleBlockType_IntId)) comboBox10.SelectedItem = titleBlockTypeDictInversed[DrawSettings.Default.user_TitleBlockType_IntId];
            else comboBox10.SelectedItem = "<нет>";

            //Общее
            textBox11.Text = DrawSettings.Default.sheetSetCurrent_Mark;
            textBox9.Text = DocSettings.Default.user_Surname;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            //Вертикальный разрез
            DrawSettings.Default.vertViewSectionOffset_Side = double.Parse(textBox1.Text);
            DrawSettings.Default.vertViewSectionOffset_Bot = double.Parse(textBox2.Text);
            DrawSettings.Default.vertViewSectionOffset_Top = double.Parse(textBox3.Text);
            DrawSettings.Default.vertViewSectionOffset_Front = double.Parse(textBox4.Text);
            DrawSettings.Default.vertViewSectionOffset_Rear = double.Parse(textBox5.Text);
            if (comboBox1.SelectedItem != null) DrawSettings.Default.vertViewSectionTemplate_IntId = viewSectionTemplateDict[comboBox1.SelectedItem.ToString()];
            if (comboBox2.SelectedItem != null) DrawSettings.Default.vertViewSectionType_IntId = viewFamilyTypeDict[comboBox2.SelectedItem.ToString()];
            DrawSettings.Default.vertViewSectionAllow_AdjustGrids = checkBox1.Checked;
            DrawSettings.Default.vertViewSectionAllow_CreateCITags = checkBox2.Checked;
            DrawSettings.Default.vertViewSectionAllow_AdjustRebarPresentation = checkBox3.Checked;
            DrawSettings.Default.vertViewSectionAllow_CreateViewBorders = checkBox4.Checked;
            DrawSettings.Default.vertViewSectionAllow_Creation = checkBox9.Checked;
            //Горизонтальный разрез
            DrawSettings.Default.horizViewSectionOffset_Side = double.Parse(textBox6.Text);
            DrawSettings.Default.horizViewSectionOffset_Bot = double.Parse(textBox7.Text);
            DrawSettings.Default.horizViewSectionOffset_Top = double.Parse(textBox8.Text);
            DrawSettings.Default.horizViewSectionOffset_Rear = double.Parse(textBox10.Text);
            DrawSettings.Default.horizViewSectionOffset_Front1 = double.Parse(textBox12.Text);
            DrawSettings.Default.horizViewSectionOffset_Front2 = double.Parse(textBox13.Text);
            DrawSettings.Default.horizViewSectionOffset_Front3 = double.Parse(textBox14.Text);
            if (comboBox3.SelectedItem != null) DrawSettings.Default.horizViewSectionTemplate_IntId = viewSectionTemplateDict[comboBox3.SelectedItem.ToString()];
            if (comboBox4.SelectedItem != null) DrawSettings.Default.horizViewSectionType_IntId = viewFamilyTypeDict[comboBox4.SelectedItem.ToString()];
            DrawSettings.Default.horizViewSectionAllow_AdjustGrids = checkBox5.Checked;
            DrawSettings.Default.horizViewSectionAllow_CreateCITags = checkBox6.Checked;
            DrawSettings.Default.horizViewSectionAllow_ReplaceGridBubblesByAnnotations = checkBox7.Checked;
            DrawSettings.Default.horizViewSectionAllow_CreateViewBorders = checkBox8.Checked;
            DrawSettings.Default.horizViewSectionAllow_Creation1 = checkBox10.Checked;
            DrawSettings.Default.horizViewSectionAllow_Creation2 = checkBox11.Checked;
            DrawSettings.Default.horizViewSectionAllow_Creation3 = checkBox12.Checked;
            //Спецификации
            if (comboBox5.SelectedItem != null) ScheduleSettings.Default.rebarScheduleTemplate_IntId = viewScheduleTemplateDict[comboBox5.SelectedItem.ToString()];
            if (comboBox6.SelectedItem != null) ScheduleSettings.Default.containerScheduleTemplate_IntId = viewScheduleTemplateDict[comboBox6.SelectedItem.ToString()];
            if (comboBox7.SelectedItem != null) ScheduleSettings.Default.ciScheduleTemplate_IntId = viewScheduleTemplateDict[comboBox7.SelectedItem.ToString()];
            if (comboBox8.SelectedItem != null) ScheduleSettings.Default.materialScheduleTemplate_IntId = viewScheduleTemplateDict[comboBox8.SelectedItem.ToString()];
            if (comboBox9.SelectedItem != null) ScheduleSettings.Default.itemScheduleTemplate_IntId = viewScheduleTemplateDict[comboBox9.SelectedItem.ToString()];
            if (comboBox11.SelectedItem != null) ScheduleSettings.Default.scheduleBorderLineStyle_IntId = graphicsStyleDict[comboBox11.SelectedItem.ToString()];
            ScheduleSettings.Default.scheduleAllow_MarkingSimpleLineRebars = checkBox13.Checked;

            //Лист
            if (comboBox10.SelectedItem != null) DrawSettings.Default.user_TitleBlockType_IntId = titleBlockTypeDict[comboBox10.SelectedItem.ToString()];

            //Общее
            DrawSettings.Default.sheetSetCurrent_Mark = textBox11.Text;
            DocSettings.Default.user_Surname = textBox9.Text;

            DocSettings.Default.Save();
            DrawSettings.Default.Save();
            ScheduleSettings.Default.Save();

            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void AllowIntegerInputOnly(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) &&
                (e.KeyChar != '.'))
            {
                e.Handled = true;
            }
        }
        private void EnableDisableVerticalVSControls(object sender, EventArgs e)
        {
            foreach (Control control in groupBox1.Controls) if (control != checkBox9) control.Enabled = checkBox9.Checked;
        }
        private void EnableDisableHorizonalVSControls(object sender, EventArgs e)
        {
            bool contolsEnabled = checkBox10.Checked == true || checkBox11.Checked == true || checkBox12.Checked == true;
            foreach (Control control in groupBox2.Controls) 
                if (control != checkBox10 && control != checkBox11 && control != checkBox12) 
                    control.Enabled = contolsEnabled;
        }
        private void EnableDisableScheduleMarkingControls(object sender, EventArgs e)
        {
            if (comboBox5.SelectedItem.ToString() == "<нет>")
            {
                checkBox13.Checked = false;
                checkBox13.Enabled = false;
            }
            else checkBox13.Enabled = true;
        }

        private void ShowToolTipForComboBox(object sender, EventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            int index = comboBox.SelectedIndex;
            if (index != -1) toolTip1.SetToolTip(comboBox, comboBox.SelectedItem.ToString());
        }
    }
}
