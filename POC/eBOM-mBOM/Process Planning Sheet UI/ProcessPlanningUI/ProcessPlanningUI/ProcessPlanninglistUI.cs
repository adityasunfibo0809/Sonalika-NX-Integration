using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.BlockStyler;
using NXOpen.UF;

public class ProcessPlanninglistUI
{
	private static Session theSession;

	private static UI theUI;

	private string theDlxFileName;

	private BlockDialog theDialog;

	private NXOpen.BlockStyler.Group group0;

	private ListBox list_box0;

	private List<Component> _candidates;

	public int[] SelectedIndices { get; private set; }

	public bool ShouldRun { get; private set; }

	public ProcessPlanninglistUI()
	{
		try
		{
			theSession = Session.GetSession();
			theUI = UI.GetUI();
			theDlxFileName = "Process Planning list UI.dlx";
			string directoryName = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
			string text = Path.Combine(directoryName, theDlxFileName);
			if (!File.Exists(text))
			{
				text = Path.Combine(AppContext.BaseDirectory, theDlxFileName);
			}
			theDialog = theUI.CreateDialog(text);
			theDialog.AddApplyHandler(apply_cb);
			theDialog.AddOkHandler(ok_cb);
			theDialog.AddUpdateHandler(update_cb);
			theDialog.AddInitializeHandler(initialize_cb);
			theDialog.AddDialogShownHandler(dialogShown_cb);
		}
		catch (Exception ex)
		{
			throw ex;
		}
	}

	public static void Main()
	{
		ProcessPlanninglistUI processPlanninglistUI = null;
		try
		{
			processPlanninglistUI = new ProcessPlanninglistUI();
			processPlanninglistUI.Launch();
			bool shouldRun = processPlanninglistUI.ShouldRun;
			int[] selectedIndices = processPlanninglistUI.SelectedIndices;
			processPlanninglistUI.Dispose();
			if (shouldRun && selectedIndices != null && selectedIndices.Length != 0)
			{
				processPlanninglistUI.RunProcessingStatic(selectedIndices);
			}
		}
		catch (Exception ex)
		{
			theUI?.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
		}
		finally
		{
			processPlanninglistUI?.Dispose();
			theSession = null;
			theUI = null;
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}
	}

	public static int GetUnloadOption(string arg)
	{
		return Convert.ToInt32(Session.LibraryUnloadOption.Immediately);
	}

	public static void UnloadLibrary(string arg)
	{
		try
		{
			theSession = null;
			theUI = null;
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}
		catch { }
	}

	public BlockDialog.DialogResponse Launch()
	{
		BlockDialog.DialogResponse result = BlockDialog.DialogResponse.Invalid;
		try
		{
			result = theDialog.Launch();
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
		}
		return result;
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
			group0 = (NXOpen.BlockStyler.Group)theDialog.TopBlock.FindBlock("group0");
			list_box0 = (ListBox)theDialog.TopBlock.FindBlock("list_box0");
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
			Part display = theSession.Parts.Display;
			if (display == null)
			{
				return;
			}
			Component rootComponent = display.ComponentAssembly.RootComponent;
			if (rootComponent == null)
			{
				return;
			}
			_candidates = new List<Component>();
			List<string> list = new List<string>();
			Component[] children = rootComponent.GetChildren();
			Array.Reverse(children);
			Component[] array = children;
			foreach (Component component in array)
			{
				Component[] children2 = component.GetChildren();
				foreach (Component component2 in children2)
				{
					_candidates.Add(component2);
					list.Add(component2.DisplayName);
				}
			}
			list_box0.SetListItems(list.ToArray());
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
		}
	}

	public int apply_cb()
	{
		int result = 0;
		try
		{
			SelectedIndices = list_box0.GetSelectedItems();
			if (SelectedIndices == null || SelectedIndices.Length == 0)
			{
				theUI.NXMessageBox.Show("Warning", NXMessageBox.DialogType.Warning, "Please select at least one sub-assembly.");
				ShouldRun = false;
				return 0;
			}
			ShouldRun = true;
		}
		catch (Exception ex)
		{
			result = 1;
			theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.Message);
		}
		return result;
	}

	public void RunProcessingStatic(int[] selectedIndices)
	{
		theSession = Session.GetSession();
		theUI = UI.GetUI();
		RunProcessing(selectedIndices);
	}

	public void RunProcessing(int[] selectedIndices)
	{
		try
		{
			List<Component> list = new List<Component>();
			foreach (int index in selectedIndices)
			{
				list.Add(_candidates[index]);
			}
			Part display = theSession.Parts.Display;
			if (display == null || display.ComponentAssembly.RootComponent == null)
			{
				return;
			}
			Dictionary<Component, Component> dictionary = PredictBaseParts(display.ComponentAssembly.RootComponent, list);
			WriteBasePartsMapping(display, dictionary);
			string directoryName = Path.GetDirectoryName(display.FullPath);
			string text = Path.Combine(directoryName, "Process Planning Sheets", "Snapshots");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			Dictionary<Component, List<string>> dictionary2 = new Dictionary<Component, List<string>>();
			Dictionary<Component, string> dictionary3 = new Dictionary<Component, string>();
			string filename = Path.Combine(directoryName, "Process Planning Sheets", "EBOM_Process_Planning.xlsx");
			if (IsFileLocked(filename))
			{
				theUI.NXMessageBox.Show("Excel File Open", NXMessageBox.DialogType.Error, "The Process Planning Excel file is currently open. Please close Excel and try again.");
				return;
			}
			bool abortAll = false;
			foreach (Component item in list)
			{
                if (abortAll) break;
				Component component = (dictionary.ContainsKey(item) ? dictionary[item] : null);
				string text2 = MakeSafeName(item.DisplayName);
				string text3 = Path.Combine(text, text2 + ".jpg");
				if (!(item.Prototype is Part part))
				{
					continue;
				}
				theSession.Parts.SetDisplay(part, maintainWorkPart: false, setEntirePart: true, out var loadStatus);
				loadStatus.Dispose();
				try
				{
					Component component2 = ((component != null) ? FindBaseComponentInSubAssembly(part, component) : null);
					if (component2 == null)
					{
						theUI.NXMessageBox.Show("Warning", NXMessageBox.DialogType.Warning, "Could not resolve base part inside sub-assembly: " + item.DisplayName + "\nSkipping GenSeqAI for this assembly.");
						continue;
					}
					List<TaggedObject> allLeafTaggedObjects = GetAllLeafTaggedObjects(part);
					if (allLeafTaggedObjects.Count == 0)
					{
						theUI.NXMessageBox.Show("Warning", NXMessageBox.DialogType.Warning, "Sub-assembly has no leaf components: " + item.DisplayName);
						continue;
					}
					string text4 = Path.Combine(directoryName, "Process Planning Sheets", "GenSeq_Output", text2);
					Directory.CreateDirectory(text4);
                    
                    while (true)
                    {
    					string text5 = GenSeqBlockStyler.ExecuteForSubAssembly(text4, component2, allLeafTaggedObjects.ToArray(), false);
    					if (text5 == null)
    					{
    						theUI.NXMessageBox.Show("Warning", NXMessageBox.DialogType.Warning, "GenSeqAI did not produce a sequence for: " + item.DisplayName);
    						break;
    					}
                        
                        // Show Sequence Adjustment UI so user can review/reorder before proceeding
                        List<string> list2 = null;
                        {
                            SequenceAdjustResult result = SequenceAdjustmentUI.ShowAndEdit(text5, item.DisplayName, allLeafTaggedObjects.ToArray(), component2);
                            if (result != null)
                            {
                                if (result.ReRunRequested)
                                {
                                    string newBasePartName = result.NewBasePart.DisplayName;

                                    string seqFile = Path.Combine(text4, "sequence.txt");
                                    if (File.Exists(seqFile))
                                        File.Delete(seqFile);

                                    theSession.Parts.SetDisplay(part, maintainWorkPart: false, setEntirePart: true, out loadStatus);
                                    loadStatus.Dispose();

                                    allLeafTaggedObjects = GetAllLeafTaggedObjects(part);
                                    component2 = (NXOpen.Assemblies.Component)allLeafTaggedObjects.FirstOrDefault(x => ((NXOpen.Assemblies.Component)x).DisplayName == newBasePartName);

                                    System.Windows.Forms.Application.DoEvents();
                                    NXOpen.UF.UFSession.GetUFSession().Disp.RegenerateDisplay();
                                    GC.Collect();
                                    continue;
                                }
                                else
                                {
                                    list2 = result.Sequence;
                                }
                            }
                            else
                            {
                                // User cancelled / closed the dialog — abort ALL remaining sub-assemblies
                                abortAll = true;
                                break;
                            }
                        }
                        if (list2 != null)
    					{
    						dictionary2[item] = list2;
                            dictionary[item] = component2;
    						try
    						{
    							NXOpen.Assemblies.Component[] children = item.GetChildren();
    							if (children != null && children.Length > 0)
    							{
    								List<NXOpen.Assemblies.Component> orderedChildren = new List<NXOpen.Assemblies.Component>();
    								foreach (string name in list2)
    								{
    									NXOpen.Assemblies.Component c = children.FirstOrDefault(x => x.DisplayName == name && !orderedChildren.Contains(x));
    									if (c != null) orderedChildren.Add(c);
    								}
    								foreach (NXOpen.Assemblies.Component c in children)
    								{
    									if (!orderedChildren.Contains(c)) orderedChildren.Add(c);
    								}
    
                                    NXOpen.Assemblies.Order activeOrderBase = theSession.Parts.Work.ComponentAssembly.GetActiveOrder();
                                    NXOpen.Assemblies.ComponentOrder activeOrder = (NXOpen.Assemblies.ComponentOrder)activeOrderBase;
    
                                    if (activeOrder.OrderType.ToString() != "UserDefined")
                                    {
                                        NXOpen.Assemblies.Order newOrderBase = activeOrder.SaveAs("GenSeqAI_Sequence_" + DateTime.Now.Ticks);
                                        activeOrder = (NXOpen.Assemblies.ComponentOrder)newOrderBase;
                                        activeOrder.Activate();
                                    }
    
    								theSession.Parts.Work.ComponentAssembly.ReorderChildrenOfParent(activeOrder, item, orderedChildren.ToArray());
    							}
    						}
    						catch (Exception ex)
    						{
    							theSession.ListingWindow.Open();
    							theSession.ListingWindow.WriteLine("Warning: Failed to reorder assembly navigator for " + item.DisplayName + ". " + ex.Message);
    						}
    					}
                        
                        // Save final confirmed sequence to persistent location
                        if (list2 != null)
                        {
                            try
                            {
                                string finalSeqPath = Path.Combine(text4, "sequence.txt");
                                File.WriteAllLines(finalSeqPath, list2);
                                
                                // Also save next to the sub-assembly part file for easy access
                                if (item.Prototype is Part subPart)
                                {
                                    string subPartDir = Path.GetDirectoryName(subPart.FullPath);
                                    if (!string.IsNullOrEmpty(subPartDir))
                                        File.WriteAllLines(Path.Combine(subPartDir, "sequence.txt"), list2);
                                }
                            }
                            catch { }
                        }
                        
                        // Animate the subassembly on the screen while it is the display part
                        theSession.Parts.SetDisplay(part, maintainWorkPart: false, setEntirePart: true, out loadStatus);
                        loadStatus.Dispose();
                        VisualizeAssemblySequence(part, list2);

                        if (component2 != null)
                        {
                            CaptureSnapshot(display, item, component2, text3);
                            dictionary3[item] = text3;
                        }

                        theSession.Parts.SetDisplay(display, maintainWorkPart: false, setEntirePart: true, out loadStatus);
                        loadStatus.Dispose();
                        System.Windows.Forms.Application.DoEvents();
                        GC.Collect();
                        break;
                    }
				}
				catch (Exception ex)
				{
					try
					{
						theSession.Parts.SetDisplay(display, maintainWorkPart: false, setEntirePart: true, out loadStatus);
						loadStatus.Dispose();
					}
					catch
					{
					}
					theUI.NXMessageBox.Show("GenSeqAI Error", NXMessageBox.DialogType.Error, "GenSeqAI failed for " + item.DisplayName + ":\n" + ex.Message);
				}
			}
			try
			{
				GenerateExcel(list, dictionary, dictionary3, dictionary2);
			}
			catch (IOException)
			{
				theUI.NXMessageBox.Show("Excel File Open", NXMessageBox.DialogType.Error, "The Process Planning Excel file is currently open. Please close Excel and try again.");
			}
		}
		catch (Exception ex3)
		{
            string msg = ex3.Message;
            if (ex3.InnerException != null) msg += "\nInner: " + ex3.InnerException.Message;
			theUI.NXMessageBox.Show("Process Planning Error", NXMessageBox.DialogType.Error, msg);
		}
	}

	private static bool IsFileLocked(string filename)
	{
		if (!File.Exists(filename))
		{
			return false;
		}
		try
		{
			using (FileStream fileStream = File.Open(filename, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
			{
				fileStream.Close();
			}
		}
		catch (IOException)
		{
			return true;
		}
		return false;
	}

	private static string MakeSafeName(string displayName)
	{
		return displayName.Replace(":", "").Replace("\\", "").Replace("/", "")
			.Replace("?", "")
			.Replace("*", "")
			.Replace("[", "")
			.Replace("]", "")
			.Replace(" ", "_");
	}

	private Component FindBaseComponentInSubAssembly(Part subPart, Component basePartComp)
	{
		if (subPart.ComponentAssembly.RootComponent == null)
		{
			return null;
		}
		if (!(basePartComp.Prototype is Part part))
		{
			return null;
		}
		List<Component> list = new List<Component>();
		GetLeafComponents(subPart.ComponentAssembly.RootComponent, list);
		foreach (Component item in list)
		{
			if (item.Prototype == part)
			{
				return item;
			}
		}
		foreach (Component item2 in list)
		{
			if (string.Equals(item2.DisplayName, basePartComp.DisplayName, StringComparison.OrdinalIgnoreCase))
			{
				return item2;
			}
		}
		return null;
	}

	private List<TaggedObject> GetAllLeafTaggedObjects(Part subPart)
	{
		List<TaggedObject> list = new List<TaggedObject>();
		if (subPart.ComponentAssembly.RootComponent == null)
		{
			return list;
		}
		List<Component> list2 = new List<Component>();
		GetLeafComponents(subPart.ComponentAssembly.RootComponent, list2);
		foreach (Component item in list2)
		{
			list.Add(item);
		}
		return list;
	}

	private void CaptureSnapshot(Part mainPart, Component subAss, Component basePartComp, string imagePath)
	{
		try
		{
			if (!(subAss.Prototype is Part part))
			{
				return;
			}
			theSession.Parts.SetDisplay(part, maintainWorkPart: false, setEntirePart: true, out var loadStatus);
			loadStatus.Dispose();
			Component component = null;
			if (basePartComp.Prototype is Part part2 && part.ComponentAssembly.RootComponent != null)
			{
				List<Component> list = new List<Component>();
				GetLeafComponents(part.ComponentAssembly.RootComponent, list);
				foreach (Component item in list)
				{

					if (item.Prototype == part2)
					{
						component = item;
						break;
					}
				}
			}
			if (theSession.Parts.Work.ModelingViews.WorkView != null)
			{
				theSession.Parts.Work.ModelingViews.WorkView.Orient(View.Canned.Trimetric, View.ScaleAdjustment.Fit);
			}
			if (part.ComponentAssembly.RootComponent != null)
			{
				List<Component> orderedComponents = new List<Component>();
				try
				{
					string seqFile = Path.Combine(Path.GetDirectoryName(part.FullPath), "sequence.txt");
					if (File.Exists(seqFile))
					{
						string[] lines = File.ReadAllLines(seqFile);
						List<Component> allLeaves = new List<Component>();
						GetLeafComponents(part.ComponentAssembly.RootComponent, allLeaves);
						foreach (string line in lines)
						{
							Component match = allLeaves.Find(c => c.DisplayName == line.Trim());
							if (match != null) orderedComponents.Add(match);
						}
					}
				}
				catch { }
				
				if (orderedComponents.Count == 0) // Fallback to raw traversal if no sequence.txt found
				{
					GetLeafComponents(part.ComponentAssembly.RootComponent, orderedComponents);
				}

				BalloonManager balloonManager = new BalloonManager();
				balloonManager.PlaceSequencedBalloons(orderedComponents, part);
			}

			if (theSession.Parts.Work.ModelingViews.WorkView != null)
			{
				var workView = theSession.Parts.Work.ModelingViews.WorkView;
				workView.Fit();
				workView.ZoomAboutPoint(0.8, new Point3d(0, 0, 0), new Point3d(0, 0, 0));
			}

			UFSession uFSession = UFSession.GetUFSession();
			uFSession.Disp.RegenerateDisplay();
			if (File.Exists(imagePath))
			{
				File.Delete(imagePath);
			}
			uFSession.Disp.CreateImage(imagePath, UFDisp.ImageFormat.Jpeg, UFDisp.BackgroundColor.White);
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Snapshot Error", NXMessageBox.DialogType.Error, "Failed to capture snapshot for " + subAss.DisplayName + ": " + ex.Message);
		}
		finally
		{
			theSession.Parts.SetDisplay(mainPart, maintainWorkPart: false, setEntirePart: true, out var loadStatus2);
			loadStatus2.Dispose();
		}
	}

	private Point3d CalculateComponentCG(Component comp)
	{
		try
		{
			NXObject[] selList = new NXObject[1] { comp };
			theSession.Measurement.GetBoundingBoxProperties(selList, 0, new Point3d(0.0, 0.0, 0.0), allowCache: false, out var _, out var _, out var _, out var ptOrigin, out var ptExtreme, out var _);
			return new Point3d((ptOrigin.X + ptExtreme.X) / 2.0, (ptOrigin.Y + ptExtreme.Y) / 2.0, (ptOrigin.Z + ptExtreme.Z) / 2.0);
		}
		catch
		{
			try
			{
				comp.GetPosition(out var position, out var _);
				return position;
			}
			catch
			{
				return new Point3d(0.0, 0.0, 0.0);
			}
		}
	}

	private Dictionary<Component, Component> PredictBaseParts(Component root, List<Component> selectedSubAssemblies)
	{
		Dictionary<Component, Component> dictionary = new Dictionary<Component, Component>();
		if (selectedSubAssemblies.Count == 0)
		{
			return dictionary;
		}
		Point3d point3d;
		try
		{
			point3d = CalculateComponentCG(root);
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Prediction Error", NXMessageBox.DialogType.Error, "Failed to calculate Main Assembly CG: " + ex.Message);
			return dictionary;
		}
		foreach (Component selectedSubAssembly in selectedSubAssemblies)
		{
			List<Component> list = new List<Component>();
			GetLeafComponents(selectedSubAssembly, list);
			if (list.Count == 0)
			{
				dictionary[selectedSubAssembly] = null;
				continue;
			}
			if (list.Count == 1)
			{
				dictionary[selectedSubAssembly] = list[0];
				continue;
			}
			Component component = null;
			double num = double.MaxValue;
			foreach (Component item in list)
			{
				try
				{
					Point3d point3d2 = CalculateComponentCG(item);
					double num2 = point3d.X - point3d2.X;
					double num3 = point3d.Y - point3d2.Y;
					double num4 = point3d.Z - point3d2.Z;
					double num5 = Math.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
					if (num5 < num)
					{
						num = num5;
						component = item;
					}
				}
				catch
				{
				}
			}
			dictionary[selectedSubAssembly] = component ?? list[0];
		}
		return dictionary;
	}

	private void WriteBasePartsMapping(Part dispPart, Dictionary<Component, Component> mapping)
	{
		try
		{
			string directoryName = Path.GetDirectoryName(dispPart.FullPath);
			string text = Path.Combine(directoryName, "Process Planning Sheets");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			string path = Path.Combine(text, "BasePartsMapping.txt");
			using (StreamWriter streamWriter = new StreamWriter(path, append: false))
			{
				streamWriter.WriteLine("Subassembly -> BasePart Mapping:");
				foreach (KeyValuePair<Component, Component> item in mapping)
				{
					string arg = ((item.Key != null) ? item.Key.DisplayName : "UnknownSubassembly");
					string arg2 = ((item.Value != null) ? item.Value.DisplayName : "None");
					string text2 = $"{arg} : {arg2}";
					streamWriter.WriteLine(text2);
				}
			}
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Error", NXMessageBox.DialogType.Error, "Failed to write base part mapping: " + ex.Message);
		}
	}

	public int update_cb(UIBlock block)
	{
		try
		{
			if (block != list_box0)
			{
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
		int num = 0;
		try
		{
			num = apply_cb();
		}
		catch (Exception ex)
		{
			num = 1;
			theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
		}
		return num;
	}

	public PropertyList GetBlockProperties(string blockID)
	{
		PropertyList result = null;
		try
		{
			result = theDialog.GetBlockProperties(blockID);
		}
		catch (Exception ex)
		{
			theUI.NXMessageBox.Show("Block Styler", NXMessageBox.DialogType.Error, ex.ToString());
		}
		return result;
	}

	private void GenerateExcel(List<Component> targets, Dictionary<Component, Component> basePartMapping, Dictionary<Component, string> imagePaths, Dictionary<Component, List<string>> sequenceMapping = null)
	{
		Part display = theSession.Parts.Display;
		string directoryName = Path.GetDirectoryName(display.FullPath);
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(display.FullPath);
		string text = Path.Combine(directoryName, "Process Planning Sheets");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
		}
		string text2 = Path.Combine(text, fileNameWithoutExtension + "_ProcessPlanningSheet.xlsx");
		if (File.Exists(text2))
		{
			File.Delete(text2);
		}
		Type typeFromProgID = Type.GetTypeFromProgID("Excel.Application");
		object obj = Activator.CreateInstance(typeFromProgID);
		ComObj comObj = new ComObj(obj);
		comObj.Set("Visible", false);
		comObj.Set("DisplayAlerts", false);
		ComObj comObj2 = comObj.Get("Workbooks");
		ComObj comObj3 = comObj2.Call("Add", Missing.Value);
		int num = 0;
		foreach (Component target in targets)
		{
			List<Component> list = new List<Component>();
			GetLeafComponents(target, list);
			Dictionary<string, List<Component>> dictionary = new Dictionary<string, List<Component>>();
			foreach (Component item in list)
			{
				if (!dictionary.ContainsKey(item.DisplayName))
				{
					dictionary[item.DisplayName] = new List<Component>();
				}
				dictionary[item.DisplayName].Add(item);
			}
			ComObj comObj4 = comObj3.Get("Sheets");
			ComObj comObj5;
			if (num == 0)
			{
				comObj5 = comObj4.Get("Item", 1);
			}
			else
			{
				int num2 = (int)comObj4.Get("Count").GetObj();
				comObj5 = comObj4.Call("Add", Missing.Value, comObj4.Get("Item", num2).GetObj());
			}
			string text3 = target.DisplayName.Replace(":", "").Replace("\\", "").Replace("/", "")
				.Replace("?", "")
				.Replace("*", "")
				.Replace("[", "")
				.Replace("]", "")
				.Replace(" ", "_");
			string text4 = ((text3.Length > 31) ? text3.Substring(0, 31) : text3);
			comObj5.Set("Name", text4);
			ComObj comObj6 = comObj5.Get("Cells", 1, 1);
			comObj6.Set("Value", "Process Planning Sheet -- " + target.DisplayName);
			comObj6.Get("Font").Set("Bold", true);
			comObj6.Get("Font").Set("Size", 14);
			if (imagePaths.ContainsKey(target) && File.Exists(imagePaths[target]))
			{
				ComObj comObj7 = comObj5.Get("Shapes");
				comObj7.Call("AddPicture", imagePaths[target], false, true, 350, 40, 250, 200);
				WriteBoldCell(comObj5, 2, 5, "Predicted Base Part:");
				Component component = (basePartMapping.ContainsKey(target) ? basePartMapping[target] : null);
				WriteCell(comObj5, 2, 6, (component != null) ? component.DisplayName : "None");
			}
			int num3 = 3;
			if (sequenceMapping != null && sequenceMapping.ContainsKey(target))
			{
				List<string> list2 = sequenceMapping[target];
				WriteBoldCell(comObj5, num3, 1, "Assembly Sequence (AI Generated)");
				num3++;
				WriteBoldCell(comObj5, num3, 1, "Step");
				WriteBoldCell(comObj5, num3, 2, "Component / Body");
				num3++;
				int num5 = 1;
				foreach (string item3 in list2)
				{
					string text5 = item3.Trim();
					if (!string.IsNullOrEmpty(text5))
					{
						WriteCell(comObj5, num3, 1, num5.ToString());
						WriteCell(comObj5, num3, 2, text5);
						comObj5.Get("Rows", num3).Set("RowHeight", 18.0);
						num3++;
						num5++;
					}
				}
			}
			comObj5.Get("Columns", 1).Call("AutoFit");
			comObj5.Get("Columns", 2).Call("AutoFit");
			comObj5.Get("Columns", 3).Call("AutoFit");
			num++;
		}
		comObj3.Call("SaveAs", text2);
		comObj3.Call("Close", false);
		comObj.Call("Quit");
		
		// Release all COM objects to prevent Excel process from hanging
		try
		{
			Marshal.ReleaseComObject(comObj3.GetObj());
			Marshal.ReleaseComObject(comObj2.GetObj());
			Marshal.ReleaseComObject(comObj.GetObj());
		}
		catch { }
		finally
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}
		theUI.NXMessageBox.Show("Success", NXMessageBox.DialogType.Information, "Process Planning Sheet generated successfully at:\n" + text2);

        // Launch Work Instruction AI generator — hidden CMD, progress bar, then result message
        try
        {
            string exePath = @"d:\Aditya Pattar\Sonalika NX Integration\generate_work_instructions_ai.exe";
            if (!System.IO.File.Exists(exePath))
                exePath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "generate_work_instructions_ai.exe");

            if (!System.IO.File.Exists(exePath))
            {
                theUI.NXMessageBox.Show("Work Instructions", NXMessageBox.DialogType.Warning,
                    "generate_work_instructions_ai.exe not found. Skipping work instruction generation.");
            }
            else
            {
                string outFolder = System.IO.Path.GetDirectoryName(text2);
                RunWorkInstructionGenerator(exePath, text2, outFolder);
            }
        }
        catch (Exception ex)
        {
            theUI.NXMessageBox.Show("Work Instructions Error", NXMessageBox.DialogType.Error,
                "Failed to launch work instruction generator:\n" + ex.Message);
        }
	}

    /// <summary>
    /// Runs generate_work_instructions_ai.exe with a progress bar.
    /// CMD window is hidden; a WinForms progress dialog is shown instead.
    /// On completion, a message box shows the output file path.
    /// </summary>
    private void RunWorkInstructionGenerator(string exePath, string inputXlsx, string outFolder)
    {
        // ---- Build progress window on its own STA thread ----
        System.Windows.Forms.Form progressForm = null;
        System.Windows.Forms.ProgressBar progressBar  = null;
        System.Windows.Forms.Label  stepLabel    = null;

        System.Threading.Thread uiThread = new System.Threading.Thread(() =>
        {
            System.Windows.Forms.Application.EnableVisualStyles();

            progressForm = new System.Windows.Forms.Form
            {
                Text            = "Generating Work Instructions",
                Width           = 500,
                Height          = 140,
                FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog,
                StartPosition   = System.Windows.Forms.FormStartPosition.CenterScreen,
                ControlBox      = false,
                TopMost         = true
            };

            var titleLabel = new System.Windows.Forms.Label
            {
                Text      = "AI Work Instruction Generator — running...",
                Left      = 10, Top = 8, Width = 470, Height = 18,
                Font      = new System.Drawing.Font("Segoe UI", 9f, System.Drawing.FontStyle.Bold),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            };

            stepLabel = new System.Windows.Forms.Label
            {
                Text      = "Starting...",
                Left      = 10, Top = 28, Width = 470, Height = 18,
                Font      = new System.Drawing.Font("Segoe UI", 8.5f),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                ForeColor = System.Drawing.Color.DimGray
            };

            progressBar = new System.Windows.Forms.ProgressBar
            {
                Left    = 10, Top = 52, Width = 470, Height = 22,
                Minimum = 0,  Maximum = 100, Value = 0,
                Style   = System.Windows.Forms.ProgressBarStyle.Continuous
            };

            progressForm.Controls.AddRange(new System.Windows.Forms.Control[]
                { titleLabel, stepLabel, progressBar });

            System.Windows.Forms.Application.Run(progressForm);
        });

        uiThread.SetApartmentState(System.Threading.ApartmentState.STA);
        uiThread.IsBackground = true;
        uiThread.Start();

        // Wait until the window handle exists
        while (progressForm == null || !progressForm.IsHandleCreated)
            System.Threading.Thread.Sleep(40);

        DateTime startTime = DateTime.Now;

        // ---- Run the exe, capturing stdout live ----
        var psi2 = new System.Diagnostics.ProcessStartInfo
        {
            FileName               = exePath,
            Arguments              = "\"" + inputXlsx + "\" --out \"" + outFolder + "\"",
            UseShellExecute        = false,
            CreateNoWindow         = true,
            WindowStyle            = System.Diagnostics.ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
            RedirectStandardError  = true
        };

        int progressValue = 0;
        using (System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi2))
        {
            // Each stdout line → update label + nudge bar
            proc.OutputDataReceived += (s, e) =>
            {
                if (e.Data == null) return;
                string line = e.Data.Trim();
                if (string.IsNullOrEmpty(line)) return;

                if (progressForm != null && progressForm.IsHandleCreated)
                {
                    progressForm.BeginInvoke(new Action(() =>
                    {
                        stepLabel.Text = line;
                        progressValue = Math.Min(progressValue + 8, 92);
                        progressBar.Value = progressValue;
                    }));
                }
            };

            proc.ErrorDataReceived += (s, e) => { /* silently discard stderr */ };
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
        }

        // ---- Close progress window ----
        if (progressForm != null && progressForm.IsHandleCreated)
        {
            progressForm.Invoke(new Action(() =>
            {
                progressBar.Value = 100;
                progressForm.Close();
            }));
            uiThread.Join(3000);
            try { progressForm.Dispose(); } catch { }
        }

        // ---- Detect output file(s) created during this run ----
        string[] newFiles = System.IO.Directory.GetFiles(outFolder)
            .Where(f => System.IO.File.GetLastWriteTime(f) >= startTime
                     && !f.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        string resultMsg = newFiles.Length > 0
            ? "Work Instructions Generated:\n" + string.Join("\n", newFiles)
            : "Work Instructions Generated.\nOutput folder:\n" + outFolder;

        theUI.NXMessageBox.Show("Work Instructions", NXMessageBox.DialogType.Information, resultMsg);
    }

    private static void VisualizeAssemblySequence(NXOpen.Part subPart, List<string> sequence)
    {
        try
        {
            if (sequence == null || sequence.Count == 0) return;

            NXOpen.Assemblies.Component rootComp = subPart.ComponentAssembly.RootComponent;
            if (rootComp == null) return;
            NXOpen.Assemblies.Component[] children = rootComp.GetChildren();
            if (children == null || children.Length == 0) return;

            // 1. Suppress all children in sequence
            foreach (NXOpen.Assemblies.Component child in children)
            {
                if (sequence.Contains(child.DisplayName))
                {
                    child.Suppress();
                }
            }
            
            System.Windows.Forms.Application.DoEvents();
            NXOpen.UF.UFSession.GetUFSession().Disp.RegenerateDisplay();
            System.Threading.Thread.Sleep(500);

            // 2. Loop through sequence in order to visually assemble it
            foreach (string partName in sequence)
            {
                NXOpen.Assemblies.Component comp = children.FirstOrDefault(c => c.DisplayName == partName);
                if (comp != null)
                {
                    comp.Unsuppress();
                    
                    // Force NX to redraw so the user sees the part appear
                    NXOpen.UF.UFSession.GetUFSession().Disp.RegenerateDisplay();
                    System.Windows.Forms.Application.DoEvents();
                    
                    // Pause so user can see it build up step by step
                    System.Threading.Thread.Sleep(800);
                }
            }
        }
        catch (Exception)
        {
            // Ignore errors to not block process planning
        }
    }

	private static void GetLeafComponents(Component comp, List<Component> leaves)
	{
		Component[] children = comp.GetChildren();
		if (children == null || children.Length == 0)
		{
			leaves.Add(comp);
			return;
		}
		Component[] array = children;
		foreach (Component comp2 in array)
		{
			GetLeafComponents(comp2, leaves);
		}
	}

	private static void WriteCell(ComObj sheet, int r, int c, string val)
	{
		ComObj comObj = sheet.Get("Cells", r, c);
		comObj.Set("Value", val);
		ComObj comObj2 = comObj.Get("Borders");
		comObj2.Set("LineStyle", 1);
		comObj2.Set("Weight", 2);
	}

	private static void WriteBoldCell(ComObj sheet, int r, int c, string val)
	{
		ComObj comObj = sheet.Get("Cells", r, c);
		comObj.Set("Value", val);
		comObj.Get("Font").Set("Bold", true);
		comObj.Get("Interior").Set("ColorIndex", 15);
		ComObj comObj2 = comObj.Get("Borders");
		comObj2.Set("LineStyle", 1);
		comObj2.Set("Weight", 2);
	}
}
