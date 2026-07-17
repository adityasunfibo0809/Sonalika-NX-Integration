using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.Features;
using NXOpen.GeometricUtilities;
using NXOpen.Positioning;
using NXOpen.UF;
using NXOpen.Utilities;

using RefsetOption = NXOpen.PartCollection.RefsetOption;
using WorkComponentOption = NXOpen.PartCollection.WorkComponentOption;
using SaveComponents = NXOpen.BasePart.SaveComponents;
using CloseAfterSave = NXOpen.BasePart.CloseAfterSave;
using CloseWholeTree = NXOpen.BasePart.CloseWholeTree;
using CloseModified = NXOpen.BasePart.CloseModified;
using UndoMarkId = NXOpen.Session.UndoMarkId;
using MarkVisibility = NXOpen.Session.MarkVisibility;
using DialogType = NXOpen.NXMessageBox.DialogType;
using MoveObjectResultOptions = NXOpen.Features.MoveObjectBuilder.MoveObjectResultOptions;
using Options = NXOpen.GeometricUtilities.ModlMotion.Options;
using ExportPositionReferenceOption = NXOpen.WavefrontObjCreator.ExportPositionReferenceOption;
using Types = NXOpen.Features.WaveLinkBuilder.Types;
using FeatureOptionType = NXOpen.Features.ExtractFaceBuilder.FeatureOptionType;
using DisplayPartOption = NXOpen.DisplayPartOption;
using PartDisplayPartWorkPartOption = NXOpen.PartDisplayPartWorkPartOption;
using Units = NXOpen.Part.Units;
using ComponentOriginType = NXOpen.Assemblies.CreateNewComponentBuilder.ComponentOriginType;

namespace GenSeqAI;

internal class GenSeq
{
	private static Session theSession = null;

	private static Part workPart = null;

	private static Part rootPart = null;

	private static Part displayPart = null;

	private static Part originalDisplayPart = null;

	private static Component baseComponent = null;

	private static Component rootComponent = null;

	private static Component clonedRootComponent = null;

	private static Body baseBody = null;

	private static Component baseDumbBodyComponent = null;

	private static Explosion explosion;

	private static Component[] explodedComponents = null;

	private static Component dumbBodyParentComponent = null;

	private static Part dumbBodyComponentPart = null;

	private static ListingWindow listingWindow = null;

	private static NXObject nXComponentObject = null;

	private static int unLinkedBodyCounter = 0;

	private static string parentAssemblyName = string.Empty;

	private static string baseDir = string.Empty;

	private static string objOutputPath = string.Empty;

	private static string seqOutputPath = string.Empty;

	private static Dictionary<Component, Component> componentAncestors;

	private static Dictionary<Component, Dictionary<Body, Component>> dumBodyComponents;

	private static Dictionary<Component, Dictionary<Body, BodyDumbRule>> dumbBodyRules;

	private static Dictionary<string, Component> dumbPartComponentNames;

	private static Dictionary<Component, Body> dumbBodyComponentToNxBody;

	private static Dictionary<Component, CoordinateSystem> csysMapping;

	private static Dictionary<Component, Point3d> componentOriginMapping;

	private static Dictionary<Component, Matrix3x3> componentOrientationMapping;

	private static Dictionary<Body, Component> bodyToComponent;

	private static Dictionary<Component, Component> parentComponentMapping;

	private static List<Component> deletedComponents;

	private static List<CoordinateSystem> csysList;

	private static List<Component> selectedComponents;

	private static List<string> bodiesInSequence;

	private static List<string> componentsInSequence;

	private static int numBodies = 0;

	public static double scaleBodyFactor = 0.01;

	private static List<string> sequence;

	public static bool recordMovieFlag = true;

	public static void InitGenSeq()
	{
		theSession = Session.GetSession();
		workPart = theSession.Parts.Work;
		rootPart = workPart;
		displayPart = theSession.Parts.Display;
		originalDisplayPart = theSession.Parts.Display;
		listingWindow = theSession.ListingWindow;
		rootComponent = ((BasePart)displayPart).ComponentAssembly.RootComponent;
		componentAncestors = new Dictionary<Component, Component>();
		dumbBodyRules = new Dictionary<Component, Dictionary<Body, BodyDumbRule>>();
		dumBodyComponents = new Dictionary<Component, Dictionary<Body, Component>>();
		dumbPartComponentNames = new Dictionary<string, Component>();
		dumbBodyComponentToNxBody = new Dictionary<Component, Body>();
		parentComponentMapping = new Dictionary<Component, Component>();
		sequence = new List<string>();
		csysList = new List<CoordinateSystem>();
		csysMapping = new Dictionary<Component, CoordinateSystem>();
		componentOriginMapping = new Dictionary<Component, Point3d>();
		componentOrientationMapping = new Dictionary<Component, Matrix3x3>();
		bodyToComponent = new Dictionary<Body, Component>();
		deletedComponents = new List<Component>();
		bodiesInSequence = new List<string>();
		componentsInSequence = new List<string>();
		numBodies = 0;
		recordMovieFlag = true;
	}

	public static void ResetGenSeq(string seqPath)
	{
		workPart = theSession.Parts.Work;
		rootPart = workPart;
		displayPart = theSession.Parts.Display;
		clonedRootComponent = ((BasePart)displayPart).ComponentAssembly.RootComponent;
		seqOutputPath = seqPath;
		InitializeOutputDir();
		SetAllComponentsAsSelected();
	}

	public static void SetScaleFactor()
	{
		CalculateDimensionsOfAssembly(out var length, out var width, out var height);
		CalculateScaleFactor(length, width, height);
	}

	private static void SetAllComponentsAsSelected()
	{
		List<Component> componentList = new List<Component>();
		GetAllComponents(clonedRootComponent, ref componentList, isLeaf: false);
		SetSelectedComponents(componentList);
	}

	private static void InitializeOutputDir()
	{
		rootComponent = ((BasePart)displayPart).ComponentAssembly.RootComponent;
		parentAssemblyName = rootComponent.DisplayName;
		baseDir = AppContext.BaseDirectory;
		objOutputPath = baseDir + "\\output\\" + parentAssemblyName;
		Directory.CreateDirectory(objOutputPath);
		RemoveAllFilesInDirectory(objOutputPath);
	}

	public static string GetWorkPartName()
	{
		return ((BasePart)workPart).Leaf;
	}

	public static Component GetRootComponent()
	{
		return rootComponent;
	}

	private static FileNew CreateNewFile(string componentFileName)
	{
		FileNew val = theSession.Parts.FileNew();
		val.TemplateFileName = "model-plain-1-mm-template.prt";
		val.UseBlankTemplate = false;
		val.TemplateType = (FileNewTemplateType)1;
		val.Units = (Units)1;
		val.AllowTemplatePostPartCreationAction(false);
		string directoryName = Path.GetDirectoryName(((BasePart)workPart).FullPath);
		string text = Guid.NewGuid().ToString("N").Substring(0, 8);
		
		string safeName = MakeSafeComponentName(componentFileName);
		val.NewFileName = Path.Combine(directoryName, safeName + "_" + text + "_component.prt");
		val.MakeDisplayedPart = false;
		return val;
	}

	public static void GetAllComponents(Component parentComponent, ref List<Component> componentList, bool isLeaf = true)
	{
		if (parentComponent.GetChildren().Length != 0)
		{
			Component[] children = parentComponent.GetChildren();
			foreach (Component parentComponent2 in children)
			{
				GetAllComponents(parentComponent2, ref componentList, isLeaf);
			}
			if (!isLeaf)
			{
				componentList.Add(parentComponent);
			}
		}
		else
		{
			componentList.Add(parentComponent);
		}
	}

	private static void InitializeAncestorForComponent(Component ancestorComponent, Component parentComponent)
	{
		if (parentComponent.GetChildren().Length != 0)
		{
			Component[] children = parentComponent.GetChildren();
			foreach (Component parentComponent2 in children)
			{
				InitializeAncestorForComponent(ancestorComponent, parentComponent2);
			}
		}
		componentAncestors[parentComponent] = ancestorComponent;
	}

	private static void InitializeAncestors()
	{
		componentAncestors.Clear();
		Component[] children = ((BasePart)displayPart).ComponentAssembly.RootComponent.GetChildren();
		foreach (Component val in children)
		{
			InitializeAncestorForComponent(val, val);
		}
	}

	private static NXObject CreateComponent(string componentName, out CoordinateSystem csys, bool isDumbBodyParent = true, bool atCustomCsys = false, Component component = null)
	{
		Point3d val = default(Point3d);
		Matrix3x3 val2 = default(Matrix3x3);
		csys = null;
		CreateNewComponentBuilder val3 = ((BasePart)workPart).AssemblyManager.CreateNewComponentBuilder();
		FileNew newFile;
		if (isDumbBodyParent)
		{
			string safeLeaf = MakeSafeComponentName(((BasePart)workPart).Leaf);
			newFile = CreateNewFile(safeLeaf);
			val3.NewComponentName = safeLeaf + "_COMPONENT";
		}
		else
		{
			newFile = CreateNewFile(componentName);
			val3.NewComponentName = MakeSafeComponentName(componentName);
		}
		
		// Ensure max length for NewComponentName
		if (val3.NewComponentName.Length > 32)
			val3.NewComponentName = val3.NewComponentName.Substring(0, 32);

		val3.ReferenceSetName = "MODEL";
		val3.OriginalObjectsDeleted = false;
		val3.NewFile = newFile;
		if (atCustomCsys && component != null)
		{
			Component val4 = ((BasePart)displayPart).ComponentAssembly.MapComponentsFromSubassembly(component)[0];
			val4.GetPosition(out val, out val2);
			csys = (CoordinateSystem)(object)((BasePart)displayPart).CoordinateSystems.CreateCoordinateSystem(val, val2, false);
			val3.ComponentOrigin = (ComponentOriginType)2;
			val3.Csys = csys;
		}
		nXComponentObject = ((Builder)val3).Commit();
		((Builder)val3).Destroy();
		return nXComponentObject;
	}

	/// <summary>Strips characters invalid for NX component names and truncates to 24 chars.</summary>
	private static string MakeSafeComponentName(string name)
	{
		if (string.IsNullOrEmpty(name)) return "comp";
		var sb = new System.Text.StringBuilder();
		foreach (char c in name)
		{
			if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
		}
		string safe = sb.Length > 0 ? sb.ToString() : "comp";
		return safe.Length > 24 ? safe.Substring(0, 24) : safe;
	}

	public static void ActivateComponent()
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected O, but got Unknown
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected O, but got Unknown
		CreateComponent("", out var _);
		dumbBodyParentComponent = (Component)nXComponentObject;
		dumbBodyComponentPart = (Part)((NXObject)dumbBodyParentComponent).Prototype;
		PartSaveStatus val = ((BasePart)dumbBodyComponentPart).Save((SaveComponents)1, (CloseAfterSave)0);
		((TransientObject)val).Dispose();
	}

	private static void HideParentUnhideDumbBodyComponent()
	{
		Component val = ((BasePart)displayPart).ComponentAssembly.RootComponent;
		((DisplayableObject)val).Blank();
		((DisplayableObject)dumbBodyParentComponent).Unblank();
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	public static void SetBaseComponent(NXObject component)
	{
		baseComponent = (Component)(object)((component is Component) ? component : null);
	}

	public static void SetSelectedComponents(List<Component> components)
	{
		selectedComponents = components;
		InitializeAncestors();
	}

	private static PartLoadStatus LoadPartFully(Component component)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		Part val = (Part)((NXObject)component).Prototype;
		return ((BasePart)val).LoadThisPartFully();
	}

	private static void LoadPartsFully()
	{
		foreach (Component selectedComponent in selectedComponents)
		{
			LoadPartFully(selectedComponent);
		}
	}

	private static void DisplayComponentNames()
	{
		foreach (Component selectedComponent in selectedComponents)
		{
		}
	}

	private static void DeleteCSYSForDumbBodyParentComponent()
	{
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected O, but got Unknown
		PartLoadStatus val = default(PartLoadStatus);
		theSession.Parts.SetWorkComponent(dumbBodyParentComponent, (RefsetOption)0, (WorkComponentOption)0, out val);
		workPart = theSession.Parts.Work;
		((TransientObject)val).Dispose();
		DatumCsys val2 = null;
		Feature[] features = ((BasePart)workPart).Features.GetFeatures();
		List<TaggedObject> list = new List<TaggedObject>();
		Feature[] array = features;
		foreach (Feature val3 in array)
		{
			if (val3 != null && val3.FeatureType == "DATUM_CSYS")
			{
				val2 = (DatumCsys)val3;
				list.Add((TaggedObject)(object)val2);
			}
		}
		list.AddRange((IEnumerable<TaggedObject>)csysList);
		TaggedObject[] array2 = list.ToArray();
		int num = theSession.UpdateManager.AddObjectsToDeleteList(array2);
		UndoMarkId newestVisibleUndoMark = theSession.NewestVisibleUndoMark;
		num = theSession.UpdateManager.DoUpdate(newestVisibleUndoMark);
		list.Clear();
	}

	private static void SetDumbBodyComponentAsDisplayPart()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		PartLoadStatus val = default(PartLoadStatus);
		theSession.Parts.SetActiveDisplay((BasePart)(object)dumbBodyComponentPart, (DisplayPartOption)1, (PartDisplayPartWorkPartOption)0, out val);
		displayPart = theSession.Parts.Display;
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	private static void ReOrientView(Matrix3x3 orientationMatrix)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		((View)((BasePart)displayPart).ModelingViews.WorkView).Orient(orientationMatrix);
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	private static void UnHideParentComponent()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		Part val = (Part)((NXObject)rootComponent).Prototype;
		PartLoadStatus val2 = default(PartLoadStatus);
		theSession.Parts.SetActiveDisplay((BasePart)(object)val, (DisplayPartOption)1, (PartDisplayPartWorkPartOption)0, out val2);
		theSession.Parts.SetWorkComponent(rootComponent, (RefsetOption)0, (WorkComponentOption)0, out val2);
		((DisplayableObject)rootComponent).Unblank();
		workPart = theSession.Parts.Work;
		displayPart = theSession.Parts.Display;
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	public static void FindBaseBodyByLargestVolume()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		Part val = (Part)((NXObject)baseComponent).Prototype;
		Body[] array = val.Bodies.ToArray();
		double num = -1.0;
		Body[] array2 = array;
		Point3d[] array5 = default(Point3d[]);
		Point3d[] array6 = default(Point3d[]);
		double[] array7 = default(double[]);
		Point3d val3 = default(Point3d);
		Point3d val4 = default(Point3d);
		double num2 = default(double);
		foreach (Body val2 in array2)
		{
			Body[] array3 = (Body[])(object)new Body[1] { val2 };
			Measurement measurement = theSession.Measurement;
			NXObject[] array4 = (NXObject[])(object)array3;
			measurement.GetBoundingBoxProperties(array4, 0, new Point3d(0.0, 0.0, 0.0), false, out array5, out array6, out array7, out val3, out val4, out num2);
			if (num2 > num)
			{
				baseBody = val2;
				num = num2;
			}
		}
	}

	private static int CreateComponentsForAllDumbBodies(Component component)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Expected O, but got Unknown
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Expected O, but got Unknown
		Part val = (Part)((NXObject)component).Prototype;
		Body[] array = val.Bodies.ToArray();
		string text = ((object)((TaggedObject)component).Tag/*cast due to constrained. prefix*/).ToString();
		PartLoadStatus val2 = default(PartLoadStatus);
		theSession.Parts.SetWorkComponent(dumbBodyParentComponent, (RefsetOption)0, (WorkComponentOption)0, out val2);
		workPart = theSession.Parts.Work;
		dumBodyComponents[component] = new Dictionary<Body, Component>();
		int num = 1;
		Body[] array2 = array;
		foreach (Body val3 in array2)
		{
			if (val3.IsSolidBody || val3.IsSheetBody)
			{
				CoordinateSystem csys;
				Component val4 = (Component)CreateComponent(text + "_" + ((object)((TaggedObject)val3).Tag/*cast due to constrained. prefix*/).ToString(), out csys, isDumbBodyParent: false, atCustomCsys: true, component);
				dumBodyComponents[component][val3] = val4;
				csysMapping[val4] = csys;
				parentComponentMapping.Add(val4, component);
				dumbBodyComponentToNxBody.Add(val4, val3);
				dumbPartComponentNames.Add(val4.DisplayName, val4);
				Part val5 = (Part)((NXObject)val4).Prototype;
				PartSaveStatus val6 = ((BasePart)val5).Save((SaveComponents)1, (CloseAfterSave)0);
				((TransientObject)val6).Dispose();
				num++;
				if (val3 == baseBody)
				{
					baseDumbBodyComponent = val4;
				}
			}
		}
		return num;
	}

	private static void CreateDumbBodyRulesForComponent(Component component)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Expected O, but got Unknown
		Part val = (Part)((NXObject)component).Prototype;
		Body[] array = val.Bodies.ToArray();
		dumbBodyRules[component] = new Dictionary<Body, BodyDumbRule>();
		Dictionary<Body, Component> dictionary = dumBodyComponents[component];
		Body[] array2 = array;
		foreach (Body val2 in array2)
		{
			if (val2.IsSolidBody || val2.IsSheetBody)
			{
				Component val3 = dictionary[val2];
				Part val4 = (Part)((NXObject)val3).Prototype;
				SelectionIntentRuleOptions val5 = ((BasePart)val4).ScRuleFactory.CreateRuleOptions();
				val5.SetSelectedFromInactive(false);
				Body[] array3 = (Body[])(object)new Body[1] { val2 };
				BodyDumbRule value = ((BasePart)val4).ScRuleFactory.CreateRuleBodyDumb(array3, true, val5);
				dumbBodyRules[component][val2] = value;
				((TransientObject)val5).Dispose();
			}
		}
	}

	private static void CreateDumbBodiesWaveGeometryLinker()
	{
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected O, but got Unknown
		PartLoadStatus val = default(PartLoadStatus);
		foreach (KeyValuePair<Component, Dictionary<Body, BodyDumbRule>> dumbBodyRule in dumbBodyRules)
		{
			Component key = dumbBodyRule.Key;
			Dictionary<Body, BodyDumbRule> value = dumbBodyRule.Value;
			theSession.Parts.SetWorkComponent(key, (RefsetOption)0, (WorkComponentOption)0, out val);
			workPart = theSession.Parts.Work;
			foreach (KeyValuePair<Body, BodyDumbRule> item in value)
			{
				Body key2 = item.Key;
				BodyDumbRule value2 = item.Value;
				Component val2 = dumBodyComponents[key][key2];
				Part val3 = (Part)((NXObject)val2).Prototype;
				SelectionIntentRule[] array = (SelectionIntentRule[])(object)new SelectionIntentRule[1] { (SelectionIntentRule)value2 };
				WaveLinkBuilder val4 = ((BasePart)val3).BaseFeatures.CreateWaveLinkBuilder((Feature)null);
				val4.Type = (Types)6;
				ExtractFaceBuilder extractFaceBuilder = val4.ExtractFaceBuilder;
				extractFaceBuilder.Associative = true;
				extractFaceBuilder.InheritDisplayProperties = true;
				extractFaceBuilder.FeatureOption = (FeatureOptionType)1;
				ScCollector extractBodyCollector = extractFaceBuilder.ExtractBodyCollector;
				extractBodyCollector.ReplaceRules(array, false);
				NXObject val5 = ((Builder)val4).Commit();
				((Builder)val4).Destroy();
			}
		}
	}

	private static void CreateDumbBodyRulesForEntireAssembly()
	{
		workPart = theSession.Parts.Work;
		int count = selectedComponents.Count;
		PartLoadStatus val = default(PartLoadStatus);
		for (int i = 0; i < count; i++)
		{
			if (selectedComponents[i] != dumbBodyParentComponent)
			{
				int num = CreateComponentsForAllDumbBodies(selectedComponents[i]);
				theSession.Parts.SetWorkComponent(selectedComponents[i], (RefsetOption)0, (WorkComponentOption)0, out val);
				workPart = theSession.Parts.Work;
				CreateDumbBodyRulesForComponent(selectedComponents[i]);
			}
		}
	}

	public static void GetMappedComponentOrientationAndOrigin(TaggedObject[] taggedObjects, out Dictionary<Component, Point3d> componentOrigins, out Dictionary<Component, Matrix3x3> componentOrientations)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		componentOrigins = new Dictionary<Component, Point3d>();
		componentOrientations = new Dictionary<Component, Matrix3x3>();
		Point3d value = default(Point3d);
		Matrix3x3 value2 = default(Matrix3x3);
		foreach (TaggedObject val in taggedObjects)
		{
			Component val2 = (Component)(object)((val is Component) ? val : null);
			Component val3 = ((BasePart)displayPart).ComponentAssembly.MapComponentsFromSubassembly(val2)[0];
			if (val3 != null)
			{
				val3.GetPosition(out value, out value2);
				componentOrigins[val2] = value;
				componentOrientations[val2] = value2;
				componentsInSequence.Add(val2.DisplayName);
			}
		}
	}

	private static void MoveMappedComponentObject(Component component)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected O, but got Unknown
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		Component val = ((BasePart)displayPart).ComponentAssembly.MapComponentsFromSubassembly(component)[0];
		PartLoadStatus val2 = default(PartLoadStatus);
		theSession.Parts.SetWorkComponent(val, (RefsetOption)0, (WorkComponentOption)0, out val2);
		workPart = (Part)((NXObject)component).Prototype;
		MoveObjectBuilder val3 = ((BasePart)workPart).BaseFeatures.CreateMoveObjectBuilder((MoveObject)null);
		val3.MoveObjectResult = (MoveObjectResultOptions)1;
		val3.TransformMotion.Option = (Options)9;
		val3.MoveParents = false;
		Point3d val4 = new Point3d(0.0, 0.0, 0.0);
		Matrix3x3 val5 = new Matrix3x3
		{
			Xx = 1.0,
			Yy = 1.0,
			Zz = 1.0
		};
		CartesianCoordinateSystem fromCsys = ((BasePart)workPart).CoordinateSystems.CreateCoordinateSystem(val4, val5, false);
		val3.TransformMotion.FromCsys = (CoordinateSystem)(object)fromCsys;
		val.GetPosition(out val4, out val5);
		CartesianCoordinateSystem toCsys = ((BasePart)workPart).CoordinateSystems.CreateCoordinateSystem(val4, val5, false);
		val3.TransformMotion.ToCsys = (CoordinateSystem)(object)toCsys;
		Body val6 = workPart.Bodies.ToArray()[0];
		bool flag = val3.ObjectToMoveObject.Add((NXObject)(object)val6);
		NXObject val7 = ((Builder)val3).Commit();
		NXObject[] committedObjects = ((Builder)val3).GetCommittedObjects();
		((Builder)val3).Destroy();
		TaggedObject obj = NXObjectManager.Get(((TaggedObject)committedObjects[0]).Tag);
		Body val8 = (Body)(object)((obj is Body) ? obj : null);
		ExportDumbBodyToObj(val8, component.DisplayName);
		DeleteObject((NXObject)(object)val8);
	}

	private static void RepositionComponent()
	{
		foreach (KeyValuePair<string, Component> dumbPartComponentName in dumbPartComponentNames)
		{
			Component value = dumbPartComponentName.Value;
			if (!deletedComponents.Contains(value))
			{
				MoveMappedComponentObject(value);
			}
		}
	}

	private static void CalculateDimensionsOfAssembly(out double length, out double width, out double height)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		List<Body> list = new List<Body>();
		foreach (Component selectedComponent in selectedComponents)
		{
			Part val = (Part)((NXObject)selectedComponent).Prototype;
			Body[] collection = val.Bodies.ToArray();
			list.AddRange(collection);
		}
		Measurement measurement = theSession.Measurement;
		NXObject[] array = (NXObject[])(object)list.ToArray();
		Point3d[] array2 = default(Point3d[]);
		Point3d[] array3 = default(Point3d[]);
		double[] array4 = default(double[]);
		Point3d val2 = default(Point3d);
		Point3d val3 = default(Point3d);
		double num = default(double);
		measurement.GetBoundingBoxProperties(array, 0, new Point3d(0.0, 0.0, 0.0), false, out array2, out array3, out array4, out val2, out val3, out num);
		length = array4[0];
		width = array4[1];
		height = array4[2];
	}

	private static void CalculateScaleFactor(double length, double width, double height)
	{
		double num = Math.Max(length, Math.Max(width, height));
		scaleBodyFactor = 10.0 / num;
	}

	private static Body ScaleBody(Body body)
	{
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Expected O, but got Unknown
		SelectionIntentRuleOptions val = ((BasePart)workPart).ScRuleFactory.CreateRuleOptions();
		val.SetSelectedFromInactive(false);
		Body[] array = (Body[])(object)new Body[1] { body };
		BodyDumbRule val2 = ((BasePart)workPart).ScRuleFactory.CreateRuleBodyDumb(array, true, val);
		((TransientObject)val).Dispose();
		SelectionIntentRule[] array2 = (SelectionIntentRule[])(object)new SelectionIntentRule[1] { (SelectionIntentRule)val2 };
		ScCollector val3 = ((BasePart)workPart).ScCollectors.CreateCollector();
		val3.ReplaceRules(array2, false);
		ScaleBuilder val4 = ((BasePart)workPart).Features.CreateScaleBuilder((Feature)null);
		val4.UniformFactor.SetFormula($"{scaleBodyFactor}");
		val4.ScaleAlongAxis.SetFormula("1");
		val4.BodyCollector = val3;
		NXObject val5 = ((Builder)val4).Commit();
		((Builder)val4).Destroy();
		Feature val6 = (Feature)val5;
		Body[] bodies = val6.GetBodies();
		if (bodies.Length != 0)
		{
			return bodies[0];
		}
		return null;
	}

	private static void ScaleDumbBody()
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected O, but got Unknown
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected O, but got Unknown
		PartLoadStatus val3 = default(PartLoadStatus);
		foreach (KeyValuePair<Component, Dictionary<Body, Component>> dumBodyComponent in dumBodyComponents)
		{
			foreach (KeyValuePair<Body, Component> item in dumBodyComponent.Value)
			{
				Component value = item.Value;
				Part val = (Part)((NXObject)value).Prototype;
				Part display = Session.GetSession().Parts.Display;
				Component val2 = ((BasePart)display).ComponentAssembly.MapComponentsFromSubassembly(value)[0];
				theSession.Parts.SetWorkComponent(val2, (RefsetOption)0, (WorkComponentOption)0, out val3);
				workPart = (Part)((NXObject)value).Prototype;
				Body body = workPart.Bodies.ToArray()[0];
				Body val4 = ScaleBody(body);
				numBodies++;
			}
		}
	}

	public static void DeleteEmptyComponents()
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		Dictionary<Component, Dictionary<Body, Component>> dictionary = new Dictionary<Component, Dictionary<Body, Component>>();
		foreach (KeyValuePair<Component, Dictionary<Body, Component>> dumBodyComponent in dumBodyComponents)
		{
			dictionary[dumBodyComponent.Key] = new Dictionary<Body, Component>();
			foreach (KeyValuePair<Body, Component> item in dumBodyComponent.Value)
			{
				Component value = item.Value;
				Part val = (Part)((NXObject)value).Prototype;
				if (val.Bodies.ToArray().Length == 0)
				{
					deletedComponents.Add(value);
					dictionary[dumBodyComponent.Key][item.Key] = value;
				}
			}
		}
		foreach (KeyValuePair<Component, Dictionary<Body, Component>> item2 in dictionary)
		{
			foreach (KeyValuePair<Body, Component> item3 in item2.Value)
			{
				dumBodyComponents[item2.Key].Remove(item3.Key);
			}
		}
	}

	public static Body GetParentBodyOfLinkedBody(Body linkedBody)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Invalid comparison between Unknown and I4
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		UFSession uFSession = UFSession.GetUFSession();
		Feature[] features = linkedBody.GetFeatures();
		if (features.Length == 0)
		{
			return null;
		}
		Feature[] array = features;
		Tag val2 = default(Tag);
		foreach (Feature val in array)
		{
			if (!(val.FeatureType == "LINKED_BODY"))
			{
				continue;
			}
			uFSession.Wave.AskLinkSource(((TaggedObject)val).Tag, true, out val2);
			if ((int)val2 == 0)
			{
				return null;
			}
			TaggedObject val3 = NXObjectManager.Get(val2);
			Body val4 = (Body)(object)((val3 is Body) ? val3 : null);
			if (val4 != null)
			{
				return val4;
			}
			if (!(val3 is DatumAxis) && !(val3 is DatumPlane))
			{
				CartesianCoordinateSystem val5 = (CartesianCoordinateSystem)(object)((val3 is CartesianCoordinateSystem) ? val3 : null);
				if (val5 == null)
				{
					continue;
				}
			}
			return null;
		}
		return null;
	}

	private static string GetObjFileName(Body body)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected O, but got Unknown
		Body parentBodyOfLinkedBody = GetParentBodyOfLinkedBody(body);
		string empty = string.Empty;
		if (parentBodyOfLinkedBody == null)
		{
			empty = $"{unLinkedBodyCounter}";
			unLinkedBodyCounter++;
		}
		else
		{
			empty = $"{((TaggedObject)parentBodyOfLinkedBody).Tag}";
			Part val = (Part)((NXObject)parentBodyOfLinkedBody).OwningPart;
		}
		return empty;
	}

	private static void RemoveAllFilesInDirectory(string dirPath)
	{
		if (!Directory.Exists(dirPath))
		{
			return;
		}
		string[] files = Directory.GetFiles(dirPath);
		foreach (string text in files)
		{
			if (!text.Contains("sequence.txt"))
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private static void ExportDumbBodyToObj(Body body, string dumbBodyObjFileName)
	{
		string objFileName = GetObjFileName(body);
		WavefrontObjCreator val = theSession.DexManager.CreateWavefrontObjCreator();
		((BaseCreator)val).OutputFile = objOutputPath + "/" + dumbBodyObjFileName + ".obj";
		val.ExportPositionReference = (ExportPositionReferenceOption)0;
		bool flag = val.ExportSelectionBlock.SelectionComp.Add((NXObject)(object)body);
		NXObject val2 = ((Builder)val).Commit();
		((Builder)val).Destroy();
	}

	private static void AddComponentAndBodyToSequence(Component parentComponent, ref Dictionary<Component, bool> componentParsed)
	{
		componentAncestors.TryGetValue(parentComponent, out var value);
		if (value != null && !componentParsed.ContainsKey(value))
		{
			CopyParts.originalComponentNames.TryGetValue(value, out var value2);
			bodiesInSequence.Add("Component: " + value2);
			componentParsed[value] = true;
		}
	}

	private static void FetchComponentNamesAndBodiesInSequence(List<string> sequence)
	{
		bodiesInSequence.Clear();
		Dictionary<Component, bool> componentParsed = new Dictionary<Component, bool>();
		foreach (string item in sequence)
		{
			dumbPartComponentNames.TryGetValue(item, out var value);
			if (value != null)
			{
				Body val = dumbBodyComponentToNxBody[value];
				Component parentComponent = parentComponentMapping[value];
				AddComponentAndBodyToSequence(parentComponent, ref componentParsed);
			}
		}
		AddComponentAndBodyToSequence(baseComponent, ref componentParsed);
	}

	private static void ReadGenSeqAIGeneratedSequence()
	{
		string path = Path.Combine(objOutputPath, "sequence.json");
		try
		{
			string text = File.ReadAllText(path);
			sequence = JsonSerializer.Deserialize<List<string>>(text, (JsonSerializerOptions)null);
		}
		catch (FileNotFoundException)
		{
		}
		catch (Exception)
		{
		}
	}

	public static void SaveDisassemblySequenceToTxt()
	{
		FetchComponentNamesAndBodiesInSequence(sequence);
		File.WriteAllLines(Path.Combine(seqOutputPath, "sequence.txt"), bodiesInSequence);
	}

	private static void GenerateDisassemblySequence()
	{
		try
		{
			string fileName = Path.Combine(AppContext.BaseDirectory, "genseq.exe");
			string arguments = ((baseDumbBodyComponent == null) ? ("--input_folder " + objOutputPath + " --base_part " + baseComponent.DisplayName) : ("--input_folder " + objOutputPath + " --base_part " + baseDumbBodyComponent.DisplayName));
			ProcessStartInfo startInfo = new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = arguments,
				UseShellExecute = false,
				CreateNoWindow = false,
				WindowStyle = ProcessWindowStyle.Minimized
			};
			Process process = new Process();
			process.StartInfo = startInfo;
			process.EnableRaisingEvents = true;
			process.Exited += delegate
			{
				try
				{
					int exitCode = process.ExitCode;
					processCompleted(exitCode);
				}
				catch (Exception)
				{
				}
				finally
				{
					process.Dispose();
				}
			};
			process.Start();
			process.WaitForExit();
			ReadGenSeqAIGeneratedSequence();
			SaveDisassemblySequenceToTxt();
			UI.GetUI().NXMessageBox.Show("Info", (DialogType)2, "Disassembly sequence generation completed.");
			GenSeqBlockStyler.stopProgressBar();
		}
		catch (Exception)
		{
		}
		finally
		{
			SaveSequenceOnExit();
		}
	}

	private static void processCompleted(int exitCode)
	{
		if (exitCode != 0)
		{
			listingWindow.WriteLine($"Process exited with code {exitCode}");
		}
	}

	public static void SaveSequenceOnExit()
	{
		string path = Path.Combine(seqOutputPath, "sequence.txt");
		if (File.Exists(path))
		{
			string[] array = File.ReadAllLines(path);
			if (array.Length == 0)
			{
				File.WriteAllLines(Path.Combine(seqOutputPath, "sequence.txt"), componentsInSequence);
			}
		}
		else
		{
			File.WriteAllLines(Path.Combine(seqOutputPath, "sequence.txt"), componentsInSequence);
		}
	}

	private static void CreateExplosion(int explosionId)
	{
		explosion = ((BasePart)workPart).ComponentAssembly.Explosions.Create($"Explosion {explosionId}");
		explosion.Show((View)(object)((BasePart)workPart).ModelingViews.WorkView);
		explodedComponents = ((Component)explosion.RootComponent).GetChildren();
	}

	private static void CreateAndSolveAssemblyExplosion(int componentIndex, Component componentToAssemble)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Expected O, but got Unknown
		//IL_00bf: Expected O, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
        componentToAssemble.Unsuppress();
		CreateExplosion(componentIndex);
		ComponentPositioner positioner = explosion.GetPositioner();
		((Positioner)positioner).ClearNetwork();
		positioner.BeginAssemblyConstraints();
		Network val = ((Positioner)positioner).EstablishNetwork();
		ComponentNetwork val2 = (ComponentNetwork)val;
		((Network)val2).MoveObjectsState = true;
		((Network)val2).DisplayComponent = ((BasePart)workPart).ComponentAssembly.RootComponent;
		List<ExplodedComponent> list = new List<ExplodedComponent>();
		Component[] array = explodedComponents;
		foreach (Component val3 in array)
		{
			if (componentToAssemble.DisplayName.Equals(val3.DisplayName))
			{
				list.Add((ExplodedComponent)val3);
			}
		}
		ExplodedComponent[] array2 = list.ToArray();
		try
		{
			int num = explosion.AutoExplodeSelectedComponents(false, array2);
			((Network)val2).Solve();
		}
		catch (NXException ex)
		{
			NXException ex2 = ex;
		}
		((Positioner)positioner).ClearNetwork();
		positioner.EndAssemblyConstraints();
		theSession.CleanUpFacetedFacesAndEdges();
		System.Threading.Thread.Sleep(1000);
		explosion.UnexplodeAllComponents();
        System.Threading.Thread.Sleep(1000);
		explosion.Hide((View)(object)((BasePart)workPart).ModelingViews.WorkView);
		explosion.Delete();
	}

	private void DeleteAllExplosions()
	{
		Explosion[] array = ((BasePart)workPart).ComponentAssembly.Explosions.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Delete();
		}
	}

	private static void VisualizeAssemblySequence()
	{
		List<Component> list = new List<Component>();
        
        foreach (string item in sequence)
		{
			dumbPartComponentNames.TryGetValue(item, out var value);
			if (value != null)
			{
                value.Suppress();
			}
		}

		int num = 1;
        List<string> reversedSequence = new List<string>(sequence);
        reversedSequence.Reverse();

		foreach (string item in reversedSequence)
		{
			dumbPartComponentNames.TryGetValue(item, out var value);
			if (value != null)
			{
				list.Add(value);
				CreateAndSolveAssemblyExplosion(num, value);
				num++;
				Body val = dumbBodyComponentToNxBody[value];
			}
		}
	}

	private static void RemoveParametersForAllComponents()
	{
		PartLoadStatus val = default(PartLoadStatus);
		foreach (Component selectedComponent in selectedComponents)
		{
			theSession.Parts.SetWorkComponent(selectedComponent, (RefsetOption)0, (WorkComponentOption)0, out val);
			RemoveParameters.GenerateDumbBodiesForCurrentWorkPart();
		}
	}

	public static void WaveGeometryLinker()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		UndoMarkId val = theSession.SetUndoMark((MarkVisibility)0, "Extract Feature");
		List<Component> list = new List<Component>();
		Component val2 = ((BasePart)displayPart).ComponentAssembly.RootComponent;
		GenSeqBlockStyler.setProgressBarLabel("Loading parts fully");
		LoadPartsFully();
		GenSeqBlockStyler.incrementProgressBar();
		GenSeqBlockStyler.setProgressBarLabel("Extracting features");
		RemoveParameters.Init();
		RemoveParametersForAllComponents();
		GenSeqBlockStyler.incrementProgressBar();
		CreateDumbBodyRulesForEntireAssembly();
		GenSeqBlockStyler.incrementProgressBar();
		CreateDumbBodiesWaveGeometryLinker();
		GenSeqBlockStyler.incrementProgressBar();
		DeleteEmptyComponents();
		GenSeqBlockStyler.incrementProgressBar();
		ScaleDumbBody();
		GenSeqBlockStyler.incrementProgressBar();
		RepositionComponent();
		GenSeqBlockStyler.incrementProgressBar();
		DeleteCSYSForDumbBodyParentComponent();
		HideParentUnhideDumbBodyComponent();
		GenSeqBlockStyler.incrementProgressBar();
		GenSeqBlockStyler.setProgressBarLabel("Generating sequence");
		theSession.DeleteUndoMark(val, "Extracted Features");
	}

	public static void GenerateSequence()
	{
		GenerateDisassemblySequence();
		GenSeqBlockStyler.incrementProgressBar();
		GenSeqBlockStyler.setProgressBarLabel("Saving and visualizing sequence");
	}

	public static void VisualizeSequence()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		Matrix3x3 matrix = ((View)((BasePart)displayPart).ModelingViews.WorkView).Matrix;
		SetDumbBodyComponentAsDisplayPart();
		ReOrientView(matrix);
		VisualizeAssemblySequence();
	}

	private static void DeleteObject(NXObject nXObject)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		TaggedObject[] array = (TaggedObject[])(object)new TaggedObject[1] { (TaggedObject)nXObject };
		int num = theSession.UpdateManager.AddObjectsToDeleteList(array);
		UndoMarkId newestVisibleUndoMark = theSession.NewestVisibleUndoMark;
		num = theSession.UpdateManager.DoUpdate(newestVisibleUndoMark);
	}

	private static void DeleteComponent(Component componentToDelete)
	{
		if (componentToDelete != null)
		{
			string displayName = componentToDelete.DisplayName;
			DeleteObject((NXObject)(object)componentToDelete);
		}
	}

	private static void DeleteComponentPartFile(Component parentComponent)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		INXObject prototype = ((NXObject)parentComponent).Prototype;
		Part val = (Part)(object)((prototype is Part) ? prototype : null);
		List<string> list = new List<string>();
		list.Add(((BasePart)val).FullPath);
		Component[] children = parentComponent.GetChildren();
		Component[] array = children;
		foreach (Component val2 in array)
		{
			list.Add(((BasePart)(Part)((NXObject)val2).Prototype).FullPath);
		}
		((BasePart)val).Save((SaveComponents)1, (CloseAfterSave)0);
		((BasePart)val).Close((CloseWholeTree)1, (CloseModified)1, (PartCloseResponses)null);
		foreach (string item in list)
		{
			if (File.Exists(item))
			{
				try
				{
					File.Delete(item);
				}
				catch (Exception)
				{
				}
			}
		}
	}

	public static void RemoveComponent()
	{
		PartSaveStatus val = ((BasePart)workPart).Save((SaveComponents)1, (CloseAfterSave)0);
		UnHideParentComponent();
		if (dumbBodyParentComponent != null)
		{
			INXObject prototype = ((NXObject)dumbBodyParentComponent).Prototype;
			Part val2 = (Part)(object)((prototype is Part) ? prototype : null);
			if (val2 != null)
			{
				DeleteComponentPartFile(dumbBodyParentComponent);
				DeleteComponent(dumbBodyParentComponent);
				RemoveAllFilesInDirectory(objOutputPath);
				((BasePart)workPart).Save((SaveComponents)1, (CloseAfterSave)0);
			}
		}
		displayPart = theSession.Parts.Display;
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	private static void RemoveCloneComponent()
	{
		DeleteComponentPartFile(clonedRootComponent);
	}

	private static void SwitchDisplayPartToOriginalPart()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		PartLoadStatus val = default(PartLoadStatus);
		theSession.Parts.SetActiveDisplay((BasePart)(object)originalDisplayPart, (DisplayPartOption)1, (PartDisplayPartWorkPartOption)0, out val);
		displayPart = theSession.Parts.Display;
		((View)((BasePart)displayPart).ModelingViews.WorkView).Fit();
	}

	public static void ResetAssembly()
	{
		SwitchDisplayPartToOriginalPart();
		RemoveCloneComponent();
	}
}

