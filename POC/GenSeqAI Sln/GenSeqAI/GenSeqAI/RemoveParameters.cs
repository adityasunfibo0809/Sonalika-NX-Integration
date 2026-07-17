using NXOpen;
using NXOpen.Features;
using System;
using System.Collections.Generic;


namespace GenSeqAI
{
    internal class RemoveParameters
    {
        private static UI theUI;
        private static NXOpen.Session theSession;
        private static NXOpen.Part workPart;
        private static List<NXOpen.TaggedObject> taggedObjects;

        public static void Init()
        {
            theSession = Session.GetSession();
            theUI = UI.GetUI();
            workPart = theSession.Parts.Work;
            taggedObjects = new List<NXOpen.TaggedObject>();
        }

        private static void ExtractAllFeatures(out List<Feature> featuresToDumb)
        {
            featuresToDumb = new List<Feature>();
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
                    }
                }
            }
            catch (Exception ex)
            {
                // listingWindow.WriteLine("Error: " + ex.Message);
            }
        }

        private static void RemoveParametersFromFeature(Feature feature)
        {
            if (feature is null) return;
            try
            {
                string featureName = feature.ToString();
                NXOpen.Features.RemoveParametersBuilder removeParametersBuilder = workPart.Features.CreateRemoveParametersBuilder();
                NXOpen.Body[] bodies = feature.GetBodies();

                if (bodies.Length == 0)
                {
                    // listingWindow.WriteLine($"No bodies found for feature: {featureName}");
                    return;
                }

                NXOpen.Body body = (NXOpen.Body)feature.GetBodies()[0];
                bool added = removeParametersBuilder.Objects.Add(body);
                NXOpen.NXObject nXObject = removeParametersBuilder.Commit();
                removeParametersBuilder.Destroy();

                // listingWindow.WriteLine($"Removed parameters for feature: {featureName}");

            }
            catch (Exception ex)
            {
                // listingWindow.WriteLine($"Error removing parameters: {ex.Message}");
            }
        }
        private static void RemoveParametersFromFeatures(List<Feature> features)
        {
            foreach (Feature feature in features)
            {
                RemoveParametersFromFeature(feature);
            }
        }

        private static void SelectAllSketches()
        {
            try
            {
                Sketch[] sketches = workPart.Sketches.ToArray();
                foreach (Sketch sketch in sketches)
                {
                    taggedObjects.Add(sketch);
                    // listingWindow.WriteLine($"Added sketch to delete: {sketch.Name}");
                }
            }
            catch (Exception ex)
            {
                // listingWindow.WriteLine("Error deleting sketches: " + ex.Message);
            }
        }

        private static void SelectEmptySolidBodies()
        {
            try
            {
                Body[] bodies = workPart.Bodies.ToArray();
                foreach (Body body in bodies)
                {
                    NXOpen.Body[] selectedBodies = new NXOpen.Body[] { body };
                    theSession.Measurement.GetBoundingBoxProperties(
                         selectedBodies,
                         0,
                         new Point3d(0.0, 0.0, 0.0),
                         false,
                         out Point3d[] boxPoints,
                         out Point3d[] boxVectors,
                         out double[] edgeLength,
                         out Point3d ptOrigin,
                         out Point3d ptExtreme,
                         out double boxVolume
                    );

                    if (boxVolume == 0)
                    {
                        taggedObjects.Add(body);
                        // listingWindow.WriteLine($"Added empty solid body to delete: {body.Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                // listingWindow.WriteLine("Error selecting empty solid bodies: " + ex.Message);
            }
        }

        private static void DeleteObjects()
        {
            foreach (var taggedObject in taggedObjects)
            {
                try
                {
                    NXOpen.TaggedObject[] objectsToDelete = new TaggedObject[1] { taggedObject };
                    int nErrs = theSession.UpdateManager.AddObjectsToDeleteList(objectsToDelete);
                    NXOpen.Session.UndoMarkId id = theSession.NewestVisibleUndoMark;
                    nErrs = theSession.UpdateManager.DoUpdate(id);
                }
                catch (Exception ex)
                {
                    // listingWindow.WriteLine("Error deleting objects: " + ex.Message);
                }
            }
        }

        public static void GenerateDumbBodiesForCurrentWorkPart()
        {
            workPart = theSession.Parts.Work;
            List<Feature> featuresToDumb = new List<Feature>();
            ExtractAllFeatures(out featuresToDumb);
            RemoveParametersFromFeatures(featuresToDumb);

            SelectAllSketches();
            SelectEmptySolidBodies();
            DeleteObjects();
        }
    }
}
