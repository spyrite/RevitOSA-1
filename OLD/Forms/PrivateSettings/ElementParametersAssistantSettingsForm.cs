using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using static RevitOSA.Properties.ElementParametersAssistant;

using Form = System.Windows.Forms.Form;
using ComboBox = System.Windows.Forms.ComboBox;
using DrawSettings = RevitOSA.Properties.Drawings;

namespace RevitOSA.Forms.PrivateSettings
{
    public partial class ElementParametersAssistantSettingsForm : Form
    {
        private Dictionary<string, int> worksetsDict;
        private Dictionary<int, string> worksetsDictInversed;
        private Dictionary<string, int> phasesDict;
        private Dictionary<int, string> phasesDictInversed;

        public ElementParametersAssistantSettingsForm(Document doc)
        {
            List<Workset> worksets = (from workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset)
                                          select workset).ToList();
            List<Phase> phases = (from phase in doc.Phases.Cast<Phase>()
                                  select phase).ToList();

            worksetsDict = new Dictionary<string, int>();
            worksetsDictInversed = new Dictionary<int, string>();
            phasesDict = new Dictionary<string, int>();
            phasesDictInversed = new Dictionary<int, string>();

            InitializeComponent();

            worksetsDict.Add("<будет унаследовано с хоста>", -1);
            worksetsDictInversed.Add(-1, "<будет унаследовано с хоста>");
            phasesDict.Add("<будет унаследовано с хоста>", -1);
            phasesDictInversed.Add(-1, "<будет унаследовано с хоста>");
            comboBox1.Items.Add("<будет унаследовано с хоста>");
            comboBox2.Items.Add("<будет унаследовано с хоста>");

            foreach (Workset workset in worksets)
            {
                worksetsDict.Add(workset.Name, workset.Id.IntegerValue);
                worksetsDictInversed.Add(workset.Id.IntegerValue, workset.Name);
                comboBox1.Items.Add(workset.Name);
            }
            foreach (Phase phase in phases)
            {
#pragma warning disable CS0618 // Тип или член устарел
                phasesDict.Add(phase.Name, phase.Id.IntegerValue);
#pragma warning restore CS0618 // Тип или член устарел
#pragma warning disable CS0618 // Тип или член устарел
                phasesDictInversed.Add(phase.Id.IntegerValue, phase.Name);
#pragma warning restore CS0618 // Тип или член устарел
                comboBox2.Items.Add(phase.Name);
            }

            //Установка значений по умолчанию
            checkBox1.Checked = Default.bip_Identity_Workset_AllowToSetValue;
            checkBox2.Checked = Default.bip_Phases_PhaseCreated_AllowToSetValue;
            checkBox3.Checked = Default.p_Identity_Section_AllowToSetValue;
            checkBox4.Checked = Default.p_Identity_Zone_AllowToSetValue;
            checkBox5.Checked = Default.p_Mark_Construction_AllowToSetValue;
            checkBox6.Checked = Default.p_Identity_Name_AllowToSetValue;
            checkBox7.Checked = Default.p_Identity_MainElement_AllowToSetValue;
            checkBox16.Checked = Default.pp_StandartItem_AllowToSetValue;
            checkBox19.Checked = Default.p_Identity_Level_AllowToSetValue;
            checkBox21.Checked = Default.pp_Number_OfLevel_AllowToSetValue;
            checkBox23.Checked = Default.p_Dims_Elevation_AllowToSetValue;
            checkBox24.Checked = Default.pp_Number_OfCol_AllowToSetValue;

            checkBox8.Checked = Default.bip_Identity_Workset_EnableDefaultValue;
            checkBox9.Checked = Default.bip_Phases_PhaseCreated_EnableDefaultValue;
            checkBox10.Checked = Default.p_Identity_Section_EnableDefaultValue;
            checkBox11.Checked = Default.p_Identity_Zone_EnableDefaultValue;
            checkBox12.Checked = Default.p_Mark_Construction_EnableDefaultValue;
            checkBox13.Checked = Default.p_Identity_Name_EnableDefaultValue;
            checkBox14.Checked = Default.p_Identity_MainElement_EnableDefaultValue;
            checkBox18.Checked = Default.pp_StandartItem_EnableDefaultValue;
            checkBox20.Checked = Default.p_Identity_Level_EnableDefaultValue;
            checkBox22.Checked = Default.pp_Number_OfLevel_EnableDefaultValue;
            checkBox25.Checked = Default.pp_Number_OfCol_EnableDefaultValue;


            if (worksetsDictInversed.ContainsKey(Default.bip_Identity_Workset_DefaultValue)) comboBox1.SelectedItem = worksetsDictInversed[Default.bip_Identity_Workset_DefaultValue];
            if (phasesDictInversed.ContainsKey(Default.bip_Phases_PhaseCreated_DefaultValue)) comboBox2.SelectedItem = phasesDictInversed[Default.bip_Phases_PhaseCreated_DefaultValue];
            textBox1.Text = Default.p_Identity_Section_DefaultValue;
            textBox2.Text = Default.p_Identity_Zone_DefaultValue;
            textBox3.Text = Default.p_Mark_Construction_DefaultValue;
            textBox4.Text = Default.p_Identity_Name_DefaultValue;
            checkBox15.Checked = Default.p_Identity_MainElement_DefaultValue;
            checkBox17.Checked = Default.pp_StandartItem_DefaultValue;
            textBox5.Text = Default.p_Identity_Level_DefaultValue;
            textBox6.Text = Default.pp_Number_OfLevel_DefaultValue.ToString();
            textBox7.Text = Default.pp_Number_OfCol_DefaultValue.ToString();


            checkBox8_CheckedChanged(checkBox8, null);
            checkBox9_CheckedChanged(checkBox9, null);
            checkBox10_CheckedChanged(checkBox10, null);
            checkBox11_CheckedChanged(checkBox11, null);
            checkBox12_CheckedChanged(checkBox12, null);
            checkBox13_CheckedChanged(checkBox13, null);
            checkBox14_CheckedChanged(checkBox14, null);
            checkBox17_CheckedChanged(checkBox17, null);
            checkBox20_CheckedChanged(checkBox20, null);
            checkBox22_CheckedChanged(checkBox22, null);
            checkBox25_CheckedChanged(checkBox25, null);
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            Default.bip_Identity_Workset_AllowToSetValue = checkBox1.Checked;
            Default.bip_Phases_PhaseCreated_AllowToSetValue = checkBox2.Checked;
            Default.p_Identity_Section_AllowToSetValue = checkBox3.Checked;
            Default.p_Identity_Zone_AllowToSetValue = checkBox4.Checked;
            Default.p_Mark_Construction_AllowToSetValue = checkBox5.Checked;
            Default.p_Identity_Name_AllowToSetValue = checkBox6.Checked;
            Default.p_Identity_MainElement_AllowToSetValue = checkBox7.Checked;
            Default.pp_StandartItem_AllowToSetValue = checkBox16.Checked;
            Default.p_Identity_Level_AllowToSetValue = checkBox19.Checked;
            Default.pp_Number_OfLevel_AllowToSetValue = checkBox21.Checked;
            Default.p_Dims_Elevation_AllowToSetValue = checkBox23.Checked;
            Default.pp_Number_OfCol_AllowToSetValue = checkBox24.Checked;

            Default.bip_Identity_Workset_EnableDefaultValue = checkBox8.Checked;
            Default.bip_Phases_PhaseCreated_EnableDefaultValue = checkBox9.Checked;
            Default.p_Identity_Section_EnableDefaultValue = checkBox10.Checked;
            Default.p_Identity_Zone_EnableDefaultValue = checkBox11.Checked;
            Default.p_Mark_Construction_EnableDefaultValue = checkBox12.Checked;
            Default.p_Identity_Name_EnableDefaultValue = checkBox13.Checked;
            Default.p_Identity_MainElement_EnableDefaultValue = checkBox14.Checked;
            Default.pp_StandartItem_EnableDefaultValue = checkBox17.Checked;
            Default.p_Identity_Level_EnableDefaultValue = checkBox20.Checked;
            Default.pp_Number_OfLevel_EnableDefaultValue = checkBox22.Checked;
            Default.pp_Number_OfCol_EnableDefaultValue = checkBox25.Checked;

            if (comboBox1.SelectedItem != null) Default.bip_Identity_Workset_DefaultValue = worksetsDict[comboBox1.SelectedItem.ToString()];
            if (comboBox2.SelectedItem != null) Default.bip_Phases_PhaseCreated_DefaultValue = phasesDict[comboBox2.SelectedItem.ToString()];
            Default.p_Identity_Section_DefaultValue = textBox1.Text;
            Default.p_Identity_Zone_DefaultValue = textBox2.Text;
            Default.p_Mark_Construction_DefaultValue = textBox3.Text;
            Default.p_Identity_Name_DefaultValue = textBox4.Text;
            Default.p_Identity_MainElement_DefaultValue = checkBox15.Checked;
            Default.pp_StandartItem_DefaultValue = checkBox18.Checked;
            Default.p_Identity_Level_DefaultValue = textBox5.Text;
            Default.pp_Number_OfLevel_DefaultValue = int.Parse(textBox6.Text);
            Default.pp_Number_OfCol_DefaultValue = int.Parse(textBox7.Text);


            Default.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void checkBox8_CheckedChanged(object sender, EventArgs e) 
        {
            comboBox1.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox9_CheckedChanged(object sender, EventArgs e)
        {
            comboBox2.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox10_CheckedChanged(object sender, EventArgs e)
        {
            textBox1.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox11_CheckedChanged(object sender, EventArgs e)
        {
            textBox2.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox12_CheckedChanged(object sender, EventArgs e)
        {
            textBox3.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox13_CheckedChanged(object sender, EventArgs e)
        {
            textBox4.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox14_CheckedChanged(object sender, EventArgs e)
        {
            checkBox15.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox17_CheckedChanged(object sender, EventArgs e)
        {
            checkBox18.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox20_CheckedChanged(object sender, EventArgs e)
        {
            textBox5.Enabled = (sender as CheckBox).Checked;
        }
        private void checkBox22_CheckedChanged(object sender, EventArgs e)
        {
            textBox6.Enabled = (sender as CheckBox).Checked;
        }
        private void ShowToolTipForComboBox(object sender, EventArgs e)
        {
            ComboBox comboBox = sender as ComboBox;
            int index = comboBox.SelectedIndex;
            if (index != -1) toolTip1.SetToolTip(comboBox, comboBox.SelectedItem.ToString());
        }

        private void AllowIntegerInputOnly(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void checkBox25_CheckedChanged(object sender, EventArgs e)
        {
            textBox7.Enabled = (sender as CheckBox).Checked;
        }
    }
}
