"""
Entry point for La Nieve Android app.
"""
import os
import sys

# Ensure the project root is in the path
root = os.path.dirname(os.path.abspath(__file__))
if root not in sys.path:
    sys.path.insert(0, root)

from lanieve.app import LaNieveApp

if __name__ == "__main__":
    LaNieveApp().run()