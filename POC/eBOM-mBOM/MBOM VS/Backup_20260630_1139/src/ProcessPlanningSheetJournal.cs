using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using NXOpen;
using NXOpen.Assemblies;

// =============================================================================
//  ProcessPlanningSheetJournal.cs
//  Generates a targeted Process Planning Sheet Excel for selected sub-assemblies.
//  Run via: NX Journal Manager -> Play -> Select this file.
// =============================================================================
public class ProcessPlanningSheetJournal
{
    static Session session;
    static NXOpen.UI theUI;
    static string outputFolder = @"d:\Aditya Pattar\Sonalika NX Integration\eBOM-mBOM\Output_CAD_CS";
    static string snapshotFolder;

    public static void Main(string[] args)
    {
        session = Session.GetSession();
        theUI = NXOpen.UI.GetUI();
        snapshotFolder = Path.Combine(outputFolder, "Snapshots");
        Directory.CreateDirectory(snapshotFolder);

        Part dispPart = GetOrOpenMBOMAssembly();
        if (dispPart == null) return;

        Component rootComp = dispPart.ComponentAssembly.RootComponent;
        if (rootComp == null)
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Assembly has no root component.");
            return;
        }

        // Scan for Level 2 and Level 3 sub-assemblies
        List<Component> candidates = new List<Component>();
        Dictionary<Component, string> compPaths = new Dictionary<Component, string>();
        Component[] allL1 = rootComp.GetChildren();

        foreach (Component l1 in allL1)
        {
            foreach (Component l2 in l1.GetChildren())
            {
                candidates.Add(l2);
                compPaths[l2] = l1.DisplayName + "  >  " + l2.DisplayName;
                foreach (Component l3 in l2.GetChildren())
                {
                    if (l3.GetChildren().Length > 0)
                    {
                        candidates.Add(l3);
                        compPaths[l3] = l1.DisplayName + "  >  " + l2.DisplayName + "  >  " + l3.DisplayName;
                    }
                }
            }
        }

        if (candidates.Count == 0)
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "No sub-assemblies found in MBOM_Generated.");
            return;
        }

        // Show selection dialog
        List<Component> selected = null;
        Application.EnableVisualStyles();
        using (SelectionDialog dlg = new SelectionDialog(candidates, compPaths))
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            selected = dlg.SelectedComponents;
        }
        if (selected == null || selected.Count == 0) return;

        // Setup Excel
        string excelPath = Path.Combine(snapshotFolder, "ProcessPlanningSheet.xlsx");
        if (File.Exists(excelPath)) { try { File.Delete(excelPath); } catch { } }

        Type excelType = Type.GetTypeFromProgID("Excel.Application");
        if (excelType == null)
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Microsoft Excel is not installed.");
            return;
        }

        ComObj excelApp = null;
        ComObj workbook = null;

        try
        {
            excelApp = new ComObj(Activator.CreateInstance(excelType));
            excelApp.Set("Visible", false);
            excelApp.Set("DisplayAlerts", false);
            workbook = excelApp.Get("Workbooks").Call("Add", Missing.Value);

            ModelingView workView = dispPart.ModelingViews.WorkView;
            ApplyIsometric(dispPart, workView);
            dispPart.Preferences.ScreenVisualization.TriadVisibility = false;

            int sheetIdx = 0;

            foreach (Component target in selected)
            {
                string partName   = target.DisplayName;
                string safePrefix = MakeSafe(partName);

                // Collect all deep-leaf components
                List<Component> allLeaves = new List<Component>();
                GetLeafComponents(target, allLeaves);
                if (allLeaves.Count == 0) allLeaves.Add(target);

                // Group leaves by display name (merge identical names = quantity)
                Dictionary<string, List<Component>> leafGroups = new Dictionary<string, List<Component>>();
                foreach (Component leaf in allLeaves)
                {
                    string n = leaf.DisplayName;
                    if (!leafGroups.ContainsKey(n)) leafGroups[n] = new List<Component>();
                    leafGroups[n].Add(leaf);
                }

                // A. Isolate + base snapshot (Isometric, Fit)
                IsolateComponent(target, allL1, rootComp);
                if (workView != null) workView.Fit();
                System.Threading.Thread.Sleep(300);

                string mainImgPath = Path.Combine(snapshotFolder, "pp_main_" + safePrefix + ".png");
                if (File.Exists(mainImgPath)) File.Delete(mainImgPath);
                ExportImage(dispPart, mainImgPath, 1920, 1080);

                Color bgColor = GetBackgroundColor(mainImgPath);

                // B. Load base snapshot as running canvas — we will draw balloons
                //    incrementally onto this canvas as we process each part.
                Bitmap canvas;
                using (Bitmap tmp = new Bitmap(mainImgPath))
                    canvas = new Bitmap(tmp);

                int ow = canvas.Width;   // 1920
                int oh = canvas.Height;  // 1080
                double imgCX = ow / 2.0;
                double imgCY = oh / 2.0;

                Graphics cg = Graphics.FromImage(canvas);
                cg.SmoothingMode     = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                cg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                List<BalloonEntry> balloonData = new List<BalloonEntry>();
                List<System.Drawing.Point> partCentroids = new List<System.Drawing.Point>();
                List<string>               miniPaths     = new List<string>();
                int num = 1;

                // C1. MASK PASS for all parts — collect one centroid per part.
                //     NO Fit between masks so all positions are in the same pixel space
                //     as the base snapshot.
                foreach (KeyValuePair<string, List<Component>> kvp in leafGroups)
                {
                    UnblankRecursive(target);
                    foreach (Component leaf in allLeaves)
                        if (leaf.DisplayName != kvp.Key) leaf.Blank();
                    System.Threading.Thread.Sleep(80);

                    string maskPath = Path.Combine(snapshotFolder,
                        "mask_" + safePrefix + "_" + MakeSafe(kvp.Key) + ".png");
                    if (File.Exists(maskPath)) File.Delete(maskPath);
                    ExportImage(dispPart, maskPath, 1920, 1080);

                    // ONE centroid per part — simple average of non-background pixels
                    partCentroids.Add(FindCentroid(maskPath, bgColor));
                }

                // C2. MINI PASS — one close-up snapshot per part (WITH Fit).
                foreach (KeyValuePair<string, List<Component>> kvp in leafGroups)
                {
                    UnblankRecursive(target);
                    foreach (Component leaf in allLeaves)
                        if (leaf.DisplayName != kvp.Key) leaf.Blank();
                    if (workView != null) workView.Fit();
                    System.Threading.Thread.Sleep(120);

                    string miniPath = Path.Combine(snapshotFolder,
                        "mini_" + safePrefix + "_" + MakeSafe(kvp.Key) + ".png");
                    if (File.Exists(miniPath)) File.Delete(miniPath);
                    ExportImage(dispPart, miniPath, 640, 480);
                    miniPaths.Add(miniPath);
                }

                UnblankRecursive(target);

                // C3. Compute balloon positions — one balloon per part, offset outward.
                //     Resolve overlaps so no two balloons sit on top of each other.
                int n2 = partCentroids.Count;
                List<System.Drawing.Point> balloonPositions = new List<System.Drawing.Point>();

                for (int i = 0; i < n2; i++)
                {
                    System.Drawing.Point pc = partCentroids[i];
                    int bx, by;

                    if (pc.X >= 0 && pc.Y >= 0 && pc.X < ow && pc.Y < oh)
                    {
                        // Radial outward from the image centre
                        double dx   = pc.X - imgCX;
                        double dy   = pc.Y - imgCY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        double nx   = dist > 1 ? dx / dist : 1.0;
                        double ny   = dist > 1 ? dy / dist : 0.0;
                        bx = (int)(pc.X + nx * 90);
                        by = (int)(pc.Y + ny * 90);
                        bx = Math.Max(30, Math.Min(ow - 30, bx));
                        by = Math.Max(20, Math.Min(oh - 20, by));
                    }
                    else
                    {
                        // Fallback: stack in top-right corner
                        bx = ow - 60;
                        by = 40 + i * 55;
                    }
                    balloonPositions.Add(new System.Drawing.Point(bx, by));
                }

                // Spread overlapping balloons apart (simple repulsion loop)
                int ovalR = 28; // approximate oval half-width for overlap check
                for (int iter = 0; iter < 30; iter++)
                {
                    for (int i = 0; i < balloonPositions.Count; i++)
                    {
                        for (int j = i + 1; j < balloonPositions.Count; j++)
                        {
                            double ddx = balloonPositions[j].X - balloonPositions[i].X;
                            double ddy = balloonPositions[j].Y - balloonPositions[i].Y;
                            double dd  = Math.Sqrt(ddx * ddx + ddy * ddy);
                            if (dd < ovalR * 2 + 10 && dd > 0)
                            {
                                // Push j away from i
                                int pushX = (int)(ddx / dd * ((ovalR * 2 + 10 - dd) / 2 + 1));
                                int pushY = (int)(ddy / dd * ((ovalR * 2 + 10 - dd) / 2 + 1));
                                balloonPositions[j] = new System.Drawing.Point(
                                    Math.Max(30, Math.Min(ow - 30, balloonPositions[j].X + pushX)),
                                    Math.Max(20, Math.Min(oh - 20, balloonPositions[j].Y + pushY)));
                                balloonPositions[i] = new System.Drawing.Point(
                                    Math.Max(30, Math.Min(ow - 30, balloonPositions[i].X - pushX)),
                                    Math.Max(20, Math.Min(oh - 20, balloonPositions[i].Y - pushY)));
                            }
                        }
                    }
                }

                // C4. Draw balloons incrementally on the canvas.
                //     One oval + one leader line per part.
                int idx2 = 0;
                foreach (KeyValuePair<string, List<Component>> kvp in leafGroups)
                {
                    System.Drawing.Point partPt    = partCentroids[idx2];
                    System.Drawing.Point balloonPt = balloonPositions[idx2];

                    DrawOvalBalloon(cg, num++, partPt, balloonPt, ow, oh);

                    balloonData.Add(new BalloonEntry
                    {
                        Number      = num - 1,
                        Name        = kvp.Key,
                        Qty         = kvp.Value.Count,
                        MiniImgPath = miniPaths[idx2],
                        Centroid    = partPt
                    });
                    idx2++;
                }

                cg.Dispose();

                // D. Save the fully annotated canvas
                string annotatedPath = mainImgPath.Replace(".png", "_balloons.png");
                canvas.Save(annotatedPath, System.Drawing.Imaging.ImageFormat.Png);
                canvas.Dispose();

                // E. Write Excel Sheet
                ComObj sheets = workbook.Get("Sheets");
                ComObj sheet;
                if (sheetIdx == 0)
                    sheet = sheets.Get("Item", 1);
                else
                {
                    int cnt = (int)sheets.Get("Count").GetObj();
                    sheet = sheets.Call("Add", Missing.Value, sheets.Get("Item", cnt).GetObj());
                }

                string sheetName = safePrefix.Length > 31 ? safePrefix.Substring(0, 31) : safePrefix;
                sheet.Set("Name", sheetName);

                // Page setup
                ComObj ps = sheet.Get("PageSetup");
                ps.Set("Orientation", 2);  // Landscape
                ps.Set("PaperSize", 9);    // A4

                // Title row
                ComObj tc = sheet.Get("Cells", 1, 1);
                tc.Set("Value", "Process Planning Sheet -- " + partName);
                tc.Get("Font").Set("Bold", true);
                tc.Get("Font").Set("Size", 14);

                // Annotated main snapshot
                ComObj shapes = sheet.Get("Shapes");
                shapes.Call("AddPicture", annotatedPath, 0, -1, 5.0f, 20.0f, 700.0f, 394.0f);

                // BOM table headers (row 28)
                int row = 28;
                WriteBoldCell(sheet, row, 1, "No.");
                WriteBoldCell(sheet, row, 2, "Sub-Component Name");
                WriteBoldCell(sheet, row, 3, "Qty");
                WriteBoldCell(sheet, row, 4, "Visual Snapshot");
                row++;

                // BOM rows
                foreach (BalloonEntry be in balloonData)
                {
                    WriteCell(sheet, row, 1, be.Number.ToString());
                    WriteCell(sheet, row, 2, be.Name);
                    WriteCell(sheet, row, 3, be.Qty.ToString());

                    sheet.Get("Rows", row).Set("RowHeight", 72.0);
                    sheet.Get("Columns", 4).Set("ColumnWidth", 15.0);

                    if (!string.IsNullOrEmpty(be.MiniImgPath) && File.Exists(be.MiniImgPath))
                    {
                        ComObj cellD = sheet.Get("Cells", row, 4);
                        float left = Convert.ToSingle(cellD.Get("Left").GetObj()) + 2f;
                        float top  = Convert.ToSingle(cellD.Get("Top").GetObj()) + 2f;
                        shapes.Call("AddPicture", be.MiniImgPath, 0, -1, left, top, 90.0f, 67.5f);
                    }
                    row++;
                }

                sheet.Get("Columns", 1).Call("AutoFit");
                sheet.Get("Columns", 2).Call("AutoFit");
                sheet.Get("Columns", 3).Call("AutoFit");

                sheetIdx++;
            }

            // Restore NX state
            foreach (Component l1 in allL1) UnblankRecursive(l1);
            ApplyIsometric(dispPart, dispPart.ModelingViews.WorkView);
            if (dispPart.ModelingViews.WorkView != null) dispPart.ModelingViews.WorkView.Fit();
            dispPart.Preferences.ScreenVisualization.TriadVisibility = true;

            try { workbook.Get("Sheets").Get("Item", "Sheet1").Call("Delete"); } catch { }
            try { workbook.Get("Sheets").Get("Item", "Sheet2").Call("Delete"); } catch { }
            try { workbook.Get("Sheets").Get("Item", "Sheet3").Call("Delete"); } catch { }

            workbook.Call("SaveAs", excelPath);
            theUI.NXMessageBox.Show("Done", NXMessageBox.DialogType.Information,
                string.Format("Process Planning Sheet saved to:\n{0}", excelPath));
        }
        catch (Exception ex)
        {
            session.ListingWindow.Open();
            session.ListingWindow.WriteLine("=== ERROR ===");
            session.ListingWindow.WriteLine(ex.Message);
            session.ListingWindow.WriteLine(ex.StackTrace);
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error,
                "An error occurred. Check the NX Listing Window for details.");
        }
        finally
        {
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

    // ---------------------------------------------------------------------------
    //  HELPERS
    // ---------------------------------------------------------------------------

    static Part GetOrOpenMBOMAssembly()
    {
        Part disp = session.Parts.Display;
        if (disp != null && disp.Name.Equals("MBOM_Generated", StringComparison.OrdinalIgnoreCase))
            return disp;

        foreach (Part p in session.Parts)
        {
            if (p.Name.Equals("MBOM_Generated", StringComparison.OrdinalIgnoreCase))
            {
                PartLoadStatus s;
                session.Parts.SetDisplay(p, false, false, out s);
                s.Dispose();
                return session.Parts.Display;
            }
        }

        string path = Path.Combine(outputFolder, "MBOM_Generated.prt");
        if (!File.Exists(path))
        {
            theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error,
                "MBOM_Generated.prt not found.\nPlease run the MBOM Generation executable first.");
            return null;
        }

        PartLoadStatus ls;
        session.Parts.OpenBaseDisplay(path, out ls);
        ls.Dispose();
        return session.Parts.Display;
    }

    static void IsolateComponent(Component target, Component[] allL1, Component root)
    {
        foreach (Component l1 in allL1) l1.Blank();

        Component parentL1 = null;
        foreach (Component l1 in allL1)
        {
            if (IsDescendantOrSelf(l1, target)) { parentL1 = l1; break; }
        }
        if (parentL1 == null) { UnblankRecursive(target); return; }

        parentL1.Unblank();

        Component parentL2 = null;
        foreach (Component l2 in parentL1.GetChildren())
        {
            if (IsDescendantOrSelf(l2, target)) { parentL2 = l2; break; }
        }

        if (parentL2 == null || parentL2 == target)
        {
            foreach (Component l2 in parentL1.GetChildren())
                if (l2 != target) l2.Blank();
        }
        else
        {
            foreach (Component l2 in parentL1.GetChildren())
                if (l2 != parentL2) l2.Blank();
            foreach (Component l3 in parentL2.GetChildren())
                if (l3 != target) l3.Blank();
        }

        UnblankRecursive(target);
    }

    static bool IsDescendantOrSelf(Component ancestor, Component target)
    {
        if (ancestor == target) return true;
        foreach (Component child in ancestor.GetChildren())
            if (IsDescendantOrSelf(child, target)) return true;
        return false;
    }

    static void UnblankRecursive(Component comp)
    {
        comp.Unblank();
        foreach (Component child in comp.GetChildren()) UnblankRecursive(child);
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

    static void ExportImage(Part part, string filePath, int width, int height)
    {
        NXOpen.Gateway.ImageExportBuilder b = part.Views.CreateImageExportBuilder();
        b.RegionMode = false;
        b.FileFormat = NXOpen.Gateway.ImageExportBuilder.FileFormats.Png;
        b.DeviceWidth = width;
        b.DeviceHeight = height;
        b.FileName = filePath;
        b.Commit();
        b.Destroy();
    }

    static void ApplyIsometric(Part part, ModelingView view)
    {
        if (view == null) return;
        try
        {
            ModelingView iso = (ModelingView)part.ModelingViews.FindObject("Isometric");
            if (iso != null) view.Orient(iso.Matrix);
        }
        catch { }
    }

    static string MakeSafe(string name)
    {
        return name.Replace(":", "").Replace("\\", "").Replace("/", "")
                   .Replace("?", "").Replace("*", "").Replace("[", "")
                   .Replace("]", "").Replace(" ", "_");
    }

    static void WriteCell(ComObj sheet, int row, int col, string val)
    {
        sheet.Get("Cells", row, col).Set("Value", val);
    }

    static void WriteBoldCell(ComObj sheet, int row, int col, string val)
    {
        ComObj cell = sheet.Get("Cells", row, col);
        cell.Set("Value", val);
        cell.Get("Font").Set("Bold", true);
    }

    static Color GetBackgroundColor(string imagePath)
    {
        try
        {
            using (Bitmap bmp = new Bitmap(imagePath))
                return bmp.GetPixel(0, 0);
        }
        catch { return Color.FromArgb(51, 51, 51); }
    }

    static System.Drawing.Point FindCentroid(string maskPath, Color bgColor)
    {
        if (string.IsNullOrEmpty(maskPath) || !File.Exists(maskPath))
            return new System.Drawing.Point(-1, -1);
        try
        {
            using (Bitmap bmp = new Bitmap(maskPath))
            {
                long sumX = 0, sumY = 0, count = 0;
                const int threshold = 30;
                const int step = 4;
                for (int x = 0; x < bmp.Width; x += step)
                {
                    for (int y = 0; y < bmp.Height; y += step)
                    {
                        Color c = bmp.GetPixel(x, y);
                        int diff = Math.Abs(c.R - bgColor.R)
                                 + Math.Abs(c.G - bgColor.G)
                                 + Math.Abs(c.B - bgColor.B);
                        if (diff > threshold) { sumX += x; sumY += y; count++; }
                    }
                }
                if (count == 0) return new System.Drawing.Point(-1, -1);
                return new System.Drawing.Point((int)(sumX / count), (int)(sumY / count));
            }
        }
        catch { return new System.Drawing.Point(-1, -1); }
    }

    // Draw ONE oval balloon + ONE leader line onto the canvas.
    // partPt    = tip of the leader line (part centroid in image pixels).
    // balloonPt = pre-computed balloon centre (after overlap resolution).
    static void DrawOvalBalloon(Graphics g, int number,
        System.Drawing.Point partPt,
        System.Drawing.Point balloonPt,
        int imgW, int imgH)
    {
        Font  fnt       = new Font("Arial", 13, FontStyle.Regular);
        Pen   ovalPen   = new Pen(Color.FromArgb(25, 25, 25), 1.5f);
        Pen   leaderPen = new Pen(Color.FromArgb(25, 25, 25), 1.1f);
        Brush whiteFill = new SolidBrush(Color.White);
        Brush numFill   = new SolidBrush(Color.Black);

        // Oval sized snugly around the number
        SizeF sz = g.MeasureString(number.ToString(), fnt);
        int   rx = (int)(sz.Width  / 2f) + 10;
        int   ry = (int)(sz.Height / 2f) + 6;

        int bCX = balloonPt.X;
        int bCY = balloonPt.Y;

        bool valid = partPt.X >= 0 && partPt.Y >= 0
                  && partPt.X < imgW && partPt.Y < imgH;

        // Leader line: from oval edge → part centroid
        if (valid)
        {
            double ldx   = partPt.X - bCX;
            double ldy   = partPt.Y - bCY;
            double ldist = Math.Sqrt(ldx * ldx + ldy * ldy);
            if (ldist > 0)
            {
                double angle = Math.Atan2(ldy, ldx);
                int edgeX = (int)(bCX + rx * Math.Cos(angle));
                int edgeY = (int)(bCY + ry * Math.Sin(angle));
                g.DrawLine(leaderPen, edgeX, edgeY, partPt.X, partPt.Y);
            }
        }

        // Draw oval (fill first so it covers the line end, then border)
        g.FillEllipse(whiteFill, bCX - rx, bCY - ry, rx * 2, ry * 2);
        g.DrawEllipse(ovalPen,   bCX - rx, bCY - ry, rx * 2, ry * 2);

        // Draw number centred in oval
        g.DrawString(number.ToString(), fnt, numFill,
            bCX - sz.Width  / 2f,
            bCY - sz.Height / 2f);
    }

    public static int GetUnloadOption(string dummy)
    {
        return (int)NXOpen.Session.LibraryUnloadOption.Immediately;
    }
}

// ---------------------------------------------------------------------------
//  DATA STRUCTURE
// ---------------------------------------------------------------------------
public class BalloonEntry
{
    public int    Number;
    public string Name;
    public int    Qty;
    public string MiniImgPath;
    public System.Drawing.Point  Centroid;
}

// ---------------------------------------------------------------------------
//  SELECTION DIALOG
// ---------------------------------------------------------------------------
public class SelectionDialog : Form
{
    private CheckedListBox _clb;
    private Button _btnOk, _btnCancel, _btnAll, _btnNone;
    private List<Component>               _candidates;
    private Dictionary<Component, string>  _paths;
    public  List<Component>               SelectedComponents;

    public SelectionDialog(List<Component> candidates, Dictionary<Component, string> paths)
    {
        _candidates = candidates;
        _paths      = paths;
        BuildUI();
    }

    private void BuildUI()
    {
        this.Text            = "Create Process Planning Sheet";
        this.Width           = 540;
        this.Height          = 640;
        this.StartPosition   = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox     = false;
        this.BackColor       = Color.FromArgb(242, 244, 248);

        Panel header = new Panel();
        header.BackColor = Color.FromArgb(30, 60, 114);
        header.Location  = new System.Drawing.Point(0, 0);
        header.Size      = new Size(540, 58);
        Label hTitle = new Label();
        hTitle.Text = "  Create Process Planning Sheet";
        hTitle.ForeColor = Color.White;
        hTitle.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        hTitle.Location = new System.Drawing.Point(5, 14);
        hTitle.Size = new Size(530, 28);
        header.Controls.Add(hTitle);
        this.Controls.Add(header);

        Label instr = new Label();
        instr.Text = "Select sub-assemblies to include in the report:";
        instr.Font = new Font("Segoe UI", 10);
        instr.Location = new System.Drawing.Point(12, 70);
        instr.Size = new Size(510, 22);
        this.Controls.Add(instr);

        _clb = new CheckedListBox();
        _clb.Location     = new System.Drawing.Point(12, 96);
        _clb.Size         = new Size(510, 450);
        _clb.CheckOnClick = true;
        _clb.Font         = new Font("Segoe UI", 10);
        _clb.BackColor    = Color.White;
        foreach (Component comp in _candidates)
        {
            string label = _paths.ContainsKey(comp) ? _paths[comp] : comp.DisplayName;
            _clb.Items.Add(label, false);
        }
        this.Controls.Add(_clb);

        _btnAll = new Button();
        _btnAll.Text     = "Select All";
        _btnAll.Location = new System.Drawing.Point(12, 558);
        _btnAll.Size     = new Size(90, 30);
        _btnAll.Click   += (s, e) => { for (int i = 0; i < _clb.Items.Count; i++) _clb.SetItemChecked(i, true); };
        this.Controls.Add(_btnAll);

        _btnNone = new Button();
        _btnNone.Text     = "Clear All";
        _btnNone.Location = new System.Drawing.Point(110, 558);
        _btnNone.Size     = new Size(90, 30);
        _btnNone.Click   += (s, e) => { for (int i = 0; i < _clb.Items.Count; i++) _clb.SetItemChecked(i, false); };
        this.Controls.Add(_btnNone);

        _btnOk = new Button();
        _btnOk.Text      = "Generate Sheet";
        _btnOk.Location  = new System.Drawing.Point(298, 558);
        _btnOk.Size      = new Size(130, 30);
        _btnOk.BackColor = Color.FromArgb(30, 60, 114);
        _btnOk.ForeColor = Color.White;
        _btnOk.FlatStyle = FlatStyle.Flat;
        _btnOk.Font      = new Font("Segoe UI", 10, FontStyle.Bold);
        _btnOk.Click    += (s, e) =>
        {
            SelectedComponents = new List<Component>();
            for (int i = 0; i < _clb.Items.Count; i++)
                if (_clb.GetItemChecked(i)) SelectedComponents.Add(_candidates[i]);
            if (SelectedComponents.Count == 0)
            {
                MessageBox.Show("Please select at least one sub-assembly.",
                    "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            this.DialogResult = DialogResult.OK;
            this.Close();
        };
        this.Controls.Add(_btnOk);

        _btnCancel = new Button();
        _btnCancel.Text     = "Cancel";
        _btnCancel.Location = new System.Drawing.Point(438, 558);
        _btnCancel.Size     = new Size(80, 30);
        _btnCancel.Click   += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
        this.Controls.Add(_btnCancel);
    }
}

// ---------------------------------------------------------------------------
//  COM REFLECTION WRAPPER
// ---------------------------------------------------------------------------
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
        _obj.GetType().InvokeMember(prop, BindingFlags.SetProperty, null, _obj, args);
    }

    public ComObj Call(string method, params object[] args)
    {
        if (args == null || args.Length == 0) args = null;
        object res = _obj.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, _obj, args);
        return new ComObj(res);
    }
}
