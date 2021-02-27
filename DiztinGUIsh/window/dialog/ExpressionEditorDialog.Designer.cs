namespace DiztinGUIsh.window.dialog
{
    partial class ExpressionEditorDialog
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.expressionEditor1 = new DiztinGUIsh.window.usercontrols.ExpressionEditor();
            this.SuspendLayout();
            // 
            // expressionEditor1
            // 
            this.expressionEditor1.Location = new System.Drawing.Point(12, 12);
            this.expressionEditor1.Name = "expressionEditor1";
            this.expressionEditor1.Size = new System.Drawing.Size(498, 299);
            this.expressionEditor1.TabIndex = 0;
            // 
            // ExpressionEditorDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(522, 324);
            this.ControlBox = false;
            this.Controls.Add(this.expressionEditor1);
            this.Name = "ExpressionEditorDialog";
            this.ShowInTaskbar = false;
            this.Text = "ExpressionEditorDialog";
            this.ResumeLayout(false);

        }

        #endregion

        private usercontrols.ExpressionEditor expressionEditor1;
    }
}