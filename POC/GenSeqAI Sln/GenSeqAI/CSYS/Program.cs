using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NXOpen;

namespace CSYS
{
    internal class Program
    {
        public static void Main(string[] args)
        {
            GenSeqBlockStyler thegenseq_block_styler = null;
            try
            {
                thegenseq_block_styler = new GenSeqBlockStyler();
                // The following method shows the dialog immediately
                thegenseq_block_styler.Launch();
            }
            catch (Exception ex)
            {
                GenSeqBlockStyler.theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            finally
            {
                if (thegenseq_block_styler != null)
                    thegenseq_block_styler.Dispose();
                thegenseq_block_styler = null;
            }
        }
    }
}
