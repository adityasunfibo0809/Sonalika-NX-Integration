using NXOpen;
using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace GenSeqAI
{
    internal class Program
    {
        [DllImport("lk.dll", EntryPoint = "LicValidModules", CallingConvention = CallingConvention.StdCall)]
        public static extern IntPtr LicValidModules(string filename, string executableName, IntPtr[] moduleNames, int count, out int outCount);

        private static string[] process_module(string[] inputArray, string license_file_name)
        {
            IntPtr[] stringPointers = new IntPtr[inputArray.Length];
            for (int i = 0; i < inputArray.Length; i++)
            {
                stringPointers[i] = Marshal.StringToHGlobalAnsi(inputArray[i]);
            }

            int outCount;
            IntPtr LicValidModulesPtr = LicValidModules(license_file_name + ".lic", "getcid.exe ", stringPointers, inputArray.Length, out outCount);
            string LicValidModulesPtrResult = Marshal.PtrToStringAnsi(LicValidModulesPtr);

            string[] resultArray = new string[outCount];
            IntPtr[] resultStrings = new IntPtr[outCount];

            for (int i = 0; i < outCount; i++)
            {
                resultStrings[i] = Marshal.ReadIntPtr(LicValidModulesPtr, i * IntPtr.Size);
                resultArray[i] = Marshal.PtrToStringAnsi(resultStrings[i]);
            }

            return resultArray;
        }

        public static int Main(string[] args)
        {

            int retValue = 1;
            string moduleName = "GenSeqAI";
            string[] inputArray = new[] { "GenSeqAI", "All" };
            string[] resultArray = process_module(inputArray, moduleName);
            
            if (!resultArray.Contains(moduleName))
            {
                NXOpen.UI.GetUI().NXMessageBox.Show("License Error", NXMessageBox.DialogType.Error, "Invalid License");
                return retValue;
            }

            GenSeqBlockStyler thegenseq_block_styler = new GenSeqBlockStyler();
            try
            {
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

            return 0;
        }
    }
}
