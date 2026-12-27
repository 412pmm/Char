"""Run the shared FBX round-trip verifier with Ardashir's material layout."""
from pathlib import Path
import runpy
import sys

sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import convert

# Load our converter before the general verifier adds the shared parser path.
runpy.run_path(str(Path(__file__).resolve().parents[2] / 'LiNuo/Model/verify.py'), run_name='__main__')
