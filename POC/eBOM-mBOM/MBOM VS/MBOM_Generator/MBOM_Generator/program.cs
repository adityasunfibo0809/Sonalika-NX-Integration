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
            bool runPlanning = false;
            try
            {
                theMBOM_Generator = new MBOM_Generator();
                // The following method shows the dialog immediately
                theMBOM_Generator.Launch();
                runPlanning = theMBOM_Generator.RunProcessPlanning;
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
            }

            if (runPlanning)
            {
                try
                {
                    System.Reflection.Assembly activeAssembly = System.Reflection.Assembly.GetExecutingAssembly();
                    string execDir = System.IO.Path.GetDirectoryName(activeAssembly.Location);
                    string targetDll = System.IO.Path.Combine(execDir, "ProcessPlanningUI.dll");

                    System.Reflection.Assembly planningAssem = null;
                    if (System.IO.File.Exists(targetDll))
                    {
                        planningAssem = System.Reflection.Assembly.LoadFrom(targetDll);
                    }
                    else
                    {
                        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            if (a.GetName().Name == "ProcessPlanningUI")
                            {
                                planningAssem = a;
                                break;
                            }
                        }
                    }

                    if (planningAssem != null)
                    {
                        Type planningType = planningAssem.GetType("ProcessPlanninglistUI");
                        if (planningType != null)
                        {
                            var planningMain = planningType.GetMethod("Main", 
                                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                            if (planningMain != null)
                            {
                                planningMain.Invoke(null, null);
                            }
                        }
                    }
                }
                catch (Exception exPl)
                {
                    UI.GetUI().NXMessageBox.Show(
                        "Process Planning Error",
                        NXMessageBox.DialogType.Error,
                        "Failed to launch Process Planning Sheet generation:\n" + exPl.ToString());
                }
            }
        }
    }
}
