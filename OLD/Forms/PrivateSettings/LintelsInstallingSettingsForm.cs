using Autodesk.Revit.DB;
using RevitOSA.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Form = System.Windows.Forms.Form;

using ComboBox = System.Windows.Forms.ComboBox;
using ModelSettings = RevitOSA.Properties.Modelling;

namespace RevitOSA.Forms.PrivateSettings
{
    public partial class LintelsInstallingSettingsForm : Form
    {
        private Dictionary<string, int> lintelFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> lintelFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> lintelElementBarFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> lintelElementBarFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> lintelElementCornerFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> lintelElementCornerFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> lintelElementRebarFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> lintelElementRebarFamilyDictInversed = new Dictionary<int, string>();

        public LintelsInstallingSettingsForm(Document doc)
        {
            //Поиск элементов для падающих списков
            List<Family> lintelFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                            where elem.Name.StartsWith("105_") && elem.Name.Contains("еремычк") && !elem.Name.Contains("русковые")
                                           select elem as Family).ToList();
            List<Family> lintelElementBarFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                    where elem.Name.StartsWith("105_") && elem.Name.Contains("русковые")
                                                    select elem as Family).ToList();
            List<Family> lintelElementCornerFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                         where elem.Name.StartsWith("105_") && elem.Name.Contains("голок")
                                                         select elem as Family).ToList();
            List<Family> lintelElementRebarFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                       where elem.Name.StartsWith("105_") && elem.Name.Contains("тержень")
                                                       select elem as Family).ToList();

            InitializeComponent();

            //Заполнение падающих списков
            lintelFamilyDict.Add("<нет>", -1);
            lintelFamilyDictInversed.Add(-1, "<нет>");
            comboBox1.Items.Add("<нет>");
            foreach (Family fam in lintelFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                lintelFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                lintelFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox1.Items.Add(fam.Name);
            }

            lintelElementBarFamilyDict.Add("<нет>", -1);
            lintelElementBarFamilyDictInversed.Add(-1, "<нет>");
            comboBox2.Items.Add("<нет>");
            foreach (Family fam in lintelElementBarFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementBarFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementBarFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox2.Items.Add(fam.Name);
            }

            lintelElementCornerFamilyDict.Add("<нет>", -1);
            lintelElementCornerFamilyDictInversed.Add(-1, "<нет>");
            comboBox3.Items.Add("<нет>");
            foreach (Family fam in lintelElementCornerFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementCornerFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementCornerFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox3.Items.Add(fam.Name);
            }

            lintelElementRebarFamilyDict.Add("<нет>", -1);
            lintelElementRebarFamilyDictInversed.Add(-1, "<нет>");
            comboBox4.Items.Add("<нет>");
            foreach (Family fam in lintelElementRebarFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementRebarFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                lintelElementRebarFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox4.Items.Add(fam.Name);
            }

            //Установка значений по умолчанию
            if (lintelFamilyDictInversed.ContainsKey(ModelSettings.Default.lintelFamily_IntId)) comboBox1.SelectedItem = lintelFamilyDictInversed[ModelSettings.Default.lintelFamily_IntId];
            else comboBox1.SelectedItem = "<нет>";

            if (lintelElementBarFamilyDictInversed.ContainsKey(ModelSettings.Default.lintelElementBarFamily_IntId)) comboBox2.SelectedItem = lintelElementBarFamilyDictInversed[ModelSettings.Default.lintelElementBarFamily_IntId];
            else comboBox2.SelectedItem = "<нет>";

            if (lintelElementCornerFamilyDictInversed.ContainsKey(ModelSettings.Default.lintelElementCornerFamily_IntId)) comboBox3.SelectedItem = lintelElementCornerFamilyDictInversed[ModelSettings.Default.lintelElementCornerFamily_IntId];
            else comboBox3.SelectedItem = "<нет>";

            if (lintelElementRebarFamilyDictInversed.ContainsKey(ModelSettings.Default.lintelElementRebarFamily_IntId)) comboBox4.SelectedItem = lintelElementRebarFamilyDictInversed[ModelSettings.Default.lintelElementRebarFamily_IntId];
            else comboBox4.SelectedItem = "<нет>";
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem != null) ModelSettings.Default.lintelFamily_IntId = lintelFamilyDict[comboBox1.SelectedItem.ToString()];
            if (comboBox2.SelectedItem != null) ModelSettings.Default.lintelElementBarFamily_IntId = lintelElementBarFamilyDict[comboBox2.SelectedItem.ToString()];
            if (comboBox3.SelectedItem != null) ModelSettings.Default.lintelElementCornerFamily_IntId = lintelElementCornerFamilyDict[comboBox3.SelectedItem.ToString()];
            if (comboBox4.SelectedItem != null) ModelSettings.Default.lintelElementRebarFamily_IntId = lintelElementRebarFamilyDict[comboBox4.SelectedItem.ToString()];

            ModelSettings.Default.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void ShowToolTipForComboBox(object sender, EventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            int index = comboBox.SelectedIndex;
            if (index != -1) toolTip1.SetToolTip(comboBox, comboBox.SelectedItem.ToString());
        }
    }
}
