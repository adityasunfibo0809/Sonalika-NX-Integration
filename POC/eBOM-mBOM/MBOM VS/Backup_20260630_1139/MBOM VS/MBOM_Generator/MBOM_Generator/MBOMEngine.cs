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

        public MBOMNode(string id, string name, int level, string parentId)
        {
            Id = id;
            Name = name;
            Level = level;
            ParentId = parentId;
            IsAssembly = false;
            PartFileName = name;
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
                                    var currentLevelIds = new Dictionary<int, string>();
                                    int rowIdx = 0;

                                    foreach (var rowList in rawRows)
                                    {
                                        rowIdx++;

                                        // Find first non-empty column to detect level (1-indexed: col0 = L1, col1 = L2, etc.)
                                        int levelCol = -1;
                                        string name = "";
                                        for (int i = 0; i < rowList.Count; i++)
                                        {
                                            if (!string.IsNullOrWhiteSpace(rowList[i]))
                                            {
                                                levelCol = i;
                                                name = rowList[i].Trim();
                                                break;
                                            }
                                        }

                                        // Skip empty rows or well-known header/section rows
                                        if (levelCol == -1 || string.IsNullOrWhiteSpace(name)) continue;
                                        if (name == "Sections" || name.StartsWith("MBOM", StringComparison.OrdinalIgnoreCase) || name == "Descriptive Part Name") continue;

                                        // Level is 1-based: col0 = Level 1, col1 = Level 2, etc.
                                        int level = levelCol + 1;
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

                                        nodes.Add(new MBOMNode(id, name, level, parentId));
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

        private void GetComponentsRecursive(Component comp, Dictionary<string, string> compDict)
        {
            string name = (comp.DisplayName ?? "").Trim();
            try
            {
                string path = comp.Prototype.OwningPart.FullPath;
                if (!string.IsNullOrWhiteSpace(path) && !compDict.ContainsKey(name))
                {
                    compDict[name] = path;
                }
            }
            catch { }

            foreach (Component child in comp.GetChildren())
            {
                GetComponentsRecursive(child, compDict);
            }
        }

        private string ResolvePartPath(string name, Dictionary<string, string> compDict, Dictionary<string, string> diskParts)
        {
            string cleanTarget = CleanName(name);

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

            // 3. Loose lookup
            foreach (var kvp in diskParts)
            {
                string cleanKey = CleanName(kvp.Key);
                if (cleanTarget.Contains(cleanKey) || cleanKey.Contains(cleanTarget))
                    return kvp.Value;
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

        private Part CreateNewPart(Session session, string outputFolder, string partName, out string path)
        {
            path = GetSafePartPath(outputFolder, partName);
            if (File.Exists(path))
            {
                try { File.Delete(path); } catch { }
            }

            UFSession uf = UFSession.GetUFSession();
            Tag partTag;
            uf.Part.New(path, 1, out partTag); // 1 = metric (mm)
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

        private Component AddComp(Part parentPart, Part compPart, string compName)
        {
            try
            {
                Point3d loc = new Point3d(0.0, 0.0, 0.0);
                Matrix3x3 ori = new Matrix3x3
                {
                    Xx = 1.0, Xy = 0.0, Xz = 0.0,
                    Yx = 0.0, Yy = 1.0, Yz = 0.0,
                    Zx = 0.0, Zy = 0.0, Zz = 1.0
                };

                PartLoadStatus partStatus;
                Component c = parentPart.ComponentAssembly.AddComponent(compPart, "MODEL", compName, loc, ori, -1, out partStatus);
                partStatus.Dispose();
                return c;
            }
            catch
            {
                return null;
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
                PartLoadStatus status1;
                session.Parts.OpenBaseDisplay(ebomPath, out status1);
                status1.Dispose();
                Part ebomPart = session.Parts.Work;

                var compDict = new Dictionary<string, string>();
                if (ebomPart != null && ebomPart.ComponentAssembly.RootComponent != null)
                {
                    GetComponentsRecursive(ebomPart.ComponentAssembly.RootComponent, compDict);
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
                session.Parts.CloseAll(BasePart.CloseModified.CloseModified, null);

                // 3. Mark assemblies
                var parentIds = new Dictionary<string, bool>();
                foreach (var n in nodes) { parentIds[n.ParentId] = true; }
                foreach (var n in nodes)
                {
                    n.IsAssembly = parentIds.ContainsKey(n.Id);
                }

                // 4. Build assemblies bottom-up
                var assemblyNodes = new List<MBOMNode>();
                foreach(var n in nodes) { if (n.IsAssembly) assemblyNodes.Add(n); }
                assemblyNodes.Sort((a, b) => b.Level.CompareTo(a.Level));

                // Assign unique PartFileName using non-breaking spaces to prevent NX Pack All
                // while keeping the visual name identical to the user.
                var nameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = assemblyNodes.Count - 1; i >= 0; i--)
                {
                    var n = assemblyNodes[i];
                    string baseName = n.Name;
                    if (nameCounts.ContainsKey(baseName))
                    {
                        nameCounts[baseName]++;
                        // Append non-breaking space (\u00A0) for duplicates
                        n.PartFileName = baseName + new string('\u00A0', nameCounts[baseName] - 1);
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
                                if (childPart != null) AddComp(assPart, childPart, child.Name);
                            }
                        }
                        else
                        {
                            string leafEbomPath = ResolvePartPath(child.Name, compDict, diskParts);
                            if (leafEbomPath != null)
                            {
                                string outLeafPath = Path.Combine(outputFolder, Path.GetFileName(leafEbomPath));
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
                                    AddComp(assPart, childPart, child.Name);
                                    resolvedLeaves++;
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
                            if (l1Part != null) AddComp(rootPart, l1Part, l1.Name);
                        }
                    }
                    else
                    {
                        string leafEbomPath = ResolvePartPath(l1.Name, compDict, diskParts);
                        if (leafEbomPath != null)
                        {
                            string outLeafPath = Path.Combine(outputFolder, Path.GetFileName(leafEbomPath));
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
                                AddComp(rootPart, l1Part, l1.Name);
                                resolvedLeaves++;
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

                string msg = string.Format("MBOM CAD generation successful.\nRoot: {0}\nCreated Assemblies: {1}\nResolved Leaves: {2}\nMissed Leaves: {3}\nMBOM Excel: {4}",
                    rootPath, createdAssemblies, resolvedLeaves, missedLeaves,
                    excelExportPath);

                if (missedLeaves > 0)
                {
                    var take5 = new List<string>();

                    for (int i = 0; i < Math.Min(5, missedList.Count); i++) take5.Add(missedList[i]);
                    msg += "\nMissed list (first 5):\n" + string.Join("\n", take5.ToArray());
                }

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

