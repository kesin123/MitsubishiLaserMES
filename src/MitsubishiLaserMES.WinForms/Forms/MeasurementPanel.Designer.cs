namespace MitsubishiLaserMES.WinForms.Forms
{
    partial class MeasurementPanel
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

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.grpMeasurement = new System.Windows.Forms.GroupBox();
            this.lblSheetCountCaption = new System.Windows.Forms.Label();
            this.numSheetCount = new System.Windows.Forms.NumericUpDown();
            this.lblSheetUnit = new System.Windows.Forms.Label();
            this.lblPointsCaption = new System.Windows.Forms.Label();
            this.lblPoints = new System.Windows.Forms.Label();
            this.lblPointsUnit = new System.Windows.Forms.Label();
            this.pnlCurrentSheet = new System.Windows.Forms.Panel();
            this.lblCurrentSheet = new System.Windows.Forms.Label();
            this.lblCurrentSheetCaption = new System.Windows.Forms.Label();
            this.dgvInput = new System.Windows.Forms.DataGridView();
            this.colInItem = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInMin = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInMax = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnCancelEdit = new System.Windows.Forms.Button();
            this.dgvRecords = new System.Windows.Forms.DataGridView();
            this.colRecSheet = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRecItem = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRecJudge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnRemove = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.grpMeasurement.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSheetCount)).BeginInit();
            this.pnlCurrentSheet.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvInput)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).BeginInit();
            this.SuspendLayout();
            //
            // grpMeasurement
            //
            this.grpMeasurement.Controls.Add(this.lblSheetCountCaption);
            this.grpMeasurement.Controls.Add(this.numSheetCount);
            this.grpMeasurement.Controls.Add(this.lblSheetUnit);
            this.grpMeasurement.Controls.Add(this.lblPointsCaption);
            this.grpMeasurement.Controls.Add(this.lblPoints);
            this.grpMeasurement.Controls.Add(this.lblPointsUnit);
            this.grpMeasurement.Controls.Add(this.pnlCurrentSheet);
            this.grpMeasurement.Controls.Add(this.dgvInput);
            this.grpMeasurement.Controls.Add(this.btnAdd);
            this.grpMeasurement.Controls.Add(this.btnCancelEdit);
            this.grpMeasurement.Controls.Add(this.dgvRecords);
            this.grpMeasurement.Controls.Add(this.btnEdit);
            this.grpMeasurement.Controls.Add(this.btnRemove);
            this.grpMeasurement.Controls.Add(this.lblStatus);
            this.grpMeasurement.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpMeasurement.Location = new System.Drawing.Point(0, 0);
            this.grpMeasurement.Name = "grpMeasurement";
            this.grpMeasurement.Size = new System.Drawing.Size(929, 262);
            this.grpMeasurement.TabIndex = 0;
            this.grpMeasurement.TabStop = false;
            this.grpMeasurement.Text = "量測 (出站時自動上傳 EAP)";
            //
            // lblSheetCountCaption
            //
            this.lblSheetCountCaption.AutoSize = true;
            this.lblSheetCountCaption.Location = new System.Drawing.Point(12, 29);
            this.lblSheetCountCaption.Name = "lblSheetCountCaption";
            this.lblSheetCountCaption.Size = new System.Drawing.Size(74, 19);
            this.lblSheetCountCaption.TabIndex = 0;
            this.lblSheetCountCaption.Text = "量測片數:";
            //
            // numSheetCount
            //
            this.numSheetCount.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.numSheetCount.ForeColor = System.Drawing.Color.Blue;
            this.numSheetCount.Location = new System.Drawing.Point(95, 25);
            this.numSheetCount.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
            this.numSheetCount.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numSheetCount.Name = "numSheetCount";
            this.numSheetCount.Size = new System.Drawing.Size(60, 29);
            this.numSheetCount.TabIndex = 1;
            this.numSheetCount.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.numSheetCount.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // lblSheetUnit
            //
            this.lblSheetUnit.AutoSize = true;
            this.lblSheetUnit.Location = new System.Drawing.Point(160, 29);
            this.lblSheetUnit.Name = "lblSheetUnit";
            this.lblSheetUnit.Size = new System.Drawing.Size(24, 19);
            this.lblSheetUnit.TabIndex = 2;
            this.lblSheetUnit.Text = "片";
            //
            // lblPointsCaption
            //
            this.lblPointsCaption.AutoSize = true;
            this.lblPointsCaption.Location = new System.Drawing.Point(12, 62);
            this.lblPointsCaption.Name = "lblPointsCaption";
            this.lblPointsCaption.Size = new System.Drawing.Size(74, 19);
            this.lblPointsCaption.TabIndex = 3;
            this.lblPointsCaption.Text = "每片量測:";
            //
            // lblPoints
            //
            this.lblPoints.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.lblPoints.ForeColor = System.Drawing.Color.Blue;
            this.lblPoints.Location = new System.Drawing.Point(95, 60);
            this.lblPoints.Name = "lblPoints";
            this.lblPoints.Size = new System.Drawing.Size(60, 24);
            this.lblPoints.TabIndex = 4;
            this.lblPoints.Text = "5";
            this.lblPoints.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblPointsUnit
            //
            this.lblPointsUnit.AutoSize = true;
            this.lblPointsUnit.Location = new System.Drawing.Point(160, 62);
            this.lblPointsUnit.Name = "lblPointsUnit";
            this.lblPointsUnit.Size = new System.Drawing.Size(24, 19);
            this.lblPointsUnit.TabIndex = 5;
            this.lblPointsUnit.Text = "點";
            //
            // pnlCurrentSheet
            //
            this.pnlCurrentSheet.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(250)))), ((int)(((byte)(240)))), ((int)(((byte)(200)))));
            this.pnlCurrentSheet.Controls.Add(this.lblCurrentSheet);
            this.pnlCurrentSheet.Controls.Add(this.lblCurrentSheetCaption);
            this.pnlCurrentSheet.Location = new System.Drawing.Point(12, 92);
            this.pnlCurrentSheet.Name = "pnlCurrentSheet";
            this.pnlCurrentSheet.Size = new System.Drawing.Size(172, 160);
            this.pnlCurrentSheet.TabIndex = 6;
            //
            // lblCurrentSheet
            //
            this.lblCurrentSheet.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblCurrentSheet.Font = new System.Drawing.Font("微軟正黑體", 32F);
            this.lblCurrentSheet.ForeColor = System.Drawing.Color.DarkOrange;
            this.lblCurrentSheet.Location = new System.Drawing.Point(0, 24);
            this.lblCurrentSheet.Name = "lblCurrentSheet";
            this.lblCurrentSheet.Size = new System.Drawing.Size(172, 136);
            this.lblCurrentSheet.TabIndex = 1;
            this.lblCurrentSheet.Text = "1";
            this.lblCurrentSheet.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblCurrentSheetCaption
            //
            this.lblCurrentSheetCaption.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblCurrentSheetCaption.Location = new System.Drawing.Point(0, 0);
            this.lblCurrentSheetCaption.Name = "lblCurrentSheetCaption";
            this.lblCurrentSheetCaption.Size = new System.Drawing.Size(172, 24);
            this.lblCurrentSheetCaption.TabIndex = 0;
            this.lblCurrentSheetCaption.Text = "目前片號";
            this.lblCurrentSheetCaption.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // dgvInput
            //
            this.dgvInput.AllowUserToAddRows = false;
            this.dgvInput.AllowUserToDeleteRows = false;
            this.dgvInput.AllowUserToResizeRows = false;
            this.dgvInput.BackgroundColor = System.Drawing.Color.WhiteSmoke;
            this.dgvInput.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvInput.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colInItem,
            this.colInMin,
            this.colInMax});
            this.dgvInput.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvInput.Location = new System.Drawing.Point(195, 25);
            this.dgvInput.MultiSelect = false;
            this.dgvInput.Name = "dgvInput";
            this.dgvInput.RowHeadersWidth = 24;
            this.dgvInput.RowTemplate.Height = 27;
            this.dgvInput.Size = new System.Drawing.Size(560, 98);
            this.dgvInput.TabIndex = 7;
            //
            // colInItem
            //
            this.colInItem.HeaderText = "項目";
            this.colInItem.Name = "colInItem";
            this.colInItem.ReadOnly = true;
            this.colInItem.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colInItem.Width = 120;
            //
            // colInMin
            //
            this.colInMin.HeaderText = "最小值";
            this.colInMin.Name = "colInMin";
            this.colInMin.ReadOnly = true;
            this.colInMin.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colInMin.Width = 62;
            //
            // colInMax
            //
            this.colInMax.HeaderText = "最大值";
            this.colInMax.Name = "colInMax";
            this.colInMax.ReadOnly = true;
            this.colInMax.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colInMax.Width = 62;
            //
            // btnAdd
            //
            this.btnAdd.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.btnAdd.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAdd.Location = new System.Drawing.Point(765, 25);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(150, 36);
            this.btnAdd.TabIndex = 8;
            this.btnAdd.Text = "新增";
            this.btnAdd.UseVisualStyleBackColor = true;
            //
            // btnCancelEdit
            //
            this.btnCancelEdit.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCancelEdit.Location = new System.Drawing.Point(765, 68);
            this.btnCancelEdit.Name = "btnCancelEdit";
            this.btnCancelEdit.Size = new System.Drawing.Size(150, 36);
            this.btnCancelEdit.TabIndex = 9;
            this.btnCancelEdit.Text = "取消輸入";
            this.btnCancelEdit.UseVisualStyleBackColor = true;
            //
            // dgvRecords
            //
            this.dgvRecords.AllowUserToAddRows = false;
            this.dgvRecords.AllowUserToDeleteRows = false;
            this.dgvRecords.AllowUserToResizeRows = false;
            this.dgvRecords.BackgroundColor = System.Drawing.Color.WhiteSmoke;
            this.dgvRecords.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvRecords.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colRecSheet,
            this.colRecItem,
            this.colRecJudge});
            this.dgvRecords.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvRecords.Location = new System.Drawing.Point(195, 130);
            this.dgvRecords.MultiSelect = false;
            this.dgvRecords.Name = "dgvRecords";
            this.dgvRecords.ReadOnly = true;
            this.dgvRecords.RowHeadersWidth = 24;
            this.dgvRecords.RowTemplate.Height = 25;
            this.dgvRecords.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRecords.Size = new System.Drawing.Size(560, 96);
            this.dgvRecords.TabIndex = 10;
            //
            // colRecSheet
            //
            this.colRecSheet.HeaderText = "片號";
            this.colRecSheet.Name = "colRecSheet";
            this.colRecSheet.ReadOnly = true;
            this.colRecSheet.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRecSheet.Width = 45;
            //
            // colRecItem
            //
            this.colRecItem.HeaderText = "項目";
            this.colRecItem.Name = "colRecItem";
            this.colRecItem.ReadOnly = true;
            this.colRecItem.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRecItem.Width = 110;
            //
            // colRecJudge
            //
            this.colRecJudge.HeaderText = "判定";
            this.colRecJudge.Name = "colRecJudge";
            this.colRecJudge.ReadOnly = true;
            this.colRecJudge.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRecJudge.Width = 45;
            //
            // btnEdit
            //
            this.btnEdit.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnEdit.Location = new System.Drawing.Point(765, 130);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(150, 36);
            this.btnEdit.TabIndex = 11;
            this.btnEdit.Text = "修改";
            this.btnEdit.UseVisualStyleBackColor = true;
            //
            // btnRemove
            //
            this.btnRemove.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemove.Location = new System.Drawing.Point(765, 173);
            this.btnRemove.Name = "btnRemove";
            this.btnRemove.Size = new System.Drawing.Size(150, 36);
            this.btnRemove.TabIndex = 12;
            this.btnRemove.Text = "移除";
            this.btnRemove.UseVisualStyleBackColor = true;
            //
            // lblStatus
            //
            this.lblStatus.BackColor = System.Drawing.Color.LightGoldenrodYellow;
            this.lblStatus.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.lblStatus.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblStatus.Location = new System.Drawing.Point(195, 231);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(720, 24);
            this.lblStatus.TabIndex = 13;
            this.lblStatus.Text = "目前沒有進站工單";
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // MeasurementPanel
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 19F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.grpMeasurement);
            this.Font = new System.Drawing.Font("微軟正黑體", 10F);
            this.Name = "MeasurementPanel";
            this.Size = new System.Drawing.Size(929, 262);
            this.grpMeasurement.ResumeLayout(false);
            this.grpMeasurement.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numSheetCount)).EndInit();
            this.pnlCurrentSheet.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvInput)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox grpMeasurement;
        private System.Windows.Forms.Label lblSheetCountCaption;
        private System.Windows.Forms.NumericUpDown numSheetCount;
        private System.Windows.Forms.Label lblSheetUnit;
        private System.Windows.Forms.Label lblPointsCaption;
        private System.Windows.Forms.Label lblPoints;
        private System.Windows.Forms.Label lblPointsUnit;
        private System.Windows.Forms.Panel pnlCurrentSheet;
        private System.Windows.Forms.Label lblCurrentSheet;
        private System.Windows.Forms.Label lblCurrentSheetCaption;
        private System.Windows.Forms.DataGridView dgvInput;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInItem;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInMin;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInMax;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnCancelEdit;
        private System.Windows.Forms.DataGridView dgvRecords;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRecSheet;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRecItem;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRecJudge;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnRemove;
        private System.Windows.Forms.Label lblStatus;
    }
}
