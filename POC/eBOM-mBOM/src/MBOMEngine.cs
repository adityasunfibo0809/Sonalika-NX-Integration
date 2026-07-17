using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using NXOpen;
using NXOpen.UF;
using NXOpen.Assemblies;
using System.IO.Compression;

namespace MBOMGenerator
{
    public class MBOMNode
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public string ParentId { get; set; }
        public bool IsAssembly { get; set; }
        public string PartFileName { get; set; }
        public int Quantity { get; set; }
        public List<int> InstanceIndices { get; set; }

        public MBOMNode(string id, string name, int level, string parentId, int quantity = 1)
        {
            Id = id;
            Name = name;
            Level = level;
            ParentId = parentId;
            IsAssembly = false;
            PartFileName = name;
            Quantity = quantity;
            InstanceIndices = new List<int>();
        }
    }

    public class GenerateResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    public class MBOMEngine
    {
        private string CleanName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            string res = Regex.Replace(s.ToLower(), @"[^a-z0-9]", "");
            res = res.Replace("pipes", "pipe")
                     .Replace("inteake", "intake")
                     .Replace("gurd", "guard");
            return res;
        }

        private List<MBOMNode> ParseExcelMapping(string excelPath)
        {
            var nodes = new List<MBOMNode>();
            string tempDir = null;
            try
            {
                string unzippedPath = excelPath;
                if (excelPath.ToLower().EndsWith(".xlsx") || excelPath.ToLower().EndsWith(".zip"))
                {
                    tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
                    Directory.CreateDirectory(tempDir);
                    System.IO.Compression.ZipFile.ExtractToDirectory(excelPath, tempDir);
                    unzippedPath = tempDir;
                }

                // 1. Load shared strings
                var sharedStrings = new List<string>();
                string sharedStringsXml = Path.Combine(unzippedPath, "xl", "sharedStrings.xml");
                if (File.Exists(sharedStringsXml))
                {
                    string wbXml = Path.Combine(unzippedPath, "xl", "workbook.xml");
                        string targetSheetId = null;
                        if (File.Exists(wbXml))
                        {
                            using (Stream wbStream = File.OpenRead(wbXml))
                            {
                                XmlDocument wbDoc = new XmlDocument();
                                wbDoc.Load(wbStream);
                                XmlNodeList sheets = wbDoc.GetElementsByTagName("sheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                                if (sheets.Count > 0)
                                {
                                    targetSheetId = sheets[0].Attributes["r:id"] != null ? sheets[0].Attributes["r:id"].Value : null;
                                }
                            }
                        }

                        string sheetTarget = "xl/worksheets/sheet1.xml";
                        string relsXml = Path.Combine(unzippedPath, "xl", "_rels", "workbook.xml.rels");
                        if (targetSheetId != null && File.Exists(relsXml))
                        {
                            using (Stream rStream = File.OpenRead(relsXml))
                            {
                                XmlDocument rDoc = new XmlDocument();
                                rDoc.Load(rStream);
                                XmlNodeList rels = rDoc.GetElementsByTagName("Relationship", "http://schemas.openxmlformats.org/package/2006/relationships");
                                foreach (XmlNode r in rels)
                                {
                                    if (r.Attributes["Id"] != null && r.Attributes["Id"].Value == targetSheetId)
                                    {
                                        string target = r.Attributes["Target"] != null ? r.Attributes["Target"].Value : "";
                                        if (!target.StartsWith("xl/")) target = "xl/" + target;
                                        sheetTarget = target;
                                    }
                                }
                            }
                        }

                        using (Stream stream = File.OpenRead(sharedStringsXml))
                        {
                            XmlDocument xdoc = new XmlDocument();
                            xdoc.Load(stream);
                            XmlNodeList siNodes = xdoc.GetElementsByTagName("si", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                            foreach (XmlNode si in siNodes)
                            {
                                XmlNode tEl = null;
                                foreach (XmlNode child in si.ChildNodes)
                                {
                                    if (child.LocalName == "t") { tEl = child; break; }
                                }
                                sharedStrings.Add(tEl != null ? tEl.InnerText : "");
                            }
                        }

                        string sheetXml = Path.Combine(unzippedPath, sheetTarget.Replace("/", "\\"));
                        if (File.Exists(sheetXml))
                        {
                            using (Stream stream = File.OpenRead(sheetXml))
                            {
                                XmlDocument xdoc = new XmlDocument();
                                xdoc.Load(stream);
                                string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                                XmlNodeList rows = xdoc.GetElementsByTagName("row", ns);

                                var rawRows = new List<List<string>>();

                                foreach (XmlNode rowEl in rows)
                                {
                                    var rowData = new Dictionary<int, string>();
                                    int maxCol = -1;

                                    foreach (XmlNode cellEl in rowEl.ChildNodes)
                                    {
                                        if (cellEl.LocalName != "c") continue;

                                        string refVal = cellEl.Attributes["r"] != null ? cellEl.Attributes["r"].Value : null;
                                        var match = Regex.Match(refVal ?? "", @"([A-Z]+)");
                                        if (match.Success)
                                        {
                                            string colStr = match.Groups[1].Value;
                                            int colIdx = 0;
                                            foreach (char c in colStr)
                                            {
                                                colIdx = colIdx * 26 + (c - 'A' + 1);
                                            }
                                            colIdx--;

                                            string tType = cellEl.Attributes["t"] != null ? cellEl.Attributes["t"].Value : null;
                                            XmlNode valEl = null;
                                            foreach (XmlNode child in cellEl.ChildNodes)
                                            {
                                                if (child.LocalName == "v") { valEl = child; break; }
                                            }

                                            string val = null;
                                            if (valEl != null)
                                            {
                                                val = valEl.InnerText;
                                                int idx;
                                                if (tType == "s" && int.TryParse(val, out idx))
                                                {
                                                    if (idx >= 0 && idx < sharedStrings.Count)
                                                        val = sharedStrings[idx];
                                                }
                                            }

                                            rowData[colIdx] = val;
                                            if (colIdx > maxCol) maxCol = colIdx;
                                        }
                                    }

                                    if (maxCol >= 0)
                                    {
                                        var rowList = new List<string>();
                                        for (int i = 0; i <= maxCol; i++)
                                        {
                                            string tempVal = rowData.ContainsKey(i) ? rowData[i] : "";
                                            rowList.Add(tempVal != null ? tempVal : "");
                                        }
                                        rawRows.Add(rowList);
                                    }
                                }

                                // Generic N-level column-wise analysis
                                {
                                    bool usesColumns = false;
                                    foreach (var rowList in rawRows)
                                    {
                                        int firstCol = -1;
                                        for (int i = 0; i < rowList.Count; i++)
                                        {
                                            if (!string.IsNullOrWhiteSpace(rowList[i]))
                                            {
                                                firstCol = i;
                                                break;
                                            }
                                        }
                                        if (firstCol > 0)
                                        {
                                            usesColumns = true;
                                            break;
                                        }
                                    }

                                    var extractedRows = new List<Tuple<int, string>>();
                                    int minLevelCol = 999;

                                    foreach (var rowList in rawRows)
                                    {
                                        int firstCol = -1;
                                        for (int i = 0; i < rowList.Count; i++)
                                        {
                                            if (!string.IsNullOrWhiteSpace(rowList[i]))
                                            {
                                                firstCol = i;
                                                break;
                                            }
                                        }

                                        if (firstCol == -1) continue;

                                        string rawVal = rowList[firstCol];
                                        string name = rawVal.Trim();
                                        if (string.IsNullOrWhiteSpace(name)) continue;
                                        if (name == "Sections" || name.StartsWith("MBOM", StringComparison.OrdinalIgnoreCase) || name == "Descriptive Part Name") continue;

                                        int levelCol = firstCol;
                                        int leadingSpaces = 0;
                                        foreach (char c in rawVal)
                                        {
                                            if (c == ' ') leadingSpaces++;
                                            else break;
                                        }

                                        // If the file uses indentation (e.g., from NX Assembly Navigator export)
                                        if (leadingSpaces > 0 && firstCol == 0 && !usesColumns)
                                        {
                                            levelCol = leadingSpaces / 4;
                                        }
                                        else
                                        {
                                            // If the same name is duplicated in a later column, use the later one as the level indicator
                                            for (int i = firstCol + 1; i < rowList.Count; i++)
                                            {
                                                if (!string.IsNullOrWhiteSpace(rowList[i]) && rowList[i].Trim() == name)
                                                {
                                                    levelCol = i;
                                                }
                                            }
                                        }

                                        if (levelCol < minLevelCol) minLevelCol = levelCol;
                                        extractedRows.Add(new Tuple<int, string>(levelCol, name));
                                    }

                                    var currentLevelIds = new Dictionary<int, string>();

                                    foreach (var row in extractedRows)
                                    {
                                        int level = (row.Item1 - minLevelCol) + 1;
                                        string name = row.Item2;
                                        int quantity = 1;
                                        var match = Regex.Match(name.Trim(), @"(?i)\s+x\s*(\d+)$", RegexOptions.RightToLeft);
                                        if (match.Success)
                                        {
                                            if (int.TryParse(match.Groups[1].Value, out int q)) quantity = q;
                                            name = name.Substring(0, match.Index).Trim();
                                        }
                                        string id = Guid.NewGuid().ToString();

                                        string parentId = "RootId";
                                        
                                        // Look back upwards through the levels to find the immediate parent
                                        for (int i = level - 1; i >= 1; i--)
                                        {
                                            if (currentLevelIds.ContainsKey(i) && currentLevelIds[i] != null)
                                            {
                                                parentId = currentLevelIds[i];
                                                break;
                                            }
                                        }

                                        // Register this node's ID at the current level
                                        currentLevelIds[level] = id;
                                        
                                        // Clear all deeper levels so new branches don't attach to old sub-assemblies
                                        var keysToClear = new List<int>();
                                        foreach (var k in currentLevelIds.Keys)
                                        {
                                            if (k > level) keysToClear.Add(k);
                                        }
                                        foreach (var k in keysToClear) currentLevelIds.Remove(k);

                                        nodes.Add(new MBOMNode(id, name, level, parentId, quantity));
                                    }
                                }
                        }
                    }
                }
            }
            finally
            {
                if (tempDir != null && Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, true); } catch { }
                }
            }
            return nodes;
        }
        private void GetAbsolutePosition(Component comp, out Point3d loc, out Matrix3x3 ori)
        {
            loc = new Point3d(0.0, 0.0, 0.0);
            ori = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
            
            Component current = comp;
            while (current != null && current.Parent != null)
            {
                current.GetPosition(out Point3d pLoc, out Matrix3x3 pOri);
                
                double nx = pOri.Xx * loc.X + pOri.Xy * loc.Y + pOri.Xz * loc.Z + pLoc.X;
                double ny = pOri.Yx * loc.X + pOri.Yy * loc.Y + pOri.Yz * loc.Z + pLoc.Y;
                double nz = pOri.Zx * loc.X + pOri.Zy * loc.Y + pOri.Zz * loc.Z + pLoc.Z;
                loc.X = nx; loc.Y = ny; loc.Z = nz;
                
                Matrix3x3 newOri = new Matrix3x3();
                newOri.Xx = pOri.Xx * ori.Xx + pOri.Xy * ori.Yx + pOri.Xz * ori.Zx;
                newOri.Xy = pOri.Xx * ori.Xy + pOri.Xy * ori.Yy + pOri.Xz * ori.Zy;
                newOri.Xz = pOri.Xx * ori.Xz + pOri.Xy * ori.Yz + pOri.Xz * ori.Zz;
                
                newOri.Yx = pOri.Yx * ori.Xx + pOri.Yy * ori.Yx + pOri.Yz * ori.Zx;
                newOri.Yy = pOri.Yx * ori.Xy + pOri.Yy * ori.Yy + pOri.Yz * ori.Zy;
                newOri.Yz = pOri.Yx * ori.Xz + pOri.Yy * ori.Yz + pOri.Yz * ori.Zz;
                
                newOri.Zx = pOri.Zx * ori.Xx + pOri.Zy * ori.Yx + pOri.Zz * ori.Zx;
                newOri.Zy = pOri.Zx * ori.Xy + pOri.Zy * ori.Yy + pOri.Zz * ori.Zy;
                newOri.Zz = pOri.Zx * ori.Xz + pOri.Zy * ori.Yz + pOri.Zz * ori.Zz;
                
                ori = newOri;
                
                current = current.Parent;
            }
        }

        private void GetComponentsRecursive(Component comp, Dictionary<string, string> compDict, Part ebomPart, Dictionary<string, List<Point3d>> origins, Dictionary<string, List<Matrix3x3>> orientations, Dictionary<string, List<string>> refSets, Dictionary<string, List<int>> layers, Dictionary<string, List<bool>> suppresses)
        {
            string name = (comp.DisplayName ?? "").Trim();
            try
            {
                string path = comp.Prototype.OwningPart.FullPath;
                string leafName = comp.Prototype.OwningPart.Leaf;
                if (!string.IsNullOrWhiteSpace(path))
                {
                    if (!compDict.ContainsKey(name)) compDict[name] = path;
                    if (!string.IsNullOrWhiteSpace(leafName) && !compDict.ContainsKey(leafName)) compDict[leafName] = path;
                    
                    if (!origins.ContainsKey(name))
                    {
                        origins[name] = new List<Point3d>();
                        orientations[name] = new List<Matrix3x3>();
                        refSets[name] = new List<string>();
                        layers[name] = new List<int>();
                        suppresses[name] = new List<bool>();
                    }
                    Point3d loc = new Point3d(0.0, 0.0, 0.0);
                    Matrix3x3 ori = new Matrix3x3
                    {
                        Xx = 1.0, Xy = 0.0, Xz = 0.0,
                        Yx = 0.0, Yy = 1.0, Yz = 0.0,
                        Zx = 0.0, Zy = 0.0, Zz = 1.0
                    };
                    try
                    {
                        GetAbsolutePosition(comp, out loc, out ori);
                    }
                    catch
                    {
                        try { comp.GetPosition(out loc, out ori); } catch { }
                    }
                    origins[name].Add(loc);
                    orientations[name].Add(ori);
                    refSets[name].Add(comp.ReferenceSet);
                    layers[name].Add(comp.Layer);
                    suppresses[name].Add(comp.IsSuppressed);
                }
            }
            catch { }

            foreach (Component child in comp.GetChildren())
            {
                GetComponentsRecursive(child, compDict, ebomPart, origins, orientations, refSets, layers, suppresses);
            }
        }

        private string ResolvePartPath(string name, Dictionary<string, string> compDict, Dictionary<string, string> diskParts)
        {
            // Remove quantity suffix from Excel output (e.g., "Tyre #1 x 4" -> "Tyre #1")
            string strippedName = System.Text.RegularExpressions.Regex.Replace(name.Trim(), @"\s+[xX]\s*\d+$", "");
            string cleanTarget = CleanName(strippedName);

            // 1. Direct lookup in diskParts
            foreach (var kvp in diskParts)
            {
                if (CleanName(kvp.Key) == cleanTarget) return kvp.Value;
            }

            // 2. Lookup in compDict
            foreach (var kvp in compDict)
            {
                if (CleanName(kvp.Key) == cleanTarget) return kvp.Value;
            }

            return null;
        }

        private Part FindLoadedPart(Session session, string path)
        {
            string norm = Path.GetFullPath(path).ToLowerInvariant();
            foreach (Part p in session.Parts)
            {
                try
                {
                    if (Path.GetFullPath(p.FullPath).ToLowerInvariant() == norm) return p;
                }
                catch { }
            }
            return null;
        }

        private string GetSafePartPath(string outputFolder, string partName)
        {
            string safeName = Regex.Replace(partName, @"[\\/*?:""<>|]", "");
            return Path.Combine(outputFolder, safeName + ".prt");
        }

        private string CleanForFilenameCompare(string filename)
        {
            if (string.IsNullOrEmpty(filename)) return "";
            string s = Path.GetFileNameWithoutExtension(filename);
            s = s.Replace("\u00A0", ""); // remove non-breaking space
            s = s.Replace(" ", ""); // remove normal space
            return s.Trim().ToLowerInvariant();
        }

        private void ForceCloseConflictingParts(Session session, string newPath)
        {
            string cleanTargetName = CleanForFilenameCompare(newPath);
            foreach (Part p in session.Parts.ToArray())
            {
                try
                {
                    string pName = CleanForFilenameCompare(p.FullPath);
                    if (pName == cleanTargetName)
                    {
                        p.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, null);
                    }
                }
                catch { }
            }
        }

        private Part CreateNewPart(Session session, string outputFolder, string partName, out string path)
        {
            path = GetSafePartPath(outputFolder, partName);
            Console.WriteLine($"[CreateNewPart] Creating: {partName} -> {path}");

            if (File.Exists(path))
            {
                try { File.Delete(path); } 
                catch (Exception e) { throw new Exception($"Failed to delete existing file {path}: {e.Message}"); }
            }

            ForceCloseConflictingParts(session, path);

            Console.WriteLine($"[CreateNewPart] Loaded parts before uf.Part.New for '{partName}':");
            foreach (Part p in session.Parts)
            {
                Console.WriteLine("   " + p.FullPath);
            }

            UFSession uf = UFSession.GetUFSession();
            Tag partTag;
            try
            {
                uf.Part.New(path, 1, out partTag); // 1 = metric (mm)
            }
            catch (Exception ex)
            {
                throw new Exception($"uf.Part.New failed for '{path}'. Exception: {ex.Message}");
            }
            
            Part part = FindLoadedPart(session, path);
            if (part == null)
            {
                throw new Exception("Part not found in session after UF.Part.New: " + path);
            }
            return part;
        }

        private Part OpenExisting(Session session, string path, out string errorMsg)
        {
            errorMsg = null;
            Console.WriteLine($"[OpenExisting] Opening: {path}");
            Part existing = FindLoadedPart(session, path);
            if (existing != null) return existing;

            try
            {
                PartLoadStatus loadStatus;
                Part part = session.Parts.Open(path, out loadStatus);
                if (part == null)
                {
                    if (loadStatus.NumberUnloadedParts > 0)
                    {
                        errorMsg = "LoadStatus Code: " + loadStatus.GetStatus(0);
                    }
                    else
                    {
                        errorMsg = "Session.Parts.Open returned null but LoadStatus is empty.";
                    }
                }
                loadStatus.Dispose();
                return part;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return null;
            }
        }

        private Component AddComp(Part parentPart, Part compPart, string compName, Point3d loc, Matrix3x3 ori, string refSet = "MODEL", int layer = -1, bool isSuppressed = false)
        {
            try
            {
                PartLoadStatus partStatus;
                Component c = parentPart.ComponentAssembly.AddComponent(compPart, refSet, compName, loc, ori, -1, out partStatus);
                if (layer >= 1 && layer <= 256)
                {
                    c.Layer = layer;
                }
                if (isSuppressed)
                {
                    c.Suppress();
                }
                partStatus.Dispose();
                return c;
            }
            catch
            {
                return null;
            }
        }
        private void GetTransform(string rawName, int instanceIdx, Dictionary<string, List<Point3d>> origins, Dictionary<string, List<Matrix3x3>> orientations, out Point3d loc, out Matrix3x3 ori)
        {
            loc = new Point3d(0.0, 0.0, 0.0);
            ori = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
            string strippedName = System.Text.RegularExpressions.Regex.Replace(rawName.Trim(), @"\s+[xX]\s*\d+$", "");
            string lookupName = origins.ContainsKey(rawName) ? rawName : strippedName;
            
            if (origins.ContainsKey(lookupName))
            {
                var locList = origins[lookupName];
                if (instanceIdx >= 0 && instanceIdx < locList.Count)
                {
                    loc = locList[instanceIdx];
                    ori = orientations[lookupName][instanceIdx];
                }
                else if (locList.Count > 0)
                {
                    loc = locList[locList.Count - 1];
                    ori = orientations[lookupName][locList.Count - 1];
                }
            }
        }

        private void GetLocalTransform(Point3d parentLoc, Matrix3x3 parentOri, Point3d childAbsLoc, Matrix3x3 childAbsOri, out Point3d localLoc, out Matrix3x3 localOri)
        {
            // R_p^T (transpose of parent orientation matrix is its inverse)
            double rpt_xx = parentOri.Xx; double rpt_xy = parentOri.Yx; double rpt_xz = parentOri.Zx;
            double rpt_yx = parentOri.Xy; double rpt_yy = parentOri.Yy; double rpt_yz = parentOri.Zy;
            double rpt_zx = parentOri.Xz; double rpt_zy = parentOri.Yz; double rpt_zz = parentOri.Zz;

            // T_c - T_p
            double dx = childAbsLoc.X - parentLoc.X;
            double dy = childAbsLoc.Y - parentLoc.Y;
            double dz = childAbsLoc.Z - parentLoc.Z;

            // T_local = R_p^T * (T_c - T_p)
            localLoc = new Point3d();
            localLoc.X = rpt_xx * dx + rpt_xy * dy + rpt_xz * dz;
            localLoc.Y = rpt_yx * dx + rpt_yy * dy + rpt_yz * dz;
            localLoc.Z = rpt_zx * dx + rpt_zy * dy + rpt_zz * dz;

            // R_local = R_p^T * R_c
            localOri = new Matrix3x3();
            localOri.Xx = rpt_xx * childAbsOri.Xx + rpt_xy * childAbsOri.Yx + rpt_xz * childAbsOri.Zx;
            localOri.Xy = rpt_xx * childAbsOri.Xy + rpt_xy * childAbsOri.Yy + rpt_xz * childAbsOri.Zy;
            localOri.Xz = rpt_xx * childAbsOri.Xz + rpt_xy * childAbsOri.Yz + rpt_xz * childAbsOri.Zz;

            localOri.Yx = rpt_yx * childAbsOri.Xx + rpt_yy * childAbsOri.Yx + rpt_yz * childAbsOri.Zx;
            localOri.Yy = rpt_yx * childAbsOri.Xy + rpt_yy * childAbsOri.Yy + rpt_yz * childAbsOri.Zy;
            localOri.Yz = rpt_yx * childAbsOri.Xz + rpt_yy * childAbsOri.Yz + rpt_yz * childAbsOri.Zz;

            localOri.Zx = rpt_zx * childAbsOri.Xx + rpt_zy * childAbsOri.Yx + rpt_zz * childAbsOri.Zx;
            localOri.Zy = rpt_zx * childAbsOri.Xy + rpt_zy * childAbsOri.Yy + rpt_zz * childAbsOri.Zy;
            localOri.Zz = rpt_zx * childAbsOri.Xz + rpt_zy * childAbsOri.Yz + rpt_zz * childAbsOri.Zz;
        }


        private void GetPlacement(string rawName, int instanceIdx, Dictionary<string, List<Point3d>> origins, Dictionary<string, List<Matrix3x3>> orientations, Dictionary<string, List<string>> refSets, Dictionary<string, List<int>> layers, Dictionary<string, List<bool>> suppresses, out Point3d loc, out Matrix3x3 ori, out string refSet, out int layer, out bool isSuppressed)
        {
            loc = new Point3d(0.0, 0.0, 0.0);
            ori = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
            refSet = "MODEL";
            layer = -1;
            isSuppressed = false;

            string strippedName = System.Text.RegularExpressions.Regex.Replace(rawName.Trim(), @"\s+[xX]\s*\d+$", "");
            string lookupName = origins.ContainsKey(rawName) ? rawName : strippedName;

            if (origins.ContainsKey(lookupName))
            {
                var locList = origins[lookupName];
                if (instanceIdx >= 0 && instanceIdx < locList.Count)
                {
                    loc = locList[instanceIdx];
                    ori = orientations[lookupName][instanceIdx];
                    refSet = refSets[lookupName][instanceIdx];
                    layer = layers[lookupName][instanceIdx];
                    isSuppressed = suppresses[lookupName][instanceIdx];
                }
                else if (locList.Count > 0)
                {
                    loc = locList[locList.Count - 1];
                    ori = orientations[lookupName][locList.Count - 1];
                    refSet = refSets[lookupName][locList.Count - 1];
                    layer = layers[lookupName][locList.Count - 1];
                    isSuppressed = suppresses[lookupName][locList.Count - 1];
                }
            }
        }

        private void SaveAndClose(Session session, Part part)
        {
            try
            {
                part.Save(BasePart.SaveComponents.False, BasePart.CloseAfterSave.False);
            }
            catch { }
            try
            {
                part.Close(BasePart.CloseWholeTree.False, BasePart.CloseModified.CloseModified, null);
            }
            catch { }
        }

        public GenerateResult GenerateMBOM(string ebomPath, string excelPath, string outputFolder)
        {
            try
            {
                // 0. Clean output folder
                Directory.CreateDirectory(outputFolder);
                /* Commenting out cleanup because we are generating exact original names, 
                   we don't want to accidentally delete source parts if the user sets outputFolder = inputFolder.
                   It's safer to only delete if the file exists exactly as we create it. */

                // 1. Parse Excel mapping
                var nodes = ParseExcelMapping(excelPath);
                if (nodes == null || nodes.Count == 0)
                {
                    return new GenerateResult { Success = false, Message = "Excel sheet mapping is empty or invalid." };
                }

                // --- DEBUG DUMP ---
                using (var writer = new StreamWriter(Path.Combine(outputFolder, "tree_dump.txt")))
                {
                    writer.WriteLine("Parsed Nodes:");
                    foreach (var n in nodes)
                    {
                        writer.WriteLine(new string(' ', n.Level * 4) + n.Name + " (L" + n.Level + ")");
                    }
                }
                // ------------------

                Session session = Session.GetSession();

                // 2. Open EBOM and collect component paths
                NXOpen.LoadOptions lo = session.Parts.LoadOptions;
                lo.ComponentsToLoad = NXOpen.LoadOptions.LoadComponents.All;
                lo.UsePartialLoading = false;
                try { lo.SetInterpartData(false, NXOpen.LoadOptions.Parent.Immediate); } catch { }
                PartLoadStatus status1;
                session.Parts.OpenBaseDisplay(ebomPath, out status1);
                status1.Dispose();
                Part ebomPart = session.Parts.Work;

                var compDict = new Dictionary<string, string>();
                var origins = new Dictionary<string, List<Point3d>>();
                var orientations = new Dictionary<string, List<Matrix3x3>>();
                var refSets = new Dictionary<string, List<string>>();
                var layers = new Dictionary<string, List<int>>();
                var suppresses = new Dictionary<string, List<bool>>();
                var instanceCounters = new Dictionary<string, int>();
                if (ebomPart != null && ebomPart.ComponentAssembly.RootComponent != null)
                {
                    GetComponentsRecursive(ebomPart.ComponentAssembly.RootComponent, compDict, ebomPart, origins, orientations, refSets, layers, suppresses);
                }

                string ebomDir = Path.GetDirectoryName(ebomPath);
                var diskParts = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(ebomDir) && Directory.Exists(ebomDir))
                {
                    foreach (string f in Directory.GetFiles(ebomDir, "*.prt"))
                    {
                        string filename = Path.GetFileNameWithoutExtension(f);
                        diskParts[filename] = f;
                    }
                }

                // Close all parts to free up names in the session, preventing "File already exists" 
                // when MBOM parts share the exact same names as EBOM parts.
                if (ebomPart != null)
                {
                    try { ebomPart.Close(BasePart.CloseWholeTree.True, BasePart.CloseModified.CloseModified, null); } catch { }
                }
                session.Parts.CloseAll(BasePart.CloseModified.CloseModified, null);

                // Force NX to clear undo cache and natively close all parts to release memory locks
                try { session.DeleteAllUndoMarks(); } catch { }
                try { UFSession.GetUFSession().Part.CloseAll(); } catch { }

                Console.WriteLine("Remaining loaded parts in session after CloseAll:");
                foreach (Part p in session.Parts.ToArray())
                {
                    Console.WriteLine(" - " + p.FullPath);
                    try
                    {
                        p.Close(BasePart.CloseWholeTree.True, BasePart.CloseModified.CloseModified, null);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("   Failed to force close: " + ex.Message);
                    }
                }

                // 3. Mark assemblies
                var parentIds = new Dictionary<string, bool>();
                foreach (var n in nodes) { parentIds[n.ParentId] = true; }
                foreach (var n in nodes)
                {
                    n.IsAssembly = parentIds.ContainsKey(n.Id);
                }

                // 3.5 Top-Down pre-pass to assign InstanceIndices deterministically
                var topDownCounters = new Dictionary<string, int>();
                Action<string> assignIndices = null;
                assignIndices = (pId) =>
                {
                    foreach (var n in nodes)
                    {
                        if (n.ParentId == pId)
                        {
                            if (!topDownCounters.ContainsKey(n.Name)) topDownCounters[n.Name] = 0;
                            n.InstanceIndices.Clear();
                            for (int i = 0; i < n.Quantity; i++)
                            {
                                n.InstanceIndices.Add(topDownCounters[n.Name]);
                                topDownCounters[n.Name]++;
                            }
                            if (n.IsAssembly)
                            {
                                assignIndices(n.Id);
                            }
                        }
                    }
                };
                assignIndices("RootId");

                // 4. Build assemblies bottom-up
                var assemblyNodes = new List<MBOMNode>();
                foreach(var n in nodes) { if (n.IsAssembly) assemblyNodes.Add(n); }
                assemblyNodes.Sort((a, b) => b.Level.CompareTo(a.Level));

                // Assign unique PartFileName using non-breaking spaces to prevent NX Pack All
                // while keeping the visual name identical to the user.
                var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = nodes.Count - 1; i >= 0; i--)
                {
                    var n = nodes[i];
                    string baseName = n.Name;
                    if (nameCounts.ContainsKey(baseName))
                    {
                        nameCounts[baseName]++;
                        // Append standard underscore suffix for duplicates to avoid Windows filename issues
                        n.PartFileName = baseName + "_" + (nameCounts[baseName] - 1);
                    }
                    else
                    {
                        nameCounts[baseName] = 1;
                        n.PartFileName = baseName;
                    }
                }

                var assemblyPaths = new Dictionary<string, string>(); // Key is Node.Id
                int createdAssemblies = 0;
                int resolvedLeaves = 0;
                int missedLeaves = 0;
                List<string> missedList = new List<string>();

                foreach (var assNode in assemblyNodes)
                {
                    string assPath;
                    Part assPart = CreateNewPart(session, outputFolder, assNode.PartFileName, out assPath);
                    assemblyPaths[assNode.Id] = assPath;
                    createdAssemblies++;

                    var children = new List<MBOMNode>();
                    foreach(var n in nodes) { if (n.ParentId == assNode.Id) children.Add(n); }
                    foreach (var child in children)
                    {
                        if (child.IsAssembly)
                        {
                            string childPath;
                            if (assemblyPaths.TryGetValue(child.Id, out childPath))
                            {
                                string dummyErr;
                                Part childPart = OpenExisting(session, childPath, out dummyErr);
                                if (childPart != null) 
                                {
                                for (int inst = 0; inst < child.Quantity; inst++)
                                {
                                    int childIdx = child.InstanceIndices != null && child.InstanceIndices.Count > inst ? child.InstanceIndices[inst] : 0;
                                    int parentIdx = assNode.InstanceIndices != null && assNode.InstanceIndices.Count > 0 ? assNode.InstanceIndices[0] : 0;

                                    Point3d loc; Matrix3x3 ori; string refSet; int layer; bool isSupp;
                                    GetPlacement(child.Name, childIdx, origins, orientations, refSets, layers, suppresses, out loc, out ori, out refSet, out layer, out isSupp);
                                    Point3d pLoc; Matrix3x3 pOri;
                                    GetTransform(assNode.Name, parentIdx, origins, orientations, out pLoc, out pOri);
                                    Point3d localLoc; Matrix3x3 localOri;
                                    GetLocalTransform(pLoc, pOri, loc, ori, out localLoc, out localOri);
                                    AddComp(assPart, childPart, child.Name, localLoc, localOri, refSet, layer, isSupp);
                                }
                                }
                            }
                        }
                        else
                        {
                            string leafEbomPath = ResolvePartPath(child.Name, compDict, diskParts);
                            if (leafEbomPath != null)
                            {
                                string outLeafPath = GetSafePartPath(outputFolder, child.PartFileName);
                                string copyError = null;
                                if (!File.Exists(outLeafPath))
                                {
                                    try { File.Copy(leafEbomPath, outLeafPath, true); } 
                                    catch (Exception ex) { copyError = "Copy Error: " + ex.Message; }
                                }
                                
                                string openError;
                                Part childPart = OpenExisting(session, outLeafPath, out openError);
                                if (childPart != null)
                                {
                                    for (int inst = 0; inst < child.Quantity; inst++)
                                    {
                                        int childIdx = child.InstanceIndices != null && child.InstanceIndices.Count > inst ? child.InstanceIndices[inst] : 0;
                                        int parentIdx = assNode.InstanceIndices != null && assNode.InstanceIndices.Count > 0 ? assNode.InstanceIndices[0] : 0;

                                        Point3d loc; Matrix3x3 ori; string refSet; int layer; bool isSuppressed;
                                        GetPlacement(child.Name, childIdx, origins, orientations, refSets, layers, suppresses, out loc, out ori, out refSet, out layer, out isSuppressed);
                                        Point3d pLoc; Matrix3x3 pOri;
                                        GetTransform(assNode.Name, parentIdx, origins, orientations, out pLoc, out pOri);
                                        Point3d localLoc; Matrix3x3 localOri;
                                        GetLocalTransform(pLoc, pOri, loc, ori, out localLoc, out localOri);
                                        AddComp(assPart, childPart, child.Name, localLoc, localOri, refSet, layer, isSuppressed);
                                    }
                                    resolvedLeaves += child.Quantity;
                                }
                                else
                                {
                                    missedLeaves++;
                                    string reason = copyError ?? openError ?? "Unknown Error";
                                    missedList.Add(child.Name + " (" + reason + ") -> Path: " + outLeafPath);
                                }
                            }
                            else
                            {
                                missedLeaves++;
                                missedList.Add(child.Name + " (Not Found)");
                            }
                        }
                    }

                    SaveAndClose(session, assPart);
                }

                // 5. Create root assembly
                string rootPath;
                Part rootPart = CreateNewPart(session, outputFolder, "MBOM_Generated", out rootPath);

                var l1Nodes = new List<MBOMNode>();
                foreach(var n in nodes) { if (n.Level == 1) l1Nodes.Add(n); }
                foreach (var l1 in l1Nodes)
                {
                    if (l1.IsAssembly)
                    {
                        string l1Path;
                        if (assemblyPaths.TryGetValue(l1.Id, out l1Path))
                        {
                            string dummyErr;
                            Part l1Part = OpenExisting(session, l1Path, out dummyErr);
                            if (l1Part != null) 
                            {
                                int childIdx = l1.InstanceIndices != null && l1.InstanceIndices.Count > 0 ? l1.InstanceIndices[0] : 0;
                                Point3d absLoc; Matrix3x3 absOri; string refSet; int layer; bool isSupp;
                                GetPlacement(l1.Name, childIdx, origins, orientations, refSets, layers, suppresses, out absLoc, out absOri, out refSet, out layer, out isSupp);
                                Point3d pLoc = new Point3d(0,0,0);
                                Matrix3x3 pOri = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
                                Point3d localLoc; Matrix3x3 localOri;
                                GetLocalTransform(pLoc, pOri, absLoc, absOri, out localLoc, out localOri);
                                AddComp(rootPart, l1Part, l1.Name, localLoc, localOri, refSet, layer, isSupp);
                            }
                        }
                    }
                    else
                    {
                        string leafEbomPath = ResolvePartPath(l1.Name, compDict, diskParts);
                        if (leafEbomPath != null)
                        {
                            string outLeafPath = GetSafePartPath(outputFolder, l1.PartFileName);
                            string copyError = null;
                            if (!File.Exists(outLeafPath))
                            {
                                try { File.Copy(leafEbomPath, outLeafPath, true); } 
                                catch (Exception ex) { copyError = "Copy Error: " + ex.Message; }
                            }
                            
                            string openError;
                            Part l1Part = OpenExisting(session, outLeafPath, out openError);
                            if (l1Part != null)
                            {
                                for (int inst = 0; inst < l1.Quantity; inst++)
                                {
                                    int childIdx = l1.InstanceIndices != null && l1.InstanceIndices.Count > inst ? l1.InstanceIndices[inst] : 0;
                                    Point3d absLoc; Matrix3x3 absOri; string refSet; int layer; bool isSupp;
                                    GetPlacement(l1.Name, childIdx, origins, orientations, refSets, layers, suppresses, out absLoc, out absOri, out refSet, out layer, out isSupp);
                                    Point3d pLoc = new Point3d(0,0,0);
                                    Matrix3x3 pOri = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
                                    Point3d localLoc; Matrix3x3 localOri;
                                    GetLocalTransform(pLoc, pOri, absLoc, absOri, out localLoc, out localOri);
                                    AddComp(rootPart, l1Part, l1.Name, localLoc, localOri, refSet, layer, isSupp);
                                }
                                resolvedLeaves += l1.Quantity;
                            }
                            else
                            {
                                missedLeaves++;
                                string reason = copyError ?? openError ?? "Unknown Error";
                                missedList.Add(l1.Name + " (" + reason + ") -> Path: " + outLeafPath);
                            }
                        }
                    }
                }

                rootPart.Save(BasePart.SaveComponents.False, BasePart.CloseAfterSave.False);

                // Fit the generated MBOM CAD assembly to screen (Ctrl+F equivalent)
                try
                {
                    PartLoadStatus fitLoadStatus;
                    session.Parts.SetDisplay(rootPart, false, false, out fitLoadStatus);
                    if (fitLoadStatus != null) fitLoadStatus.Dispose();
                    ModelingView workView = session.Parts.Display != null
                        ? session.Parts.Display.ModelingViews.WorkView
                        : null;
                    if (workView != null)
                        workView.Fit();
                }
                catch { /* Non-critical: fit view may fail in headless contexts */ }

                // Write Level 2 parts list for the standalone Snapshot Journal
                List<string> level2Parts = new List<string>();
                foreach (var node in nodes)
                {
                    if (node.Level == 2 && node.IsAssembly)
                    {
                        string partPath;
                        if (assemblyPaths.TryGetValue(node.Id, out partPath) && File.Exists(partPath))
                        {
                            level2Parts.Add(partPath);
                        }
                    }
                }
                string l2ListPath = Path.Combine(outputFolder, "Level2_Parts.txt");
                File.WriteAllLines(l2ListPath, level2Parts.ToArray());


                // Stage 3: Export MBOM Excel from the root assembly tree
                string excelExportPath = Path.Combine(outputFolder, "MBOM_Export.xlsx");
                ExportMBOMExcel(session, rootPart, excelExportPath);

                string msg = string.Format("MBOM CAD generation successful.\nMBOM CAD : {0}\nMBOM Excel: {1}",
                    rootPath, excelExportPath);

                return new GenerateResult { Success = true, Message = msg };
            }
            catch (Exception ex)
            {
                return new GenerateResult { Success = false, Message = "Generation failed: " + ex.ToString() };
            }
        }

        // ==========================================================
        // STAGE 2: Snapshots of Level 2 sub-assemblies
        // ==========================================================

        // ==========================================================
        // STAGE 3: Export MBOM Excel from MBOM CAD assembly tree
        // ==========================================================

        private void ExportMBOMExcel(Session session, Part rootPart, string outputPath)
        {
            // Traverse root assembly and collect (level, partName) rows
            var rows = new List<Tuple<int, string>>();
            if (rootPart != null && rootPart.ComponentAssembly.RootComponent != null)
            {
                foreach (Component topComp in rootPart.ComponentAssembly.RootComponent.GetChildren())
                {
                    TraverseForExcel(topComp, 1, rows);
                }
            }

            if (rows.Count == 0) return;

            // Determine max depth to set number of columns
            int maxDepth = 1;
            foreach (var r in rows) { if (r.Item1 > maxDepth) maxDepth = r.Item1; }

            // Build Open XML XLSX in a temp directory, then ZIP
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            try
            {
                // Collect all string values for the shared strings table
                var allStrings = new List<string>();
                // Build header strings
                for (int d = 1; d <= maxDepth; d++)
                    allStrings.Add("L" + d);
                // Part name strings
                foreach (var r in rows)
                    if (!allStrings.Contains(r.Item2))
                        allStrings.Add(r.Item2);

                // --- [Content_Types].xml ---
                File.WriteAllText(Path.Combine(tempDir, "[Content_Types].xml"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml\"/>" +
                    "</Types>");

                // --- _rels/.rels ---
                Directory.CreateDirectory(Path.Combine(tempDir, "_rels"));
                File.WriteAllText(Path.Combine(tempDir, "_rels", ".rels"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");

                // --- xl/workbook.xml ---
                Directory.CreateDirectory(Path.Combine(tempDir, "xl"));
                File.WriteAllText(Path.Combine(tempDir, "xl", "workbook.xml"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
                    "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    "<sheets><sheet name=\"MBOM\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                    "</workbook>");

                // --- xl/_rels/workbook.xml.rels ---
                Directory.CreateDirectory(Path.Combine(tempDir, "xl", "_rels"));
                File.WriteAllText(Path.Combine(tempDir, "xl", "_rels", "workbook.xml.rels"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings\" Target=\"sharedStrings.xml\"/>" +
                    "</Relationships>");

                // --- xl/sharedStrings.xml ---
                var sbSS = new System.Text.StringBuilder();
                sbSS.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
                sbSS.Append("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" count=\"" + allStrings.Count + "\" uniqueCount=\"" + allStrings.Count + "\">" );
                foreach (var s in allStrings)
                {
                    string escaped = s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
                    sbSS.Append("<si><t xml:space=\"preserve\">" + escaped + "</t></si>");
                }
                sbSS.Append("</sst>");
                File.WriteAllText(Path.Combine(tempDir, "xl", "sharedStrings.xml"), sbSS.ToString());

                // --- xl/worksheets/sheet1.xml ---
                Directory.CreateDirectory(Path.Combine(tempDir, "xl", "worksheets"));
                var sbSheet = new System.Text.StringBuilder();
                sbSheet.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
                sbSheet.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

                // Header row
                sbSheet.Append("<row r=\"1\">");
                for (int d = 1; d <= maxDepth; d++)
                {
                    int ssIdx = allStrings.IndexOf("L" + d);
                    string colLetter = GetColumnLetter(d);
                    sbSheet.Append("<c r=\"" + colLetter + "1\" t=\"s\"><v>" + ssIdx + "</v></c>");
                }
                sbSheet.Append("</row>");

                // Data rows
                for (int i = 0; i < rows.Count; i++)
                {
                    int rowNum = i + 2; // 1-based, header is row 1
                    int depth = rows[i].Item1;
                    string partName = rows[i].Item2;
                    int ssIdx = allStrings.IndexOf(partName);
                    string colLetter = GetColumnLetter(depth);
                    sbSheet.Append("<row r=\"" + rowNum + "\"><c r=\"" + colLetter + rowNum + "\" t=\"s\"><v>" + ssIdx + "</v></c></row>");
                }

                sbSheet.Append("</sheetData></worksheet>");
                File.WriteAllText(Path.Combine(tempDir, "xl", "worksheets", "sheet1.xml"), sbSheet.ToString());

                // ZIP everything into .xlsx
                if (File.Exists(outputPath)) File.Delete(outputPath);
                ZipFile.CreateFromDirectory(tempDir, outputPath);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private void TraverseForExcel(Component comp, int depth, List<Tuple<int, string>> rows)
        {
            string name = (comp.DisplayName ?? comp.Name ?? "").Trim();
            // Strip trailing non-breaking spaces used for deduplication
            name = name.TrimEnd('\u00A0').Trim();
            if (!string.IsNullOrEmpty(name))
                rows.Add(Tuple.Create(depth, name));

            foreach (Component child in comp.GetChildren())
            {
                TraverseForExcel(child, depth + 1, rows);
            }
        }

        private string GetColumnLetter(int colIndex) // 1-based
        {
            string result = "";
            while (colIndex > 0)
            {
                colIndex--;
                result = (char)('A' + colIndex % 26) + result;
                colIndex /= 26;
            }
            return result;
        }

        public static int GetUnloadOption(string dummy) { return (int)Session.LibraryUnloadOption.Immediately; }

        public static void Main(string[] args)
        {
            string ebomPath = @"d:\Aditya Pattar\Sonalika NX Integration\Ebom\STL_tractor\EBOM.prt";
            string excelPath = @"d:\Aditya Pattar\Sonalika NX Integration\eBOM-mBOM\ExtractedExcel";
            string outputFolder = @"d:\Aditya Pattar\Sonalika NX Integration\eBOM-mBOM\Output_CAD_CS";

            if (args.Length >= 3)
            {
                ebomPath = args[0];
                excelPath = args[1];
                outputFolder = args[2];
            }

            MBOMEngine engine = new MBOMEngine();
            var result = engine.GenerateMBOM(ebomPath, excelPath, outputFolder);

            Console.WriteLine("\nSuccess: " + result.Success);
            Console.WriteLine("Message: " + result.Message);
        }
    }
}

