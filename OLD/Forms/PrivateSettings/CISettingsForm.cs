using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

using ComboBox = System.Windows.Forms.ComboBox;
using ReinfSettings = RevitOSA.Properties.Reinforcement;
using Form = System.Windows.Forms.Form;

namespace RevitOSA.Forms.PrivateSettings
{
    public partial class CISettingsForm : Form
    {
        private Dictionary<string, int> ciFamiliesDict;
        private Dictionary<int, string> ciFamiliesDictInversed;

        public CISettingsForm(Document doc)
        {
            List<Family> ciFamilies = (from elem in new FilteredElementCollector(doc).OfClass(typeof(Family))
                                                      where (elem as Family).Name.StartsWith("220_")
                                                      select (elem as Family)).ToList();

            ciFamiliesDict = new Dictionary<string, int>();
            ciFamiliesDictInversed = new Dictionary<int, string>();

            InitializeComponent();

            ciFamiliesDict.Add("<нет>", -1);
            ciFamiliesDictInversed.Add(-1, "<нет>");
            comboBox1.Items.Add("<нет>");

            foreach (Family fam in ciFamilies)
            {
#pragma warning disable CS0618 // Тип или член устарел
                ciFamiliesDict.Add(fam.Name, fam.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                ciFamiliesDictInversed.Add(fam.Id.IntegerValue, fam.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox1.Items.Add(fam.Name);
            }

            //Установка значений по умолчанию
            if (ciFamiliesDictInversed.ContainsKey(ReinfSettings.Default.ci_Family_IntId)) comboBox1.SelectedItem = ciFamiliesDictInversed[ReinfSettings.Default.ci_Family_IntId];
            else comboBox1.SelectedItem = "<нет>";
            textBox2.Text = ReinfSettings.Default.ci_Step.ToString();
            textBox3.Text = ReinfSettings.Default.ci_BottomAlign.ToString();
            textBox4.Text = ReinfSettings.Default.ci_ConcreteCatchAccuracy.ToString();
            textBox1.Text = ReinfSettings.Default.ci_SmallWallAccuracy.ToString();
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem != null) ReinfSettings.Default.ci_Family_IntId = ciFamiliesDict[comboBox1.SelectedItem.ToString()];
            ReinfSettings.Default.ci_Step = double.Parse(textBox2.Text);
            ReinfSettings.Default.ci_BottomAlign = double.Parse(textBox3.Text);
            ReinfSettings.Default.ci_ConcreteCatchAccuracy = double.Parse(textBox4.Text);
            ReinfSettings.Default.ci_SmallWallAccuracy = double.Parse(textBox1.Text);

            ReinfSettings.Default.Save();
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
