using System;
using System.IO;
using NXOpen;
using NXOpen.BlockStyler;

namespace MBOM_Generator
{

    //------------------------------------------------------------------------------
    //Represents Block Styler application class
    //------------------------------------------------------------------------------
    public class MBOM_Generator
    {
        //class members
        private static Session theSession = null;
        public static UI theUI = null;
        private string theDlxFileName;
        private BlockDialog theDialog;
        private NXOpen.BlockStyler.Group group0;
        private FileSelection ebomcadfile;// Block type: NativeFileBrowser
        private FileSelection mbomxlsx;// Block type: NativeFileBrowser
        private FolderSelection outputfolder;// Block type: NativeFolderBrowser

        //------------------------------------------------------------------------------
        //Constructor for NX Styler class
        //------------------------------------------------------------------------------
        public MBOM_Generator()
        {
            try
            {
                theSession = Session.GetSession();
                theUI = UI.GetUI();
                theDlxFileName = "MBOM_Generator.dlx";
                theDialog = theUI.CreateDialog(System.IO.Path.Combine(AppContext.BaseDirectory,theDlxFileName));
                theDialog.AddApplyHandler(new BlockDialog.Apply(apply_cb));
                theDialog.AddOkHandler(new BlockDialog.Ok(ok_cb));
                theDialog.AddUpdateHandler(new BlockDialog.Update(update_cb));
                theDialog.AddInitializeHandler(new BlockDialog.Initialize(initialize_cb));
                theDialog.AddDialogShownHandler(new BlockDialog.DialogShown(dialogShown_cb));
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                throw ex;
            }
        }
        //------------------------------- DIALOG LAUNCHING ---------------------------------
        //
        //    Before invoking this application one needs to open any part/empty part in NX
        //    because of the behavior of the blocks.
        //
        //    Make sure the dlx file is in one of the following locations:
        //        1.) From where NX session is launched
        //        2.) $UGII_USER_DIR/application
        //        3.) For released applications, using UGII_CUSTOM_DIRECTORY_FILE is highly
        //            recommended. This variable is set to a full directory path to a file 
        //            containing a list of root directories for all custom applications.
        //            e.g., UGII_CUSTOM_DIRECTORY_FILE=$UGII_BASE_DIR\ugii\menus\custom_dirs.dat
        //
        //    You can create the dialog using one of the following way:
        //
        //    1. Journal Replay
        //
        //        1) Replay this file through Tool->Journal->Play Menu.
        //
        //    2. USER EXIT
        //
        //        1) Create the Shared Library -- Refer "Block UI Styler programmer's guide"
        //        2) Invoke the Shared Library through File->Execute->NX Open menu.
        //
        //------------------------------------------------------------------------------

        //------------------------------------------------------------------------------
        // This method specifies how a shared image is unloaded from memory
        // within NX. This method gives you the capability to unload an
        // internal NX Open application or user  exit from NX. Specify any
        // one of the three constants as a return value to determine the type
        // of unload to perform:
        //
        //
        //    Immediately : unload the library as soon as the automation program has completed
        //    Explicitly  : unload the library from the "Unload Shared Image" dialog
        //    AtTermination : unload the library when the NX session terminates
        //
        //
        // NOTE:  A program which associates NX Open applications with the menubar
        // MUST NOT use this option since it will UNLOAD your NX Open application image
        // from the menubar.
        //------------------------------------------------------------------------------
        public static int GetUnloadOption(string arg)
        {
            //return System.Convert.ToInt32(Session.LibraryUnloadOption.Explicitly);
            return Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
            // return System.Convert.ToInt32(Session.LibraryUnloadOption.AtTermination);
        }

        //------------------------------------------------------------------------------
        // Following method cleanup any housekeeping chores that may be needed.
        // This method is automatically called by NX.
        //------------------------------------------------------------------------------
        public static void UnloadLibrary(string arg)
        {
            try
            {
                //---- Enter your code here -----
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }

        //------------------------------------------------------------------------------
        //This method launches the dialog to screen
        //------------------------------------------------------------------------------
        public BlockDialog.DialogResponse Launch()
        {
            BlockDialog.DialogResponse dialogResponse = BlockDialog.DialogResponse.Invalid;
            try
            {
                dialogResponse = theDialog.Launch();
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            return dialogResponse;
        }

        //------------------------------------------------------------------------------
        //Method Name: Dispose
        //------------------------------------------------------------------------------
        public void Dispose()
        {
            if (theDialog != null)
            {
                theDialog.Dispose();
                theDialog = null;
            }
        }

        //------------------------------------------------------------------------------
        //---------------------Block UI Styler Callback Functions--------------------------
        //------------------------------------------------------------------------------

        //------------------------------------------------------------------------------
        //Callback Name: initialize_cb
        //------------------------------------------------------------------------------
        public void initialize_cb()
        {
            try
            {
                group0 = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("group0");
                ebomcadfile = (FileSelection)theDialog.TopBlock.FindBlock("ebomcadfile");
                mbomxlsx = (FileSelection)theDialog.TopBlock.FindBlock("mbomxlsx");
                outputfolder = (FolderSelection)theDialog.TopBlock.FindBlock("outputfolder");
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
        }

        //------------------------------------------------------------------------------
        //Callback Name: dialogShown_cb
        //This callback is executed just before the dialog launch. Thus any value set 
        //here will take precedence and dialog will be launched showing that value. 
        //------------------------------------------------------------------------------
        public void dialogShown_cb()
        {
            try
            {
                PropertyList ebomProps = ebomcadfile.GetProperties();
                ebomProps.SetString("Path", "");
                ebomProps.Dispose();

                PropertyList mbomProps = mbomxlsx.GetProperties();
                mbomProps.SetString("Path", "");
                mbomProps.Dispose();

                PropertyList folderProps = outputfolder.GetProperties();
                folderProps.SetString("Path", "");
                folderProps.Dispose();
            }
            catch (Exception ex)
            {
                theUI.NXMessageBox.Show(
                    "Error",
                    NXMessageBox.DialogType.Error,
                    ex.ToString());
            }
        }

        //------------------------------------------------------------------------------
        //Callback Name: apply_cb
        //------------------------------------------------------------------------------
        public int apply_cb()
        {
            int errorCode = 0;

            try
            {
                //=========================
                // Get EBOM CAD File
                //=========================
                string ebomPath = "";
                using (PropertyList ebomProps = ebomcadfile.GetProperties())
                {
                    ebomPath = ebomProps.GetString("Path");
                }

                //=========================
                // Get MBOM Excel File
                //=========================
                string mbomPath = "";
                using (PropertyList mbomProps = mbomxlsx.GetProperties())
                {
                    mbomPath = mbomProps.GetString("Path");
                }

                //=========================
                // Get Output Folder
                //=========================
                string folderPath = "";
                using (PropertyList folderProps = outputfolder.GetProperties())
                {
                    folderPath = folderProps.GetString("Path");
                }

                //=========================
                // Validate Inputs
                //=========================
                if (string.IsNullOrWhiteSpace(ebomPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "Please select an EBOM CAD file.");
                    return 1;
                }

                if (!File.Exists(ebomPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "EBOM CAD file does not exist:\n" + ebomPath);
                    return 1;
                }

                if (string.IsNullOrWhiteSpace(mbomPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "Please select an MBOM Excel file.");
                    return 1;
                }

                if (!File.Exists(mbomPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "MBOM Excel file does not exist:\n" + mbomPath);
                    return 1;
                }

                if (string.IsNullOrWhiteSpace(folderPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "Please select an Output Folder.");
                    return 1;
                }

                if (!Directory.Exists(folderPath))
                {
                    theUI.NXMessageBox.Show(
                        "Error",
                        NXMessageBox.DialogType.Error,
                        "Output folder does not exist:\n" + folderPath);
                    return 1;
                }

                //=========================
                // Start MBOM Generation
                //=========================
                theUI.NXMessageBox.Show(
                    "MBOM Generator",
                    NXMessageBox.DialogType.Information,
                    "Starting MBOM Generation...");

                MBOMGenerator.MBOMEngine engine = new MBOMGenerator.MBOMEngine();

                MBOMGenerator.GenerateResult result =
                    engine.GenerateMBOM(ebomPath, mbomPath, folderPath);

                if (result.Success)
                {
                    theUI.NXMessageBox.Show(
                        "Success",
                        NXMessageBox.DialogType.Information,
                        result.Message);

                    // Ask user if they want to run the process planning sheet generation now
                    try
                    {
                        // Dynamically look up and run the ProcessPlanningSheetJournal
                        System.Reflection.Assembly activeAssembly = System.Reflection.Assembly.GetExecutingAssembly();
                        Type planningType = activeAssembly.GetType("ProcessPlanningSheetJournal") ?? 
                                            Type.GetType("ProcessPlanningSheetJournal");

                        if (planningType != null)
                        {
                            var planningMain = planningType.GetMethod("Main", 
                                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                            if (planningMain != null)
                            {
                                int resp = theUI.NXMessageBox.Show(
                                    "Process Planning",
                                    NXMessageBox.DialogType.Question,
                                    "Do you want to create a Process Planning Sheet for the generated MBOM CAD sub-assemblies?");
                                
                                if (resp == 1) // 1 represents DialogResponse.Yes / Ok / Yes response
                                {
                                    planningMain.Invoke(null, new object[] { new string[] { } });
                                }
                            }
                        }
                        else
                        {
                            // If not loaded in the same assembly context, notify the user to play the journal
                            theUI.NXMessageBox.Show(
                                "Process Planning",
                                NXMessageBox.DialogType.Information,
                                "To generate the Process Planning Sheet, please run 'ProcessPlanningSheetJournal.cs' via the Journal Player (Tools -> Journal -> Play).");
                        }
                    }
                    catch (Exception exPl)
                    {
                        theUI.NXMessageBox.Show(
                            "Process Planning Error",
                            NXMessageBox.DialogType.Error,
                            "Could not initialize Process Planning sheet: " + exPl.Message);
                    }
                }
                else
                {
                    theUI.NXMessageBox.Show(
                        "Generation Failed",
                        NXMessageBox.DialogType.Error,
                        result.Message);

                    errorCode = 1;
                }
            }
            catch (NXOpen.NXException nxEx)
            {
                errorCode = 1;

                theUI.NXMessageBox.Show(
                    "NX Exception",
                    NXMessageBox.DialogType.Error,
                    nxEx.Message + "\n\nError Code : " + nxEx.ErrorCode);
            }
            catch (Exception ex)
            {
                errorCode = 1;

                theUI.NXMessageBox.Show(
                    "Exception",
                    NXMessageBox.DialogType.Error,
                    ex.ToString());
            }

            return errorCode;
        }

        //------------------------------------------------------------------------------
        //Callback Name: update_cb
        //------------------------------------------------------------------------------
        public int update_cb(UIBlock block)
        {
            try
            {
                if (block == ebomcadfile)
                {
                    //---------Enter your code here-----------
                }
                else if (block == mbomxlsx)
                {
                    //---------Enter your code here-----------
                }
                else if (block == outputfolder)
                {
                    //---------Enter your code here-----------
                }
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            return 0;
        }

        //------------------------------------------------------------------------------
        //Callback Name: ok_cb
        //------------------------------------------------------------------------------
        public int ok_cb()
        {
            int errorCode = 0;
            try
            {
                errorCode = apply_cb();
                //---- Enter your callback code here -----
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                errorCode = 1;
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            return errorCode;
        }

        //------------------------------------------------------------------------------
        //Function Name: GetBlockProperties
        //Returns the propertylist of the specified BlockID
        //------------------------------------------------------------------------------
        public PropertyList GetBlockProperties(string blockID)
        {
            PropertyList plist = null;
            try
            {
                plist = theDialog.GetBlockProperties(blockID);
            }
            catch (Exception ex)
            {
                //---- Enter your exception handling code here -----
                theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
            }
            return plist;
        }

    }
}