
using NXOpen;
public class MathUtils {
    public static void GetLocalTransform(
        Point3d parentLoc, Matrix3x3 parentOri,
        Point3d childAbsLoc, Matrix3x3 childAbsOri,
        out Point3d localLoc, out Matrix3x3 localOri)
    {
        // R_p^T (transpose of parent orientation)
        double rpt_xx = parentOri.Xx; double rpt_xy = parentOri.Yx; double rpt_xz = parentOri.Zx;
        double rpt_yx = parentOri.Xy; double rpt_yy = parentOri.Yy; double rpt_yz = parentOri.Zy;
        double rpt_zx = parentOri.Xz; double rpt_zy = parentOri.Yz; double rpt_zz = parentOri.Zz;

        // T_c - T_p
        double dx = childAbsLoc.X - parentLoc.X;
        double dy = childAbsLoc.Y - parentLoc.Y;
        double dz = childAbsLoc.Z - parentLoc.Z;

        // T_local = R_p^T * (T_c - T_p)
        localLoc = new Point3d();
        localLoc.X = rpt_xx * dx + rpt_xy * dy + rpt_xz * dz;
        localLoc.Y = rpt_yx * dx + rpt_yy * dy + rpt_yz * dz;
        localLoc.Z = rpt_zx * dx + rpt_zy * dy + rpt_zz * dz;

        // R_local = R_p^T * R_c
        localOri = new Matrix3x3();
        localOri.Xx = rpt_xx * childAbsOri.Xx + rpt_xy * childAbsOri.Yx + rpt_xz * childAbsOri.Zx;
        localOri.Xy = rpt_xx * childAbsOri.Xy + rpt_xy * childAbsOri.Yy + rpt_xz * childAbsOri.Zy;
        localOri.Xz = rpt_xx * childAbsOri.Xz + rpt_xy * childAbsOri.Yz + rpt_xz * childAbsOri.Zz;

        localOri.Yx = rpt_yx * childAbsOri.Xx + rpt_yy * childAbsOri.Yx + rpt_yz * childAbsOri.Zx;
        localOri.Yy = rpt_yx * childAbsOri.Xy + rpt_yy * childAbsOri.Yy + rpt_yz * childAbsOri.Zy;
        localOri.Yz = rpt_yx * childAbsOri.Xz + rpt_yy * childAbsOri.Yz + rpt_yz * childAbsOri.Zz;

        localOri.Zx = rpt_zx * childAbsOri.Xx + rpt_zy * childAbsOri.Yx + rpt_zz * childAbsOri.Zx;
        localOri.Zy = rpt_zx * childAbsOri.Xy + rpt_zy * childAbsOri.Yy + rpt_zz * childAbsOri.Zy;
        localOri.Zz = rpt_zx * childAbsOri.Xz + rpt_zy * childAbsOri.Yz + rpt_zz * childAbsOri.Zz;
    }
}
