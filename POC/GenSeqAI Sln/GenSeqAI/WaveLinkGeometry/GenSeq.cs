using System;
using System.Collections.Generic;
using System.IO;
using NXOpen;
using NXOpen.UF;


namespace GenSeqAI
{
    internal class GenSeq
    {
        private NXOpen.Session theSession = null;
        private NXOpen.Part workPart = null;
        private NXOpen.Part rootPart = null;
        private NXOpen.Part displayPart = null;
        private NXOpen.Assemblies.Component dumbBodyParentComponent = null;
        private NXOpen.Part dumbBodyComponentPart = null;
        private NXOpen.ListingWindow listingWindow = null;
        private NXOpen.NXObject nXComponentObject = null;
        private string parentAssemblyName = String.Empty;
        private string baseDir = String.Empty;
        private string objOutputPath = String.Empty;
        private Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.Assemblies.Component>> dumBodyComponents;
        private Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.BodyDumbRule>> dumbBodyRules;
        private Dictionary<string, NXOpen.Assemblies.Component> dumbPartComponentNames;

        public GenSeq()
        {
            theSession = NXOpen.Session.GetSession();
            workPart = theSession.Parts.Work;
            rootPart = workPart;
            displayPart = theSession.Parts.Display;
            listingWindow = theSession.ListingWindow;
            dumbBodyRules = new Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.BodyDumbRule>>();
            dumBodyComponents = new Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.Assemblies.Component>>();
            dumbPartComponentNames = new Dictionary<string, NXOpen.Assemblies.Component>();

            InitializeOutputDir();
        }

        private void InitializeOutputDir()
        {
            NXOpen.Assemblies.Component rootComponent = displayPart.ComponentAssembly.RootComponent;
            parentAssemblyName = rootComponent.DisplayName;
            baseDir = AppContext.BaseDirectory;
            objOutputPath = $"{baseDir}/output/{parentAssemblyName}";

            Directory.CreateDirectory(objOutputPath);
            RemoveAllFilesInDirectory(objOutputPath);
        }

        public string GetWorkPartName() { return workPart.Name; }

        private NXOpen.FileNew CreateNewFile(string componentFileName)
        {

            NXOpen.FileNew componentFile = theSession.Parts.FileNew();
            componentFile.UseBlankTemplate = false;
            componentFile.ApplicationName = "ModelTemplate";
            componentFile.Units = NXOpen.Part.Units.Millimeters;
            componentFile.TemplateType = NXOpen.FileNewTemplateType.Item;
            componentFile.TemplatePresentationName = "Model";
            componentFile.AllowTemplatePostPartCreationAction(false);
            componentFile.TemplateFileName = "model-plain-1-mm-template.prt";
            string baseDir = System.IO.Path.GetDirectoryName(workPart.FullPath);
            componentFile.NewFileName = System.IO.Path.Combine(baseDir, componentFileName + "_component.prt");
            componentFile.MakeDisplayedPart = false;

            return componentFile;
        }
        private NXObject CreateComponent(string componentName, bool isDumbBodyParent = true)
        {
            NXOpen.FileNew componentFile;
            NXOpen.Assemblies.CreateNewComponentBuilder createNewComponentBuilder = workPart.AssemblyManager.CreateNewComponentBuilder();

            if (isDumbBodyParent)
            {
                componentFile = CreateNewFile(GetWorkPartName());
                createNewComponentBuilder.NewComponentName = GetWorkPartName() + "_COMPONENT";
            }
            else
            {
                componentFile = CreateNewFile(componentName);
                createNewComponentBuilder.NewComponentName = componentName + "_COMPONENT";
            }

            createNewComponentBuilder.ReferenceSetName = "MODEL";
            createNewComponentBuilder.OriginalObjectsDeleted = false;
            createNewComponentBuilder.NewFile = componentFile;
            nXComponentObject = createNewComponentBuilder.Commit();

            createNewComponentBuilder.Destroy();
            theSession.CleanUpFacetedFacesAndEdges();

            return nXComponentObject;
        }

        public void ActivateComponent()
        {
            CreateComponent("");
            dumbBodyParentComponent = ((NXOpen.Assemblies.Component) nXComponentObject);
            dumbBodyComponentPart = (NXOpen.Part) dumbBodyParentComponent.Prototype;
            NXOpen.PartSaveStatus partSaveStatus = dumbBodyComponentPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
            partSaveStatus.Dispose();
        }

        private NXOpen.PartLoadStatus LoadPartFully(NXOpen.Assemblies.Component component)
        {
            NXOpen.Part part = (NXOpen.Part) component.Prototype;
            NXOpen.PartLoadStatus partLoadStatus = part.LoadThisPartFully();
            return partLoadStatus;
        }

        private void LoadPartsFully(ref List<NXOpen.Assemblies.Component> componentList)
        {
            foreach (NXOpen.Assemblies.Component component in componentList)
                LoadPartFully(component);
        }

        private void GetAllComponents(
            NXOpen.Assemblies.Component parentComponent,
            ref List<NXOpen.Assemblies.Component> componentList)
        {
            if (parentComponent.GetChildren().Length > 0)
            {
                foreach (var component in parentComponent.GetChildren())
                    GetAllComponents(component, ref componentList);
            }
            else if ((NXObject) parentComponent != nXComponentObject)
                componentList.Add(parentComponent);
        }

        private void DisplayComponentNames(ref List<NXOpen.Assemblies.Component> componentList)
        {
            foreach (var component in componentList) 
            {
                // // listingWindow.WriteLine(component.DisplayName);
            }
        }

        private void SetDumbBodyComponentAsDisplayPart()
        {
            NXOpen.PartLoadStatus loadStatus;
            theSession.Parts.SetActiveDisplay(dumbBodyComponentPart, DisplayPartOption.AllowAdditional, PartDisplayPartWorkPartOption.SameAsDisplay, out loadStatus);
            displayPart = theSession.Parts.Display;
            displayPart.ModelingViews.WorkView.Fit();
        }

        private void CreateComponentsForAllDumbBodies(NXOpen.Assemblies.Component component)
        {
            NXOpen.Part part = (NXOpen.Part) component.Prototype;
            NXOpen.Body[] bodies = part.Bodies.ToArray();
            NXOpen.PartLoadStatus partLoadStatus;

            string componentTag = component.Tag.ToString();
            theSession.Parts.SetWorkComponent(dumbBodyParentComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
            workPart = theSession.Parts.Work;
            dumBodyComponents[component] = new Dictionary<Body, NXOpen.Assemblies.Component>();

            foreach (NXOpen.Body body in bodies)
            {
                if (body.IsSolidBody || body.IsSheetBody)
                {
                    NXOpen.Assemblies.Component dumbBodyComponent = (NXOpen.Assemblies.Component)CreateComponent(componentTag + "_" + body.Tag.ToString(), false);
                    dumBodyComponents[component][body] = dumbBodyComponent;
                    dumbPartComponentNames.Add(dumbBodyComponent.DisplayName, dumbBodyComponent);
                    NXOpen.Part dumbBodyPart = (NXOpen.Part)dumbBodyComponent.Prototype;
                    NXOpen.PartSaveStatus partSaveStatus = dumbBodyPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
                    partSaveStatus.Dispose();
                }
            }
        }

        private void CreateDumbBodyRulesForComponent(NXOpen.Assemblies.Component component)
        {
            
            NXOpen.Part part = (NXOpen.Part) component.Prototype;
            NXOpen.Body[] bodies = part.Bodies.ToArray();
            dumbBodyRules[component] = new Dictionary<Body, BodyDumbRule>();
            Dictionary<NXOpen.Body, NXOpen.Assemblies.Component> compoments = dumBodyComponents[component];

            foreach (NXOpen.Body body in bodies)
            {
                if (body.IsSolidBody || body.IsSheetBody)
                {
                    NXOpen.Assemblies.Component dumbBodyComponent = compoments[body];
                    NXOpen.Part dumbBodyPart = (NXOpen.Part)dumbBodyComponent.Prototype;

                    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions = dumbBodyPart.ScRuleFactory.CreateRuleOptions();
                    selectionIntentRuleOptions.SetSelectedFromInactive(false);

                    NXOpen.Body[] dumbBodies = new NXOpen.Body[1];
                    dumbBodies[0] = body;

                    NXOpen.BodyDumbRule bodyDumbRule = dumbBodyPart.ScRuleFactory.CreateRuleBodyDumb(dumbBodies, true, selectionIntentRuleOptions);
                    dumbBodyRules[component][body] = bodyDumbRule;

                    selectionIntentRuleOptions.Dispose();
                }
            }
        }

        private void CreateDumbBodiesWaveGeometryLinker()
        {
            foreach(var kvpComponentDumbRule in dumbBodyRules)
            {

                NXOpen.PartLoadStatus partLoadStatus;
                NXOpen.Assemblies.Component component = kvpComponentDumbRule.Key;
                Dictionary<NXOpen.Body, NXOpen.BodyDumbRule> dumbBodyRules = kvpComponentDumbRule.Value;
                theSession.Parts.SetWorkComponent(component, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
                workPart = theSession.Parts.Work;

                foreach (var BodyDumbRule in dumbBodyRules)
                {

                    NXOpen.Body body = BodyDumbRule.Key;
                    NXOpen.BodyDumbRule bodyDumbRule = BodyDumbRule.Value;
                    NXOpen.Assemblies.Component dumbBodyComponent = dumBodyComponents[component][body];
                    NXOpen.Part dumbBodyPart = (NXOpen.Part) dumbBodyComponent.Prototype;

                    NXOpen.SelectionIntentRule[] rules = new NXOpen.SelectionIntentRule[1];
                    rules[0] = bodyDumbRule;

                    NXOpen.Features.WaveLinkBuilder waveLinkBuilder = dumbBodyPart.BaseFeatures.CreateWaveLinkBuilder(null);
                    waveLinkBuilder.Type = NXOpen.Features.WaveLinkBuilder.Types.BodyLink;

                    NXOpen.Features.ExtractFaceBuilder extractFaceBuilder = waveLinkBuilder.ExtractFaceBuilder;
                    extractFaceBuilder.Associative = true;
                    extractFaceBuilder.InheritDisplayProperties = true;
                    extractFaceBuilder.FeatureOption = NXOpen.Features.ExtractFaceBuilder.FeatureOptionType.SeparateFeatureForEachBody;

                    NXOpen.ScCollector scCollector = extractFaceBuilder.ExtractBodyCollector;
                    scCollector.ReplaceRules(rules, false);

                    NXOpen.NXObject nXObject = waveLinkBuilder.Commit();
                    waveLinkBuilder.Destroy();
                }
            }
        }

        private void CreateDumbBodyRulesForEntireAssembly(ref List<NXOpen.Assemblies.Component> allComponents)
        {
            workPart = theSession.Parts.Work;
            int mumComponents = allComponents.Count;

            for (int i = 0; i < mumComponents; i++)
            {
                if (allComponents[i] != dumbBodyParentComponent)
                {
                    // listingWindow.WriteLine($"Creating dumb body rule for component {allComponents[i].DisplayName}");
                    CreateComponentsForAllDumbBodies(allComponents[i]);

                    NXOpen.PartLoadStatus partLoadStatus;
                    theSession.Parts.SetWorkComponent(allComponents[i], NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
                    workPart = theSession.Parts.Work;

                    CreateDumbBodyRulesForComponent(allComponents[i]);
                }
            }
        }
        public NXOpen.Body GetParentBodyOfLinkedBody(Body linkedBody)
        {
            UFSession uf = UFSession.GetUFSession();

            // Get the feature that created this body
            NXOpen.Features.Feature[] features = linkedBody.GetFeatures();

            // Unlinked body
            if (features.Length == 0)
                return null;

            foreach (NXOpen.Features.Feature feature in features)
            {
                // // listingWindow.WriteLine($"Feature Type {feature.FeatureType} Name {feature.ToString()}");
                if (feature.FeatureType == "LINKED_BODY")
                {
                    // Ask UF API for the source of this link
                    Tag sourceTag;
                    uf.Wave.AskLinkSource(feature.Tag, true, out sourceTag);

                    // Parent part not available (broken link or unloaded)
                    if (sourceTag == Tag.Null)
                        return null;

                    NXOpen.TaggedObject sourceObj = NXOpen.Utilities.NXObjectManager.Get(sourceTag);
                    // // listingWindow.WriteLine($"Source object Tag {sourceObj.Tag} Name {sourceObj.ToString()}");

                    if (sourceObj is NXOpen.Body sourceBody)
                    {
                        return sourceBody;
                    }
                    else if (sourceObj is DatumAxis || sourceObj is DatumPlane || sourceObj is CartesianCoordinateSystem csys)
                    {
                        return null;
                    }
                }
            }

            return null;
        }
        private void RemoveAllFilesInDirectory(string dirPath)
        {
            if (Directory.Exists(dirPath))
            {
                foreach (string file in Directory.GetFiles(dirPath))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception)
                    {
                        // Ignore errors (file in use, permission issues, etc.)
                    }
                }
            }
        }

        public void WaveGeometryLinker()
        {
            List<NXOpen.Assemblies.Component> allComponents = new List<NXOpen.Assemblies.Component>();
            NXOpen.Assemblies.Component rootComponent = displayPart.ComponentAssembly.RootComponent;
            listingWindow.WriteLine($"Root Component {rootComponent.DisplayName}");
            
            GetAllComponents(rootComponent, ref allComponents);
            listingWindow.WriteLine($"Fetched all components in the assembly");

            DisplayComponentNames(ref allComponents);
            listingWindow.WriteLine($"Displayed part names");

            LoadPartsFully(ref allComponents);
            listingWindow.WriteLine($"Loaded parts fully");

            CreateDumbBodyRulesForEntireAssembly(ref allComponents);
            listingWindow.WriteLine($"Created dumb body rules for the entire assembly");

            CreateDumbBodiesWaveGeometryLinker();
            listingWindow.WriteLine($"Wave Links created for each body in the entire assembly");
        }

        private void DeleteComponent(NXOpen.Assemblies.Component componentToDelete)
        {
            if (componentToDelete != null)
            {
                string compDisplayName = componentToDelete.DisplayName;
                NXOpen.TaggedObject[] objectsToDelete = new NXOpen.TaggedObject[1];
                objectsToDelete[0] = componentToDelete;
                int nErrs = theSession.UpdateManager.AddObjectsToDeleteList(objectsToDelete);
                NXOpen.Session.UndoMarkId id = theSession.NewestVisibleUndoMark;
                nErrs = theSession.UpdateManager.DoUpdate(id);
                // listingWindow.WriteFullline($"Removed component {compDisplayName} from assembly");
            }
        }
        private void DeleteComponentPartFile(string componentFilePath)
        {
            if (System.IO.File.Exists(componentFilePath))
            {
                try
                {
                    System.IO.File.Delete(componentFilePath);
                    // listingWindow.WriteLine("Deleted file: " + componentFilePath);
                }
                catch (Exception ex)
                {
                    // listingWindow.WriteLine("Could not delete: " + ex.Message);
                }
            }
        }
        public void RemoveComponent()
        {
            NXOpen.Assemblies.Component comp = nXComponentObject as NXOpen.Assemblies.Component;
            if (comp != null)
            {
                NXOpen.Part compPart = comp.Prototype as NXOpen.Part;
                if (compPart != null)
                {
                    string componentFilePath = compPart.FullPath;
                    // listingWindow.WriteLine($"Closing component file path {componentFilePath}");
                    compPart.Close(
                        NXOpen.BasePart.CloseWholeTree.True,
                        NXOpen.BasePart.CloseModified.CloseModified,
                        null
                    );
                    DeleteComponentPartFile(componentFilePath);
                    DeleteComponent(comp);

                   NXOpen.PartSaveStatus partSaveStatus = workPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
                   // listingWindow.WriteLine($"Saved part file status: {partSaveStatus.ToString()}");
                }
            }
        }
    }
}
