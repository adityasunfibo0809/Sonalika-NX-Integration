
# eBOM to MBOM Integration Pipeline

## 📖 Overview

The **eBOM to MBOM Integration Pipeline** is an automated toolset for Siemens NX that bridges Engineering Bill of Materials (eBOM) and Manufacturing Bill of Materials (mBOM). It dynamically reads an MBOM hierarchy defined in an Excel sheet, searches an existing eBOM CAD structure for matching leaf parts, clones them, and constructs a brand new MBOM CAD Assembly.

It then captures high-quality trimetric snapshots of all major sub-assemblies (Level 2) and exports the final validated MBOM hierarchy back into a new Excel document.

---

## 🏗️ Architecture

Due to NX Open API licensing restrictions (Author vs. Execute licenses) and background-graphics limitations, the architecture is split into two distinct execution contexts:

1. **External Headless Engine (`MBOMEngine.exe`)**:
   - A standalone C# console application compiled against .NET Framework 4.8.
   - Executed via `run_dotnet_nxopen.exe` to operate on an Execute-only license.
   - Handles the heavy lifting: Excel parsing, part copying, CAD tree generation (Stage 1), and final Excel reporting (Stage 3).
2. **Internal NX Journal (`Level2SnapshotJournal.cs`)**:
   - A standalone C# script executed directly inside the NX UI via the Journal Manager.
   - Handles the visual rendering: Relies on the active NX Graphics Viewport to safely capture screenshots without hitting "Invalid Object State" exceptions (Stage 2).

---

## 🔄 Workflow & Stages

### Stage 1: MBOM CAD Generation (External Engine)

* **Goal**: Build `MBOM_Generated.prt` based on an input Excel file.
* **Workflow**:
  1. Opens the root eBOM part to index available leaf components.
  2. Parses the input MBOM Excel file row-by-row, evaluating strict column hierarchy (e.g., L1, L2, L3, L4) to build an internal Tree data structure.
  3. Iterates through the tree. If a node is an assembly, it creates a new empty `.prt` file. If a node is a leaf (part), it copies the part from the eBOM directory to the output directory.
  4. Assembles the nodes together in NX, creating relationships (Add Component).
  5. Saves the newly generated root assembly.
  6. Writes a text file (`Level2_Parts.txt`) listing the absolute paths of all Level 2 assemblies for Stage 2.

### Stage 2: Level 2 Sub-Assembly Snapshots (NX Journal)

* **Goal**: Create 1920x1080 Trimetric PNG snapshots of all Level 2 assemblies.
* **Workflow**:
  1. User runs `Level2SnapshotJournal.cs` from NX Developer -> Play.
  2. The script reads `Level2_Parts.txt`.
  3. For each part, it opens it as the Display Part in the UI.
  4. Rotates the Work View to a standard Trimetric orientation.
  5. Fits the geometry to the screen and hides the NX Triad.
  6. Utilizes `ImageExportBuilder` to capture a full-resolution PNG to the `/Snapshots` folder.
  7. Closes the part and restores the Triad.

### Stage 3: MBOM Excel Export (External Engine)

* **Goal**: Generate a final `MBOM_Export.xlsx` validating the CAD output.
* **Workflow**:
  1. Re-opens the generated `MBOM_Generated.prt`.
  2. Recursively traverses the CAD component tree.
  3. Formats the data back into a multi-column Excel layout (Level 1, Level 2, Level N...) using the `ClosedXML` library.

---

## ⚙️ Key Functions & Logic

### MBOMEngine.cs (External Executable)

- `Main()`: Bootstraps the NX Session, validates CLI arguments, and triggers `GenerateMBOM`.
- `ReadExcelHierarchy()`: Uses `ClosedXML` to read the Excel sheet. It utilizes a "Last Seen Node" tracking logic to accurately place children under the correct parent regardless of hierarchy depth.
- `IndexEbomLeaves()`: Recursively scans the input eBOM CAD assembly, mapping Part Names to their physical file paths.
- `GenerateMBOM()`: The core orchestrator. Manages NX Part initialization (`uf.Part.New`), file copying (`File.Copy`), and component addition (`AddComp`).
- `ExportMBOMExcel()`: Traverses the `rootPart.ComponentAssembly` using a recursive `TraverseForExcel()` helper, formatting the output into a grid matrix and saving via ClosedXML.

### Level2SnapshotJournal.cs (NX Journal)

- `Main()`: Entry point for the NX Journal.
- `session.Parts.OpenBaseDisplay()`: Loads the part cleanly into the viewport.
- `workView.Orient(Matrix3x3)`: Applies a mathematically defined 3x3 rotation matrix to force the camera into a perfect Trimetric angle.
- `workView.Fit()`: Scales the camera zoom to encompass all visible geometry.
- `dispPart.Views.CreateImageExportBuilder()`: Instantiates the NX image capture utility, specifically setting `RegionMode = false` to capture the entire viewport at 1920x1080.

---

## 🚀 Execution Instructions

1. **Run Stages 1 & 3**:
   Execute the compiled executable using the Siemens NX `run_dotnet_nxopen` wrapper:
   ```powershell
   & "C:\Program Files\Siemens\NX2206\NXBIN\run_dotnet_nxopen.exe" "path\to\MBOMEngine.exe" "path\to\EBOM.prt" "path\to\Input_Excel.xlsx" "path\to\Output_Folder"
   ```
2. **Run Stage 2 (Snapshots)**:
   - Open **Siemens NX**.
   - Navigate to **Developer tab -> Play** (Journal).
   - Select `src\Level2SnapshotJournal.cs` and click **Run**.
   - View your snapshots in the `Output_Folder/Snapshots` directory.

