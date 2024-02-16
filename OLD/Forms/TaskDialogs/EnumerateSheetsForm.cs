using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitOSA.Executing.Common;
using RevitOSA.FunctionalBase.Drawings;
using RevitOSA.FunctionalBase.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;
using CheckBox = System.Windows.Forms.CheckBox;
using Form = System.Windows.Forms.Form;

using DrawSettings = RevitOSA.Properties.Drawings;
using TextBox = System.Windows.Forms.TextBox;

namespace RevitOSA.Forms.TaskDialogs
{
    public partial class EnumerateSheetsForm : Form
    {
        public EnumerateSheetsForm(InputData inputData)
        {
            List<ViewSheet> sheets = (from id in inputData.SelectedElemIds
                                      where inputData.Doc.GetElement(id) is ViewSheet
                                      select inputData.Doc.GetElement(id) as ViewSheet).ToList();
            string sheetSetMark = null;
            if (sheets.Count > 0) sheetSetMark = SheetTools.GetSheetSetMarkOrPrefix(sheets.First());

            InitializeComponent();

            textBox2.Text = sheetSetMark;
            textBox3.Text = SheetEnumerator.NumberPrefix;
            checkBox1.Checked = DrawSettings.Default.sheetNumeration_PrefixEqualsSheetSet;
            TextBox3_TextChanged(textBox3, null);

            textBox4.Text = SheetEnumerator.NumberSuffix;
            TextBox4_TextChanged(textBox4, null);
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            //Проверка вводных
            bool condition = !string.IsNullOrEmpty(textBox1.Text) && !textBox1.Text.Contains('.') && int.Parse(textBox1.Text) > 0;

            if (condition)
            {
                SheetEnumerator.StartNumber = int.Parse(textBox1.Text);
                SheetEnumerator.SheetSetName = textBox2.Text;
                if (checkBox1.Checked) SheetEnumerator.NumberPrefix = textBox2.Text;
                else SheetEnumerator.NumberPrefix = textBox3.Text;
                SheetEnumerator.NumberSuffix = textBox4.Text;

                DrawSettings.Default.sheetNumeration_PrefixEqualsSheetSet = checkBox1.Checked;

                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                string message = "Некорректный ввод данных";
                TaskDialog.Show("Ошибка", message, TaskDialogCommonButtons.Retry);
                DialogResult = DialogResult.None;
            }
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
        private void CheckBox1_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox checkBox = (CheckBox)sender;
            if (checkBox.Checked)
            {
                textBox3.Text = textBox2.Text;
                textBox3.Enabled = false;
            }
            else
            {
                textBox3.Enabled = true;
            }
        }
        private void TextBox3_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (!string.IsNullOrEmpty(textBox.Text)) label6.Text = textBox.Text + "-";
            else label6.Text = string.Empty;
        }
        private void TextBox4_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (!string.IsNullOrEmpty(textBox.Text)) label7.Text = "." + textBox.Text;
            else label7.Text = string.Empty;
        }
        private void TextBox2_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (textBox3.Enabled == false) textBox3.Text = textBox.Text;
        }
    }
}
