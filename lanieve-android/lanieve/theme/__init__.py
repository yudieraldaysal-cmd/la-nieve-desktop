"""
Theme configuration matching the original La Nieve WPF app colors.
"""

from kivymd.app import MDApp

PRIMARY = "#4FC3F7"
PRIMARY_DARK = "#0288D1"
BACKGROUND = "#F5FAFF"
SIDEBAR = "#E3F2FD"
CARD = "#FFFFFF"
LOW_STOCK = "#FFCDD2"
LOW_STOCK_TEXT = "#C62828"
POSITIVE = "#2E7D32"
MONTH = "#1565C0"
SECTION = "#546E7A"
BORDER = "#BBDEFB"
CALC_BG = "#E3F2FD"


def apply_theme(app):
    app.theme_cls.primary_palette = "LightBlue"
    app.theme_cls.primary_hue = "300"
    app.theme_cls.theme_style = "Light"
    app.theme_cls.material_style = "M3"