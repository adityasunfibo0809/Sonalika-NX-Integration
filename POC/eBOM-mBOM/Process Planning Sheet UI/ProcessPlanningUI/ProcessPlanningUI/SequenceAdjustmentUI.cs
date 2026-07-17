//==============================================================================
//       Filename: SequenceAdjustmentUI.cs
//==============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NXOpen;
using NXOpen.BlockStyler;

public class SequenceAdjustResult
{
    public bool ReRunRequested { get; set; }
    public NXOpen.Assemblies.Component NewBasePart { get; set; }
    public List<string> Sequence { get; set; }
}

public class SequenceAdjustmentUI
{
    private static Session theSession = null;
    private static UI theUI = null;
    private string theDlxFileName;
    private NXOpen.BlockStyler.BlockDialog theDialog;
    private NXOpen.BlockStyler.Label seqLabel;
    private NXOpen.BlockStyler.Group group0;
    private NXOpen.BlockStyler.Enumeration basePart;
    private NXOpen.BlockStyler.Button generateSeq;
    private NXOpen.BlockStyler.Group group1;
    private NXOpen.BlockStyler.ListBox seqList;

    private string _sequenceTxtPath;
    private NXOpen.TaggedObject[] _allLeafComponents;
    private NXOpen.Assemblies.Component _currentBasePart;
    public SequenceAdjustResult Result { get; private set; }
    
    public SequenceAdjustmentUI(string sequenceTxtPath, string subAssemblyName, NXOpen.TaggedObject[] allLeafComponents, NXOpen.Assemblies.Component currentBasePart)
    {
        _sequenceTxtPath = sequenceTxtPath;
        _allLeafComponents = allLeafComponents;
        _currentBasePart = currentBasePart;
        Result = new SequenceAdjustResult { Sequence = new List<string>() };

        try
        {
            theSession = Session.GetSession();
            theUI = UI.GetUI();
            
            string assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string assemblyDir = System.IO.Path.GetDirectoryName(assemblyPath);
            theDlxFileName = System.IO.Path.Combine(assemblyDir, "SequenceAdjustmentUI.dlx");
            
            theDialog = theUI.CreateDialog(theDlxFileName);
            theDialog.AddOkHandler(new NXOpen.BlockStyler.BlockDialog.Ok(ok_cb));
            theDialog.AddUpdateHandler(new NXOpen.BlockStyler.BlockDialog.Update(update_cb));
            theDialog.AddInitializeHandler(new NXOpen.BlockStyler.BlockDialog.Initialize(initialize_cb));
            theDialog.AddDialogShownHandler(new NXOpen.BlockStyler.BlockDialog.DialogShown(dialogShown_cb));
        }
        catch (Exception ex)
        {
            throw ex;
        }
    }

    public static SequenceAdjustResult ShowAndEdit(string sequenceTxtPath, string subAssemblyName, NXOpen.TaggedObject[] allLeafComponents, NXOpen.Assemblies.Component currentBasePart)
    {
        SequenceAdjustmentUI ui = null;
        try
        {
            ui = new SequenceAdjustmentUI(sequenceTxtPath, subAssemblyName, allLeafComponents, currentBasePart);
            ui.Launch();
            return ui.Result;
        }
        catch (Exception ex)
        {
            UI.GetUI().NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, ex.ToString());
            return null;
        }
        finally
        {
            if (ui != null)
                ui.Dispose();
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
        if (theDialog != null)
        {
            theDialog.Dispose();
            theDialog = null;
        }
    }

    public void initialize_cb()
    {
        try
        {
            seqLabel = (NXOpen.BlockStyler.Label)theDialog.TopBlock.FindBlock("seqLabel");
            group0 = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("group0");
            basePart = (NXOpen.BlockStyler.Enumeration)theDialog.TopBlock.FindBlock("basePart");
            generateSeq = (NXOpen.BlockStyler.Button)theDialog.TopBlock.FindBlock("generateSeq");
            group1 = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("group1");
            seqList = (NXOpen.BlockStyler.ListBox)theDialog.TopBlock.FindBlock("seqList");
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
            // Step 1: Populate Base Part dropdown with all leaf names, pre-select predicted base
            if (_allLeafComponents != null)
            {
                List<string> leafNames = new List<string>();
                int defaultIndex = -1;
                for (int i = 0; i < _allLeafComponents.Length; i++)
                {
                    NXOpen.Assemblies.Component leaf = (NXOpen.Assemblies.Component)_allLeafComponents[i];
                    leafNames.Add(leaf.DisplayName);
                    if (_currentBasePart != null && leaf.Tag == _currentBasePart.Tag)
                        defaultIndex = i;
                }

                basePart.SetEnumMembers(leafNames.ToArray());

                if (defaultIndex >= 0)
                    basePart.ValueAsString = leafNames[defaultIndex];
            }

            // Step 2: Load sequence list EXCLUDING the base part
            // Only non-base parts appear so user can freely reorder them
            string currentBase = _currentBasePart?.DisplayName;
            if (File.Exists(_sequenceTxtPath))
            {
                var lines = new List<string>(File.ReadAllLines(_sequenceTxtPath));
                lines.Reverse();

                List<string> finalLines = new List<string>();
                foreach (string line in lines)
                {
                    string t = line.Trim();
                    // Exclude empty lines and the base part itself
                    if (!string.IsNullOrEmpty(t) && t != currentBase)
                        finalLines.Add(t);
                }

                seqList.SetListItems(finalLines.ToArray());
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
    }

    public int update_cb(NXOpen.BlockStyler.UIBlock block)
    {
        try
        {
            if (block == basePart)
            {
                string selectedName = basePart.ValueAsString;
                if (!string.IsNullOrEmpty(selectedName))
                {
                    // Warn user if they changed from the AI-predicted base part
                    string predictedName = _currentBasePart?.DisplayName;
                    if (!string.IsNullOrEmpty(predictedName) && selectedName != predictedName)
                    {
                        theUI.NXMessageBox.Show(
                            "Base Part Changed",
                            NXMessageBox.DialogType.Warning,
                            "⚠ Base Part Changed\n\n" +
                            "You have selected \"" + selectedName + "\" as the new base part.\n\n" +
                            "The current sequence was generated for the AI-predicted base part \"" + predictedName + "\".\n\n" +
                            "The sequence order shown below may not be accurate for the new base part.\n" +
                            "Click \"Generate New Sequence\" to re-run GenSeqAI with the updated base part.");
                    }

                    // Rebuild the list: remove new base, restore old base back into list
                    List<string> allLeafNames = new List<string>();
                    foreach (NXOpen.Assemblies.Component leaf in _allLeafComponents)
                        allLeafNames.Add(leaf.DisplayName);

                    List<string> currentList = new List<string>(seqList.GetListItems());

                    // Add back any part that was previously the base (it becomes a regular part now)
                    foreach (string name in allLeafNames)
                    {
                        if (name != selectedName && !currentList.Contains(name))
                            currentList.Add(name);
                    }

                    // Remove the newly selected base part from the sequence list
                    currentList.RemoveAll(x => x.Trim() == selectedName);

                    seqList.SetListItems(currentList.ToArray());
                }
            }
            else if (block == generateSeq)
            {
                string selectedName = basePart.ValueAsString;
                if (!string.IsNullOrEmpty(selectedName) && _allLeafComponents != null)
                {
                    var newBase = _allLeafComponents.FirstOrDefault(x => ((NXOpen.Assemblies.Component)x).DisplayName == selectedName);
                    if (newBase != null)
                    {
                        Result.ReRunRequested = true;
                        Result.NewBasePart = (NXOpen.Assemblies.Component)newBase;
                        theUI.NXMessageBox.Show("Re-run GenSeq", NXMessageBox.DialogType.Information, "Re-run requested with base part: " + selectedName + ".\nPlease click OK to proceed.");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return 0;
    }

    public int ok_cb()
    {
        int errorCode = 0;
        try
        {
            if (Result.ReRunRequested == false)
            {
                string[] items = seqList.GetListItems();
                string selectedBase = basePart.ValueAsString;

                // Build final sequence: base part first, then the user-ordered list
                List<string> finalSequence = new List<string>();
                if (!string.IsNullOrEmpty(selectedBase))
                    finalSequence.Add(selectedBase);

                if (items != null)
                {
                    foreach (string item in items)
                    {
                        string t = item.Trim();
                        // Don't double-add the base part
                        if (!string.IsNullOrEmpty(t) && t != selectedBase)
                            finalSequence.Add(t);
                    }
                }

                Result.Sequence.Clear();
                Result.Sequence.AddRange(finalSequence);
                File.WriteAllLines(_sequenceTxtPath, finalSequence.ToArray());
            }
        }
        catch (Exception ex)
        {
            errorCode = 1;
            theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
        }
        return errorCode;
    }
}
