using System;
using System.Collections.Generic;
using System.IO;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.Features;
using NXOpen.Positioning;
using NXOpen.UF;


namespace CSYS
{
    internal class GenSeq
    {
        private NXOpen.Session theSession = null;
        private NXOpen.Part workPart = null;
        private NXOpen.Part rootPart = null;
        private NXOpen.Part displayPart = null;
        private NXOpen.Assemblies.Explosion explosion;
        NXOpen.Assemblies.Component[] explodedComponents = null;
        private NXOpen.Assemblies.Component dumbBodyRootComponent = null;
        private NXOpen.Part dumbBodyComponentPart = null;
        private NXOpen.ListingWindow listingWindow = null;
        private NXOpen.NXObject nXComponentObject = null;
        private static int unLinkedBodyCounter = 0;
        private string parentAssemblyName = String.Empty;
        private string baseDir = String.Empty;
        private string objOutputPath = String.Empty;
        private Dictionary<NXOpen.Assemblies.Component, NXOpen.Assemblies.Component> componentMapping = null;
        private Dictionary<NXOpen.Assemblies.Component, NXOpen.Assemblies.Component> referenceComponents = null;
        private Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.Assemblies.Component>> dumBodyComponents;
        private Dictionary<NXOpen.Assemblies.Component, Dictionary<NXOpen.Body, NXOpen.BodyDumbRule>> dumbBodyRules;
        private Dictionary<string, NXOpen.Assemblies.Component> dumbPartComponentNames;
        private List<string> sequence;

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
            componentMapping = new Dictionary<Component, Component>();
            referenceComponents = new Dictionary<Component, Component>();
            sequence = new List<string>();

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
        private NXObject CreateComponent(
            string componentName,
            bool addComponent,
            NXOpen.Assemblies.Component component = null,
            bool isDumbBodyParent = true,
            bool atCustomCsys = false
        )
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

            if (addComponent && component != null)
            {
                createNewComponentBuilder.ObjectForNewComponent.Add(component);
            }

            if (atCustomCsys && component != null)
            {
                NXOpen.Assemblies.Component mappedComponent = displayPart.ComponentAssembly.MapComponentsFromSubassembly(component)[0];
                NXOpen.Point3d origin;
                NXOpen.Matrix3x3 orientation;
                mappedComponent.GetPosition(out origin, out orientation);
                NXOpen.CoordinateSystem csys = workPart.CoordinateSystems.CreateCoordinateSystem(origin, orientation, false);
                createNewComponentBuilder.ComponentOrigin = CreateNewComponentBuilder.ComponentOriginType.Newcsys;
                createNewComponentBuilder.Csys = csys;
            }

            createNewComponentBuilder.ReferenceSetName = "MODEL";
            createNewComponentBuilder.OriginalObjectsDeleted = false;
            createNewComponentBuilder.NewFile = componentFile;

            createNewComponentBuilder.LayerOption = NXOpen.Assemblies.CreateNewComponentBuilder.ComponentLayerOptionType.Work;
            nXComponentObject = createNewComponentBuilder.Commit();

            createNewComponentBuilder.Destroy();
            theSession.CleanUpFacetedFacesAndEdges();

            return nXComponentObject;
        }

        public void ActivateComponent()
        {
            CreateComponent("", false, null, true);
            dumbBodyRootComponent = ((NXOpen.Assemblies.Component)nXComponentObject);
            dumbBodyComponentPart = (NXOpen.Part)dumbBodyRootComponent.Prototype;
            NXOpen.PartSaveStatus partSaveStatus = dumbBodyComponentPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
            partSaveStatus.Dispose();
        }

        private NXOpen.PartLoadStatus LoadPartFully(NXOpen.Assemblies.Component component)
        {
            NXOpen.Part part = (NXOpen.Part)component.Prototype;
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
            else if ((NXObject)parentComponent != nXComponentObject)
                componentList.Add(parentComponent);
        }

        private void DisplayComponentNames(ref List<NXOpen.Assemblies.Component> componentList)
        {
            foreach (var component in componentList)
            {
                // listingWindow.WriteLine(component.DisplayName);
            }
        }

        private void DeleteCSYSForDumbBodyParentComponent()
        {
            NXOpen.PartLoadStatus partLoadStatus1;
            theSession.Parts.SetWorkComponent(dumbBodyRootComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus1);
            workPart = theSession.Parts.Work;
            partLoadStatus1.Dispose();

            NXOpen.Features.DatumCsys datumCsys = null;
            NXOpen.Features.Feature[] features = workPart.Features.GetFeatures();

            foreach (NXOpen.Features.Feature feature in features)
                if (feature != null && feature.FeatureType == "DATUM_CSYS")
                    datumCsys = (NXOpen.Features.DatumCsys)feature;

            NXOpen.TaggedObject[] objectsToBeDeleted = new NXOpen.TaggedObject[1];
            objectsToBeDeleted[0] = datumCsys;

            int nErrs = theSession.UpdateManager.AddObjectsToDeleteList(objectsToBeDeleted);
            NXOpen.Session.UndoMarkId id = theSession.NewestVisibleUndoMark;
            nErrs = theSession.UpdateManager.DoUpdate(id);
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

            NXOpen.PartSaveStatus partSaveStatus;
            NXOpen.PartLoadStatus partLoadStatus;

            string componentTag = component.Tag.ToString();
            theSession.Parts.SetWorkComponent(dumbBodyRootComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
            workPart = theSession.Parts.Work;

            NXOpen.Assemblies.Component dumbBodyParentComponent = (NXOpen.Assemblies.Component) CreateComponent(componentTag, true, component, false);
            NXOpen.Assemblies.Component referenceComponent = (NXOpen.Assemblies.Component) dumbBodyParentComponent.GetChildren()[0];
            NXOpen.Assemblies.Component mappedDumbBodyParentComponent = displayPart.ComponentAssembly.MapComponentsFromSubassembly(dumbBodyParentComponent)[0];
            referenceComponents[component] = referenceComponent;

            componentMapping[component] = mappedDumbBodyParentComponent;
            dumBodyComponents[component] = new Dictionary<NXOpen.Body, NXOpen.Assemblies.Component>();

            theSession.Parts.SetWorkComponent(mappedDumbBodyParentComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
            workPart = theSession.Parts.Work;

            foreach (NXOpen.Body body in bodies)
            {
                if (body.IsSolidBody)
                {
                    // listingWindow.WriteLine($"Creating component for body {body.Name} tag {body.Tag}");
                    NXOpen.Assemblies.Component dumbBodyComponent = (NXOpen.Assemblies.Component) CreateComponent(componentTag + "_" + body.Tag, false, component, false, true);
                    dumBodyComponents[component][body] = dumbBodyComponent;
                    dumbPartComponentNames.Add(dumbBodyComponent.DisplayName, dumbBodyComponent);
                    NXOpen.Part dumbBodyPart = (NXOpen.Part)dumbBodyComponent.Prototype;
                    partSaveStatus = dumbBodyPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
                }
            }

            NXOpen.Part dumbBodyParentPart = (NXOpen.Part)mappedDumbBodyParentComponent.Prototype;
            partSaveStatus = dumbBodyParentPart.Save(NXOpen.BasePart.SaveComponents.True, NXOpen.BasePart.CloseAfterSave.False);
            partSaveStatus.Dispose();
        }

        private void CreateDumbBodyRulesForComponent(NXOpen.Assemblies.Component component)
        {

            NXOpen.PartLoadStatus partLoadStatus;
            NXOpen.Assemblies.Component mappedDumbBodyParentComponent = componentMapping[component];

            theSession.Parts.SetWorkComponent(mappedDumbBodyParentComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
            workPart = theSession.Parts.Work;

            dumbBodyRules[component] = new Dictionary<NXOpen.Body, BodyDumbRule>();
            Dictionary<NXOpen.Body, NXOpen.Assemblies.Component> compoments = dumBodyComponents[component];

            NXOpen.Assemblies.Component referenceComponent = referenceComponents[component];
            NXOpen.Part referencePart = (NXOpen.Part)referenceComponent.Prototype;
            NXOpen.Body[] bodies = referencePart.Bodies.ToArray();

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
        private void CreateDumbBodyRulesForEntireAssembly(ref List<NXOpen.Assemblies.Component> allComponents)
        {
            workPart = theSession.Parts.Work;
            int mumComponents = allComponents.Count;
            listingWindow.Open();

            for (int i = 0; i < mumComponents; i++)
            {
                if (allComponents[i] != dumbBodyRootComponent)
                {
                    CreateComponentsForAllDumbBodies(allComponents[i]);
                    CreateDumbBodyRulesForComponent(allComponents[i]);
                }
            }
        }

        private void GetPositionAndOrientation(NXOpen.Assemblies.Component component)
        {
            NXOpen.Point3d pt;
            NXOpen.Matrix3x3 mx;
            component.GetPosition(out pt, out mx);

            listingWindow.WriteLine($"Name {component.DisplayName} Tag {component.Tag}");
            listingWindow.WriteLine($"Position {pt.ToString()}");
            listingWindow.WriteLine($"Orientation {mx.ToString()}");
            listingWindow.WriteLine("------------------------------------------------------------------");
        }

        private void CreateDumbBodiesWaveGeometryLinker()
        {

            foreach (var kvpComponentDumbRule in dumbBodyRules)
            {
                NXOpen.Assemblies.Component component = kvpComponentDumbRule.Key;
                Dictionary<NXOpen.Body, NXOpen.BodyDumbRule> bodyRules = kvpComponentDumbRule.Value;

                NXOpen.PartLoadStatus partLoadStatus;
                NXOpen.Assemblies.Component referenceComponent = referenceComponents[component];
                NXOpen.Assemblies.Component mappedComponent = displayPart.ComponentAssembly.MapComponentsFromSubassembly(referenceComponent)[0];
                theSession.Parts.SetWorkComponent(mappedComponent, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus);
                workPart = theSession.Parts.Work;

                foreach (var BodyDumbRule in bodyRules)
                {

                    NXOpen.Body body = BodyDumbRule.Key;
                    NXOpen.BodyDumbRule bodyDumbRule = BodyDumbRule.Value;
                    NXOpen.Assemblies.Component dumbBodyComponent = dumBodyComponents[component][body];
                    NXOpen.Part dumbBodyPart = (NXOpen.Part) dumbBodyComponent.Prototype;

                    NXOpen.SelectionIntentRule[] rules = new NXOpen.SelectionIntentRule[1];
                    rules[0] = bodyDumbRule;

                    NXOpen.Features.WaveLinkBuilder waveLinkBuilder = dumbBodyPart.BaseFeatures.CreateWaveLinkBuilder(null);
                    waveLinkBuilder.Type = NXOpen.Features.WaveLinkBuilder.Types.BodyLink;
                    waveLinkBuilder.Associative = false;
                    waveLinkBuilder.MakePositionIndependent = false;
                    waveLinkBuilder.CopyThreads = false;
                    waveLinkBuilder.CopyGroups = false;

                    NXOpen.Features.ExtractFaceBuilder extractFaceBuilder = waveLinkBuilder.ExtractFaceBuilder;
                    extractFaceBuilder.Associative = false;
                    extractFaceBuilder.InheritDisplayProperties = true;
                    extractFaceBuilder.FeatureOption = NXOpen.Features.ExtractFaceBuilder.FeatureOptionType.SeparateFeatureForEachBody;
                    extractFaceBuilder.ParentPart = NXOpen.Features.ExtractFaceBuilder.ParentPartType.WorkPart;
                    extractFaceBuilder.MakePositionIndependent = false;
                    extractFaceBuilder.CopyThreads = false;
                    extractFaceBuilder.CopyGroups = false;

                    NXOpen.ScCollector scCollector = extractFaceBuilder.ExtractBodyCollector;
                    scCollector.ReplaceRules(rules, false);

                    NXOpen.NXObject nXObject = waveLinkBuilder.Commit();
                    waveLinkBuilder.Destroy();
                }
            }
        }

        public NXOpen.Body GetParentBodyOfLinkedBody(NXOpen.Body linkedBody)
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

        private string GetObjFileName(NXOpen.Body body)
        {
            NXOpen.Body parentBody = GetParentBodyOfLinkedBody(body);

            string objFileName = string.Empty;
            if (parentBody == null)
            {
                objFileName = $"{unLinkedBodyCounter}";
                unLinkedBodyCounter++;
            }
            else
            {
                objFileName = $"{parentBody.Tag}";
                NXOpen.Part owingPart = (NXOpen.Part)parentBody.OwningPart;
                // // listingWindow.WriteLine($"Parent body of the extracted dumb body {objFileName}");
            }

            return objFileName;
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
            // listingWindow.WriteLine($"Root Component {rootComponent.DisplayName}");

            GetAllComponents(rootComponent, ref allComponents);
            // listingWindow.WriteLine($"Fetched all components in the assembly");

            DisplayComponentNames(ref allComponents);
            // listingWindow.WriteLine($"Displayed part names");

            LoadPartsFully(ref allComponents);
            // listingWindow.WriteLine($"Loaded parts fully");

            CreateDumbBodyRulesForEntireAssembly(ref allComponents);
            // listingWindow.WriteLine($"Created dumb body rules for the entire assembly");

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
