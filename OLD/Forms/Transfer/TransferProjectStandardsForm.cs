using Autodesk.Revit.DB;
using RevitOSA.Executing.Common;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Form = System.Windows.Forms.Form;
using View = Autodesk.Revit.DB.View;
using TextBox = System.Windows.Forms.TextBox;

using DocSettings = RevitOSA.Properties.Docs;

namespace RevitOSA.Forms.Transfer
{
    public partial class TransferProjectStandardsForm : Form
    {
        private Autodesk.Revit.ApplicationServices.Application app;
        private Document sourceDoc;
        private Document targetDoc;
        private Dictionary<string, View> sourceDocTemplatesDict;
        private Dictionary<string, FilterElement> sourceDocFiltersDict;
        private List<ElementId> elemIds;

        public TransferProjectStandardsForm(InputData inputData)
        {
            app = inputData.App;
            targetDoc = inputData.Doc;

            InitializeComponent();

            if (!string.IsNullOrEmpty(DocSettings.Default.TransferFile_Path))
            {
                string fileName = DocSettings.Default.TransferFile_Path.Split(Path.DirectorySeparatorChar).Last();
                textBox1.Text = fileName;
            }
            else
            {
                textBox1.Enabled = false;
                textBox1.Text = "<Выберите файл через команду 'Найти файл'>";
            }

            EnableDisableListBoxes();
        }

        private void SubmitForm(object sender, EventArgs e)
        {
            elemIds = new List<ElementId>();
            if (listBox1.Enabled == true)
                foreach (object sel in listBox1.SelectedItems)
                    elemIds.Add(sourceDocTemplatesDict[sel.ToString()].Id);
            if (listBox2.Enabled == true)
                foreach (object sel in listBox2.SelectedItems)
                    elemIds.Add(sourceDocFiltersDict[sel.ToString()].Id);
            if (elemIds.Count > 0)
            {
                CopyPasteOptions cpo = new CopyPasteOptions();
                ElementTransformUtils.CopyElements(sourceDoc, elemIds, targetDoc, Transform.Identity, cpo);
            }

            if (sourceDoc != null && !sourceDoc.IsModified) sourceDoc.Close(false);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelForm(object sender, EventArgs e)
        {
            if (sourceDoc != null && !sourceDoc.IsModified) sourceDoc.Close(false);
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void EnableDisableListBoxes()
        {
            listBox1.Items.Clear();
            listBox2.Items.Clear();

            if (!string.IsNullOrEmpty(DocSettings.Default.TransferFile_Path))
            { 
                sourceDoc = app.OpenDocumentFile(DocSettings.Default.TransferFile_Path);
                
                //Шаблоны видов
                List<View> templates = (from elem in new FilteredElementCollector(sourceDoc).OfClass(typeof(View))
                                                          where (elem as View).IsTemplate
                                                          select (elem as View)).ToList();
                sourceDocTemplatesDict = new Dictionary<string, View>();
                if (templates.Count > 0)
                {
                    listBox1.Enabled = true;
                    button3.Enabled = true;
                    foreach (View template in templates)
                    {
                        sourceDocTemplatesDict.Add(template.Name, template);
                        listBox1.Items.Add(template.Name);
                    }
                }
                else
                {
                    listBox1.Enabled = false;
                    button3.Enabled = false;
                }

                //Фильтры
                List<FilterElement> filters = (from elem in new FilteredElementCollector(sourceDoc).OfClass(typeof(FilterElement))
                                               select(elem as FilterElement)).ToList();
                sourceDocFiltersDict= new Dictionary<string, FilterElement>();
                if (filters.Count > 0)
                {
                    listBox2.Enabled = true;
                    button4.Enabled = true;
                    foreach (FilterElement filter in filters)
                    {
                        if (!sourceDocFiltersDict.ContainsKey(filter.Name))
                        {
                            sourceDocFiltersDict.Add(filter.Name, filter);
                            listBox2.Items.Add(filter.Name);
                        }
                    }
                }
                else
                {
                    listBox2.Enabled = false;
                    button4.Enabled = false;
                }
            }
            else
            {
                sourceDoc = null;
                listBox1.Enabled = false;
                listBox2.Enabled = false;
                button3.Enabled = false;
                button4.Enabled = false;
            }
        }
        private void UnselectInListBox1(object sender, EventArgs e) { listBox1.ClearSelected(); }
        private void UnselectInListBox2(object sender, EventArgs e) { listBox2.ClearSelected(); }
        private void ShowToolTipForTextBox(object sender, EventArgs e)
        {
            TextBox textBox = sender as TextBox;
            toolTip1.SetToolTip(textBox, DocSettings.Default.TransferFile_Path);
        }
    }
}
