using System;
using NXOpen;
using NXOpen.UF;
using NXOpen.BlockStyler;
using CopySelectedComponents;


public class AssemblySelection
{
    public static Session theSession = null;
    public static UI theUI = null;
    private string theDlxFileName;
    private NXOpen.Part displayPart;
    private NXOpen.Part workPart;

    private NXOpen.BlockStyler.BlockDialog theDialog;
    private NXOpen.BlockStyler.Group copyGroup;
    private NXOpen.BlockStyler.SelectObject componentSelection;// Block type: Selection
    private NXOpen.BlockStyler.FolderSelection destinationDir;// Block type: NativeFolderBrowser
    //------------------------------------------------------------------------------
    //Bit Option for Property: SnapPointTypesEnabled
    //------------------------------------------------------------------------------
    public static readonly int              SnapPointTypesEnabled_UserDefined = (1 << 0);
    public static readonly int                 SnapPointTypesEnabled_Inferred = (1 << 1);
    public static readonly int           SnapPointTypesEnabled_ScreenPosition = (1 << 2);
    public static readonly int                 SnapPointTypesEnabled_EndPoint = (1 << 3);
    public static readonly int                 SnapPointTypesEnabled_MidPoint = (1 << 4);
    public static readonly int             SnapPointTypesEnabled_ControlPoint = (1 << 5);
    public static readonly int             SnapPointTypesEnabled_Intersection = (1 << 6);
    public static readonly int                SnapPointTypesEnabled_ArcCenter = (1 << 7);
    public static readonly int            SnapPointTypesEnabled_QuadrantPoint = (1 << 8);
    public static readonly int            SnapPointTypesEnabled_ExistingPoint = (1 << 9);
    public static readonly int             SnapPointTypesEnabled_PointonCurve = (1 <<10);
    public static readonly int           SnapPointTypesEnabled_PointonSurface = (1 <<11);
    public static readonly int         SnapPointTypesEnabled_PointConstructor = (1 <<12);
    public static readonly int     SnapPointTypesEnabled_TwocurveIntersection = (1 <<13);
    public static readonly int             SnapPointTypesEnabled_TangentPoint = (1 <<14);
    public static readonly int                    SnapPointTypesEnabled_Poles = (1 <<15);
    public static readonly int         SnapPointTypesEnabled_BoundedGridPoint = (1 <<16);
    public static readonly int         SnapPointTypesEnabled_FacetVertexPoint = (1 <<17);
    public static readonly int            SnapPointTypesEnabled_DefiningPoint = (1 <<18);
    //------------------------------------------------------------------------------
    //Bit Option for Property: SnapPointTypesOnByDefault
    //------------------------------------------------------------------------------
    public static readonly int             SnapPointTypesOnByDefault_EndPoint = (1 << 3);
    public static readonly int             SnapPointTypesOnByDefault_MidPoint = (1 << 4);
    public static readonly int         SnapPointTypesOnByDefault_ControlPoint = (1 << 5);
    public static readonly int         SnapPointTypesOnByDefault_Intersection = (1 << 6);
    public static readonly int            SnapPointTypesOnByDefault_ArcCenter = (1 << 7);
    public static readonly int        SnapPointTypesOnByDefault_QuadrantPoint = (1 << 8);
    public static readonly int        SnapPointTypesOnByDefault_ExistingPoint = (1 << 9);
    public static readonly int         SnapPointTypesOnByDefault_PointonCurve = (1 <<10);
    public static readonly int       SnapPointTypesOnByDefault_PointonSurface = (1 <<11);
    public static readonly int     SnapPointTypesOnByDefault_PointConstructor = (1 <<12);
    public static readonly int     SnapPointTypesOnByDefault_BoundedGridPoint = (1 <<16);
    public static readonly int     SnapPointTypesOnByDefault_FacetVertexPoint = (1 <<17);

    public AssemblySelection()
    {
        try
        {
            theSession = Session.GetSession();
            theUI = UI.GetUI();
            displayPart = theSession.Parts.Display;
            workPart = theSession.Parts.Work;
            theDlxFileName = "assembly_selection.dlx";
            theDialog = theUI.CreateDialog(System.IO.Path.Combine(AppContext.BaseDirectory, theDlxFileName));
            theDialog.AddOkHandler(new NXOpen.BlockStyler.BlockDialog.Ok(ok_cb));
            theDialog.AddUpdateHandler(new NXOpen.BlockStyler.BlockDialog.Update(update_cb));
            theDialog.AddInitializeHandler(new NXOpen.BlockStyler.BlockDialog.Initialize(initialize_cb));
            theDialog.AddDialogShownHandler(new NXOpen.BlockStyler.BlockDialog.DialogShown(dialogShown_cb));
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            throw ex;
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
            NXOpen.Selection.MaskTriple[] selectionMask = new NXOpen.Selection.MaskTriple[1];
            selectionMask[0].Type = NXOpen.UF.UFConstants.UF_component_type;
            selectionMask[0].Subtype = 0;
            selectionMask[0].SolidBodySubtype = 0;

            copyGroup = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("copyGroup");
            destinationDir = (NXOpen.BlockStyler.FolderSelection)theDialog.TopBlock.FindBlock("destinationDir");

            componentSelection = (NXOpen.BlockStyler.SelectObject)theDialog.TopBlock.FindBlock("componentSelection");
            componentSelection.MaximumScopeAsString = "Entire Assembly";
            componentSelection.AddFilter(NXOpen.UF.UFConstants.UF_component_type);
            componentSelection.SetSelectionFilter(
                NXOpen.Selection.SelectionAction.ClearAndEnableSpecific,
                selectionMask
            );
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public void dialogShown_cb()
    {
        try
        {
            destinationDir.Path = "";
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public int update_cb( NXOpen.BlockStyler.UIBlock block)
    {
        try
        {
            if(block == componentSelection)
            {
                
            }
            else if(block == destinationDir)
            {
            
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return 0;
    }

    public void CopyAssembly()
    {
        try
        {
            CopyParts.outputDir = destinationDir.Path;
            CopyParts.taggedObjects = componentSelection.GetSelectedObjects();
            CopyParts.assemblyName = displayPart.Name;
            CopyParts.CreateAssembly();
            CopyParts.CopySelectedComponents();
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
            if (componentSelection.GetSelectedObjects().Length == 0)
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "No components selected");
            else if (destinationDir.Path.Length == 0)
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, "No destination directory selected");
            else
                CopyAssembly();
        }
        catch (Exception ex)
        {
            errorCode = 1;
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return errorCode;
    }

    public PropertyList GetBlockProperties(string blockID)
    {
        PropertyList plist =null;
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
}
