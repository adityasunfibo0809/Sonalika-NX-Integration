using NXOpen;
using NXOpen.UF;
using System;
using System.Collections.Generic;


namespace GenSeqAI
{
    public class CopyParts
    {
        private static Session theSession;
        private static List<NXOpen.Assemblies.Component> selectedComponents;
        private static NXOpen.Part displayPart;
        private static NXOpen.Part workPart;
        private static NXOpen.Assemblies.Component baseComponent;
        private static NXOpen.Assemblies.Component clonedBaseComponent;
        private static Dictionary<NXOpen.Assemblies.Component, NXOpen.Point3d> componentOrigins;
        private static Dictionary<NXOpen.Assemblies.Component, NXOpen.Matrix3x3> componentOrientations;
        public static Dictionary<NXOpen.Assemblies.Component, string> originalComponentNames;

        public static string outputDir;
        public static string assemblyName;
        public static TaggedObject[] taggedObjects;

        public static void Init(
            string outDir, string assemName, NXOpen.Assemblies.Component baseComp,
            TaggedObject[] objs,
            Dictionary<NXOpen.Assemblies.Component, NXOpen.Point3d> compOrigins,
            Dictionary<NXOpen.Assemblies.Component, NXOpen.Matrix3x3> compOrientations
        )
        {
            outputDir = outDir;
            assemblyName = assemName;
            taggedObjects = objs;
            baseComponent = baseComp;
            clonedBaseComponent = null;
            componentOrigins = compOrigins;
            componentOrientations = compOrientations;
            originalComponentNames = new Dictionary<NXOpen.Assemblies.Component, string>();
        }

        public static void CreateAssembly()
        {
            theSession = Session.GetSession();
            string uniqueId = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            NXOpen.Part assemblyClone = theSession.Parts.NewDisplay($"{outputDir}\\{assemblyName}_{uniqueId}_new.prt", NXOpen.Part.Units.Millimeters);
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
            NXOpen.ListingWindow listingWindow = theSession.ListingWindow;
            int count = 0;

            foreach (NXOpen.Assemblies.Component component in selectedComponents)
            {
                string refSetName = "MODEL";
                Part prototypePart = (NXOpen.Part) component.Prototype;
                string partFilePath = prototypePart.FullPath;
                
                string outputPartFilePath = $"{outputDir}\\{prototypePart.Leaf}_{count}_new.prt";
                // listingWindow.WriteLine($"Copying {partFilePath} to {outputPartFilePath}");

                System.IO.File.Copy(partFilePath, outputPartFilePath, true);

                string compName = $"{prototypePart.Leaf}_new";
                PartLoadStatus status = null;
                int layers = -1;

                // Create an identity matrix to use for orientation
                NXOpen.Point3d origin = componentOrigins[component];
                NXOpen.Matrix3x3 matrix = componentOrientations[component];
                NXOpen.Assemblies.Component clonedComponent = compAssy.AddComponent(outputPartFilePath, refSetName, compName, origin, matrix, layers, out status);

                if (component == baseComponent)
                {
                    clonedBaseComponent = clonedComponent;
                }
                originalComponentNames[clonedComponent] = component.DisplayName;
                count++;
            }

            theSession.Parts.SetWork(assemblyClone);
            displayPart.ModelingViews.WorkView.Fit();
            workPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
        }

        public static NXOpen.Assemblies.Component GetBaseComponent()
        {
            return clonedBaseComponent;
        }
    }
}
