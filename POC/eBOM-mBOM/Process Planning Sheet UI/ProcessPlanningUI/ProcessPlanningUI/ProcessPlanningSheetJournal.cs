using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using NXOpen;
using NXOpen.BlockStyler;
using NXOpen.Assemblies;

public class ProcessPlanningSheetJournal
{
    private static Session theSession = null;
    private static UI theUI = null;
    private string theDlxFileName;
    private NXOpen.BlockStyler.BlockDialog theDialog;
    private NXOpen.BlockStyler.Group group0;
    private NXOpen.BlockStyler.ListBox list_box0;

    private List<Component> _candidates;

    public ProcessPlanningSheetJournal()
    {
        try
        {
            theSession = Session.GetSession();
            theUI = UI.GetUI();
            
            // Hardcoded absolute path to the user's DLX file
            theDlxFileName = @"d:\Aditya Pattar\Sonalika NX Integration\eBOM-mBOM\Process Planning Sheet UI\Process Planning list UI.dlx";
            
            theDialog = theUI.CreateDialog(theDlxFileName);
            theDialog.AddApplyHandler(new NXOpen.BlockStyler.BlockDialog.Apply(apply_cb));
            theDialog.AddOkHandler(new NXOpen.BlockStyler.BlockDialog.Ok(ok_cb));
            theDialog.AddUpdateHandler(new NXOpen.BlockStyler.BlockDialog.Update(update_cb));
            theDialog.AddInitializeHandler(new NXOpen.BlockStyler.BlockDialog.Initialize(initialize_cb));
            theDialog.AddDialogShownHandler(new NXOpen.BlockStyler.BlockDialog.DialogShown(dialogShown_cb));
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    public static void Main()
    {
        ProcessPlanningSheetJournal theJournal = null;
        try
        {
            theJournal = new ProcessPlanningSheetJournal();
            theJournal.Launch();
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, ex.ToString());
        }
        finally
        {
            if (theJournal != null)
                theJournal.Dispose();
        }
    }

    public static int GetUnloadOption(string arg)
    {
        return System.Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
    }

    public NXOpen.BlockStyler.BlockDialog.DialogResponse Launch()
    {
        NXOpen.BlockStyler.BlockDialog.DialogResponse dialogResponse = NXOpen.BlockStyler.BlockDialog.DialogResponse.Invalid;
        try
        {
            dialogResponse = theDialog.Launch();
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return dialogResponse;
    }

    public void Dispose()
    {
        if (theDialog != null)
        {
            theDialog.Dispose();
            theDialog = null;
        }
    }

    public void initialize_cb()
    {
        try
        {
            group0 = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("group0");
            list_box0 = (NXOpen.BlockStyler.ListBox)theDialog.TopBlock.FindBlock("list_box0");
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public void dialogShown_cb()
    {
        try
        {
            Part dispPart = theSession.Parts.Display;
            if (dispPart == null) return;
            Component root = dispPart.ComponentAssembly.RootComponent;
            if (root == null) return;

            _candidates = new List<Component>();
            List<string> displayNames = new List<string>();

            // Scan for Level 2, 3, 4 sub-assemblies
            Component[] l1Children = root.GetChildren();
            foreach (Component l1 in l1Children)
            {
                foreach (Component l2 in l1.GetChildren())
                {
                    // Level 2
                    _candidates.Add(l2);
                    displayNames.Add("L2: " + l2.DisplayName);

                    foreach (Component l3 in l2.GetChildren())
                    {
                        // Level 3
                        _candidates.Add(l3);
                        displayNames.Add("  L3: " + l3.DisplayName);

                        foreach (Component l4 in l3.GetChildren())
                        {
                            // Level 4
                            _candidates.Add(l4);
                            displayNames.Add("    L4: " + l4.DisplayName);
                        }
                    }
                }
            }

            // Set the items in the ListBox
            list_box0.SetListItems(displayNames.ToArray());
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public int update_cb(NXOpen.BlockStyler.UIBlock block)
    {
        return 0;
    }

    public int apply_cb()
    {
        int errorCode = 0;
        try
        {
            int[] selectedIndices = list_box0.GetSelectedItems();
            if (selectedIndices == null || selectedIndices.Length == 0)
            {
                theUI.NXMessageBox.Show("Warning", NXMessageBox.DialogType.Warning, "Please select at least one sub-assembly.");
                return 0;
            }

            List<Component> selectedComps = new List<Component>();
            foreach (int i in selectedIndices)
            {
                selectedComps.Add(_candidates[i]);
            }

            // 1. Predict base parts for selected subassemblies
            Part dispPart = theSession.Parts.Display;
            if (dispPart != null && dispPart.ComponentAssembly.RootComponent != null)
            {
                Dictionary<Component, Component> basePartMapping = PredictBaseParts(dispPart.ComponentAssembly.RootComponent, selectedComps);
                WriteBasePartsMapping(dispPart, basePartMapping);
            }

            // 2. Generate Excel
            GenerateExcel(selectedComps);
        }
        catch (Exception ex)
        {
            errorCode = 1;
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return errorCode;
    }

    private Point3d CalculateComponentCG(Component comp)
    {
        try
        {
            NXObject[] objs = new NXObject[] { comp };
            Point3d[] boxPoints;
            Point3d[] boxVectors;
            double[] edgeLength;
            Point3d ptOrigin;
            Point3d ptExtreme;
            double boxVolume;

            theSession.Measurement.GetBoundingBoxProperties(
                objs,
                0,
                new Point3d(0.0, 0.0, 0.0),
                false,
                out boxPoints,
                out boxVectors,
                out edgeLength,
                out ptOrigin,
                out ptExtreme,
                out boxVolume
            );

            return new Point3d(
                (ptOrigin.X + ptExtreme.X) / 2.0,
                (ptOrigin.Y + ptExtreme.Y) / 2.0,
                (ptOrigin.Z + ptExtreme.Z) / 2.0
            );
        }
        catch
        {
            try
            {
                Point3d loc;
                Matrix3x3 ori;
                comp.GetPosition(out loc, out ori);
                return loc;
            }
            catch
            {
                return new Point3d(0.0, 0.0, 0.0);
            }
        }
    }

    private Dictionary<Component, Component> PredictBaseParts(Component root, List<Component> selectedSubAssemblies)
    {
        var mapping = new Dictionary<Component, Component>();
        if (selectedSubAssemblies.Count == 0) return mapping;

        // 1. Calculate CG of the Entire Main Assembly
        Point3d mainAssemblyCG;
        try
        {
            mainAssemblyCG = CalculateComponentCG(root);
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Prediction Error", NXMessageBox.DialogType.Error, "Failed to calculate Main Assembly CG: " + ex.Message);
            return mapping;
        }

        // 2. Predict Base Part for each selected subassembly
        foreach (Component subAss in selectedSubAssemblies)
        {
            List<Component> leaves = new List<Component>();
            GetLeafComponents(subAss, leaves);

            if (leaves.Count == 0)
            {
                mapping[subAss] = null;
                continue;
            }
            if (leaves.Count == 1)
            {
                mapping[subAss] = leaves[0];
                continue;
            }

            Component closestLeaf = null;
            double minDistance = double.MaxValue;

            foreach (Component leaf in leaves)
            {
                try
                {
                    Point3d leafCG = CalculateComponentCG(leaf);
                    double dx = mainAssemblyCG.X - leafCG.X;
                    double dy = mainAssemblyCG.Y - leafCG.Y;
                    double dz = mainAssemblyCG.Z - leafCG.Z;
                    double dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);

                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestLeaf = leaf;
                    }
                }
                catch
                {
                    // Skip leaf calculation if it fails (e.g. empty sheet metal or bounding box failure)
                }
            }

            mapping[subAss] = closestLeaf ?? leaves[0];
        }

        return mapping;
    }

    private void WriteBasePartsMapping(Part dispPart, Dictionary<Component, Component> mapping)
    {
        try
        {
            string partDir = Path.GetDirectoryName(dispPart.FullPath);
            string outputFolder = Path.Combine(partDir, "Process Planning Sheets");
            if (!Directory.Exists(outputFolder)) Directory.CreateDirectory(outputFolder);

            string mappingFile = Path.Combine(outputFolder, "BasePartsMapping.txt");
            
            theSession.ListingWindow.Open();
            theSession.ListingWindow.WriteLine("=== GenSeqAI Base Part Prediction Mapping ===");

            using (StreamWriter writer = new StreamWriter(mappingFile, false))
            {
                writer.WriteLine("Subassembly -> BasePart Mapping:");
                foreach (var kvp in mapping)
                {
                    string subName = kvp.Key != null ? kvp.Key.DisplayName : "UnknownSubassembly";
                    string baseName = kvp.Value != null ? kvp.Value.DisplayName : "None";
                    
                    string line = string.Format("{0} : {1}", subName, baseName);
                    writer.WriteLine(line);
                    theSession.ListingWindow.WriteLine(line);
                }
            }
            theSession.ListingWindow.WriteLine("=============================================");
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Failed to write base part mapping: " + ex.Message);
        }
    }

    public int ok_cb()
    {
        int errorCode = 0;
        try
        {
            errorCode = apply_cb();
        }
        catch (Exception ex)
        {
            errorCode = 1;
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return errorCode;
    }

    // =========================================================================
    // EXCEL GENERATION LOGIC
    // =========================================================================
    private void GenerateExcel(List<Component> targets)
    {
        Part dispPart = theSession.Parts.Display;
        string partDir = Path.GetDirectoryName(dispPart.FullPath);
        string partName = Path.GetFileNameWithoutExtension(dispPart.FullPath);

        string outputFolder = Path.Combine(partDir, "Process Planning Sheets");
        if (!Directory.Exists(outputFolder)) Directory.CreateDirectory(outputFolder);

        string excelPath = Path.Combine(outputFolder, partName + "_ProcessPlanningSheet.xlsx");
        if (File.Exists(excelPath)) File.Delete(excelPath);

        Type excelType = Type.GetTypeFromProgID("Excel.Application");
        object excelApp = Activator.CreateInstance(excelType);
        ComObj excel = new ComObj(excelApp);
        excel.Set("Visible", false);
        excel.Set("DisplayAlerts", false);

        ComObj workbooks = excel.Get("Workbooks");
        ComObj workbook = workbooks.Call("Add", Missing.Value);

        int sheetIdx = 0;
        foreach (Component target in targets)
        {
            List<Component> allLeaves = new List<Component>();
            GetLeafComponents(target, allLeaves);

            Dictionary<string, List<Component>> leafGroups = new Dictionary<string, List<Component>>();
            foreach (Component leaf in allLeaves)
            {
                if (!leafGroups.ContainsKey(leaf.DisplayName))
                    leafGroups[leaf.DisplayName] = new List<Component>();
                leafGroups[leaf.DisplayName].Add(leaf);
            }

            ComObj sheets = workbook.Get("Sheets");
            ComObj sheet;
            if (sheetIdx == 0)
                sheet = sheets.Get("Item", 1);
            else
            {
                int cnt = (int)sheets.Get("Count").GetObj();
                sheet = sheets.Call("Add", Missing.Value, sheets.Get("Item", cnt).GetObj());
            }

            string safeName = target.DisplayName.Replace(":", "").Replace("\\", "").Replace("/", "")
                                                .Replace("?", "").Replace("*", "").Replace("[", "")
                                                .Replace("]", "").Replace(" ", "_");
            string sheetName = safeName.Length > 31 ? safeName.Substring(0, 31) : safeName;
            sheet.Set("Name", sheetName);

            ComObj tc = sheet.Get("Cells", 1, 1);
            tc.Set("Value", "Process Planning Sheet -- " + target.DisplayName);
            tc.Get("Font").Set("Bold", true);
            tc.Get("Font").Set("Size", 14);

            int row = 3;
            WriteBoldCell(sheet, row, 1, "No.");
            WriteBoldCell(sheet, row, 2, "Sub-Component Name");
            WriteBoldCell(sheet, row, 3, "Qty");
            row++;

            int num = 1;
            foreach (KeyValuePair<string, List<Component>> kvp in leafGroups)
            {
                WriteCell(sheet, row, 1, num.ToString());
                WriteCell(sheet, row, 2, kvp.Key);
                WriteCell(sheet, row, 3, kvp.Value.Count.ToString());
                sheet.Get("Rows", row).Set("RowHeight", 18.0);
                row++;
                num++;
            }

            sheet.Get("Columns", 1).Call("AutoFit");
            sheet.Get("Columns", 2).Call("AutoFit");
            sheet.Get("Columns", 3).Call("AutoFit");
            
            sheetIdx++;
        }

        workbook.Call("SaveAs", excelPath);
        workbook.Call("Close", false);
        excel.Call("Quit");

        theUI.NXMessageBox.Show("Success", NXMessageBox.DialogType.Information, "Process Planning Sheet generated successfully at:\n" + excelPath);
    }

    static void GetLeafComponents(Component comp, List<Component> leaves)
    {
        Component[] children = comp.GetChildren();
        if (children == null || children.Length == 0)
            leaves.Add(comp);
        else
            foreach (Component child in children)
                GetLeafComponents(child, leaves);
    }

    static void WriteCell(ComObj sheet, int r, int c, string val)
    {
        ComObj cell = sheet.Get("Cells", r, c);
        cell.Set("Value", val);
        ComObj borders = cell.Get("Borders");
        borders.Set("LineStyle", 1);
        borders.Set("Weight", 2);
    }

    static void WriteBoldCell(ComObj sheet, int r, int c, string val)
    {
        ComObj cell = sheet.Get("Cells", r, c);
        cell.Set("Value", val);
        cell.Get("Font").Set("Bold", true);
        cell.Get("Interior").Set("ColorIndex", 15);
        ComObj borders = cell.Get("Borders");
        borders.Set("LineStyle", 1);
        borders.Set("Weight", 2);
    }
}

// =============================================================================
//  COM REFLECTION WRAPPER (no Microsoft.Office.Interop dependency)
// =============================================================================
public class ComObj
{
    private object _obj;
    public ComObj(object obj) { _obj = obj; }
    public object GetObj() { return _obj; }

    public ComObj Get(string prop, params object[] args)
    {
        if (args == null || args.Length == 0) args = null;
        object res = _obj.GetType().InvokeMember(
            prop, BindingFlags.GetProperty, null, _obj, args);
        return new ComObj(res);
    }

    public void Set(string prop, params object[] args)
    {
        _obj.GetType().InvokeMember(
            prop, BindingFlags.SetProperty, null, _obj, args);
    }

    public ComObj Call(string method, params object[] args)
    {
        if (args == null || args.Length == 0) args = null;
        object res = _obj.GetType().InvokeMember(
            method, BindingFlags.InvokeMethod, null, _obj, args);
        return new ComObj(res);
    }
}