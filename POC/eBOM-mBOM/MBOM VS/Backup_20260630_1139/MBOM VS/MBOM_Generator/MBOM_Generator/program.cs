using NXOpen;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MBOM_Generator
{
    public class program
    {
        public static void Main()
        {
            MBOM_Generator theMBOM_Generator = null;
            try
            {
                theMBOM_Generator = new MBOM_Generator();
                // The following method shows the dialog immediately
                theMBOM_Generator.Launch();
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                MBOM_Generator.theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            finally
            {
                if (theMBOM_Generator != null)
                    theMBOM_Generator.Dispose();
                theMBOM_Generator = null;
            }
        }
    }
}
