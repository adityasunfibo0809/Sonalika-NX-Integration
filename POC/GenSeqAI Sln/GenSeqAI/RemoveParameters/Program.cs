using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.Features;
using NXOpen.UF;

namespace RemoveParameters
{
    public class Program
    {

        public static UI theUI;
        public static NXOpen.Session theSession;
        public static NXOpen.Part workPart;
        public static NXOpen.ListingWindow listingWindow;

        public static void ExtractAllFeatures(out List<Feature> featuresToDumb)
        {
            featuresToDumb = new List<Feature>();
            listingWindow.Open();
            listingWindow.WriteLine("Listing features");
            try
            {
                Feature[] features = workPart.Features.ToArray();
                foreach (Feature feature in features)
                {
                    // Skip datum / reference / already dumb
                    if (feature is DatumFeature) continue;
                    if (!feature.Suppressed)
                    {
                        featuresToDumb.Add(feature);
                        listingWindow.WriteLine($"Added feature to {feature.Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                listingWindow.WriteLine("Error: " + ex.Message);
            }
        }

        public static void RemoveParametersFromFeature(Feature feature)
        {
            
            if(feature is null) return;
            
            try
            {
                string featureName = feature.ToString();
                NXOpen.Features.RemoveParametersBuilder removeParametersBuilder = workPart.Features.CreateRemoveParametersBuilder();
                NXOpen.Body[] bodies = feature.GetBodies();
                
                if(bodies.Length == 0)
                {
                    listingWindow.WriteLine($"No bodies found for feature: {featureName}");
                    return;
                }

                NXOpen.Body body = (NXOpen.Body) feature.GetBodies()[0];
                bool added = removeParametersBuilder.Objects.Add(body);
                NXOpen.NXObject nXObject = removeParametersBuilder.Commit();
                removeParametersBuilder.Destroy();
                
                listingWindow.WriteLine($"Removed parameters for feature: {featureName}");
            
            }
            catch (Exception ex)
            {
                listingWindow.WriteLine($"Error removing parameters: {ex.Message}");
            }
        }
        public static void RemoveParametersFromFeatures(List<Feature> features)
        {
            foreach (Feature feature in features)
            {
                RemoveParametersFromFeature(feature);
            }
        }

        public static int Main(string[] args)
        {
            theSession = NXOpen.Session.GetSession();
            workPart = theSession.Parts.Work;
            listingWindow = theSession.ListingWindow;
            theUI = NXOpen.UI.GetUI();

            List<Feature> featuresToDumb = new List<Feature>();
            ExtractAllFeatures(out featuresToDumb);
            RemoveParametersFromFeatures(featuresToDumb);

            return 0;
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
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }
    }
}
