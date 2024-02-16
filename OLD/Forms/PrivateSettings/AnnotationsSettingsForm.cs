using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using ComboBox = System.Windows.Forms.ComboBox;
using AnnSettings = RevitOSA.Properties.Annotations;



namespace RevitOSA.Forms.PrivateSettings
{
    public partial class AnnotationsSettingsForm : System.Windows.Forms.Form
    {
        private List<Dictionary<string, int>> annotationTypeDicts = new List<Dictionary<string, int>>
        {
            new Dictionary<string, int>(),
            new Dictionary<string, int>(),
            new Dictionary<string, int>(),
            new Dictionary<string, int>(),
            new Dictionary<string, int>(),
            new Dictionary<string, int>(),
            new Dictionary<string, int>()
        };
        private List<Dictionary<int, string>> annotationTypeDictsInversed = new List<Dictionary<int, string>>
        {
            new Dictionary<int, string>(),
            new Dictionary<int, string>(),
            new Dictionary<int, string>(),
            new Dictionary<int, string>(),
            new Dictionary<int, string>(),
            new Dictionary<int, string>(),
            new Dictionary<int, string>()
        };
        private Dictionary<string, int> linePatternElementDict = new Dictionary<string, int>();
        private Dictionary<int, string> linePatternElementDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> graphicsStyleDict = new Dictionary<string, int>();
        private Dictionary<int, string> graphicsStyleDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> textNoteTypeDict = new Dictionary<string, int>();
        private Dictionary<int, string> textNoteTypeDictInversed = new Dictionary<int, string>();


        public AnnotationsSettingsForm(Document doc)
        {
            //Поиск элементов для падающих списков
            List<string> familyNamePrefixes = new List<string>
            {
                "011_Линия обрыва",
                "030_Обозначение оси",
                "040_Общ_",
                "042_КЖ_Арматура",
                "042_КЖ_Группы закладных деталей (Группы)"
            };
            List<List<FamilySymbol>> annotationTypeSets = new List<List<FamilySymbol>>();
            foreach(string prefix in familyNamePrefixes)
            {
                List<FamilySymbol> annotationTypes = (from sym in new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol))
                                                      where (sym as FamilySymbol).FamilyName.StartsWith(prefix)
                                                      select sym as FamilySymbol).ToList();
                annotationTypeSets.Add(annotationTypes);
            };
            List<MultiReferenceAnnotationType> mraTypes = (from mraType in new FilteredElementCollector(doc).OfClass(typeof(MultiReferenceAnnotationType))
                                                                       where mraType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString().StartsWith("1П_")
                                                                       select mraType as MultiReferenceAnnotationType).ToList();

            List<LinePatternElement> linePatternElems = (from elem in new FilteredElementCollector(doc).OfClass(typeof(LinePatternElement))
                                                         select elem as LinePatternElement).ToList();
            List<GraphicsStyle> graphStyles = (from elem in new FilteredElementCollector(doc).OfClass(typeof(GraphicsStyle))
                                               where (elem as GraphicsStyle).GraphicsStyleCategory.Parent != null 
                                               && (elem as GraphicsStyle).GraphicsStyleCategory.Parent.BuiltInCategory == BuiltInCategory.OST_Lines
                                               && elem.Name.StartsWith("1П_")
                                               select elem as GraphicsStyle).ToList();
            List<TextNoteType> textNoteTypes = new FilteredElementCollector(doc).OfClass(typeof(TextNoteType)).Cast<TextNoteType>().ToList();

            InitializeComponent();

            //Заполнение падающих списков
            List<ComboBox> annComboBoxes = new List<ComboBox> { comboBox3, comboBox4, comboBox5, comboBox6, comboBox9, comboBox7, comboBox8};
            for (int i = 0; i < 5; i++)
            {
                annotationTypeDicts[i].Add("<нет>", -1);
                annotationTypeDictsInversed[i].Add(-1, "<нет>");
                annComboBoxes[i].Items.Add("<нет>");
                List<FamilySymbol> annotationTypes = annotationTypeSets[i];
                foreach (FamilySymbol annotationType in annotationTypes)
                {
                    string name = annotationType.get_Parameter(BuiltInParameter.SYMBOL_FAMILY_AND_TYPE_NAMES_PARAM).AsString();
#pragma warning disable CS0618 // Тип или член устарел
                    annotationTypeDicts[i].Add(name, annotationType.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                    annotationTypeDictsInversed[i].Add(annotationType.Id.IntegerValue, name);
#pragma warning restore CS0618 // Тип или член устарел
                    annComboBoxes[i].Items.Add(name);
                }
            }
            for (int i = 5; i < 7; i++)
            {
                annotationTypeDicts[i].Add("<нет>", -1);
                annotationTypeDictsInversed[i].Add(-1, "<нет>");
                annComboBoxes[i].Items.Add("<нет>");
                foreach (MultiReferenceAnnotationType mraType in mraTypes)
                {
                    string name = mraType.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_NAME).AsString();
#pragma warning disable CS0618 // Тип или член устарел
                    annotationTypeDicts[i].Add(name, mraType.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                    annotationTypeDictsInversed[i].Add(mraType.Id.IntegerValue, name);
#pragma warning restore CS0618 // Тип или член устарел
                    annComboBoxes[i].Items.Add(name);
                }
            }

            linePatternElementDict.Add("<нет>", -1);
            linePatternElementDictInversed.Add(-1, "<нет>");
            comboBox1.Items.Add("<нет>");
            foreach (LinePatternElement linePatternElem in linePatternElems)
            {
#pragma warning disable CS0618 // Тип или член устарел
                linePatternElementDict.Add(linePatternElem.Name, linePatternElem.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                linePatternElementDictInversed.Add(linePatternElem.Id.IntegerValue, linePatternElem.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox1.Items.Add(linePatternElem.Name);
            }

            graphicsStyleDict.Add("<нет>", -1);
            graphicsStyleDictInversed.Add(-1, "<нет>");
            comboBox2.Items.Add("<нет>");
            foreach (GraphicsStyle graphStyle in graphStyles)
            {
#pragma warning disable CS0618 // Тип или член устарел
                graphicsStyleDict.Add(graphStyle.Name, graphStyle.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                graphicsStyleDictInversed.Add(graphStyle.Id.IntegerValue, graphStyle.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox2.Items.Add(graphStyle.Name);
            }

            textNoteTypeDict.Add("<нет>", -1);
            textNoteTypeDictInversed.Add(-1, "<нет>");
            comboBox10.Items.Add("<нет>");
            foreach (TextNoteType textNoteType in textNoteTypes)
            {
#pragma warning disable CS0618 // Тип или член устарел
                textNoteTypeDict.Add(textNoteType.Name, textNoteType.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                textNoteTypeDictInversed.Add(textNoteType.Id.IntegerValue, textNoteType.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox10.Items.Add(textNoteType.Name);
            }

            //Установка значений по умолчанию
            textBox1.Text = AnnSettings.Default.cropLine_a0.ToString();
            textBox2.Text = AnnSettings.Default.cropLine_a1.ToString();
            textBox3.Text = AnnSettings.Default.cropLine_a2.ToString();
            textBox4.Text = AnnSettings.Default.gridTail_l0.ToString();
            textBox5.Text = AnnSettings.Default.ciTagOffset_a0.ToString();
            textBox6.Text = AnnSettings.Default.ciTagOffset_a1.ToString();
            textBox7.Text = AnnSettings.Default.ciTagOffset_a2.ToString();
            if (linePatternElementDictInversed.ContainsKey(AnnSettings.Default.rebarHiddenPattern_IntId)) comboBox1.SelectedItem = linePatternElementDictInversed[AnnSettings.Default.rebarHiddenPattern_IntId];
            else comboBox1.SelectedItem = "<нет>";
            if (graphicsStyleDictInversed.ContainsKey(AnnSettings.Default.rebarBoundLineStyle_IntId)) comboBox2.SelectedItem = graphicsStyleDictInversed[AnnSettings.Default.rebarBoundLineStyle_IntId];
            else comboBox2.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[0].ContainsKey(AnnSettings.Default.cropLineType_IntId)) comboBox3.SelectedItem = annotationTypeDictsInversed[0][AnnSettings.Default.cropLineType_IntId];
            else comboBox3.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[1].ContainsKey(AnnSettings.Default.gridAnnBubbleType_IntId)) comboBox4.SelectedItem = annotationTypeDictsInversed[1][AnnSettings.Default.gridAnnBubbleType_IntId];
            else comboBox4.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[2].ContainsKey(AnnSettings.Default.ciTagType_IntId)) comboBox5.SelectedItem = annotationTypeDictsInversed[2][AnnSettings.Default.ciTagType_IntId];
            else comboBox5.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[4].ContainsKey(AnnSettings.Default.ciGroupTagType_IntId)) comboBox9.SelectedItem = annotationTypeDictsInversed[4][AnnSettings.Default.ciGroupTagType_IntId];
            else comboBox9.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[3].ContainsKey(AnnSettings.Default.rebarTagType_Single_IntId)) comboBox6.SelectedItem = annotationTypeDictsInversed[3][AnnSettings.Default.rebarTagType_Single_IntId];
            else comboBox6.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[5].ContainsKey(AnnSettings.Default.rebarTagType_Arrows1_IntId)) comboBox7.SelectedItem = annotationTypeDictsInversed[5][AnnSettings.Default.rebarTagType_Arrows1_IntId];
            else comboBox7.SelectedItem = "<нет>";
            if (annotationTypeDictsInversed[6].ContainsKey(AnnSettings.Default.rebarTagType_Arrows2_IntId)) comboBox8.SelectedItem = annotationTypeDictsInversed[6][AnnSettings.Default.rebarTagType_Arrows2_IntId];
            else comboBox8.SelectedItem = "<нет>";
            if (textNoteTypeDictInversed.ContainsKey(AnnSettings.Default.textNoteType_IntId)) comboBox10.SelectedItem = textNoteTypeDictInversed[AnnSettings.Default.textNoteType_IntId];
            else comboBox10.SelectedItem = "<нет>";

            checkBox1.Checked = AnnSettings.Default.cropLine_IncludeLinks;
            groupBox6.Enabled = AnnSettings.Default.cropLine_IncludeLinks;

            checkBox2.Checked = AnnSettings.Default.cropLine_ByViewBorders;
            checkBox3.Checked = AnnSettings.Default.cropLine_ByViewBorders_Left;
            checkBox4.Checked = AnnSettings.Default.cropLine_ByViewBorders_Top;
            checkBox5.Checked = AnnSettings.Default.cropLine_ByViewBorders_Right;
            checkBox6.Checked = AnnSettings.Default.cropLine_ByViewBorders_Bottom;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            AnnSettings.Default.cropLine_a0 = double.Parse(textBox1.Text);
            AnnSettings.Default.cropLine_a1 = double.Parse(textBox2.Text);
            AnnSettings.Default.cropLine_a2 = double.Parse(textBox3.Text);
            AnnSettings.Default.gridTail_l0 = double.Parse(textBox4.Text);
            AnnSettings.Default.ciTagOffset_a0 = double.Parse(textBox5.Text);
            AnnSettings.Default.ciTagOffset_a1 = double.Parse(textBox6.Text);
            AnnSettings.Default.ciTagOffset_a2 = double.Parse(textBox7.Text);
            if (comboBox1.SelectedItem != null) AnnSettings.Default.rebarHiddenPattern_IntId = linePatternElementDict[comboBox1.SelectedItem.ToString()];
            if (comboBox2.SelectedItem != null) AnnSettings.Default.rebarBoundLineStyle_IntId = graphicsStyleDict[comboBox2.SelectedItem.ToString()];
            if (comboBox3.SelectedItem != null) AnnSettings.Default.cropLineType_IntId = annotationTypeDicts[0][comboBox3.SelectedItem.ToString()];
            if (comboBox4.SelectedItem != null) AnnSettings.Default.gridAnnBubbleType_IntId = annotationTypeDicts[1][comboBox4.SelectedItem.ToString()];
            if (comboBox5.SelectedItem != null) AnnSettings.Default.ciTagType_IntId = annotationTypeDicts[2][comboBox5.SelectedItem.ToString()];
            if (comboBox9.SelectedItem != null) AnnSettings.Default.ciGroupTagType_IntId = annotationTypeDicts[4][comboBox9.SelectedItem.ToString()];
            if (comboBox6.SelectedItem != null) AnnSettings.Default.rebarTagType_Single_IntId = annotationTypeDicts[3][comboBox6.SelectedItem.ToString()];
            if (comboBox7.SelectedItem != null) AnnSettings.Default.rebarTagType_Arrows1_IntId = annotationTypeDicts[5][comboBox7.SelectedItem.ToString()];
            if (comboBox8.SelectedItem != null) AnnSettings.Default.rebarTagType_Arrows2_IntId = annotationTypeDicts[6][comboBox8.SelectedItem.ToString()];
            if (comboBox10.SelectedItem != null) AnnSettings.Default.textNoteType_IntId = textNoteTypeDict[comboBox10.SelectedItem.ToString()];

            AnnSettings.Default.cropLine_IncludeLinks = checkBox1.Checked;
            AnnSettings.Default.cropLine_ByViewBorders = checkBox2.Checked;
            AnnSettings.Default.cropLine_ByViewBorders_Left = checkBox3.Checked;
            AnnSettings.Default.cropLine_ByViewBorders_Top = checkBox4.Checked;
            AnnSettings.Default.cropLine_ByViewBorders_Right = checkBox5.Checked;
            AnnSettings.Default.cropLine_ByViewBorders_Bottom = checkBox6.Checked;

            AnnSettings.Default.Save();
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

        private void ShowToolTipForComboBox(object sender, EventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            int index = comboBox.SelectedIndex;
            if (index != -1) toolTip1.SetToolTip(comboBox, comboBox.SelectedItem.ToString());
        }

    }
}