// NX 2306
// Journal created by HP on Sat Sep 20 17:21:42 2025 India Standard Time
//
using System;
using NXOpen;

public class NXJournal
{
  public static void Main(string[] args)
  {
    NXOpen.Session theSession = NXOpen.Session.GetSession();
    NXOpen.Part workPart = theSession.Parts.Work;
    NXOpen.Part displayPart = theSession.Parts.Display;
    // ----------------------------------------------
    //   Menu: Assemblies->Components->New Component...
    // ----------------------------------------------
    NXOpen.Session.UndoMarkId markId1;
    markId1 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Create New Component");
    
    NXOpen.Session.UndoMarkId markId2;
    markId2 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, null);
    
    NXOpen.FileNew fileNew1;
    fileNew1 = theSession.Parts.FileNew();
    
    fileNew1.UseBlankTemplate = false;
    
    fileNew1.ApplicationName = "ModelTemplate";
    
    fileNew1.Units = NXOpen.Part.Units.Millimeters;
    
    fileNew1.TemplateType = NXOpen.FileNewTemplateType.Item;
    
    fileNew1.TemplatePresentationName = "Model";
    
    fileNew1.AllowTemplatePostPartCreationAction(false);
    
    fileNew1.TemplateFileName = "model-plain-1-mm-template.prt";
    
    fileNew1.NewFileName = "C:\\Users\\HP\\Downloads\\AnimationDesigner\\model5.prt";
    
    theSession.DeleteUndoMark(markId2, null);
    
    fileNew1.MakeDisplayedPart = false;
    
    NXOpen.Session.UndoMarkId markId3;
    markId3 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Start");
    
    NXOpen.Assemblies.CreateNewComponentBuilder createNewComponentBuilder1;
    createNewComponentBuilder1 = workPart.AssemblyManager.CreateNewComponentBuilder();
    
    createNewComponentBuilder1.NewComponentName = "MODEL4";
    
    createNewComponentBuilder1.ReferenceSet = NXOpen.Assemblies.CreateNewComponentBuilder.ComponentReferenceSetType.EntirePartOnly;
    
    createNewComponentBuilder1.ReferenceSetName = "MODEL";
    
    createNewComponentBuilder1.OriginalObjectsDeleted = false;
    
    theSession.SetUndoMarkName(markId3, "New Component Dialog");
    
    createNewComponentBuilder1.NewComponentName = "MODEL5";
    
    NXOpen.Session.UndoMarkId markId4;
    markId4 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "New Component");
    
    theSession.DeleteUndoMark(markId4, null);
    
    NXOpen.Session.UndoMarkId markId5;
    markId5 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "New Component");
    
    createNewComponentBuilder1.NewFile = fileNew1;
    
    NXOpen.NXObject nXObject1;
    nXObject1 = createNewComponentBuilder1.Commit();
    
    theSession.DeleteUndoMark(markId5, null);
    
    theSession.SetUndoMarkName(markId3, "New Component");
    
    createNewComponentBuilder1.Destroy();
    
    theSession.DeleteUndoMarksUpToMark(markId3, null, false);
    
    theSession.CleanUpFacetedFacesAndEdges();
    
    NXOpen.Session.UndoMarkId markId6;
    markId6 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Make Work Part");
    
    NXOpen.Assemblies.Component component1 = ((NXOpen.Assemblies.Component)nXObject1);
    NXOpen.PartLoadStatus partLoadStatus1;
    theSession.Parts.SetWorkComponent(component1, NXOpen.PartCollection.RefsetOption.Entire, NXOpen.PartCollection.WorkComponentOption.Visible, out partLoadStatus1);
    
    workPart = theSession.Parts.Work; // model5
    partLoadStatus1.Dispose();
    theSession.SetUndoMarkName(markId6, "Make Work Part");
    
    // ----------------------------------------------
    //   Menu: Insert->Associative Copy->WAVE Geometry Linker...
    // ----------------------------------------------
    NXOpen.Session.UndoMarkId markId7;
    markId7 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Start");
    
    NXOpen.Features.Feature nullNXOpen_Features_Feature = null;
    NXOpen.Features.WaveLinkBuilder waveLinkBuilder1;
    waveLinkBuilder1 = workPart.BaseFeatures.CreateWaveLinkBuilder(nullNXOpen_Features_Feature);
    
    NXOpen.Features.WaveDatumBuilder waveDatumBuilder1;
    waveDatumBuilder1 = waveLinkBuilder1.WaveDatumBuilder;
    
    NXOpen.Features.CompositeCurveBuilder compositeCurveBuilder1;
    compositeCurveBuilder1 = waveLinkBuilder1.CompositeCurveBuilder;
    
    NXOpen.Features.WaveSketchBuilder waveSketchBuilder1;
    waveSketchBuilder1 = waveLinkBuilder1.WaveSketchBuilder;
    
    NXOpen.Features.WaveRoutingBuilder waveRoutingBuilder1;
    waveRoutingBuilder1 = waveLinkBuilder1.WaveRoutingBuilder;
    
    NXOpen.Features.WavePointBuilder wavePointBuilder1;
    wavePointBuilder1 = waveLinkBuilder1.WavePointBuilder;
    
    NXOpen.Features.ExtractFaceBuilder extractFaceBuilder1;
    extractFaceBuilder1 = waveLinkBuilder1.ExtractFaceBuilder;
    
    NXOpen.Features.MirrorBodyBuilder mirrorBodyBuilder1;
    mirrorBodyBuilder1 = waveLinkBuilder1.MirrorBodyBuilder;
    
    NXOpen.GeometricUtilities.CurveFitData curveFitData1;
    curveFitData1 = compositeCurveBuilder1.CurveFitData;
    
    curveFitData1.Tolerance = 0.01;
    
    curveFitData1.AngleTolerance = 0.5;
    
    NXOpen.Section section1;
    section1 = compositeCurveBuilder1.Section;
    
    section1.SetAllowRefCrvs(false);
    
    extractFaceBuilder1.FaceOption = NXOpen.Features.ExtractFaceBuilder.FaceOptionType.FaceChain;
    
    waveLinkBuilder1.Type = NXOpen.Features.WaveLinkBuilder.Types.BodyLink;
    
    extractFaceBuilder1.FaceOption = NXOpen.Features.ExtractFaceBuilder.FaceOptionType.FaceChain;
    
    extractFaceBuilder1.AngleTolerance = 45.0;
    
    waveDatumBuilder1.DisplayScale = 2.0;
    
    extractFaceBuilder1.ParentPart = NXOpen.Features.ExtractFaceBuilder.ParentPartType.OtherPart;
    
    mirrorBodyBuilder1.ParentPartType = NXOpen.Features.MirrorBodyBuilder.ParentPart.OtherPart;
    
    theSession.SetUndoMarkName(markId7, "WAVE Geometry Linker Dialog");
    
    compositeCurveBuilder1.Section.DistanceTolerance = 0.01;
    
    compositeCurveBuilder1.Section.ChainingTolerance = 0.0094999999999999998;
    
    compositeCurveBuilder1.Section.AngleTolerance = 0.5;
    
    compositeCurveBuilder1.Section.DistanceTolerance = 0.01;
    
    compositeCurveBuilder1.Section.ChainingTolerance = 0.0094999999999999998;
    
    extractFaceBuilder1.Associative = true;
    
    extractFaceBuilder1.MakePositionIndependent = false;
    
    extractFaceBuilder1.FixAtCurrentTimestamp = false;
    
    extractFaceBuilder1.HideOriginal = false;
    
    extractFaceBuilder1.InheritDisplayProperties = true;
    
    NXOpen.ScCollector scCollector1;
    scCollector1 = extractFaceBuilder1.ExtractBodyCollector;
    
    extractFaceBuilder1.CopyThreads = true;
    
    extractFaceBuilder1.FeatureOption = NXOpen.Features.ExtractFaceBuilder.FeatureOptionType.SeparateFeatureForEachBody;
    
    extractFaceBuilder1.CopyGroups = false;
    
    extractFaceBuilder1.InheritMaterial = true;
    
    waveLinkBuilder1.InheritMaterial = true;
    
    mirrorBodyBuilder1.InheritMaterial = true;
    
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions1;
    selectionIntentRuleOptions1 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions1.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies1 = new NXOpen.Body[1];
    NXOpen.Assemblies.Explosion explosion1 = ((NXOpen.Assemblies.Explosion)displayPart.ComponentAssembly.Explosions.FindObject("sequence explosion"));
    NXOpen.Assemblies.ExplodedComponent explodedComponent1 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10414261 1"));
    NXOpen.Body body1 = ((NXOpen.Body)explodedComponent1.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(5)"));
    bodies1[0] = body1;
    NXOpen.BodyDumbRule bodyDumbRule1;
    bodyDumbRule1 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies1, true, selectionIntentRuleOptions1);
    
    selectionIntentRuleOptions1.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions2;
    selectionIntentRuleOptions2 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions2.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies2 = new NXOpen.Body[6];
    NXOpen.Assemblies.ExplodedComponent explodedComponent2 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 7467106 1"));
    NXOpen.Body body2 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(16)"));
    bodies2[0] = body2;
    NXOpen.Body body3 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(18)"));
    bodies2[1] = body3;
    NXOpen.Body body4 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(19)"));
    bodies2[2] = body4;
    NXOpen.Body body5 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(17)"));
    bodies2[3] = body5;
    NXOpen.Body body6 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(15)"));
    bodies2[4] = body6;
    NXOpen.Body body7 = ((NXOpen.Body)explodedComponent2.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(20)"));
    bodies2[5] = body7;
    NXOpen.BodyDumbRule bodyDumbRule2;
    bodyDumbRule2 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies2, true, selectionIntentRuleOptions2);
    
    selectionIntentRuleOptions2.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions3;
    selectionIntentRuleOptions3 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions3.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies3 = new NXOpen.Body[3];
    NXOpen.Assemblies.ExplodedComponent explodedComponent3 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10237239 1"));
    NXOpen.Assemblies.ExplodedComponent explodedComponent4 = ((NXOpen.Assemblies.ExplodedComponent)explodedComponent3.FindObject("COMPONENT aaa00754 1"));
    NXOpen.Body body8 = ((NXOpen.Body)explodedComponent4.FindObject("PROTO#.Bodies|REVOLVED(20088)"));
    bodies3[0] = body8;
    NXOpen.Body body9 = ((NXOpen.Body)explodedComponent4.FindObject("PROTO#.Bodies|REVOLVED(19397)"));
    bodies3[1] = body9;
    NXOpen.Body body10 = ((NXOpen.Body)explodedComponent4.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(19398)"));
    bodies3[2] = body10;
    NXOpen.BodyDumbRule bodyDumbRule3;
    bodyDumbRule3 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies3, true, selectionIntentRuleOptions3);
    
    selectionIntentRuleOptions3.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions4;
    selectionIntentRuleOptions4 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions4.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies4 = new NXOpen.Body[1];
    NXOpen.Assemblies.ExplodedComponent explodedComponent5 = ((NXOpen.Assemblies.ExplodedComponent)explodedComponent3.FindObject("COMPONENT abn00753 1"));
    NXOpen.Body body11 = ((NXOpen.Body)explodedComponent5.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(10985)"));
    bodies4[0] = body11;
    NXOpen.BodyDumbRule bodyDumbRule4;
    bodyDumbRule4 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies4, true, selectionIntentRuleOptions4);
    
    selectionIntentRuleOptions4.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions5;
    selectionIntentRuleOptions5 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions5.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies5 = new NXOpen.Body[1];
    NXOpen.Assemblies.ExplodedComponent explodedComponent6 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10263081 1"));
    NXOpen.Body body12 = ((NXOpen.Body)explodedComponent6.FindObject("PROTO#.Bodies|EXTRUDED(1)"));
    bodies5[0] = body12;
    NXOpen.BodyDumbRule bodyDumbRule5;
    bodyDumbRule5 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies5, true, selectionIntentRuleOptions5);
    
    selectionIntentRuleOptions5.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions6;
    selectionIntentRuleOptions6 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions6.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies6 = new NXOpen.Body[1];
    NXOpen.Assemblies.ExplodedComponent explodedComponent7 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10414261 2"));
    NXOpen.Body body13 = ((NXOpen.Body)explodedComponent7.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(5)"));
    bodies6[0] = body13;
    NXOpen.BodyDumbRule bodyDumbRule6;
    bodyDumbRule6 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies6, true, selectionIntentRuleOptions6);
    
    selectionIntentRuleOptions6.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions7;
    selectionIntentRuleOptions7 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions7.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies7 = new NXOpen.Body[1];
    NXOpen.Assemblies.ExplodedComponent explodedComponent8 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10414261 3"));
    NXOpen.Body body14 = ((NXOpen.Body)explodedComponent8.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(5)"));
    bodies7[0] = body14;
    NXOpen.BodyDumbRule bodyDumbRule7;
    bodyDumbRule7 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies7, true, selectionIntentRuleOptions7);
    
    selectionIntentRuleOptions7.Dispose();
    NXOpen.SelectionIntentRuleOptions selectionIntentRuleOptions8;
    selectionIntentRuleOptions8 = workPart.ScRuleFactory.CreateRuleOptions();
    
    selectionIntentRuleOptions8.SetSelectedFromInactive(false);
    
    NXOpen.Body[] bodies8 = new NXOpen.Body[1];
    NXOpen.Assemblies.ExplodedComponent explodedComponent9 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT 10258267 1"));
    NXOpen.Body body15 = ((NXOpen.Body)explodedComponent9.FindObject("PROTO#.Bodies|UNPARAMETERIZED_FEATURE(0)"));
    bodies8[0] = body15;
    NXOpen.BodyDumbRule bodyDumbRule8;
    bodyDumbRule8 = workPart.ScRuleFactory.CreateRuleBodyDumb(bodies8, true, selectionIntentRuleOptions8);
    
    selectionIntentRuleOptions8.Dispose();
    NXOpen.SelectionIntentRule[] rules1 = new NXOpen.SelectionIntentRule[8];
    rules1[0] = bodyDumbRule1;
    rules1[1] = bodyDumbRule2;
    rules1[2] = bodyDumbRule3;
    rules1[3] = bodyDumbRule4;
    rules1[4] = bodyDumbRule5;
    rules1[5] = bodyDumbRule6;
    rules1[6] = bodyDumbRule7;
    rules1[7] = bodyDumbRule8;
    scCollector1.ReplaceRules(rules1, false);
    
    NXOpen.Session.UndoMarkId markId8;
    markId8 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "WAVE Geometry Linker");
    
    NXOpen.NXObject nXObject2;
    nXObject2 = waveLinkBuilder1.Commit();
    
    theSession.DeleteUndoMark(markId8, null);
    
    theSession.SetUndoMarkName(markId7, "WAVE Geometry Linker");
    
    waveLinkBuilder1.Destroy();
    
    NXOpen.Session.UndoMarkId markId9;
    markId9 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Start");
    
    NXOpen.Features.WaveLinkBuilder waveLinkBuilder2;
    waveLinkBuilder2 = workPart.BaseFeatures.CreateWaveLinkBuilder(nullNXOpen_Features_Feature);
    
    NXOpen.Features.WaveDatumBuilder waveDatumBuilder2;
    waveDatumBuilder2 = waveLinkBuilder2.WaveDatumBuilder;
    
    NXOpen.Features.CompositeCurveBuilder compositeCurveBuilder2;
    compositeCurveBuilder2 = waveLinkBuilder2.CompositeCurveBuilder;
    
    NXOpen.Features.WaveSketchBuilder waveSketchBuilder2;
    waveSketchBuilder2 = waveLinkBuilder2.WaveSketchBuilder;
    
    NXOpen.Features.WaveRoutingBuilder waveRoutingBuilder2;
    waveRoutingBuilder2 = waveLinkBuilder2.WaveRoutingBuilder;
    
    NXOpen.Features.WavePointBuilder wavePointBuilder2;
    wavePointBuilder2 = waveLinkBuilder2.WavePointBuilder;
    
    NXOpen.Features.ExtractFaceBuilder extractFaceBuilder2;
    extractFaceBuilder2 = waveLinkBuilder2.ExtractFaceBuilder;
    
    NXOpen.Features.MirrorBodyBuilder mirrorBodyBuilder2;
    mirrorBodyBuilder2 = waveLinkBuilder2.MirrorBodyBuilder;
    
    NXOpen.GeometricUtilities.CurveFitData curveFitData2;
    curveFitData2 = compositeCurveBuilder2.CurveFitData;
    
    curveFitData2.Tolerance = 0.01;
    
    curveFitData2.AngleTolerance = 0.5;
    
    NXOpen.Section section2;
    section2 = compositeCurveBuilder2.Section;
    
    section2.SetAllowRefCrvs(false);
    
    extractFaceBuilder2.FaceOption = NXOpen.Features.ExtractFaceBuilder.FaceOptionType.FaceChain;
    
    waveLinkBuilder2.Type = NXOpen.Features.WaveLinkBuilder.Types.BodyLink;
    
    extractFaceBuilder2.FaceOption = NXOpen.Features.ExtractFaceBuilder.FaceOptionType.FaceChain;
    
    extractFaceBuilder2.AngleTolerance = 45.0;
    
    waveDatumBuilder2.DisplayScale = 2.0;
    
    extractFaceBuilder2.ParentPart = NXOpen.Features.ExtractFaceBuilder.ParentPartType.OtherPart;
    
    mirrorBodyBuilder2.ParentPartType = NXOpen.Features.MirrorBodyBuilder.ParentPart.OtherPart;
    
    theSession.SetUndoMarkName(markId9, "WAVE Geometry Linker Dialog");
    
    compositeCurveBuilder2.Section.DistanceTolerance = 0.01;
    
    compositeCurveBuilder2.Section.ChainingTolerance = 0.0094999999999999998;
    
    compositeCurveBuilder2.Section.AngleTolerance = 0.5;
    
    compositeCurveBuilder2.Section.DistanceTolerance = 0.01;
    
    compositeCurveBuilder2.Section.ChainingTolerance = 0.0094999999999999998;
    
    extractFaceBuilder2.Associative = true;
    
    extractFaceBuilder2.MakePositionIndependent = false;
    
    extractFaceBuilder2.FixAtCurrentTimestamp = false;
    
    extractFaceBuilder2.HideOriginal = false;
    
    extractFaceBuilder2.InheritDisplayProperties = true;
    
    NXOpen.ScCollector scCollector2;
    scCollector2 = extractFaceBuilder2.ExtractBodyCollector;
    
    extractFaceBuilder2.CopyThreads = true;
    
    extractFaceBuilder2.FeatureOption = NXOpen.Features.ExtractFaceBuilder.FeatureOptionType.SeparateFeatureForEachBody;
    
    extractFaceBuilder2.CopyGroups = false;
    
    extractFaceBuilder2.InheritMaterial = true;
    
    waveLinkBuilder2.InheritMaterial = true;
    
    mirrorBodyBuilder2.InheritMaterial = true;
    
    // ----------------------------------------------
    //   Dialog Begin WAVE Geometry Linker
    // ----------------------------------------------
    waveLinkBuilder2.Destroy();
    
    theSession.UndoToMark(markId9, null);
    
    theSession.DeleteUndoMark(markId9, null);
    
    theSession.CleanUpFacetedFacesAndEdges();
    
    NXOpen.NXObject[] selectedObjects1 = new NXOpen.NXObject[1];
    NXOpen.Features.ExtractFace extractFace1 = ((NXOpen.Features.ExtractFace)nXObject2);
    selectedObjects1[0] = extractFace1;
    theSession.Information.DisplayObjectsDetails(selectedObjects1);
    
    NXOpen.Session.UndoMarkId markId10;
    markId10 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Hide");
    
    NXOpen.DisplayableObject[] objects1 = new NXOpen.DisplayableObject[31];
    NXOpen.Body body16 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(1)"));
    objects1[0] = body16;
    NXOpen.Body body17 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(10)"));
    objects1[1] = body17;
    NXOpen.Body body18 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(8)"));
    objects1[2] = body18;
    NXOpen.Body body19 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(11)"));
    objects1[3] = body19;
    NXOpen.Body body20 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(12)"));
    objects1[4] = body20;
    NXOpen.Body body21 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(3)"));
    objects1[5] = body21;
    NXOpen.Body body22 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(4)"));
    objects1[6] = body22;
    NXOpen.Body body23 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(15)"));
    objects1[7] = body23;
    NXOpen.Body body24 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(2)"));
    objects1[8] = body24;
    NXOpen.Body body25 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(13)"));
    objects1[9] = body25;
    NXOpen.Body body26 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(14)"));
    objects1[10] = body26;
    NXOpen.Body body27 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(5)"));
    objects1[11] = body27;
    NXOpen.Body body28 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(9)"));
    objects1[12] = body28;
    NXOpen.Body body29 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(6)"));
    objects1[13] = body29;
    NXOpen.Body body30 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(7)"));
    objects1[14] = body30;
    NXOpen.DatumAxis datumAxis1 = ((NXOpen.DatumAxis)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) X axis"));
    objects1[15] = datumAxis1;
    NXOpen.Assemblies.ExplodedComponent explodedComponent10 = ((NXOpen.Assemblies.ExplodedComponent)explosion1.RootComponent.FindObject("COMPONENT model5 1"));
    NXOpen.DatumAxis datumAxis2 = ((NXOpen.DatumAxis)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) X axis"));
    objects1[16] = datumAxis2;
    NXOpen.Point point1 = ((NXOpen.Point)component1.FindObject("PROTO#.Features|DATUM_CSYS(0)|POINT 1"));
    objects1[17] = point1;
    NXOpen.Point point2 = ((NXOpen.Point)explodedComponent10.FindObject("PROTO#.Features|DATUM_CSYS(0)|POINT 1"));
    objects1[18] = point2;
    NXOpen.DatumPlane datumPlane1 = ((NXOpen.DatumPlane)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) XZ plane"));
    objects1[19] = datumPlane1;
    NXOpen.DatumPlane datumPlane2 = ((NXOpen.DatumPlane)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) XZ plane"));
    objects1[20] = datumPlane2;
    NXOpen.DatumAxis datumAxis3 = ((NXOpen.DatumAxis)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) Z axis"));
    objects1[21] = datumAxis3;
    NXOpen.DatumAxis datumAxis4 = ((NXOpen.DatumAxis)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) Z axis"));
    objects1[22] = datumAxis4;
    NXOpen.CartesianCoordinateSystem cartesianCoordinateSystem1 = ((NXOpen.CartesianCoordinateSystem)component1.FindObject("PROTO#.Features|DATUM_CSYS(0)|CSYSTEM 1"));
    objects1[23] = cartesianCoordinateSystem1;
    NXOpen.DatumPlane datumPlane3 = ((NXOpen.DatumPlane)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) YZ plane"));
    objects1[24] = datumPlane3;
    NXOpen.CartesianCoordinateSystem cartesianCoordinateSystem2 = ((NXOpen.CartesianCoordinateSystem)explodedComponent10.FindObject("PROTO#.Features|DATUM_CSYS(0)|CSYSTEM 1"));
    objects1[25] = cartesianCoordinateSystem2;
    NXOpen.DatumPlane datumPlane4 = ((NXOpen.DatumPlane)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) YZ plane"));
    objects1[26] = datumPlane4;
    NXOpen.DatumAxis datumAxis5 = ((NXOpen.DatumAxis)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) Y axis"));
    objects1[27] = datumAxis5;
    NXOpen.DatumAxis datumAxis6 = ((NXOpen.DatumAxis)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) Y axis"));
    objects1[28] = datumAxis6;
    NXOpen.DatumPlane datumPlane5 = ((NXOpen.DatumPlane)component1.FindObject("PROTO#.Datums|DATUM_CSYS(0) XY plane"));
    objects1[29] = datumPlane5;
    NXOpen.DatumPlane datumPlane6 = ((NXOpen.DatumPlane)explodedComponent10.FindObject("PROTO#.Datums|DATUM_CSYS(0) XY plane"));
    objects1[30] = datumPlane6;
    theSession.DisplayManager.BlankObjects(objects1);
    
    displayPart.ModelingViews.WorkView.FitAfterShowOrHide(NXOpen.View.ShowOrHideType.HideOnly);
    
    NXOpen.Session.UndoMarkId markId11;
    markId11 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Show");
    
    NXOpen.DisplayableObject[] objects2 = new NXOpen.DisplayableObject[1];
    NXOpen.Body body31 = ((NXOpen.Body)component1.FindObject("PROTO#.Bodies|LINKED_BODY(1)"));
    objects2[0] = body31;
    theSession.DisplayManager.ShowObjects(objects2, NXOpen.DisplayManager.LayerSetting.ChangeLayerToSelectable);
    
    displayPart.ModelingViews.WorkView.FitAfterShowOrHide(NXOpen.View.ShowOrHideType.ShowOnly);
    
    // ----------------------------------------------
    //   Menu: File->Export->OBJ...
    // ----------------------------------------------
    NXOpen.Session.UndoMarkId markId12;
    markId12 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Start");
    
    NXOpen.WavefrontObjCreator wavefrontObjCreator1;
    wavefrontObjCreator1 = theSession.DexManager.CreateWavefrontObjCreator();
    
    wavefrontObjCreator1.ExportSelectionBlock.SelectionScope = NXOpen.ObjectSelector.Scope.SelectedObjects;
    
    wavefrontObjCreator1.FlattenAssemblyStructure = true;
    
    wavefrontObjCreator1.SettingsFile = "C:\\Program Files\\Siemens\\NX2306\\translators\\wavefrontobj\\nxobj.def";
    
    wavefrontObjCreator1.InputFile = "C:\\Users\\HP\\Downloads\\AnimationDesigner\\model5.prt";
    
    wavefrontObjCreator1.OutputFile = "C:\\Users\\HP\\Documents\\GenSeq\\obj\\model5.obj";
    
    wavefrontObjCreator1.InputFile = "C:\\Users\\HP\\Downloads\\AnimationDesigner\\model5.prt";
    
    wavefrontObjCreator1.OutputFile = "C:\\Users\\HP\\Documents\\GenSeq\\obj\\model5.obj";
    
    wavefrontObjCreator1.FlattenAssemblyStructure = true;
    
    wavefrontObjCreator1.OutputFile = "C:\\Users\\HP\\Documents\\GenSeq\\obj\\model5.obj";
    
    theSession.SetUndoMarkName(markId12, "Export OBJ File Dialog");
    
    bool added1;
    added1 = wavefrontObjCreator1.ExportSelectionBlock.SelectionComp.Add(body31);
    
    wavefrontObjCreator1.FlattenAssemblyStructure = true;
    
    wavefrontObjCreator1.OutputFile = "C:\\Users\\HP\\Documents\\GenSeq\\obj\\model5.obj";
    
    NXOpen.Session.UndoMarkId markId13;
    markId13 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "Export OBJ File");
    
    theSession.DeleteUndoMark(markId13, null);
    
    NXOpen.Session.UndoMarkId markId14;
    markId14 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "Export OBJ File");
    
    wavefrontObjCreator1.OutputFile = "C:\\Users\\HP\\Documents\\GenSeq\\obj\\model5.obj";
    
    wavefrontObjCreator1.FileSaveFlag = false;
    
    NXOpen.NXObject nXObject3;
    nXObject3 = wavefrontObjCreator1.Commit();
    
    theSession.DeleteUndoMark(markId14, null);
    
    theSession.SetUndoMarkName(markId12, "Export OBJ File");
    
    wavefrontObjCreator1.Destroy();
    
    theSession.CleanUpFacetedFacesAndEdges();
    
    NXOpen.Session.UndoMarkId markId15;
    markId15 = theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Visible, "Hide");
    
    NXOpen.DisplayableObject[] objects3 = new NXOpen.DisplayableObject[1];
    objects3[0] = body31;
    theSession.DisplayManager.BlankObjects(objects3);
    
    displayPart.ModelingViews.WorkView.FitAfterShowOrHide(NXOpen.View.ShowOrHideType.HideOnly);
    
    // ----------------------------------------------
    //   Menu: Tools->Automation->Journal->Stop Recording
    // ----------------------------------------------
    
  }
  public static int GetUnloadOption(string dummy) { return (int)NXOpen.Session.LibraryUnloadOption.Immediately; }
}
