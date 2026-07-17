using GenSeqAI;
using NXOpen;
using NXOpen.BlockStyler;
using NXOpen.UF;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;


public class GenSeqBlockStyler
{
    //class members
    private static Session theSession = null;
    public static UI theUI = null;
    private string theDlxFileName;
    private static NXOpen.BlockStyler.BlockDialog theDialog;
    private static NXOpen.Part displayPart;
    private static NXOpen.ListingWindow listingWindow;
    private NXOpen.BlockStyler.Group partsGroup;// Block type: Group
    private NXOpen.BlockStyler.SelectObject selectObjects;// Block type: Selection
    private NXOpen.BlockStyler.SelectObject selectBasePart;// Block type: Selection
    private NXOpen.BlockStyler.Toggle selectAllCheckBox;// Block type: Toggle
    private NXOpen.BlockStyler.FolderSelection destinationDir;
    private NXOpen.BlockStyler.Toggle movieRecordToggleBtn;
    //------------------------------------------------------------------------------
    //Bit Option for Property: SnapPointTypesEnabled
    //------------------------------------------------------------------------------
    public static readonly int SnapPointTypesEnabled_UserDefined = (1 << 0);
    public static readonly int SnapPointTypesEnabled_Inferred = (1 << 1);
    public static readonly int SnapPointTypesEnabled_ScreenPosition = (1 << 2);
    public static readonly int SnapPointTypesEnabled_EndPoint = (1 << 3);
    public static readonly int SnapPointTypesEnabled_MidPoint = (1 << 4);
    public static readonly int SnapPointTypesEnabled_ControlPoint = (1 << 5);
    public static readonly int SnapPointTypesEnabled_Intersection = (1 << 6);
    public static readonly int SnapPointTypesEnabled_ArcCenter = (1 << 7);
    public static readonly int SnapPointTypesEnabled_QuadrantPoint = (1 << 8);
    public static readonly int SnapPointTypesEnabled_ExistingPoint = (1 << 9);
    public static readonly int SnapPointTypesEnabled_PointonCurve = (1 << 10);
    public static readonly int SnapPointTypesEnabled_PointonSurface = (1 << 11);
    public static readonly int SnapPointTypesEnabled_PointConstructor = (1 << 12);
    public static readonly int SnapPointTypesEnabled_TwocurveIntersection = (1 << 13);
    public static readonly int SnapPointTypesEnabled_TangentPoint = (1 << 14);
    public static readonly int SnapPointTypesEnabled_Poles = (1 << 15);
    public static readonly int SnapPointTypesEnabled_BoundedGridPoint = (1 << 16);
    public static readonly int SnapPointTypesEnabled_FacetVertexPoint = (1 << 17);
    public static readonly int SnapPointTypesEnabled_DefiningPoint = (1 << 18);
    //------------------------------------------------------------------------------
    //Bit Option for Property: SnapPointTypesOnByDefault
    //------------------------------------------------------------------------------
    public static readonly int SnapPointTypesOnByDefault_EndPoint = (1 << 3);
    public static readonly int SnapPointTypesOnByDefault_MidPoint = (1 << 4);
    public static readonly int SnapPointTypesOnByDefault_ControlPoint = (1 << 5);
    public static readonly int SnapPointTypesOnByDefault_Intersection = (1 << 6);
    public static readonly int SnapPointTypesOnByDefault_ArcCenter = (1 << 7);
    public static readonly int SnapPointTypesOnByDefault_QuadrantPoint = (1 << 8);
    public static readonly int SnapPointTypesOnByDefault_ExistingPoint = (1 << 9);
    public static readonly int SnapPointTypesOnByDefault_PointonCurve = (1 << 10);
    public static readonly int SnapPointTypesOnByDefault_PointonSurface = (1 << 11);
    public static readonly int SnapPointTypesOnByDefault_PointConstructor = (1 << 12);
    public static readonly int SnapPointTypesOnByDefault_BoundedGridPoint = (1 << 16);
    public static readonly int SnapPointTypesOnByDefault_FacetVertexPoint = (1 << 17);

    //------------------------------------------------------------------------------
    //Constructor for NX Styler class
    //------------------------------------------------------------------------------

    private static Thread progressThread;
    private static progressBarWindow progressWindow;
    private static List<NXOpen.Assemblies.Component> selectedComponents;

    public GenSeqBlockStyler()
    {
        try
        {
            theSession = Session.GetSession();
            listingWindow = theSession.ListingWindow;
            theUI = UI.GetUI();
            GenSeq.InitGenSeq();
            displayPart = theSession.Parts.Display;
            theDlxFileName = "genseq_block_styler.dlx";
            string dllDir = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            theDialog = theUI.CreateDialog(System.IO.Path.Combine(dllDir, theDlxFileName));
            theDialog.AddOkHandler(new NXOpen.BlockStyler.BlockDialog.Ok(ok_cb));
            theDialog.AddUpdateHandler(new NXOpen.BlockStyler.BlockDialog.Update(update_cb));
            theDialog.AddInitializeHandler(new NXOpen.BlockStyler.BlockDialog.Initialize(initialize_cb));
            theDialog.AddDialogShownHandler(new NXOpen.BlockStyler.BlockDialog.DialogShown(dialogShown_cb));
            selectedComponents = new List<NXOpen.Assemblies.Component>();
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            throw ex;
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
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public NXOpen.BlockStyler.BlockDialog.DialogResponse Launch()
    {
        NXOpen.BlockStyler.BlockDialog.DialogResponse dialogResponse = NXOpen.BlockStyler.BlockDialog.DialogResponse.Invalid;
        try
        {
            dialogResponse = theDialog.Launch();
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return dialogResponse;
    }

    // Modeless show with a manual message pump to bypass NX's strict modal Launch restrictions
    public void ShowDialogWait()
    {
        try
        {
            theDialog.Show();
            
            // Loop while dialog is open. theDialog.GetBlockProperties().GetBoolean("Show") 
            // usually throws if it's destroyed, so we use a flag or catch.
            bool isOpen = true;
            while (isOpen)
            {
                try
                {
                    // If this succeeds, the dialog is still open
                    theDialog.GetBlockProperties("selectObjects");
                    System.Windows.Forms.Application.DoEvents();
                    System.Threading.Thread.Sleep(50);
                }
                catch
                {
                    // Dialog was disposed/closed
                    isOpen = false;
                }
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public void Dispose()
    {
        if(theDialog != null)
        {
            theDialog.Dispose();
            theDialog = null;
        }
    }
    
    public void initialize_cb()
    {
        try
        {
            partsGroup = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("partsGroup");
            selectObjects = (NXOpen.BlockStyler.SelectObject)theDialog.TopBlock.FindBlock("selectObjects");
            partsGroup = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("partsGroup");
            selectBasePart = (NXOpen.BlockStyler.SelectObject)theDialog.TopBlock.FindBlock("selectBasePart");
            selectAllCheckBox = (NXOpen.BlockStyler.Toggle)theDialog.TopBlock.FindBlock("selectAllCheckBox");
            destinationDir = (NXOpen.BlockStyler.FolderSelection)theDialog.TopBlock.FindBlock("destinationDir");
            /*
             * Selection filter to select only components
             */
            List<Selection.MaskTriple> filter = new List<Selection.MaskTriple>();
            Selection.MaskTriple componentMask = new Selection.MaskTriple();
            componentMask.Type = UFConstants.UF_component_type;
            componentMask.Subtype = UFConstants.UF_all_subtype;
            filter.Add(componentMask);
            selectObjects.SetSelectionFilter(Selection.SelectionAction.ClearAndEnableSpecific, filter.ToArray());
            selectBasePart.SetSelectionFilter(Selection.SelectionAction.ClearAndEnableSpecific, filter.ToArray());
            movieRecordToggleBtn = (NXOpen.BlockStyler.Toggle)theDialog.TopBlock.FindBlock("movieRecordToggleBtn");
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    private static NXOpen.Assemblies.Component preselectedBasePart = null;
    private static NXOpen.TaggedObject[] preselectedLeaves = null;
    private static string preselectedOutputDir = null;

    public static string ExecuteForSubAssemblyUI(string outputFolder, NXOpen.Assemblies.Component baseComponent, NXOpen.TaggedObject[] allLeafComponents)
    {
        preselectedBasePart = baseComponent;
        preselectedLeaves = allLeafComponents;
        preselectedOutputDir = outputFolder;

        GenSeqBlockStyler styler = null;
        try
        {
            styler = new GenSeqBlockStyler();
            styler.Launch();
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        finally
        {
            if (styler != null) styler.Dispose();
        }

        string sequenceTxtPath = System.IO.Path.Combine(outputFolder, "sequence.txt");
        if (System.IO.File.Exists(sequenceTxtPath))
            return sequenceTxtPath;
        return null;
    }

    public void dialogShown_cb()
    {
        try
        {
            selectAllCheckBox.Value = true;
            selectAllCheckBox.Show = false;
            update_cb(selectAllCheckBox);
            destinationDir.Path = "";

            if (preselectedBasePart != null)
            {
                selectBasePart.SetSelectedObjects(new NXOpen.TaggedObject[] { preselectedBasePart });
            }
            if (preselectedLeaves != null && preselectedLeaves.Length > 0)
            {
                selectObjects.SetSelectedObjects(preselectedLeaves);
            }
            if (!string.IsNullOrEmpty(preselectedOutputDir))
            {
                destinationDir.Path = preselectedOutputDir;
            }
            
            preselectedBasePart = null;
            preselectedLeaves = null;
            preselectedOutputDir = null;
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public int ok_cb()
    {
        int errorCode = 0;
        try
        {
            GenSeqAIProcess();
        }
        catch (Exception ex)
        {
            errorCode = 1;
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return errorCode;
    }

    internal static void startProgressBar(
        int stepSize = 0, double interval = 0.0,
        bool timerStatus = false, string progresslabel = "")
    {
        progressThread = new Thread(() =>
        {
            progressWindow = new progressBarWindow();
            if(stepSize > 0)
                progressWindow.setSetpSize(stepSize);
            if(interval > 0.0)
                progressWindow.setInterval(interval);
            if(timerStatus)
                progressWindow.setTimerStatus(timerStatus);
            if(!string.IsNullOrEmpty(progresslabel))
                progressWindow.setProgressLabel(progresslabel);
            Application.Run(progressWindow); // starts message loop
        });

        progressThread.SetApartmentState(ApartmentState.STA);
        progressThread.Start();
    }

    internal static void enableVisualizeDisassemblyBtn()
    {
        PropertyList blockProperties = GetBlockProperties("viewSequenceBtn");
        blockProperties.SetLogical("Enable", true);
    }

    internal static void enableSaveDisassemblySeqBtn()
    {
        PropertyList blockProperties = GetBlockProperties("saveSequenceBtn");
        blockProperties.SetLogical("Enable", true);
    }

    internal static void stopProgressBar()
    {
        if (progressWindow != null && progressWindow.IsHandleCreated)
        {
            progressWindow.Invoke(new Action(() =>
            {
                progressWindow.setProgressLabel("Completed!");
                System.Threading.Thread.Sleep(2000);
                progressWindow.Close();
            }));
            progressThread.Join();
            progressWindow.Dispose();

            progressWindow = null;
            progressThread = null;
        }
    }

    internal static void incrementProgressBar()
    {
        if (progressWindow != null && progressWindow.IsHandleCreated)
        {
            progressWindow.Invoke(new Action(() =>
            {
                progressWindow.incrementProgressBar();
            }));
        }
    }

    internal static void setProgressBarLabel(string label)
    {
        if (progressWindow != null && progressWindow.IsHandleCreated)
        {
            progressWindow.Invoke(new Action(() =>
            {
                progressWindow.setProgressLabel(label);
            }));
        }
    }

    public int GenSeqAIProcess()
    {
        if (selectedComponents.Count == 0)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "Please select at least one component.");
            return 1;
        }
        if (destinationDir.Path == "")
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "Please select a destination directory.");
            return 1;
        }

        NXOpen.TaggedObject[] selectedBasePartObjects = selectBasePart.GetSelectedObjects();
        if (selectedBasePartObjects.Length == 0) {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "Please select a base part.");
            return 1;
        }

        NXOpen.TaggedObject[] selectedTaggedObjects = selectObjects.GetSelectedObjects();
        NXOpen.Assemblies.Component baseComponent = selectedBasePartObjects[0] as NXOpen.Assemblies.Component;

        bool isBasePartSelected = selectedTaggedObjects.Contains(selectedBasePartObjects[0]);
        if (!isBasePartSelected)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "Base component not selected.");
            return 1;
        }

        GenSeq.SetScaleFactor();

        GenSeq.GetMappedComponentOrientationAndOrigin(
            selectedTaggedObjects,
            out Dictionary<NXOpen.Assemblies.Component, Point3d> componentOrigins,
            out Dictionary<NXOpen.Assemblies.Component, Matrix3x3> componentOrientations
        );

        CopyParts.Init(destinationDir.Path, ((NXOpen.BasePart)displayPart).Leaf, baseComponent, selectedTaggedObjects, componentOrigins, componentOrientations);
        CopyParts.CreateAssembly();
        CopyParts.CopySelectedComponents();
        
        NXOpen.Assemblies.Component baseComp = CopyParts.GetBaseComponent();
        if (baseComp == null)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "Base component is null.");
            return 1;
        }

        startProgressBar();
        while (progressWindow == null || !progressWindow.IsHandleCreated)
            Thread.Sleep(50);

        GenSeq.SetBaseComponent(baseComp);
        GenSeq.ResetGenSeq(destinationDir.Path);

        GenSeq.FindBaseBodyByLargestVolume();
        GenSeq.ActivateComponent();

        GenSeq.WaveGeometryLinker();
        GenSeq.GenerateSequence();

        Thread.Sleep(2000);
        stopProgressBar();

        if (movieRecordToggleBtn.Value)
            theUI.MovieManager.Start($"{destinationDir.Path}/sequence.avi", false);
        
        GenSeq.VisualizeSequence();
        
        if (movieRecordToggleBtn.Value)
            theUI.MovieManager.End();

        GenSeq.RemoveComponent();
        GenSeq.ResetAssembly();

        return 0;
    }

    public int update_cb(NXOpen.BlockStyler.UIBlock block)
    {
        try
        {
            if (block == selectAllCheckBox)
            {
                // Select or deselect all components in the assembly
                bool isChecked = selectAllCheckBox.Value;
                if (isChecked)
                {
                    List<NXOpen.Assemblies.Component> componentList = new List<NXOpen.Assemblies.Component>();
                    NXOpen.Assemblies.Component rootComponent = GenSeq.GetRootComponent();
                    GenSeq.GetAllComponents(rootComponent, ref componentList);
                    selectObjects.SetSelectedObjects(componentList.ToArray());
                    selectedComponents.AddRange(componentList);
                }
                else
                {
                    NXOpen.TaggedObject[] selectedTaggedObjects = new NXOpen.TaggedObject[0];
                    selectObjects.SetSelectedObjects(selectedTaggedObjects);
                    selectedComponents.Clear();
                }
                GenSeq.SetSelectedComponents(selectedComponents);
                // genSeq.CalculateDimensionsOfAssembly(out double l, out double w, out double h);
            }
            else if (block == selectObjects)
            {
                NXOpen.TaggedObject[] selectedTaggedObjects = selectObjects.GetSelectedObjects();
                selectedComponents.Clear();

                foreach (NXOpen.TaggedObject taggedObject in selectedTaggedObjects)
                {
                    NXOpen.Assemblies.Component selectedObject = taggedObject as NXOpen.Assemblies.Component;
                    if (selectedObject != null)
                        selectedComponents.Add(selectedObject);
                }
                GenSeq.SetSelectedComponents(selectedComponents);
                // genSeq.CalculateDimensionsOfAssembly(out double l, out double w, out double h);
            }
            else if(block == selectBasePart)
            {
                NXOpen.TaggedObject[] selectedBasePartObjects = selectBasePart.GetSelectedObjects();
                if(selectedBasePartObjects.Length > 0)
                {
                    NXOpen.Assemblies.Component selectedObject = selectedBasePartObjects[0] as NXOpen.Assemblies.Component;
                    GenSeq.SetBaseComponent(selectedObject);
                }
            }
            else if (block == movieRecordToggleBtn)
            {
                GenSeq.recordMovieFlag = movieRecordToggleBtn.Value;
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return 0;
    }

    public static PropertyList GetBlockProperties(string blockID)
    {
        PropertyList plist = null;
        try
        {
            plist = theDialog.GetBlockProperties(blockID);
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return plist;
    }

    // =========================================================================
    // PROGRAMMATIC ENTRY POINT — called by ProcessPlanningUI (no dialog shown)
    // =========================================================================
    /// <summary>
    /// Runs the full GenSeqAI disassembly-sequence pipeline for one sub-assembly
    /// without showing the GenSeqAI Block Styler dialog. Call this from
    /// ProcessPlanningUI after the sub-assembly has already been set as the
    /// NX display part.
    /// </summary>
    /// <param name="outputFolder">
    ///   Folder where copied parts, sequence.json and sequence.txt are written.
    /// </param>
    /// <param name="baseComponent">
    ///   The predicted base part component, resolved inside the sub-assembly context.
    /// </param>
    /// <param name="allLeafComponents">
    ///   Every leaf component of the sub-assembly that should participate in the
    ///   sequence (including the base part itself).
    /// </param>
    /// <param name="recordMovie">
    ///   When true, an .avi movie of the visualized sequence is saved to outputFolder.
    /// </param>
    /// <returns>
    ///   Full path of sequence.txt on success; null if the pipeline failed.
    /// </returns>
    public static string ExecuteForSubAssembly(
        string outputFolder,
        NXOpen.Assemblies.Component baseComponent,
        NXOpen.TaggedObject[] allLeafComponents,
        bool recordMovie = false)
    {
        try
        {
            // --- Bootstrap static state (same as constructor, but no dialog) ---
            theSession    = Session.GetSession();
            theUI         = UI.GetUI();
            displayPart   = theSession.Parts.Display;
            listingWindow = theSession.ListingWindow;

            GenSeq.InitGenSeq();

            List<NXOpen.Assemblies.Component> leafComps = new List<NXOpen.Assemblies.Component>();
            foreach (var tagObj in allLeafComponents)
            {
                var comp = tagObj as NXOpen.Assemblies.Component;
                if (comp != null) leafComps.Add(comp);
            }
            GenSeq.SetSelectedComponents(leafComps);

            // Step 1: Calculate assembly scale factor from bounding box
            GenSeq.SetScaleFactor();

            // Step 2: Map each component to its absolute world origin/orientation
            GenSeq.GetMappedComponentOrientationAndOrigin(
                allLeafComponents,
                out Dictionary<NXOpen.Assemblies.Component, Point3d>    componentOrigins,
                out Dictionary<NXOpen.Assemblies.Component, Matrix3x3> componentOrientations
            );

            // Step 3: Copy all selected parts to outputFolder and create a flat clone assembly
            CopyParts.Init(
                outputFolder,
                ((NXOpen.BasePart)displayPart).Leaf,
                baseComponent,
                allLeafComponents,
                componentOrigins,
                componentOrientations
            );
            CopyParts.CreateAssembly();
            CopyParts.CopySelectedComponents();

            NXOpen.Assemblies.Component clonedBase = CopyParts.GetBaseComponent();
            if (clonedBase == null)
            {
                theUI.NXMessageBox.Show("GenSeqAI", NXMessageBox.DialogType.Error,
                    "Base component could not be resolved in the cloned assembly.");
                return null;
            }

            // Step 4: Initialise GenSeq on the cloned assembly
            GenSeq.SetBaseComponent(clonedBase);
            GenSeq.ResetGenSeq(outputFolder);

            // Step 5: Detect the largest body inside the base part
            GenSeq.FindBaseBodyByLargestVolume();

            // Step 6: Create dumb-body parent component (internal working component)
            GenSeq.ActivateComponent();

            // Step 7: Show progress bar while heavy processing runs
            startProgressBar(stepSize: 8, progresslabel: "Running GenSeqAI...");
            while (progressWindow == null || !progressWindow.IsHandleCreated)
                Thread.Sleep(50);

            // Step 8: Wave-link geometry, remove parameters, scale bodies for AI
            GenSeq.WaveGeometryLinker();

            // Step 9: Call genseq.exe → reads sequence.json → writes sequence.txt
            GenSeq.GenerateSequence();

            Thread.Sleep(1500);
            stopProgressBar();

            // Step 10: Optionally record .avi of the animated disassembly (REMOVED)
            // Movie recording and visualization is now handled after SequenceAdjustmentUI
            // GenSeq.recordMovieFlag = recordMovie;
            // if (recordMovie)
            //     theUI.MovieManager.Start(System.IO.Path.Combine(outputFolder, "sequence.avi"), false);
            // GenSeq.VisualizeSequence();
            // if (recordMovie)
            //     theUI.MovieManager.End();

            // Step 11: Clean up — remove temporary dumb-body component, restore display
            GenSeq.RemoveComponent();
            GenSeq.ResetAssembly();

            // Return path of the generated sequence file
            string seqPath = System.IO.Path.Combine(outputFolder, "sequence.txt");
            return System.IO.File.Exists(seqPath) ? seqPath : null;
        }
        catch (Exception ex)
        {
            try { stopProgressBar(); } catch { }
            theUI?.NXMessageBox.Show("GenSeqAI Pipeline Error", NXMessageBox.DialogType.Error,
                ex.Message + "\n\n" + ex.StackTrace);
            return null;
        }
    }
}
