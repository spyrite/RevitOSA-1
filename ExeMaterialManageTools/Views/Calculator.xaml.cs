using System;
using System.Windows;
using System.Windows.Controls;


namespace ExeMaterialManageTools.Views
{
    /// <summary>
    /// Логика взаимодействия для MaterialManagerWindow.xaml
    /// </summary>
    public partial class Calculator : Window
    {
        string leftop = "";
        string operation = "";
        string rightop = "";
        bool clear_text = false;

        public Calculator()
        {
            InitializeComponent();
            foreach (UIElement c in LayoutRoot.Children)
            {
                if (c is Button)
                {
                    ((Button)c).Click += Button_Click;
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string s = (string)((Button)e.OriginalSource).Content;
            textBlockAll.Text += s;
            if (Int32.TryParse(s, out _))
            {
                if (clear_text)
                {
                    textBlock.Text = "";
                    clear_text = false;
                    if (operation == "")
                    {
                        rightop = "";
                        leftop = "";
                        textBlockAll.Text = s;
                    }
                }
                textBlock.Text += s;
                if (operation == "") leftop += s;
                else rightop += s;
            }
            else
            {
                clear_text = true;
                if (s == "=")
                {
                    if (leftop == "" || rightop == "")
                    {
                        textBlockAll.Text = textBlockAll.Text.Remove(textBlock.Text.Length-1);
                        return;
                    }
                    Update_RightOp();
                    if (rightop != "")
                    {
                        textBlock.Text = rightop;
                        textBlockAll.Text += rightop;
                    }
                    operation = "";
                }
                else if (s == "CLEAR")
                {
                    leftop = "";
                    rightop = "";
                    operation = "";
                    textBlock.Text = "";
                    textBlockAll.Text = "";
                }
                else
                {
                    if (rightop != "" && leftop != "")
                    {
                        Update_RightOp();
                        leftop = rightop;
                        rightop = "";
                    }
                    if (operation != "") textBlock.Text = leftop;
                    if (textBlock.Text != "На 0 делить нельзя!") operation = s;
                    
                }
            }
        }

        private void Update_RightOp()
        {
            int num1 = Int32.Parse(leftop);
            int num2 = Int32.Parse(rightop);
            switch (operation)
            {
                case "+" :
                    rightop = (num1 + num2).ToString();
                    break;
                case "-" :
                    rightop = (num1 - num2).ToString();
                    break;
                case "*":
                    rightop = (num1 * num2).ToString();
                    break;
                case "/":
                    if (num2 != 0) rightop = (num1 / num2).ToString();
                    else
                    {
                        textBlock.Text = "На 0 делить нельзя!";
                        leftop = "";
                        rightop = "";
                        operation = "";
                    }
                    break;
            }
        }
    }
}
