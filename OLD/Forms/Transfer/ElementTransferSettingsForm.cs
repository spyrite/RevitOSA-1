using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Form = System.Windows.Forms.Form;

using ComboBox = System.Windows.Forms.ComboBox;
using ModelSettings = RevitOSA.Properties.Modelling;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace RevitOSA.Forms
{
    public partial class ElementTransferSettingsForm : Form
    {
        private Dictionary<string, int> slabOpeningFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> slabOpeningFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> wallOpeningFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> wallOpeningFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> doorVoidFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> doorVoidFamilyDictInversed = new Dictionary<int, string>();
        private Dictionary<string, int> windowVoidFamilyDict = new Dictionary<string, int>();
        private Dictionary<int, string> windowVoidFamilyDictInversed = new Dictionary<int, string>();

        public ElementTransferSettingsForm(Document doc)
        {
            //Поиск элементов для падающих списков
            List<Family> slabOpeningFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                where elem.Name.StartsWith("232_") && elem.Name.Contains("тверстие")
                                                select elem as Family).ToList();
            List<Family> wallOpeningFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                where elem.Name.StartsWith("231_") && elem.Name.Contains("тверстие")
                                                select elem as Family).ToList();
            List<Family> doorVoidFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                where elem.Name.StartsWith("231_") && elem.Name.Contains("верной про")
                                                select elem as Family).ToList();
            List<Family> windowVoidFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                where elem.Name.StartsWith("231_") && elem.Name.Contains("конный про")
                                                select elem as Family).ToList();

            InitializeComponent();

            //Заполнение падающих списков
            slabOpeningFamilyDict.Add("<не копировать>", -1);
            slabOpeningFamilyDictInversed.Add(-1, "<не копировать>");
            comboBox1.Items.Add("<не копировать>");
            foreach (Family fam in slabOpeningFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                slabOpeningFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                slabOpeningFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox1.Items.Add(fam.Name);
            }

            wallOpeningFamilyDict.Add("<не копировать>", -1);
            wallOpeningFamilyDictInversed.Add(-1, "<не копировать>");
            comboBox2.Items.Add("<не копировать>");
            foreach (Family fam in wallOpeningFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                wallOpeningFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                wallOpeningFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox2.Items.Add(fam.Name);
            }

            doorVoidFamilyDict.Add("<не копировать>", -1);
            doorVoidFamilyDictInversed.Add(-1, "<не копировать>");
            comboBox3.Items.Add("<не копировать>");
            foreach (Family fam in doorVoidFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                doorVoidFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                doorVoidFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox3.Items.Add(fam.Name);
            }

            windowVoidFamilyDict.Add("<не копировать>", -1);
            windowVoidFamilyDictInversed.Add(-1, "<не копировать>");
            comboBox4.Items.Add("<не копировать>");
            foreach (Family fam in windowVoidFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                windowVoidFamilyDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                windowVoidFamilyDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox4.Items.Add(fam.Name);
            }

            //Установка значений по умолчанию
            if (slabOpeningFamilyDictInversed.ContainsKey(ModelSettings.Default.slabOpeningFamily_IntId)) comboBox1.SelectedItem = slabOpeningFamilyDictInversed[ModelSettings.Default.slabOpeningFamily_IntId];
            else comboBox1.SelectedItem = "<не копировать>";

            if (wallOpeningFamilyDictInversed.ContainsKey(ModelSettings.Default.wallOpeningFamily_IntId)) comboBox2.SelectedItem = wallOpeningFamilyDictInversed[ModelSettings.Default.wallOpeningFamily_IntId];
            else comboBox2.SelectedItem = "<не копировать>";

            if (doorVoidFamilyDictInversed.ContainsKey(ModelSettings.Default.doorVoidFamily_IntId)) comboBox3.SelectedItem = doorVoidFamilyDictInversed[ModelSettings.Default.doorVoidFamily_IntId];
            else comboBox3.SelectedItem = "<не копировать>";

            if (windowVoidFamilyDictInversed.ContainsKey(ModelSettings.Default.windowVoidFamily_IntId)) comboBox4.SelectedItem = windowVoidFamilyDictInversed[ModelSettings.Default.windowVoidFamily_IntId];
            else comboBox4.SelectedItem = "<не копировать>";
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem != null) ModelSettings.Default.slabOpeningFamily_IntId = slabOpeningFamilyDict[comboBox1.SelectedItem.ToString()];
            if (comboBox2.SelectedItem != null) ModelSettings.Default.wallOpeningFamily_IntId = wallOpeningFamilyDict[comboBox2.SelectedItem.ToString()];
            if (comboBox3.SelectedItem != null) ModelSettings.Default.doorVoidFamily_IntId = doorVoidFamilyDict[comboBox3.SelectedItem.ToString()];
            if (comboBox4.SelectedItem != null) ModelSettings.Default.windowVoidFamily_IntId = windowVoidFamilyDict[comboBox4.SelectedItem.ToString()];
            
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
