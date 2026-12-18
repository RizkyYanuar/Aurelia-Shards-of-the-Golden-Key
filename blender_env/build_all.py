"""Run in a single Blender background session."""
import importlib
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
ASSETS = ("lantai_batu", "dinding_menara", "sudut_lorong", "pintu_ruangan", "tangga_menara")


if __name__ == "__main__":
    results = [importlib.import_module(asset).main() for asset in ASSETS]
    print("\nAURELIA | Ringkasan visual dan hierarki\n" + "\n".join(results))
