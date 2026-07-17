using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.IO.Compression;

class DumpExcel
{
    static void Main()
    {
        string excelPath = @"d:\Aditya Pattar\Sonalika NX Integration\STL_tractor2\MBOM Updated.xlsx";
        string outputPath = @"d:\Aditya Pattar\Sonalika NX Integration\excel_dump.txt";
        
        List<string> lines = new List<string>();
        
        using (ZipArchive archive = ZipFile.OpenRead(excelPath))
        {
            var sharedStringsEntry = archive.GetEntry("xl/sharedStrings.xml");
            List<string> sharedStrings = new List<string>();
            if (sharedStringsEntry != null)
            {
                using (Stream stream = sharedStringsEntry.Open())
                {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(stream);
                    XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
                    nsmgr.AddNamespace("ss", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    foreach (XmlNode node in doc.SelectNodes("//ss:si", nsmgr))
                    {
                        string t = "";
                        foreach (XmlNode tNode in node.SelectNodes(".//ss:t", nsmgr)) t += tNode.InnerText;
                        sharedStrings.Add(t);
                    }
                }
            }

            var sheetEntry = archive.GetEntry("xl/worksheets/sheet1.xml") ?? archive.GetEntry("xl/worksheets/sheet2.xml");
            using (Stream stream = sheetEntry.Open())
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(stream);
                XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
                nsmgr.AddNamespace("ss", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

                int rowCount = 0;
                foreach (XmlNode rowNode in doc.SelectNodes("//ss:sheetData/ss:row", nsmgr))
                {
                    rowCount++;
                    int maxCol = -1;
                    Dictionary<int, string> rowData = new Dictionary<int, string>();
                    foreach (XmlNode cellEl in rowNode.SelectNodes("ss:c", nsmgr))
                    {
                        string rAtt = cellEl.Attributes["r"]?.Value;
                        if (rAtt != null)
                        {
                            string colStr = System.Text.RegularExpressions.Regex.Match(rAtt, @"^[A-Z]+").Value;
                            int colIdx = 0;
                            foreach (char c in colStr) colIdx = colIdx * 26 + (c - 'A' + 1);
                            colIdx--;

                            string tType = cellEl.Attributes["t"]?.Value;
                            XmlNode valEl = cellEl.SelectSingleNode("ss:v", nsmgr);
                            string val = valEl?.InnerText;
                            if (val != null && tType == "s" && int.TryParse(val, out int idx) && idx < sharedStrings.Count)
                                val = sharedStrings[idx];
                            
                            rowData[colIdx] = val;
                            if (colIdx > maxCol) maxCol = colIdx;
                        }
                    }

                    if (maxCol >= 0)
                    {
                        int levelCol = -1;
                        string name = "";
                        for (int i = 0; i <= maxCol; i++)
                        {
                            string val = rowData.ContainsKey(i) ? rowData[i] : "";
                            if (levelCol == -1 && !string.IsNullOrWhiteSpace(val))
                            {
                                levelCol = i;
                                name = val.Trim();
                            }
                        }

                        if (levelCol != -1 && !string.IsNullOrWhiteSpace(name))
                        {
                            lines.Add($"Row {rowCount}: [L{levelCol + 1}] {name}");
                        }
                    }
                }
            }
        }
        File.WriteAllLines(outputPath, lines);
        Console.WriteLine("Done.");
    }
}
