namespace GenSeqAI
{
    partial class progressBarWindow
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
            this.components = new System.ComponentModel.Container();
            this.progressBar = new System.Windows.Forms.ProgressBar();
            this.extractFeaturesLabel = new System.Windows.Forms.Label();
            this.progressPercentage = new System.Windows.Forms.Label();
            this.progressTimer = new System.Windows.Forms.Timer(this.components);
            this.SuspendLayout();
            // 
            // progressBar
            // 
            this.progressBar.BackColor = System.Drawing.Color.DimGray;
            this.progressBar.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(192)))), ((int)(((byte)(0)))));
            this.progressBar.Location = new System.Drawing.Point(39, 72);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(513, 23);
            this.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this.progressBar.TabIndex = 0;
            // 
            // extractFeaturesLabel
            // 
            this.extractFeaturesLabel.AutoSize = true;
            this.extractFeaturesLabel.BackColor = System.Drawing.Color.DimGray;
            this.extractFeaturesLabel.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.extractFeaturesLabel.ForeColor = System.Drawing.Color.White;
            this.extractFeaturesLabel.Location = new System.Drawing.Point(40, 26);
            this.extractFeaturesLabel.Name = "extractFeaturesLabel";
            this.extractFeaturesLabel.Size = new System.Drawing.Size(266, 29);
            this.extractFeaturesLabel.TabIndex = 1;
            this.extractFeaturesLabel.Text = "Extracting Features ...";
            this.extractFeaturesLabel.Click += new System.EventHandler(this.loadingLabel_Click);
            // 
            // progressPercentage
            // 
            this.progressPercentage.AutoSize = true;
            this.progressPercentage.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.progressPercentage.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.progressPercentage.Location = new System.Drawing.Point(43, 115);
            this.progressPercentage.Name = "progressPercentage";
            this.progressPercentage.Size = new System.Drawing.Size(50, 29);
            this.progressPercentage.TabIndex = 2;
            this.progressPercentage.Text = "0%";
            this.progressPercentage.Click += new System.EventHandler(this.label1_Click);
            // 
            // progressTimer
            // 
            this.progressTimer.Interval = 10000;
            this.progressTimer.Tick += new System.EventHandler(this.progressTimer_Tick);
            // 
            // progressBarWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.DimGray;
            this.ClientSize = new System.Drawing.Size(583, 165);
            this.Controls.Add(this.progressPercentage);
            this.Controls.Add(this.extractFeaturesLabel);
            this.Controls.Add(this.progressBar);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "progressBarWindow";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "ProgressBar";
            this.Load += new System.EventHandler(this.progressBarWindow_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.Label extractFeaturesLabel;
        private System.Windows.Forms.Label progressPercentage;
        private System.Windows.Forms.Timer progressTimer;
    }
}