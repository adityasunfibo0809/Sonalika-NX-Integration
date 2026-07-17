import trimesh
import os
import csv
import sys

def calculate_surface_area_and_volume(obj_file_path: str):
    """
    Calculate surface area and enclosed volume of a 3D mesh from an OBJ file.

    Parameters:
        obj_file_path (str): Path to the OBJ file

    Returns:
        tuple: (surface_area, volume)
    """
    mesh = trimesh.load(obj_file_path)

    # Convert scene to mesh if needed
    if isinstance(mesh, trimesh.Scene):
        mesh = trimesh.util.concatenate(mesh.dump())

    if not isinstance(mesh, trimesh.Trimesh):
        raise TypeError(f"{obj_file_path} is not a valid mesh.")

    surface_area = mesh.area
    volume = mesh.volume
    return surface_area, volume


def process_folder(folder_path: str):
    """
    Process all OBJ files in a folder and write surface area and volume to a CSV file.

    Parameters:
        folder_path (str): Path to the folder containing OBJ files
    """
    if not os.path.isdir(folder_path):
        raise NotADirectoryError(f"Folder not found: {folder_path}")

    obj_files = [f for f in os.listdir(folder_path) if f.lower().endswith(".obj")]

    if not obj_files:
        print(f"No OBJ files found in folder: {folder_path}")
        return

    results = []
    total_surface_area, total_vol = 0, 0
    for filename in obj_files:
        file_path = os.path.join(folder_path, filename)
        try:
            area, vol = calculate_surface_area_and_volume(file_path)
            results.append((filename, area, vol))
            total_surface_area += area
            total_vol += vol
            print(f"Area: {area:.6f} | Volume: {vol:.6f}")
        except Exception as e:
            print(f"❌ Failed to process {filename}: {e}")
    
    print(f"Area: {total_surface_area:.6f} | Volume: {total_vol:.6f}")

if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("Usage: python main.py <folder_path>")
        sys.exit(1)

    folder = sys.argv[1]
    try:
        process_folder(folder)
    except Exception as e:
        print(f"❌ Error: {e}")
