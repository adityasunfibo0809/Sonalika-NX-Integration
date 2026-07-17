using System;
using System.IO;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.Positioning;

public class ExtractAssemblyData
{
    public static void Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: run_journal ExtractAssemblyData.cs -args <input_prt> <output_txt>");
            return;
        }

        string partPath = args[0];
        string outputPath = args[1];

        Session theSession = Session.GetSession();
        PartLoadStatus loadStatus;
        Part part = (Part)theSession.Parts.OpenBaseDisplay(partPath, out loadStatus);
        loadStatus.Dispose();

        if (part == null)
        {
            Console.WriteLine("Failed to open part: " + partPath);
            return;
        }

        using (StreamWriter sw = new StreamWriter(outputPath))
        {
            sw.WriteLine("=== Assembly Data for " + part.Leaf + " ===");
            
            if (part.ComponentAssembly != null && part.ComponentAssembly.RootComponent != null)
            {
                Traverse(part.ComponentAssembly.RootComponent, 0, sw);
            }
            else
            {
                sw.WriteLine("No components found.");
            }
        }
    }

    private static void Traverse(Component comp, int level, StreamWriter sw)
    {
        string indent = new string(' ', level * 4);
        
        Point3d pos;
        Matrix3x3 ori;
        try { comp.GetPosition(out pos, out ori); } 
        catch { pos = new Point3d(); ori = new Matrix3x3(); }
        
        Point3d absPos = new Point3d();
        Matrix3x3 absOri = new Matrix3x3();
        try { GetAbsolutePosition(comp, out absPos, out absOri); } catch { }

        sw.WriteLine(indent + "Component: " + comp.DisplayName);
        Part prototypePart = comp.Prototype as Part;
        if (prototypePart != null)
        {
            sw.WriteLine(indent + "  Prototype: " + prototypePart.Leaf);
        }
        sw.WriteLine(indent + "  Reference Set: " + comp.ReferenceSet);
        sw.WriteLine(indent + "  Is Suppressed: " + comp.IsSuppressed);
        sw.WriteLine(indent + "  Local Position: [" + pos.X + ", " + pos.Y + ", " + pos.Z + "]");
        sw.WriteLine(indent + "  Absolute Position: [" + absPos.X + ", " + absPos.Y + ", " + absPos.Z + "]");
        sw.WriteLine(indent + "  Abs Orientation X: [" + absOri.Xx + ", " + absOri.Xy + ", " + absOri.Xz + "]");
        sw.WriteLine(indent + "  Layer: " + comp.Layer);
        sw.WriteLine("");

        foreach (Component child in comp.GetChildren())
        {
            Traverse(child, level + 1, sw);
        }
    }

    private static void GetAbsolutePosition(Component comp, out Point3d loc, out Matrix3x3 ori)
    {
        loc = new Point3d(0.0, 0.0, 0.0);
        ori = new Matrix3x3 { Xx = 1.0, Xy = 0.0, Xz = 0.0, Yx = 0.0, Yy = 1.0, Yz = 0.0, Zx = 0.0, Zy = 0.0, Zz = 1.0 };
        
        Component current = comp;
        while (current != null)
        {
            Point3d pLoc; Matrix3x3 pOri;
            current.GetPosition(out pLoc, out pOri);
            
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

    public static int GetUnloadOption(string arg)
    {
        return System.Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
    }
}
