using System;
using System.Windows.Forms;

namespace GenSeqAI
{
    public partial class progressBarWindow : Form
    {
        public progressBarWindow()
        {
            InitializeComponent();
        }

        private void loadingLabel_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void progressBarWindow_Load(object sender, EventArgs e)
        {

        }

        public void setTimerStatus(bool status)
        {
            progressTimer.Enabled = status;
        }

        public void setProgressLabel(string labelText)
        {
            extractFeaturesLabel.Text = labelText;
        }

        public void setSetpSize(int stepSize)
        {
            progressBar.Step = stepSize;
        }

        public void setInterval(double secs)
        {
            progressTimer.Interval = (int) (1000 * secs);
        }

        public void incrementProgressBar()
        {
            progressBar.PerformStep();
            progressPercentage.Text = progressBar.Value.ToString() + "%";
            if (progressBar.Value >= 100)
            {
                extractFeaturesLabel.Text = "Features Extracted Successfully!";
                this.Close();
            }
        }

        private void progressTimer_Tick(object sender, EventArgs e)
        {
            progressBar.PerformStep();
            if (progressBar.Value >= 100)
            {
                progressPercentage.Text = "100%";
            }
            else
                progressPercentage.Text = string.Format("{0:0}%", progressBar.Value);
        }
    }
}
