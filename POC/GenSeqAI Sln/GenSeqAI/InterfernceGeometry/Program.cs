using System;
using System.Collections.Generic;
using System.Xml.Linq;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.CAE;
using NXOpen.UF;
using static NXOpen.BodyDes.OnestepUnformBuilder;

struct InterferenceBodyAttributes
{
    NXOpen.Body body;
    double density;
    double weight;
    double surfaceArea;
    double volume;
    public InterferenceBodyAttributes(NXOpen.Body body, double density, double weight, double surfaceArea, double volume)
    {
        this.body = body;
        this.density = density;
        this.weight = weight;
        this.surfaceArea = surfaceArea;
        this.volume = volume;
    }
};

namespace InterfernceGeometry
{
    internal class Program
    {

        static NXOpen.Session theSession = null;
        static NXOpen.Part workPart = null;
        static NXOpen.Part displayPart = null;
        static NXOpen.ListingWindow listingWindow = null;

        public static void Main(string[] args)
        {
            theSession = NXOpen.Session.GetSession();
            workPart = theSession.Parts.Work;
            displayPart = theSession.Parts.Display;
            listingWindow = theSession.ListingWindow;
            
            NXOpen.Assemblies.Component rootComponent = displayPart.ComponentAssembly.RootComponent;
            NXOpen.Part part = (NXOpen.Part) rootComponent.Prototype;

            calculateInterferenceBodies();

            NXOpen.Body[] bodies = part.Bodies.ToArray();
            List<InterferenceBodyAttributes> interferenceBodyList;
            calculateInterferenceBodyProperties(bodies, out interferenceBodyList);
        }

        public static void calculateInterferenceBodies()
        {
            try {

                List<NXOpen.Body> bodyList1 = new List<NXOpen.Body>();
                List<NXOpen.Body> bodyList2 = new List<NXOpen.Body>();

                NXOpen.Assemblies.ClearanceAnalysisBuilder clearanceAnalysisBuilder = workPart.AssemblyManager.CreateClearanceAnalysisBuilder(null);
                clearanceAnalysisBuilder.CalculationMethod = NXOpen.Assemblies.ClearanceAnalysisBuilder.CalculationMethodType.ExactifLoaded;
                clearanceAnalysisBuilder.ClearanceBetween = NXOpen.Assemblies.ClearanceAnalysisBuilder.ClearanceBetweenEntity.Bodies;
                clearanceAnalysisBuilder.ClearanceSetName = "SET1";
                clearanceAnalysisBuilder.Layer = 1;
                NXOpen.NXObject nXObject = clearanceAnalysisBuilder.Commit();
                clearanceAnalysisBuilder.Destroy();

                NXOpen.Assemblies.ClearanceSet clearanceSet = ((NXOpen.Assemblies.ClearanceSet) nXObject);
                clearanceSet.PerformAnalysis(NXOpen.Assemblies.ClearanceSet.ReanalyzeOutOfDateExcludedPairs.False);

                foreach (NXOpen.Assemblies.Component component in workPart.ComponentAssembly.RootComponent.GetChildren())
                {
                    NXOpen.Part part = (NXOpen.Part)component.Prototype;
                    foreach (NXOpen.Body body in part.Bodies)
                    {
                        bodyList1.Add(body);
                        bodyList2.Add(body);
                    }
                }

                NXOpen.Body[] bodies1 = bodyList1.ToArray();
                NXOpen.Body[] bodies2 = bodyList2.ToArray();
                listingWindow.Open();
                listingWindow.WriteLine("Number of bodies in set 1: " + bodies1.Length);
                listingWindow.WriteLine("Number of bodies in set 2: " + bodies2.Length);

                clearanceSet.CreateInterferenceGeometry(bodies1, bodies2);
            }
            catch (Exception ex)
            {
                UI.GetUI().NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }

        public static void calculateInterferenceBodyProperties(NXOpen.Body[] bodies, out List<InterferenceBodyAttributes> interferenceBodyList)
        {
            interferenceBodyList = new List<InterferenceBodyAttributes>();
            try
            {

                NXOpen.Session theSession = NXOpen.Session.GetSession();
                foreach (NXOpen.Body body in bodies)
                {

                    NXOpen.IBody[] interferenceBodies = new NXOpen.IBody[1];
                    interferenceBodies[0] = body;
                    double[] massprops;
                    double weight;
                    NXOpen.Point3d centroid;
                    double[] centroidunit;
                    double density;
                    double[] axis;
                    theSession.Measurement.GetBodyProperties(interferenceBodies, 0.98999999999999999, false, out massprops, out weight, out centroid, out centroidunit, out density, out axis);
                    interferenceBodyList.Add(new InterferenceBodyAttributes(body, density, weight, massprops[0], massprops[1]));
                }
            }
            catch (Exception ex)
            {
                UI.GetUI().NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }

        public static int GetUnloadOption(string arg)
        {
            return System.Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
        }

        public static void UnloadLibrary(string arg)
        {
            try
            {
                GetUnloadOption(arg);
            }
            catch (Exception ex)
            {
                UI.GetUI().NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }
    }
}
