using NXOpen;
using NXOpen.UF;
using System;
using System.Collections.Generic;


namespace CopySelectedComponents
{
    public class CopyParts
    {
        private static Session theSession;
        private static List<NXOpen.Assemblies.Component> selectedComponents;
        private static NXOpen.Part displayPart;
        private static NXOpen.Part workPart;

        public static string outputDir;
        public static string assemblyName;
        public static TaggedObject[] taggedObjects;

        public static void CreateAssembly()
        {
            theSession = Session.GetSession();
            NXOpen.Part assemblyClone = theSession.Parts.NewDisplay($"{outputDir}\\{assemblyName}_new.prt", NXOpen.Part.Units.Millimeters);
            theSession.Parts.SetWork(assemblyClone);
            
            workPart = theSession.Parts.Work;
            displayPart = theSession.Parts.Display;

            NXOpen.PartSaveStatus partSaveStatus = workPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);

            selectedComponents = new List<NXOpen.Assemblies.Component>();
            foreach (NXOpen.TaggedObject taggedObject in taggedObjects)
            {
                NXOpen.Assemblies.Component selectedObject = taggedObject as NXOpen.Assemblies.Component;
                if (selectedObject != null)
                    selectedComponents.Add(selectedObject);
            }
        }

        public static void CopySelectedComponents()
        {
            NXOpen.Part assemblyClone = theSession.Parts.Work;
            NXOpen.Assemblies.ComponentAssembly compAssy = assemblyClone.ComponentAssembly;

            foreach (NXOpen.Assemblies.Component component in selectedComponents)
            {
                string refSetName = "MODEL";
                Part prototypePart = (NXOpen.Part) component.Prototype;
                string partFilePath = prototypePart.FullPath;
                string outputPartFilePath = $"{outputDir}\\{prototypePart.Name}_new.prt";
                System.IO.File.Copy(partFilePath, outputPartFilePath, true);

                string compName = $"{prototypePart.Name}_new";

                PartLoadStatus status = null;
                NXOpen.Point3d origin = new NXOpen.Point3d(0, 0, 0);
                int layers = -1;

                // Create an identity matrix to use for orientation
                NXOpen.Matrix3x3 matrix = new NXOpen.Matrix3x3();
                matrix.Xx = 1;
                matrix.Xy = 0;
                matrix.Xz = 0;
                matrix.Yx = 0;
                matrix.Yy = 1;
                matrix.Yz = 0;
                matrix.Zx = 0;
                matrix.Zy = 0;
                matrix.Zz = 1;

                NXOpen.Assemblies.Component clonedComponent = compAssy.AddComponent(outputPartFilePath, refSetName, compName, origin, matrix, layers, out status);
            }

            theSession.Parts.SetWork(assemblyClone);
            displayPart.ModelingViews.WorkView.Fit();
            workPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
        }
    }
}
