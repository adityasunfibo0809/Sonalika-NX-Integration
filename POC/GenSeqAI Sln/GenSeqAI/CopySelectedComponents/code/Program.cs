using System;
using NXOpen;
using System.Collections.Generic;
using NXOpen.UF;
using System.IO;
using NXOpen.Assemblies;
using Microsoft.Office.Interop.Word;

public class Program
{
    // class members
    private static Session theSession;
    public static UI theUI;
    private static UFSession theUfSession;
    public static Program theProgram;
    public static bool isDisposeCalled;
    public static PartLoadStatus partLoadStatus;
    public static string assembly_path = null;
    public Program()
    {
        try
        {
            theSession = Session.GetSession();
            theUI = UI.GetUI();
            theUfSession = UFSession.GetUFSession();
            isDisposeCalled = false;
        }
        catch (NXOpen.NXException ex)
        {
            // ---- Enter your exception handling code here -----
            // UI.GetUI().NXMessageBox.Show("Message", NXMessageBox.DialogType.Error, ex.Message);
        }
    }
    public static int Main(string[] args)
    {
        int retValue = 0;
        try
        {
            theProgram = new Program();
            AsignPaths();
        A:
            BrowserUI.BrowseUIMain();
            if (BrowserUI.cancel == 1)
            {
                return 0;
            }
            if (BrowserUI.folder_path == null || BrowserUI.folder_path == string.Empty || BrowserUI.folder_path == " ")
            {
                UI.GetUI().NXMessageBox.Show("Select Output Folder", NXMessageBox.DialogType.Error, "Please select output folder.");
                goto A;
            }

            Parameter.ParmeterUIMain();
            if (Parameter.cancel == 1)
            {
                return 0;
            }
            Part modelpart = theSession.Parts.Work;
            string modelname = theSession.Parts.Work.Name;
            #region PartImport&DSave
            CopyTo();
            Part workPart = theSession.Parts.Work;
            string[] part_files = Directory.GetFiles(@BrowserUI.folder_path + "\\ThreePointLinkageAssembly");
            for (int i = 1; i < part_files.Length; i++)
            {
                try
                {
                    theSession.Parts.OpenActiveDisplay(part_files[i], DisplayPartOption.AllowAdditional, out partLoadStatus);
                    theSession.Parts.Display.Views.WorkView.Orient(NXOpen.View.Canned.Isometric, NXOpen.View.ScaleAdjustment.Fit);
                    theSession.Parts.Work.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
                    theSession.Parts.Work.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, theSession.Parts.NewPartCloseResponses());
                }
                catch (Exception ex)
                {

                }
                
            }
            ImportFiles(@BrowserUI.folder_path + "\\ThreePointLinkageAssembly\\3 point hitch.prt", modelpart, modelname);
            Part workpart = theSession.Parts.Display;
            CreateExpression();
            theUfSession.Modl.Update();
            theSession.Parts.Display.Views.WorkView.Orient(NXOpen.View.Canned.Isometric, NXOpen.View.ScaleAdjustment.Fit);
            theSession.Parts.Work.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
            UI.GetUI().NXMessageBox.Show("Assembly Update Status", NXMessageBox.DialogType.Information, "All components updated successfully.");
            #endregion
            theProgram.Dispose();
        }
        catch (NXOpen.NXException ex)
        {
        }
        return retValue;
    }
    public void Dispose()
    {
        try
        {
            if (isDisposeCalled == false)
            {
                //TODO: Add your application code here 
            }
            isDisposeCalled = true;
        }
        catch (NXOpen.NXException ex)
        {
            // ---- Enter your exception handling code here -----

        }
    }
    public static int GetUnloadOption(string arg)
    {
        //Unloads the image explicitly, via an unload dialog
        //return System.Convert.ToInt32(Session.LibraryUnloadOption.Explicitly);

        //Unloads the image immediately after execution within NX
        return System.Convert.ToInt32(Session.LibraryUnloadOption.Immediately);

        //Unloads the image when the NX session terminates
        // return System.Convert.ToInt32(Session.LibraryUnloadOption.AtTermination);
    }
    public static void ImportFiles(string path, Part workPart, string name)
    {
        try
        {
            // NXOpen.Part workPart = theSession.Parts.Work;
            NXOpen.BasePart basePart1 = null;
            // string name = theSession.Parts.Work.Name;

            NXOpen.Part part1 = ((NXOpen.Part)theSession.Parts.FindObject(name));
            basePart1 = theSession.Parts.OpenActiveDisplay(path, NXOpen.DisplayPartOption.AllowAdditional, out PartLoadStatus partLoadStatus1);
            theSession.Parts.SetActiveDisplay(part1, NXOpen.DisplayPartOption.AllowAdditional, NXOpen.PartDisplayPartWorkPartOption.UseLast, out PartLoadStatus partLoadStatus2);
            part1.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, null);
            workPart = basePart1 as Part;
            theSession.Parts.SetActiveDisplay(workPart, NXOpen.DisplayPartOption.AllowAdditional, NXOpen.PartDisplayPartWorkPartOption.UseLast, out PartLoadStatus partLoadStatus21);
            workPart = theSession.Parts.Work;
            theSession = NXOpen.Session.GetSession();
            workPart = theSession.Parts.Work;
        }
        catch (Exception ex)
        {
        }
    }
    public static List<Component> GetAllComponent(Session theSession)
    {
        List<Component> AllComponents = new List<Component>();
        try
        {
            Part displayPart = theSession.Parts.Display;
            ComponentAssembly c = displayPart.ComponentAssembly;

            AllComponents.Add(c.RootComponent);
            if (c.RootComponent != null)
            {
                CollectComponentChildren(AllComponents, c.RootComponent);
            }
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Message", NXMessageBox.DialogType.Error, ex.Message);
        }
        return AllComponents;
    }
    public static void CollectComponentChildren(List<Component> AllComponents, Component Comp)
    {
        try
        {
            foreach (Component child in Comp.GetChildren())
            {
                BasePart myPart = child.Prototype.OwningPart;
                AllComponents.Add(child);

                if (myPart != null)
                {
                    CollectComponentChildren(AllComponents, child);
                }
            }
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Message", NXMessageBox.DialogType.Error, ex.Message);
        }
    }
    public static void CopyTo()
    {
        try
        {
            DirectoryInfo dire_info = new DirectoryInfo(assembly_path);
            FileInfo[] files = dire_info.GetFiles();
            Directory.CreateDirectory(BrowserUI.folder_path + "\\ThreePointLinkageAssembly");
            for (int i = 0; i < files.Length; i++)
            {
                files[i].CopyTo(BrowserUI.folder_path + "\\ThreePointLinkageAssembly\\" + files[i].Name, true);
            }
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Message", NXMessageBox.DialogType.Error, ex.Message);
        }
    }
    public static void AsignPaths()
    {

        try
        {
            string dllPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string ipDir = (new FileInfo(dllPath)).Directory.Parent.FullName;
            BrowserUI.browse_dlx = ipDir + "\\DLX\\BrowserUI.dlx";
            Parameter.parameter_dlx = ipDir + "\\DLX\\UI.dlx";
            Parameter.imagepath = ipDir + "\\DLX\\ui_image.jpg";
            assembly_path = ipDir + "\\ASSEMBLY";
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Message", NXMessageBox.DialogType.Error, ex.Message);
        }
    }
    public static void CreateExpression()
    {
        try
        {
            Part workpart = theSession.Parts.Work;
            Expression expr1 = workpart.Expressions.CreateExpressionWithUnit("String", @"Project_Number=" + '"' + Parameter.part_number + '"', null);
            Expression expr2 = workpart.Expressions.CreateExpressionWithUnit("String", @"Tractor_Platform=" + '"' + Parameter.tractor_platform + '"', null);
            Expression expr3 = workpart.Expressions.Create("Horsepower" + "=" + Convert.ToDouble(Parameter.horsepower_hp));
            Expression expr4 = workpart.Expressions.Create("Upper_Lift_Arm_Length" + "=" + Convert.ToDouble(Parameter.upper_lift_lenght_arm));
            Expression expr5 = workpart.Expressions.Create("Upper_Lift_Arm_Pin_Diameter" + "=" + Convert.ToDouble(Parameter.lift_arm_pin_diameter_string));
            Expression expr6 = workpart.Expressions.Create("Lower_Lift_Arm_Length" + "=" + Convert.ToDouble(Parameter.lower_lift_arm_length));//
            Expression expr7 = workpart.Expressions.Create("Body_Length" + "=" + Convert.ToDouble(Parameter.lower_lift_arm_length));
            Expression expr8 = workpart.Expressions.Create("Lower_Lift_Arm_Pin_Hole_Diameter" + "=" + Convert.ToDouble(Parameter.pin_hole_diameter_lwr_lift_arm_string));
            Expression expr10 = workpart.Expressions.Create("Hydraulic_Stroke_Length" + "=" + Convert.ToDouble(Parameter.hydraulic_stroke_length_string));
            Expression expr11 = workpart.Expressions.Create("Hydraulic_Cylinder_Diameter" + "=" + Convert.ToDouble(Parameter.hydraulic_cyli_diam_string));
            Expression expr12 = workpart.Expressions.Create("Stabilizer_Length" + "=" + Convert.ToDouble(Parameter.stabilzer_length_string));
            Expression expr13 = workpart.Expressions.Create("Stabilizer_Diameter" + "=" + Convert.ToDouble(Parameter.stabilizer_diam_string));
            Expression expr14 = workpart.Expressions.Create("Lift_Rod_Length" + "=" + Convert.ToDouble(Parameter.lift_rod_length_string));
            Expression expr15 = workpart.Expressions.Create("Lift_Rod_Diameter" + "=" + Convert.ToDouble(Parameter.lift_rod_pinhole_diam_string));
            Expression expr16 = workpart.Expressions.Create("Limiter_Strap_Length" + "=" + Convert.ToDouble(Parameter.limiter_strap_length_string));
            Expression expr17 = workpart.Expressions.Create("Limiter_Strap_Width" + "=" + Convert.ToDouble(Parameter.limiter_strap_width_string));
            Expression expr18 = workpart.Expressions.Create("Adjustable_SideLink_Length" + "=" + Convert.ToDouble(Parameter.adj_side_link_length));
            Expression expr19 = workpart.Expressions.Create("Adjustable_SideLink_Diameter" + "=" + Convert.ToDouble(Parameter.adj_side_link_diameter));
            Expression expr20 = workpart.Expressions.Create("Hydraulic_Lift_Arm_Length" + "=" + Convert.ToDouble(Parameter.hydrualic_lift_arm_length_string));
            Expression expr21 = workpart.Expressions.Create("Hydraulic_Lift_Arm_Diameter" + "=" + Convert.ToDouble(Parameter.hydrualic_lift_arm_diam_string));
        }
        catch (Exception ex)
        {
        }
    }
}

