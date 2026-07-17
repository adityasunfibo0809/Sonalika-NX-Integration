using NXOpen;
using System;


namespace CopySelectedComponents
{
    public class Program
    {
        public static AssemblySelection assembly_selection;
        public static void Main(string[] args)
        {
            assembly_selection = new AssemblySelection();
            try
            {
                assembly_selection.Launch();
            }
            catch (Exception ex)
            {
                AssemblySelection.theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            finally
            {
                if (assembly_selection != null)
                    assembly_selection.Dispose();
                assembly_selection = null;
            }
        }

        public static int GetUnloadOption(string arg)
        {
            return System.Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
        }

        public static void UnloadLibrary(string arg)
        {
            try
            {
                
            }
            catch (Exception ex)
            {
                AssemblySelection.theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }
    }
}
