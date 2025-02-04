using Autodesk.Revit.DB;
using RevitOSA.CoreMain.FB;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Form = System.Windows.Forms.Form;
using Autodesk.Revit.UI;
using System.Globalization;
using System.Resources;
using System.Collections;

using DrawSettings = RevitOSA.CoreSettings.Properties.Drawings;
using TextBox = System.Windows.Forms.TextBox;
using System.Reflection.Emit;

#if COMPANY_FP
using RevitOSA.CoreSettings.ResourcesFP;
#else
using RevitOSA.CoreSettings.ResourcesOLP;
#endif

namespace RevitOSA.Forms.TaskDialogs
{
    public partial class HowManySheetsCreateForm : Form
    {
        private List<string> existSheetNumbers;

        public HowManySheetsCreateForm(Document doc)
        {
            existSheetNumbers = (from elem in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet))
                                select (elem as ViewSheet).SheetNumber).ToList();

            ResourceSet allSheetSizes = AllPaperSizesInversed.ResourceManager.GetResourceSet(CultureInfo.CurrentCulture, true, true);

            InitializeComponent();

            textBox5.Text = DrawSettings.Default.sheetSetCurrent_Mark;
            textBox3.Text = SheetDesign.SheetCreator.NewSheetsNumberPrefix;
            checkBox2.Checked = DrawSettings.Default.sheetNumeration_PrefixEqualsSheetSet;
            TextBox3_TextChanged(textBox3, null);

            textBox4.Text = SheetDesign.SheetCreator.NewSheetsNumberSuffix;
            TextBox4_TextChanged(textBox4, null);

            //Заполнение падающего списка форматов листов
            foreach (DictionaryEntry entry in allSheetSizes) comboBox1.Items.Add(entry.Value);
            if (!string.IsNullOrEmpty(SheetDesign.SheetCreator.NewSheetsSize)) comboBox1.SelectedItem = SheetDesign.SheetCreator.NewSheetsSize;
            else comboBox1.SelectedItem = "A3";

            textBox1.Text = SheetDesign.SheetCreator.NewSheetsCount.ToString();
            textBox2.Text = SheetDesign.SheetCreator.NewSheetsStartNumber.ToString();
            checkBox1.Checked = SheetDesign.SheetCreator.NewSheetsPortrait;
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            //Проверка вводных
            bool condition1 = !string.IsNullOrEmpty(textBox1.Text);
            bool condition2 = !string.IsNullOrEmpty(textBox2.Text);
            bool condition3 = DrawSettings.Default.user_TitleBlockType_IntId != -1;

            if (condition1 && condition2 && condition3)
            {
                SheetDesign.SheetCreator.NewSheetNumbers = new List<string>();
                SheetDesign.SheetCreator.FailedSheetNumbers = new List<string>();
                SheetDesign.SheetCreator.NewSheetsSize = comboBox1.SelectedItem.ToString();
                SheetDesign.SheetCreator.NewSheetsPortrait = checkBox1.Checked;
                SheetDesign.SheetCreator.NewSheetsCount = int.Parse(textBox1.Text);
                SheetDesign.SheetCreator.NewSheetsStartNumber = int.Parse(textBox2.Text);
                SheetDesign.SheetCreator.NewSheetsNumberPrefix = textBox3.Text;
                SheetDesign.SheetCreator.NewSheetsNumberSuffix = textBox4.Text;

                string sheetNumber;
                for (int i = 0; i < SheetDesign.SheetCreator.NewSheetsCount; i++)
                {
                    sheetNumber = (SheetDesign.SheetCreator.NewSheetsStartNumber + i).ToString();
                    if (!string.IsNullOrEmpty(SheetDesign.SheetCreator.NewSheetsNumberPrefix))
                        sheetNumber = SheetDesign.SheetCreator.NewSheetsNumberPrefix + "-" + sheetNumber;
                    if (!string.IsNullOrEmpty(SheetDesign.SheetCreator.NewSheetsNumberSuffix))
                        sheetNumber = sheetNumber + "." + SheetDesign.SheetCreator.NewSheetsNumberSuffix;
                    if (!existSheetNumbers.Contains(sheetNumber)) SheetDesign.SheetCreator.NewSheetNumbers.Add(sheetNumber);
                    else SheetDesign.SheetCreator.FailedSheetNumbers.Add(sheetNumber);
                }

                DrawSettings.Default.sheetSetCurrent_Mark = textBox5.Text;

                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                string message = "Некорректный ввод данных";
                if (!condition3) message = "Не задан тип штампа в 'Настройках параметров создания видов'";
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
        private void CheckBox2_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox checkBox = (CheckBox)sender;
            if (checkBox.Checked)
            {
                textBox3.Text = textBox5.Text;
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
            if (!string.IsNullOrEmpty(textBox.Text)) label4.Text = textBox.Text + "-";
            else label4.Text = string.Empty;
        }
        private void TextBox4_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (!string.IsNullOrEmpty(textBox.Text)) label6.Text = "." + textBox.Text;
            else label6.Text = string.Empty;
        }
        private void TextBox5_TextChanged(object sender, EventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (textBox3.Enabled == false) textBox3.Text = textBox.Text;
        }
    }
}
