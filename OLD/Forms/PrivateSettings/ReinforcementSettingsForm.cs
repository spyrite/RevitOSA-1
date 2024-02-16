using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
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
using ComboBox = System.Windows.Forms.ComboBox;
using Form = System.Windows.Forms.Form;
using ReinfSettings = RevitOSA.Properties.Reinforcement;

namespace RevitOSA.Forms
{
    public partial class ReinforcementSettingsForm : Form
    {
        private Dictionary<string, int> rebarBarTypesDict;
        private Dictionary<int, string> rebarBarTypesDictInversed;
        private List<string> rClassNames = new List<string> { "A240", "A400", "A500" };

        public ReinforcementSettingsForm(Document doc)
        {
            List<RebarBarType> rebarBarTypes = (from elem in new FilteredElementCollector(doc).OfClass(typeof(RebarBarType))
                                               select (elem as RebarBarType)).ToList();

            rebarBarTypes = rebarBarTypes.OrderBy(rebarBarType => rebarBarType.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString()).ToList();

            rebarBarTypesDict = new Dictionary<string, int>();
            rebarBarTypesDictInversed = new Dictionary<int, string>();

            InitializeComponent();

            foreach (string rClassName in rClassNames) comboBox01.Items.Add(rClassName);

            rebarBarTypesDict.Add("<нет>", -1);
            rebarBarTypesDictInversed.Add(-1, "<нет>");
            List<ComboBox> comboBoxes = new List<ComboBox> { comboBox11, comboBox12, comboBox21, comboBox22, comboBox23, comboBox31, comboBox32, comboBox41 };
            foreach (ComboBox comboBox in comboBoxes) comboBox.Items.Add("<нет>");

            foreach (RebarBarType rebarBarType in rebarBarTypes)
            {
                string rebarBarTypeName = rebarBarType.get_Parameter(BuiltInParameter.SYMBOL_NAME_PARAM).AsString();
#pragma warning disable CS0618 // Тип или член устарел
                rebarBarTypesDict.Add(rebarBarTypeName, rebarBarType.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                rebarBarTypesDictInversed.Add(rebarBarType.Id.IntegerValue, rebarBarTypeName);
#pragma warning restore CS0618 // Тип или член устарел
                foreach (ComboBox comboBox in comboBoxes) comboBox.Items.Add(rebarBarTypeName);
            }

            //Установка значений по умолчанию
            //Общее
            if (rClassNames.Contains(ReinfSettings.Default.reinf_RClass)) comboBox01.SelectedItem = ReinfSettings.Default.reinf_RClass;
            
            //Для обрамлений отверстий
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Voids_X_Type_IntId)) comboBox11.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Voids_X_Type_IntId];
            else comboBox11.SelectedItem = "<нет>";
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Voids_Y_Type_IntId)) comboBox12.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Voids_Y_Type_IntId];
            else comboBox12.SelectedItem = "<нет>";
            textBox11.Text = ReinfSettings.Default.reinf_Voids_X_Step.ToString();
            textBox12.Text = ReinfSettings.Default.reinf_Voids_Y_Step.ToString();
            textBox13.Text = ReinfSettings.Default.reinf_Voids_X_N.ToString();
            textBox14.Text = ReinfSettings.Default.reinf_Voids_Y_N.ToString();

            //Для стен
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Walls_X_Type_IntId)) comboBox21.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Walls_X_Type_IntId];
            else comboBox21.SelectedItem = "<нет>";
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Walls_Y_Type_IntId)) comboBox22.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Walls_X_Type_IntId];
            else comboBox22.SelectedItem = "<нет>";
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Studs_Type_IntId)) comboBox23.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Studs_Type_IntId];
            else comboBox23.SelectedItem = "<нет>";
            textBox21.Text = ReinfSettings.Default.reinf_Walls_X_Bottom_CenterAlign.ToString();
            textBox22.Text = ReinfSettings.Default.reinf_Walls_X_Center_PreCenterAlign.ToString();
            textBox23.Text = ReinfSettings.Default.reinf_Walls_Y_Edge_CenterAlign.ToString();
            textBox24.Text = ReinfSettings.Default.reinf_Walls_RebarCover_Edge.ToString();
            textBox25.Text = ReinfSettings.Default.reinf_Walls_Y_Edge_Step.ToString();
            textBox26.Text = ReinfSettings.Default.reinf_Studs_Step.ToString();
            textBox27.Text = ReinfSettings.Default.reinf_Walls_X_Step.ToString();
            textBox28.Text = ReinfSettings.Default.reinf_Walls_Y_Step.ToString();

            //Для колонн
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Columns_Y_Type_IntId)) comboBox31.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Columns_Y_Type_IntId];
            else comboBox31.SelectedItem = "<нет>";
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId)) comboBox32.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId];
            else comboBox32.SelectedItem = "<нет>";
            textBox31.Text = ReinfSettings.Default.reinf_Columns_Y_Edge_CenterAlign.ToString();
            textBox32.Text = ReinfSettings.Default.reinf_Columns_Stirrup_Step.ToString();

            //Для балок
            if (rebarBarTypesDictInversed.ContainsKey(ReinfSettings.Default.reinf_Beam_Stirrup_Type_IntId)) comboBox41.SelectedItem = rebarBarTypesDictInversed[ReinfSettings.Default.reinf_Beam_Stirrup_Type_IntId];
            else comboBox41.SelectedItem = "<нет>";
            textBox41.Text = ReinfSettings.Default.reinf_Beams_Stirrup_Step.ToString();
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            //Общее
            if (comboBox01.SelectedItem != null) ReinfSettings.Default.reinf_RClass = ReinfSettings.Default.reinf_RClass;
            
            //Для обрамлений отверстий
            if (comboBox11.SelectedItem != null) ReinfSettings.Default.reinf_Voids_X_Type_IntId = rebarBarTypesDict[comboBox11.SelectedItem.ToString()];
            if (comboBox12.SelectedItem != null) ReinfSettings.Default.reinf_Voids_Y_Type_IntId = rebarBarTypesDict[comboBox12.SelectedItem.ToString()];
            ReinfSettings.Default.reinf_Voids_X_Step = double.Parse(textBox11.Text);
            ReinfSettings.Default.reinf_Voids_Y_Step = double.Parse(textBox12.Text);
            ReinfSettings.Default.reinf_Voids_X_N = int.Parse(textBox13.Text);
            ReinfSettings.Default.reinf_Voids_Y_N = int.Parse(textBox14.Text);

            //Для стен
            if (comboBox21.SelectedItem != null) ReinfSettings.Default.reinf_Walls_X_Type_IntId = rebarBarTypesDict[comboBox21.SelectedItem.ToString()];
            if (comboBox22.SelectedItem != null) ReinfSettings.Default.reinf_Walls_Y_Type_IntId = rebarBarTypesDict[comboBox22.SelectedItem.ToString()];
            if (comboBox23.SelectedItem != null) ReinfSettings.Default.reinf_Studs_Type_IntId = rebarBarTypesDict[comboBox23.SelectedItem.ToString()];
            ReinfSettings.Default.reinf_Walls_X_Bottom_CenterAlign = double.Parse(textBox21.Text);
            ReinfSettings.Default.reinf_Walls_X_Center_PreCenterAlign = double.Parse(textBox22.Text);
            ReinfSettings.Default.reinf_Walls_Y_Edge_CenterAlign = double.Parse(textBox23.Text);
            ReinfSettings.Default.reinf_Walls_RebarCover_Edge = double.Parse(textBox24.Text);
            ReinfSettings.Default.reinf_Walls_Y_Edge_Step = double.Parse(textBox25.Text);
            ReinfSettings.Default.reinf_Studs_Step = double.Parse(textBox26.Text);
            ReinfSettings.Default.reinf_Walls_X_Step = double.Parse(textBox27.Text);
            ReinfSettings.Default.reinf_Walls_Y_Step = double.Parse(textBox28.Text);

            //Для колонн
            if (comboBox31.SelectedItem != null) ReinfSettings.Default.reinf_Columns_Y_Type_IntId = rebarBarTypesDict[comboBox31.SelectedItem.ToString()];
            if (comboBox32.SelectedItem != null) ReinfSettings.Default.reinf_Columns_Stirrup_Type_IntId = rebarBarTypesDict[comboBox32.SelectedItem.ToString()];
            ReinfSettings.Default.reinf_Columns_Y_Edge_CenterAlign = double.Parse(textBox31.Text);
            ReinfSettings.Default.reinf_Columns_Stirrup_Step = double.Parse(textBox32.Text);

            //Для балок
            if (comboBox41.SelectedItem != null) ReinfSettings.Default.reinf_Beam_Stirrup_Type_IntId = rebarBarTypesDict[comboBox41.SelectedItem.ToString()];
            ReinfSettings.Default.reinf_Beams_Stirrup_Step = double.Parse(textBox41.Text);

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
