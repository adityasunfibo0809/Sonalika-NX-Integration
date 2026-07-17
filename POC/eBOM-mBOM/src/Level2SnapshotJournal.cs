using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using NXOpen;
using NXOpen.Assemblies;

public class Level2SnapshotJournal
{
    public static void Main(string[] args)
    {
        Session session = Session.GetSession();
        NXOpen.UI theUI = NXOpen.UI.GetUI();

        string outputFolder = @"d:\Aditya Pattar\Sonalika NX Integration\eBOM-mBOM\Output_CAD_CS";
        string rootAssemblyPath = Path.Combine(outputFolder, "MBOM_Generated.prt");
        string snapshotFolder = Path.Combine(outputFolder, "Snapshots");
        string excelExportPath = Path.Combine(snapshotFolder, "Visual_MBOM.xlsx");

        if (!File.Exists(rootAssemblyPath))
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "MBOM_Generated.prt not found. Please run the MBOM Generation executable first.");
            return;
        }

        Directory.CreateDirectory(snapshotFolder);

        if (File.Exists(excelExportPath))
        {
            try { File.Delete(excelExportPath); } catch { }
        }

        Type excelType = Type.GetTypeFromProgID("Excel.Application");
        if (excelType == null)
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Microsoft Excel is not installed or available via COM on this system.");
            return;
        }

        ComObj excelApp = null;
        ComObj workbook = null;

        try
        {
            // Initialize Excel via late binding wrapper to avoid 'dynamic' compiler errors
            excelApp = new ComObj(Activator.CreateInstance(excelType));
            excelApp.Set("Visible", false);
            excelApp.Set("DisplayAlerts", false);
            ComObj workbooks = excelApp.Get("Workbooks");
            workbook = workbooks.Call("Add", Missing.Value);

            // 1. Open or locate the Root Assembly in the session
            Part dispPart = session.Parts.Display;
            if (dispPart == null || !dispPart.Name.Equals("MBOM_Generated", StringComparison.OrdinalIgnoreCase))
            {
                Part existingPart = null;
                foreach (Part p in session.Parts)
                {
                    if (p.Name.Equals("MBOM_Generated", StringComparison.OrdinalIgnoreCase))
                    {
                        existingPart = p;
                        break;
                    }
                }

                if (existingPart != null)
                {
                    PartLoadStatus status;
                    session.Parts.SetDisplay(existingPart, false, false, out status);
                    status.Dispose();
                    dispPart = session.Parts.Display;
                }
                else
                {
                    PartLoadStatus loadStatus;
                    session.Parts.OpenBaseDisplay(rootAssemblyPath, out loadStatus);
                    loadStatus.Dispose();
                    dispPart = session.Parts.Display;
                }
            }

            Part workPart = session.Parts.Work;

            if (dispPart == null || dispPart.ComponentAssembly == null || dispPart.ComponentAssembly.RootComponent == null)
            {
                theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Failed to load the assembly structure.");
                return;
            }

            Component rootComp = dispPart.ComponentAssembly.RootComponent;
            Component[] l1Comps = rootComp.GetChildren();

            ModelingView workView = dispPart.ModelingViews.WorkView;

            // Orient the main assembly to Isometric once
            if (workView != null)
            {
                try
                {
                    ModelingView isoView = (ModelingView)dispPart.ModelingViews.FindObject("Isometric");
                    if (isoView != null)
                    {
                        workView.Orient(isoView.Matrix);
                    }
                }
                catch { } // Fallback to current view if Isometric isn't found
            }
            
            // Hide the Triad
            dispPart.Preferences.ScreenVisualization.TriadVisibility = false;

            int count = 0;

            // Loop through Level 1
            foreach (Component l1Comp in l1Comps)
            {
                Component[] l2Comps = l1Comp.GetChildren();
                
                // Loop through Level 2
                foreach (Component targetL2 in l2Comps)
                {
                    // HIDE ALL Level 1 components
                    foreach (Component c1 in l1Comps) c1.Blank();

                    // SHOW the parent Level 1 component of our target
                    l1Comp.Unblank();

                    // HIDE ALL Level 2 siblings under this Level 1 parent
                    foreach (Component siblingL2 in l2Comps)
                    {
                        if (siblingL2 != targetL2) siblingL2.Blank();
                    }

                    // SHOW our target Level 2 component
                    targetL2.Unblank();

                    // Ensure children of targetL2 are visible
                    UnblankRecursive(targetL2);

                    // Fit the view to just this component
                    if (workView != null) workView.Fit();

                    System.Threading.Thread.Sleep(200); // Allow viewport to refresh

                    // Export Image
                    string partName = targetL2.DisplayName;
                    string imgPath = Path.Combine(snapshotFolder, partName + ".png");
                    if (File.Exists(imgPath)) File.Delete(imgPath);

                    NXOpen.Gateway.ImageExportBuilder builder = dispPart.Views.CreateImageExportBuilder();
                    builder.RegionMode = false;
                    builder.FileFormat = NXOpen.Gateway.ImageExportBuilder.FileFormats.Png;
                    builder.DeviceWidth = 1920;
                    builder.DeviceHeight = 1080;
                    builder.FileName = imgPath;
                    builder.Commit();
                    builder.Destroy();

                    // Create Excel Sheet
                    ComObj sheets = workbook.Get("Sheets");
                    int sheetCount = (int)sheets.Get("Count").GetObj();
                    ComObj lastSheet = sheets.Get("Item", sheetCount);
                    ComObj sheet = sheets.Call("Add", Missing.Value, lastSheet.GetObj());
                    
                    string sheetName = partName.Replace(":", "").Replace("\\", "").Replace("/", "").Replace("?", "").Replace("*", "").Replace("[", "").Replace("]", "");
                    if (sheetName.Length > 31) sheetName = sheetName.Substring(0, 31);
                    sheet.Set("Name", sheetName);

                    // Insert Image into Excel (LinkToFile = 0, SaveWithDoc = -1)
                    ComObj shapes = sheet.Get("Shapes");
                    shapes.Call("AddPicture", imgPath, 0, -1, 10, 10, 640, 360);

                    // Option B: Group all nested LEAF components, isolate, and take Mini-Snapshots
                    var leafGroups = new Dictionary<string, List<Component>>();
                    List<Component> allLeaves = new List<Component>();
                    GetLeafComponents(targetL2, allLeaves);

                    // If a Level 2 part has no children at all, it's a leaf itself.
                    if (allLeaves.Count == 0) allLeaves.Add(targetL2);

                    foreach (Component leaf in allLeaves)
                    {
                        string name = leaf.DisplayName;
                        if (!leafGroups.ContainsKey(name)) leafGroups[name] = new List<Component>();
                        leafGroups[name].Add(leaf);
                    }

                    // Write BOM Headers
                    int row = 27; // Start row below the main image
                    sheet.Get("Cells", row, 1).Set("Value", "Sub-Component Name");
                    sheet.Get("Cells", row, 1).Get("Font").Set("Bold", true);
                    sheet.Get("Cells", row, 2).Set("Value", "Quantity");
                    sheet.Get("Cells", row, 2).Get("Font").Set("Bold", true);
                    sheet.Get("Cells", row, 3).Set("Value", "Visual Snapshot");
                    sheet.Get("Cells", row, 3).Get("Font").Set("Bold", true);

                    row++;
                    foreach (var kvp in leafGroups)
                    {
                        string subName = kvp.Key;
                        int qty = kvp.Value.Count;

                        // Isolate this specific leaf component (and its identical instances) for the mini-snapshot
                        // 1. Unblank everything under targetL2 to ensure no parent assemblies are blocking visibility
                        UnblankRecursive(targetL2);
                        
                        // 2. Blank ALL leaf geometry EXCEPT the ones matching this subName
                        foreach (Component leaf in allLeaves)
                        {
                            if (leaf.DisplayName != subName)
                            {
                                leaf.Blank();
                            }
                        }

                        if (workView != null) workView.Fit();
                        System.Threading.Thread.Sleep(150);

                        string safeSubName = subName.Replace(":", "").Replace("\\", "").Replace("/", "").Replace("?", "").Replace("*", "").Replace("[", "").Replace("]", "");
                        string miniImgPath = Path.Combine(snapshotFolder, "mini_" + safeSubName + ".png");
                        if (File.Exists(miniImgPath)) File.Delete(miniImgPath);

                        NXOpen.Gateway.ImageExportBuilder miniBuilder = dispPart.Views.CreateImageExportBuilder();
                        miniBuilder.RegionMode = false;
                        miniBuilder.FileFormat = NXOpen.Gateway.ImageExportBuilder.FileFormats.Png;
                        miniBuilder.DeviceWidth = 640;
                        miniBuilder.DeviceHeight = 480;
                        miniBuilder.FileName = miniImgPath;
                        miniBuilder.Commit();
                        miniBuilder.Destroy();

                        // Write data to Excel
                        sheet.Get("Cells", row, 1).Set("Value", subName);
                        sheet.Get("Cells", row, 2).Set("Value", qty);
                        
                        sheet.Get("Rows", row).Set("RowHeight", 60);
                        sheet.Get("Columns", 3).Set("ColumnWidth", 15);

                        ComObj cellC = sheet.Get("Cells", row, 3);
                        float left = Convert.ToSingle(cellC.Get("Left").GetObj()) + 2f;
                        float top = Convert.ToSingle(cellC.Get("Top").GetObj()) + 2f;

                        shapes.Call("AddPicture", miniImgPath, 0, -1, left, top, 80, 55);

                        row++;
                    }

                    // Auto-fit text columns
                    sheet.Get("Columns", 1).Call("AutoFit");
                    sheet.Get("Columns", 2).Call("AutoFit");
                    
                    UnblankRecursive(targetL2);

                    count++;
                }
            }

            // Restore visibility of everything
            foreach (Component l1Comp in l1Comps)
            {
                UnblankRecursive(l1Comp);
            }
            
            if (workView != null)
            {
                try
                {
                    ModelingView isoView = (ModelingView)dispPart.ModelingViews.FindObject("Isometric");
                    if (isoView != null) workView.Orient(isoView.Matrix);
                }
                catch { }
                workView.Fit();
            }
            
            dispPart.Preferences.ScreenVisualization.TriadVisibility = true;

            // Remove default "Sheet1" if it exists
            try { workbook.Get("Sheets").Get("Item", "Sheet1").Call("Delete"); } catch { }
            try { workbook.Get("Sheets").Get("Item", "Sheet2").Call("Delete"); } catch { }
            try { workbook.Get("Sheets").Get("Item", "Sheet3").Call("Delete"); } catch { }

            // Save Excel
            workbook.Call("SaveAs", excelExportPath);

            theUI.NXMessageBox.Show("Snapshots Complete", NXMessageBox.DialogType.Information, string.Format("Successfully saved {0} Level 2 snapshots and created:\n{1}", count, excelExportPath));
        }
        catch (Exception ex)
        {
            session.ListingWindow.Open();
            session.ListingWindow.WriteLine("Error during snapshots/Excel generation: " + ex.Message);
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "An error occurred. Check the listing window.");
        }
        finally
        {
            // Safely cleanup COM objects
            if (workbook != null && workbook.GetObj() != null)
            {
                try { workbook.Call("Close", false, Missing.Value, Missing.Value); } catch { }
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook.GetObj());
            }
            if (excelApp != null && excelApp.GetObj() != null)
            {
                try { excelApp.Call("Quit"); } catch { }
                System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp.GetObj());
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    private static void UnblankRecursive(Component comp)
    {
        comp.Unblank();
        foreach (Component child in comp.GetChildren())
        {
            UnblankRecursive(child);
        }
    }

    private static void GetLeafComponents(Component comp, List<Component> leaves)
    {
        Component[] children = comp.GetChildren();
        if (children == null || children.Length == 0)
        {
            leaves.Add(comp);
        }
        else
        {
            foreach (Component child in children)
            {
                GetLeafComponents(child, leaves);
            }
        }
    }

    public static int GetUnloadOption(string dummy)
    {
        return (int)NXOpen.Session.LibraryUnloadOption.Immediately;
    }
}

// Lightweight Reflection wrapper to avoid 'dynamic' keyword which requires Microsoft.CSharp.dll
public class ComObj
{
    private object _obj;
    public ComObj(object obj) { _obj = obj; }
    public object GetObj() { return _obj; }

    public ComObj Get(string prop, params object[] args)
    {
        if (args == null || args.Length == 0) args = null;
        object res = _obj.GetType().InvokeMember(prop, BindingFlags.GetProperty, null, _obj, args);
        return new ComObj(res);
    }

    public void Set(string prop, params object[] args)
    {
        if (args != null && args.Length == 1)
        {
            _obj.GetType().InvokeMember(prop, BindingFlags.SetProperty, null, _obj, args);
        }
        else if (args != null && args.Length > 1)
        {
            // For parameterized properties like Cells[row, col] = value
            object[] valueArr = new object[] { args[args.Length - 1] };
            object[] idxArr = new object[args.Length - 1];
            Array.Copy(args, 0, idxArr, 0, args.Length - 1);
            
            // Call the getter first, then set value. Wait, Excel Cells[r,c].Value = v is easier
            // actually just do obj.GetType().InvokeMember(prop, SetProperty, null, obj, args) might work for indexed props
            _obj.GetType().InvokeMember(prop, BindingFlags.SetProperty, null, _obj, args);
        }
    }

    public ComObj Call(string method, params object[] args)
    {
        if (args == null || args.Length == 0) args = null;
        object res = _obj.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, _obj, args);
        return new ComObj(res);
    }
}
