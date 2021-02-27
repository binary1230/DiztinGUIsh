using System;
using System.Windows.Forms;
using Diz.Core.model;

namespace DiztinGUIsh.window.usercontrols
{
    public partial class ExpressionEditor : UserControl
    {
        private Data data;
        private int romOffset = -1;

        public Data Data
        {
            get => data;
            set
            {
                data = value;
                OnDataUpdated();
            }
        }

        public int RomOffset
        {
            get => romOffset;
            set
            {
                romOffset = value;
                OnDataUpdated();
            }
        }
        private void OnDataUpdated()
        {
            if (data == null || romOffset == -1)
                return;

            exprOriginal.Expression = exprEditable.Expression = Data.GetInstruction(RomOffset);
        }

        public string Expression => exprEditable.Expression;

        public event EventHandler Saved;
        public event EventHandler Cancelled;
        
        // take an expression, return error msg or ""
        public Func<string, string> IsValidExpression
        {
            get => exprEditable.IsValidExpression;
            set => exprEditable.IsValidExpression = value;
        }

        public ExpressionEditor()
        {
            InitializeComponent();

            exprEditable.ExprTextChanged += ExprEditable_ExprTextChanged;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            Saved?.Invoke(null, null);
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Cancelled?.Invoke(null, null);
        }

        private void ExprEditable_ExprTextChanged(object sender, EventArgs e)
        {
            if (sender != exprEditable)
                return;

            UpdateUi();
        }

        private void UpdateUi()
        {
            btnSave.Enabled = exprEditable.ErrorMsg != "";
        }

        private void ExpressionEditor_Load(object sender, EventArgs e)
        {
            exprEditable.EditingEnabled = true;
            exprOriginal.EditingEnabled = false;

            UpdateUi();
        }
    }
}
