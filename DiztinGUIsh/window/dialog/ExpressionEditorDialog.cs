using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Diz.Core.model;

namespace DiztinGUIsh.window.dialog
{
    public partial class ExpressionEditorDialog : Form
    {
        public ExpressionEditorDialog(Data data, int romOffset)
        {
            InitializeComponent();

            expressionEditor1.Cancelled += ExpressionEditor1_Cancelled;
            expressionEditor1.Saved += ExpressionEditor1OnSaved;
            expressionEditor1.IsValidExpression = IsValidExpression;
            expressionEditor1.Data = data;
            expressionEditor1.RomOffset = romOffset;
        }

        private string IsValidExpression(string arg)
        {
            return "";
        }

        private void ExpressionEditor1OnSaved(object sender, EventArgs e)
        {
            
        }

        private void ExpressionEditor1_Cancelled(object sender, EventArgs e)
        {
            
        }
    }
}
