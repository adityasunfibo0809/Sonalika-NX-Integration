using System;
using System.Collections.Generic;
using NXOpen;
using NXOpen.Assemblies;
using NXOpen.Annotations;

/// <summary>
/// Places PMI Balloon Notes on components in sequence order.
/// Exact journal pattern: Component -> Prototype Part -> Bodies -> Faces -> Edges
/// Leader arrow attaches to the mid-point of an edge via InferSnapType.Mid
/// </summary>
public class BalloonManager
{
    private Session theSession;

    public BalloonManager()
    {
        theSession = Session.GetSession();
    }

    // -----------------------------------------------------------------------
    // PUBLIC ENTRY POINT
    // -----------------------------------------------------------------------

    private class BalloonTarget
    {
        public Component Leaf;
        public Edge TargetEdge;
        public Point3d MidPoint;
        public int SequenceNumber;
        public double SortAngle;
        public Point3d PartCenter;
    }

    public void PlaceSequencedBalloons(List<Component> orderedComponents, Part targetPart)
    {
        // 1) Find valid edges and calculate TRUE bounding box of the entire assembly
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        bool foundAny = false;

        List<BalloonTarget> targets = new List<BalloonTarget>();
        HashSet<string> seenNames = new HashSet<string>();
        int seq = 1;
        foreach (Component leaf in orderedComponents)
        {
            if (seenNames.Contains(leaf.DisplayName))
            {
                continue;
            }
            
            Edge edge = GetFirstEdgeFromComponent(leaf);
            if (edge != null)
            {
                seenNames.Add(leaf.DisplayName);
                BalloonTarget bt = new BalloonTarget();
                bt.Leaf = leaf;
                bt.TargetEdge = edge;
                bt.MidPoint = GetEdgeMidPoint(edge);
                bt.SequenceNumber = seq;

                try
                {
                    NXObject[] selList = new NXObject[1] { leaf };
                    theSession.Measurement.GetBoundingBoxProperties(
                        selList, 0, new Point3d(0, 0, 0), false,
                        out var _, out var _, out var _,
                        out Point3d ptO, out Point3d ptE, out var _);
                    bt.PartCenter = new Point3d((ptO.X + ptE.X) / 2.0, (ptO.Y + ptE.Y) / 2.0, (ptO.Z + ptE.Z) / 2.0);
                }
                catch
                {
                    bt.PartCenter = bt.MidPoint;
                }

                targets.Add(bt);
            }
            seq++;
        }

        foreach (var bt in targets)
        {
            if (bt.MidPoint.X < minX) minX = bt.MidPoint.X;
            if (bt.MidPoint.Y < minY) minY = bt.MidPoint.Y;
            if (bt.MidPoint.Z < minZ) minZ = bt.MidPoint.Z;
            if (bt.MidPoint.X > maxX) maxX = bt.MidPoint.X;
            if (bt.MidPoint.Y > maxY) maxY = bt.MidPoint.Y;
            if (bt.MidPoint.Z > maxZ) maxZ = bt.MidPoint.Z;
            foundAny = true;
        }

        if (!foundAny)
        {
            minX = -1000; minY = -1000; minZ = -1000;
            maxX = 1000; maxY = 1000; maxZ = 1000;
        }

        // 2) Fan balloons perfectly outside the bounding box in the Y-Z plane
        double cx = (maxX + minX) / 2.0;
        double cy = (maxY + minY) / 2.0;
        double cz = (maxZ + minZ) / 2.0;
        
        // Use a single radius based on the largest dimension of the bounding box
        double radius = Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ)) / 2.0 + 350.0;

        // Get view vectors to draw perfect circle on screen
        Vector3d vx = new Vector3d(0, 1, 0);
        Vector3d vy = new Vector3d(0, 0, 1);
        Vector3d vz = new Vector3d(1, 0, 0);
        try {
            var view = theSession.Parts.Work.ModelingViews.WorkView;
            if (view != null) {
                var m = view.Matrix;
                vx = new Vector3d(m.Xx, m.Xy, m.Xz);
                vy = new Vector3d(m.Yx, m.Yy, m.Yz);
                vz = new Vector3d(m.Zx, m.Zy, m.Zz);
            }
        } catch { }

        List<BalloonTarget> leftSide = new List<BalloonTarget>();
        List<BalloonTarget> rightSide = new List<BalloonTarget>();

        // Project midpoints to screen space to determine Left vs Right, and for sorting
        foreach (var bt in targets)
        {
            double dx = bt.MidPoint.X - cx;
            double dy = bt.MidPoint.Y - cy;
            double dz = bt.MidPoint.Z - cz;
            
            // Screen X is horizontal on the screen (positive is right, negative is left)
            double screenX = dx * vx.X + dy * vx.Y + dz * vx.Z;
            // Screen Y is vertical on the screen (positive is up, negative is down)
            double screenY = dx * vy.X + dy * vy.Y + dz * vy.Z;

            bt.SortAngle = screenY; // We will use SortAngle to store ScreenY temporarily for sorting

            if (screenX < 0)
                leftSide.Add(bt);
            else
                rightSide.Add(bt);
        }

        // Sort descending by Screen Y (Top to Bottom)
        leftSide.Sort((a, b) => b.SortAngle.CompareTo(a.SortAngle));
        rightSide.Sort((a, b) => b.SortAngle.CompareTo(a.SortAngle));

        double camOffset = 50.0; // Bring 50mm towards camera to avoid clipping

        // Create radial arc for Left Side (Angles: 135 deg down to 225 deg)
        double startAngleLeft = 3.0 * Math.PI / 4.0; 
        double endAngleLeft = 5.0 * Math.PI / 4.0;
        
        for (int i = 0; i < leftSide.Count; i++)
        {
            double angle = startAngleLeft;
            if (leftSide.Count > 1)
                angle = startAngleLeft + (endAngleLeft - startAngleLeft) * ((double)i / (leftSide.Count - 1));

            Point3d origin = new Point3d(
                cx + radius * Math.Cos(angle) * vx.X + radius * Math.Sin(angle) * vy.X + camOffset * vz.X,
                cy + radius * Math.Cos(angle) * vx.Y + radius * Math.Sin(angle) * vy.Y + camOffset * vz.Y,
                cz + radius * Math.Cos(angle) * vx.Z + radius * Math.Sin(angle) * vy.Z + camOffset * vz.Z
            );
            CreateSafeBalloon(leftSide[i], origin, targetPart);
        }

        // Create radial arc for Right Side (Angles: 45 deg down to -45 deg)
        double startAngleRight = Math.PI / 4.0;
        double endAngleRight = -Math.PI / 4.0;

        for (int i = 0; i < rightSide.Count; i++)
        {
            double angle = startAngleRight;
            if (rightSide.Count > 1)
                angle = startAngleRight + (endAngleRight - startAngleRight) * ((double)i / (rightSide.Count - 1));

            Point3d origin = new Point3d(
                cx + radius * Math.Cos(angle) * vx.X + radius * Math.Sin(angle) * vy.X + camOffset * vz.X,
                cy + radius * Math.Cos(angle) * vx.Y + radius * Math.Sin(angle) * vy.Y + camOffset * vz.Y,
                cz + radius * Math.Cos(angle) * vx.Z + radius * Math.Sin(angle) * vy.Z + camOffset * vz.Z
            );
            CreateSafeBalloon(rightSide[i], origin, targetPart);
        }
    }

    private void CreateSafeBalloon(BalloonTarget bt, Point3d origin, Part targetPart)
    {
        try
        {
            CreatePmiBalloon(bt.TargetEdge, bt.MidPoint, origin, bt.SequenceNumber.ToString(), targetPart);
        }
        catch (Exception ex)
        {
            try
            {
                NXOpen.UI.GetUI().NXMessageBox.Show(
                    "Balloon Warning", NXMessageBox.DialogType.Warning,
                    "Could not place balloon for '" + bt.Leaf.DisplayName + "':\n" + ex.Message);
            }
            catch { }
        }
    }

    // -----------------------------------------------------------------------
    // GEOMETRY HELPERS
    // -----------------------------------------------------------------------

    private Edge GetFirstEdgeFromComponent(Component comp)
    {
        try
        {
            Part proto = comp.Prototype as Part;
            if (proto == null) return null;

            if (!proto.IsFullyLoaded)
            {
                proto.LoadThisPartFully();
            }

            foreach (Body body in proto.Bodies)
            {
                try
                {
                    foreach (Face face in body.GetFaces())
                    {
                        try
                        {
                            foreach (Edge protoEdge in face.GetEdges())
                            {
                                Edge occEdge = comp.FindOccurrence(protoEdge) as Edge;
                                if (occEdge != null)
                                {
                                    return occEdge;
                                }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }
        }
        catch { }
        return null;
    }

    private Point3d GetEdgeMidPoint(Edge edge)
    {
        try
        {
            edge.GetVertices(out Point3d v1, out Point3d v2);
            return new Point3d((v1.X + v2.X) / 2.0, (v1.Y + v2.Y) / 2.0, (v1.Z + v2.Z) / 2.0);
        }
        catch
        {
            return new Point3d(0, 0, 0);
        }
    }

    // -----------------------------------------------------------------------
    // CORE - CREATE ONE PMI BALLOON  (mirrors NX journal exactly)
    // -----------------------------------------------------------------------

    private void CreatePmiBalloon(
        Edge    targetEdge,
        Point3d leaderPoint,
        Point3d balloonOrigin,
        string  text,
        Part    workPart)
    {
        NXOpen.Annotations.BalloonNote nullBalloon = null;
        NXOpen.Annotations.BalloonNoteBuilder builder =
            workPart.PmiManager.PmiAttributes.CreateBalloonNoteBuilder(nullBalloon);

        // Identity / text (journal pattern)
        builder.Origin.SetInferRelativeToGeometry(true);
        builder.Title       = "Balloon Note";
        builder.Category    = "User Defined";
        builder.Identifier  = "User Defined";
        builder.Revision    = "-";
        builder.BalloonText = text;
        builder.SetText(new string[] { "" });   // journal keeps this empty; label is in BalloonText
        builder.Scale = 20.0; // reduced balloon size

        // View / plane
        builder.Origin.Plane.PlaneMethod = NXOpen.Annotations.PlaneBuilder.PlaneMethodType.ModelView;
        builder.Origin.SetInferRelativeToGeometry(true);

        // Leader
        NXOpen.Annotations.LeaderData leaderData = workPart.Annotations.CreateLeaderData();
        leaderData.StubSize           = 5.0;
        leaderData.Arrowhead          = NXOpen.Annotations.LeaderData.ArrowheadType.FilledArrow;
        leaderData.VerticalAttachment = NXOpen.Annotations.LeaderVerticalAttachment.Center;
        builder.Leader.Leaders.Append(leaderData);
        leaderData.StubSide = NXOpen.Annotations.LeaderSide.Inferred;

        builder.Origin.Anchor = NXOpen.Annotations.OriginBuilder.AlignmentPosition.MidCenter;
        builder.SetText(new string[] { "" });
        builder.Origin.SetInferRelativeToGeometry(true);
        builder.Origin.SetInferRelativeToGeometry(true);

        NXOpen.View nullView = null;

        // First leader SetValue: use live WorkView (journal step 1)
        leaderData.Leader.SetValue(
            NXOpen.InferSnapType.SnapType.Mid, targetEdge,
            workPart.ModelingViews.WorkView, leaderPoint,
            null, nullView, new Point3d(0, 0, 0));

        // Second call with WorkView (journal records twice)
        leaderData.Leader.SetValue(
            NXOpen.InferSnapType.SnapType.Mid, targetEdge,
            workPart.ModelingViews.WorkView, leaderPoint,
            null, nullView, new Point3d(0, 0, 0));

        // Associate the EDGE (not the component) to the balloon
        builder.AssociatedObjects.Nxobjects.Add(targetEdge);
        builder.Style.LineArrowStyle.FirstArrowType  = NXOpen.Annotations.ArrowheadType.FilledArrow;
        builder.Style.LineArrowStyle.SecondArrowType = NXOpen.Annotations.ArrowheadType.FilledArrow;

        leaderData.StubSide = NXOpen.Annotations.LeaderSide.Left;

        // Leader refresh with nullView (journal after settings dialog)
        leaderData.Leader.SetValue(
            NXOpen.InferSnapType.SnapType.Mid, targetEdge,
            nullView, leaderPoint, null, nullView, leaderPoint);

        // Text size = 50 (increased for visibility relative to balloon size)
        builder.Style.LetteringStyle.GeneralTextSize = 50.0;

        leaderData.StubSide = NXOpen.Annotations.LeaderSide.Right;
        leaderData.Leader.SetValue(
            NXOpen.InferSnapType.SnapType.Mid, targetEdge,
            nullView, leaderPoint, null, nullView, leaderPoint);

        // Balloon circle position: AssociativeOriginType.Drag (exact journal pattern)
        NXOpen.Annotations.Annotation.AssociativeOriginData assocOrigin =
            new NXOpen.Annotations.Annotation.AssociativeOriginData();
        assocOrigin.OriginType              = NXOpen.Annotations.AssociativeOriginType.Drag;
        assocOrigin.View                    = nullView;
        assocOrigin.ViewOfGeometry          = nullView;
        assocOrigin.PointOnGeometry         = null;
        assocOrigin.VertAnnotation          = null;
        assocOrigin.VertAlignmentPosition   = NXOpen.Annotations.AlignmentPosition.TopLeft;
        assocOrigin.HorizAnnotation         = null;
        assocOrigin.HorizAlignmentPosition  = NXOpen.Annotations.AlignmentPosition.TopLeft;
        assocOrigin.AlignedAnnotation       = null;
        assocOrigin.DimensionLine           = 0;
        assocOrigin.AssociatedView          = nullView;
        assocOrigin.AssociatedPoint         = null;
        assocOrigin.OffsetAnnotation        = null;
        assocOrigin.OffsetAlignmentPosition = NXOpen.Annotations.AlignmentPosition.TopLeft;
        assocOrigin.XOffsetFactor           = 0.0;
        assocOrigin.YOffsetFactor           = 0.0;
        assocOrigin.StackAlignmentPosition  = NXOpen.Annotations.StackAlignmentPosition.Above;
        builder.Origin.SetAssociativeOrigin(assocOrigin);

        // Set the 3-D position of the balloon circle
        builder.Origin.Origin.SetValue(null, nullView, balloonOrigin);
        builder.Origin.SetInferRelativeToGeometry(true);

        // Final leader refresh before Commit (journal pattern)
        leaderData.StubSide = NXOpen.Annotations.LeaderSide.Right;
        leaderData.Leader.SetValue(
            NXOpen.InferSnapType.SnapType.Mid, targetEdge,
            nullView, leaderPoint, null, nullView, leaderPoint);

        // Commit & clean up
        NXOpen.Session.UndoMarkId markId =
            theSession.SetUndoMark(NXOpen.Session.MarkVisibility.Invisible, "Balloon");
        builder.Commit();
        theSession.DeleteUndoMark(markId, null);
        builder.Destroy();
    }
}
