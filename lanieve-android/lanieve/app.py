import os
from pathlib import Path
from datetime import datetime

from kivy.app import App
from kivy.uix.screenmanager import ScreenManager
from kivy.lang import Builder
from kivy.properties import StringProperty, NumericProperty
from kivy.metrics import dp
from kivy.clock import Clock
from kivy.factory import Factory
from kivy.uix.scrollview import ScrollView

from kivymd.app import MDApp
from kivymd.uix.navigationdrawer import MDNavigationDrawer
from kivymd.uix.dialog import MDDialog
from kivymd.uix.button import MDRaisedButton
from kivymd.uix.textfield import MDTextField
from kivymd.uix.card import MDCard
from kivymd.uix.label import MDLabel
from kivymd.uix.boxlayout import MDBoxLayout
from kivymd.uix.screen import MDScreen

from lanieve.theme import apply_theme
from lanieve.database.schema import initialize_db
from lanieve.database.connection import get_db_path, get_connection
from lanieve.database.repository import (
    get_all_categories, create_category, delete_category,
    get_all_products, get_product_by_id, save_product, delete_product,
    register_movement, get_recent_movements,
    complete_sale, get_sales_summary,
    get_comparison, get_top_selling,
    export_backup, import_backup, reset_all_data, update_product_stock,
    _get_db,
)
from lanieve.database.models import (
    CategoryDto, ProductDto, CartItemDto,
    StockMovementType, SaveProductRequest,
)
from lanieve.utils.formatters import format_currency
from lanieve.utils.license import verify_code, compute_next_code


# ─── KV files loaded from strings ───

KV_ROOT = """
<LicenseScreen>:
    name: "license"

    MDBoxLayout:
        orientation: "vertical"
        padding: dp(32)
        spacing: dp(16)
        md_bg_color: "#FFFFFF"

        BoxLayout:
            orientation: "vertical"
            spacing: dp(24)
            size_hint_y: None
            pos_hint: {"center_y": 0.5}

            MDLabel:
                text: "La Nieve - Activación"
                font_style: "H5"
                halign: "center"
                theme_text_color: "Custom"
                text_color: "#0288D1"

            MDLabel:
                text: "Ingrese el código de activación para continuar."
                halign: "center"
                theme_text_color: "Secondary"

            MDTextField:
                id: license_code
                hint_text: "Código de 14 caracteres"
                max_text_length: 14
                size_hint_x: 0.8
                pos_hint: {"center_x": 0.5}

            MDLabel:
                id: license_error
                text: ""
                theme_text_color: "Custom"
                text_color: "#D32F2F"
                halign: "center"

            MDRaisedButton:
                text: "Activar"
                pos_hint: {"center_x": 0.5}
                on_release: app.activate_license()


# ─── ViewClass KV templates for RecycleView ───

<ProductCard>:
    orientation: "horizontal"
    padding: dp(12)
    spacing: dp(8)
    size_hint_y: None
    height: dp(64)
    MDBoxLayout:
        orientation: "vertical"
        spacing: dp(2)
        MDLabel:
            text: root.name
            font_style: "Subtitle1"
            halign: "left"
            text_size: self.size
        MDLabel:
            text: root.sku + "  |  " + root.category
            font_style: "Caption"
            halign: "left"
            theme_text_color: "Secondary"
    MDBoxLayout:
        orientation: "vertical"
        spacing: dp(2)
        size_hint_x: 0.3
        MDLabel:
            text: root.price
            font_style: "H6"
            halign: "right"
            theme_text_color: "Custom"
            text_color: "#0288D1"
        MDLabel:
            text: "Stock: " + root.stock
            font_style: "Caption"
            halign: "right"
            theme_text_color: "Secondary"

<ClosureRow>:
    orientation: "horizontal"
    padding: dp(12)
    spacing: dp(8)
    size_hint_y: None
    height: dp(48)
    MDBoxLayout:
        orientation: "vertical"
        spacing: dp(2)
        size_hint_x: 0.35
        MDLabel:
            text: root.product_name
            font_style: "Subtitle1"
            halign: "left"
            text_size: self.size
    MDTextField:
        id: surplus
        hint_text: "Sobrante"
        text: str(int(root.surplus_stock))
        input_filter: "int"
        size_hint_x: 0.2
        multiline: False
        on_text: app.update_surplus(root, self.text)
    MDLabel:
        text: "Vend: " + str(int(root.sold))
        font_style: "Caption"
        size_hint_x: 0.15
        halign: "center"
    MDLabel:
        text: root.revenue > 0 and format_currency(root.revenue) or "$0"
        font_style: "Caption"
        size_hint_x: 0.3
        halign: "right"
        theme_text_color: "Custom"
        text_color: "#2E7D32"

<MovementRow>:
    orientation: "horizontal"
    padding: dp(12)
    spacing: dp(8)
    size_hint_y: None
    height: dp(36)
    MDLabel:
        text: root.date
        font_style: "Caption"
        size_hint_x: 0.25
        halign: "center"
    MDLabel:
        text: root.product
        font_style: "Body2"
        size_hint_x: 0.4
        halign: "left"
        text_size: self.size
    MDLabel:
        text: root.mtype
        font_style: "Caption"
        size_hint_x: 0.15
        halign: "center"
        theme_text_color: "Custom"
        text_color: "#2E7D32" if root.mtype == "Entrada" else "#D32F2F"
    MDLabel:
        text: str(root.qty)
        font_style: "Caption"
        size_hint_x: 0.2
        halign: "center"

<TopRow>:
    orientation: "horizontal"
    padding: dp(12)
    spacing: dp(8)
    size_hint_y: None
    height: dp(36)
    MDLabel:
        text: root.name
        font_style: "Body2"
        size_hint_x: 0.5
        halign: "left"
        text_size: self.size
    MDLabel:
        text: root.qty
        font_style: "Caption"
        size_hint_x: 0.25
        halign: "center"
    MDLabel:
        text: root.revenue
        font_style: "Caption"
        size_hint_x: 0.25
        halign: "right"
        theme_text_color: "Custom"
        text_color: "#2E7D32"


<MainScreen>:
    name: "main"

    MDBoxLayout:
        orientation: "vertical"

        MDTopAppBar:
            title: "La Nieve"
            md_bg_color: "#4FC3F7"
            specific_text_color: "#FFFFFF"
            left_action_items: [["menu", lambda x: nav_drawer.set_state("toggle")]]

        MDNavigationLayout:

            ScreenManager:
                id: screen_manager
                ProductsScreen:
                    name: "products"
                InventoryScreen:
                    name: "inventory"
                PosScreen:
                    name: "pos"

            MDNavigationDrawer:
                id: nav_drawer
                MDNavigationDrawerMenu:
                    MDNavigationDrawerLabel:
                        text: "Menú"
                    MDNavigationDrawerItem:
                        text: "Productos"
                        icon: "package-variant"
                        on_release: app.switch_screen("products")
                    MDNavigationDrawerItem:
                        text: "Inventario"
                        icon: "warehouse"
                        on_release: app.switch_screen("inventory")
                    MDNavigationDrawerItem:
                        text: "Cuadre"
                        icon: "calculator"
                        on_release: app.switch_screen("pos")


<ProductsScreen>:
    name: "products"

    ScrollView:
        MDBoxLayout:
            orientation: "vertical"
            padding: dp(16)
            spacing: dp(12)
            adaptive_height: True

            MDLabel:
                text: "Catálogo de productos"
                font_style: "H5"
                halign: "center"
                adaptive_height: True
                theme_text_color: "Custom"
                text_color: "#0288D1"

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True
                size_hint_y: None
                height: dp(48)

                MDRectangleFlatButton:
                    text: "Recargar"
                    on_release: app.load_products()

            MDBoxLayout:
                orientation: "horizontal"
                size_hint_y: None
                height: dp(48)
                spacing: dp(8)

                MDTextField:
                    id: search_field
                    hint_text: "Buscar producto..."
                    on_text: app.filter_products
                    size_hint_x: 0.6

                MDTextField:
                    id: category_filter
                    hint_text: "Categoría"
                    on_text: app.filter_products
                    size_hint_x: 0.4

            RecycleView:
                id: products_list
                viewclass: "ProductCard"
                size_hint_y: None
                height: dp(300)
                RecycleBoxLayout:
                    default_size: None, dp(64)
                    default_size_hint: 1, None
                    orientation: "vertical"
                    spacing: dp(4)

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True
                size_hint_y: None
                height: dp(48)

                MDRectangleFlatButton:
                    text: "+ Nuevo producto"
                    on_release: app.show_product_dialog()

                MDRectangleFlatButton:
                    text: "+ Nueva categoría"
                    on_release: app.show_category_dialog()


<InventoryScreen>:
    name: "inventory"

    ScrollView:
        MDBoxLayout:
            orientation: "vertical"
            padding: dp(12)
            spacing: dp(8)
            adaptive_height: True

            MDLabel:
                text: "Control de inventario"
                font_style: "H5"
                halign: "center"
                adaptive_height: True
                theme_text_color: "Custom"
                text_color: "#0288D1"

            MDLabel:
                id: inv_date
                text: ""
                halign: "center"
                font_style: "Caption"
                theme_text_color: "Secondary"
                adaptive_height: True

            MDGridLayout:
                cols: 3
                spacing: dp(8)
                size_hint_y: None
                height: dp(80)
                adaptive_height: True

                MDCard:
                    orientation: "vertical"
                    padding: dp(8)
                    md_bg_color: "#E8F5E9"
                    MDLabel:
                        text: "Ganancia hoy"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: inv_today_profit
                        text: "$0"
                        theme_text_color: "Custom"
                        text_color: "#2E7D32"
                        font_style: "H6"
                        halign: "center"

                MDCard:
                    orientation: "vertical"
                    padding: dp(8)
                    md_bg_color: "#E3F2FD"
                    MDLabel:
                        text: "Ganancia mes"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: inv_month_profit
                        text: "$0"
                        theme_text_color: "Custom"
                        text_color: "#1565C0"
                        font_style: "H6"
                        halign: "center"

                MDCard:
                    orientation: "vertical"
                    padding: dp(8)
                    md_bg_color: "#FFF3E0"
                    MDLabel:
                        text: "Inversión total"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: inv_total_investment
                        text: "$0"
                        theme_text_color: "Custom"
                        text_color: "#E65100"
                        font_style: "H6"
                        halign: "center"

            MDLabel:
                text: "Movimientos de stock"
                font_style: "H6"
                adaptive_height: True

            RecycleView:
                id: movement_list
                viewclass: "MovementRow"
                size_hint_y: None
                height: dp(180)
                RecycleBoxLayout:
                    default_size: 0, dp(36)
                    default_size_hint: 1, None
                    orientation: "vertical"

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True

                MDTextField:
                    id: movement_product
                    hint_text: "Producto"
                    size_hint_x: 0.4

                MDTextField:
                    id: movement_qty
                    hint_text: "Cantidad"
                    input_filter: "int"
                    size_hint_x: 0.2

                MDRaisedButton:
                    text: "Entrada"
                    on_release: app.register_movement("Entrada")
                    size_hint_x: 0.2

                MDRaisedButton:
                    text: "Salida"
                    on_release: app.register_movement("Salida")
                    size_hint_x: 0.2

            MDLabel:
                text: "Productos más vendidos"
                font_style: "H6"
                adaptive_height: True

            RecycleView:
                id: top_list
                viewclass: "TopRow"
                size_hint_y: None
                height: dp(150)
                RecycleBoxLayout:
                    default_size: 0, dp(36)
                    default_size_hint: 1, None
                    orientation: "vertical"

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True
                size_hint_y: None
                height: dp(48)

                MDRaisedButton:
                    text: "Exportar respaldo"
                    on_release: app.export_data()
                    size_hint_x: 0.33

                MDRaisedButton:
                    text: "Importar respaldo"
                    on_release: app.import_data()
                    size_hint_x: 0.33

                MDRaisedButton:
                    text: "Restablecer datos"
                    md_bg_color: "#D32F2F"
                    on_release: app.confirm_reset_data()
                    size_hint_x: 0.34


<PosScreen>:
    name: "pos"

    ScrollView:
        MDBoxLayout:
            orientation: "vertical"
            padding: dp(12)
            spacing: dp(8)
            adaptive_height: True

            MDLabel:
                text: "Cuadre"
                font_style: "H5"
                halign: "center"
                adaptive_height: True
                theme_text_color: "Custom"
                text_color: "#0288D1"

            MDLabel:
                id: cuadre_date
                text: ""
                halign: "center"
                font_style: "Caption"
                theme_text_color: "Secondary"
                adaptive_height: True

            MDBoxLayout:
                orientation: "horizontal"
                size_hint_y: None
                height: dp(90)
                spacing: dp(8)

                MDCard:
                    size_hint_x: 0.5
                    md_bg_color: "#E3F2FD"
                    orientation: "vertical"
                    padding: dp(8)
                    MDLabel:
                        text: "Ventas hoy"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: daily_revenue
                        text: "$0"
                        font_style: "H6"
                        halign: "center"
                        theme_text_color: "Custom"
                        text_color: "#0288D1"
                    MDLabel:
                        id: daily_profit
                        text: "Gan: $0"
                        font_style: "Caption"
                        halign: "center"

                MDCard:
                    size_hint_x: 0.5
                    md_bg_color: "#E8F5E9"
                    orientation: "vertical"
                    padding: dp(8)
                    MDLabel:
                        text: "Ventas del mes"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: monthly_revenue
                        text: "$0"
                        font_style: "H6"
                        halign: "center"
                        theme_text_color: "Custom"
                        text_color: "#0288D1"
                    MDLabel:
                        id: monthly_profit
                        text: "Gan: $0"
                        font_style: "Caption"
                        halign: "center"

            MDTextField:
                id: pos_search
                hint_text: "Buscar producto..."
                on_text: app.reload_closure()

            RecycleView:
                id: closure_list
                viewclass: "ClosureRow"
                size_hint_y: None
                height: dp(160)
                RecycleBoxLayout:
                    default_size: 0, dp(48)
                    default_size_hint: 1, None
                    orientation: "vertical"

            MDCard:
                orientation: "vertical"
                padding: dp(8)
                spacing: dp(4)
                md_bg_color: "#F5F5F5"
                size_hint_y: None
                adaptive_height: True

                MDLabel:
                    text: "Calculadora"
                    font_style: "Caption"
                    bold: True

                MDTextField:
                    id: calc_display
                    hint_text: "0"
                    readonly: True
                    size_hint_y: None
                    height: dp(40)

                MDGridLayout:
                    cols: 4
                    spacing: dp(4)
                    size_hint_y: None
                    adaptive_height: True

                    MDRaisedButton:
                        text: "7"
                        on_release: app.calc_input("7")
                    MDRaisedButton:
                        text: "8"
                        on_release: app.calc_input("8")
                    MDRaisedButton:
                        text: "9"
                        on_release: app.calc_input("9")
                    MDRaisedButton:
                        text: "/"
                        md_bg_color: "#FF9800"
                        on_release: app.calc_input("/")

                    MDRaisedButton:
                        text: "4"
                        on_release: app.calc_input("4")
                    MDRaisedButton:
                        text: "5"
                        on_release: app.calc_input("5")
                    MDRaisedButton:
                        text: "6"
                        on_release: app.calc_input("6")
                    MDRaisedButton:
                        text: "*"
                        md_bg_color: "#FF9800"
                        on_release: app.calc_input("*")

                    MDRaisedButton:
                        text: "1"
                        on_release: app.calc_input("1")
                    MDRaisedButton:
                        text: "2"
                        on_release: app.calc_input("2")
                    MDRaisedButton:
                        text: "3"
                        on_release: app.calc_input("3")
                    MDRaisedButton:
                        text: "-"
                        md_bg_color: "#FF9800"
                        on_release: app.calc_input("-")

                    MDRaisedButton:
                        text: "C"
                        md_bg_color: "#F44336"
                        on_release: app.calc_clear()
                    MDRaisedButton:
                        text: "0"
                        on_release: app.calc_input("0")
                    MDRaisedButton:
                        text: "."
                        on_release: app.calc_input(".")
                    MDRaisedButton:
                        text: "+"
                        md_bg_color: "#FF9800"
                        on_release: app.calc_input("+")

                MDBoxLayout:
                    orientation: "horizontal"
                    spacing: dp(4)
                    size_hint_y: None
                    adaptive_height: True

                    MDRaisedButton:
                        text: "="
                        md_bg_color: "#4CAF50"
                        on_release: app.calc_equals()
                        size_hint_x: 0.4

                    MDRaisedButton:
                        text: "Efectivo"
                        on_release: app.calc_use_cash()
                        size_hint_x: 0.3

                    MDRaisedButton:
                        text: "Digital"
                        on_release: app.calc_use_digital()
                        size_hint_x: 0.3

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True

                MDTextField:
                    id: cash_amount
                    hint_text: "Efectivo"
                    input_filter: "float"
                    on_text: app.update_payment()

                MDTextField:
                    id: digital_amount
                    hint_text: "Digital"
                    input_filter: "float"
                    on_text: app.update_payment()

            MDBoxLayout:
                orientation: "horizontal"
                spacing: dp(8)
                adaptive_height: True

                MDCard:
                    size_hint_x: 0.5
                    orientation: "vertical"
                    padding: dp(8)
                    MDLabel:
                        text: "Ingreso total"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: total_income
                        text: "$0"
                        font_style: "H6"
                        halign: "center"

                MDCard:
                    size_hint_x: 0.5
                    orientation: "vertical"
                    padding: dp(8)
                    MDLabel:
                        text: "Ganancia"
                        font_style: "Caption"
                        halign: "center"
                    MDLabel:
                        id: total_profit_pos
                        text: "$0"
                        theme_text_color: "Custom"
                        text_color: "#2E7D32"
                        font_style: "H6"
                        halign: "center"

            MDRaisedButton:
                text: "Registrar Cuadre"
                on_release: app.register_closure()
"""

# ─── Custom widget classes for RecycleView ───

class ProductCard(MDCard):
    product_id = NumericProperty(0)
    sku = StringProperty("")
    name = StringProperty("")
    category = StringProperty("")
    price = StringProperty("")
    stock = StringProperty("")

Factory.register("ProductCard", cls=ProductCard)


class ClosureRow(MDCard):
    product_id = NumericProperty(0)
    product_name = StringProperty("")
    sale_price = NumericProperty(0.0)
    cost_price = NumericProperty(0.0)
    initial_stock = NumericProperty(0)
    surplus_stock = NumericProperty(0)
    sold = NumericProperty(0)
    revenue = NumericProperty(0.0)

    def on_initial_stock(self, instance, value):
        self.sold = max(0, value - self.surplus_stock)
        self.revenue = self.sold * self.sale_price

    def on_surplus_stock(self, instance, value):
        self.sold = max(0, self.initial_stock - int(value))
        self.revenue = self.sold * self.sale_price

Factory.register("ClosureRow", cls=ClosureRow)


class MovementRow(MDCard):
    date = StringProperty("")
    product = StringProperty("")
    mtype = StringProperty("")
    qty = NumericProperty(0)

Factory.register("MovementRow", cls=MovementRow)


class TopRow(MDCard):
    name = StringProperty("")
    qty = StringProperty("")
    revenue = StringProperty("")

Factory.register("TopRow", cls=TopRow)


# ─── Screens ───

class LicenseScreen(MDScreen):
    pass


class ProductsScreen(MDScreen):
    pass


class PosScreen(MDScreen):
    pass


class InventoryScreen(MDScreen):
    pass


class MainScreen(MDScreen):
    pass


# ─── Application ───

class LaNieveApp(MDApp):
    def build(self):
        apply_theme(self)
        Builder.load_string(KV_ROOT)

        sm = ScreenManager()
        sm.add_widget(LicenseScreen())
        sm.add_widget(MainScreen())
        return sm

    def on_start(self):
        conn = get_connection()
        initialize_db(conn)
        conn.close()

        db = _get_db()
        cats = db.execute("SELECT COUNT(*) as c FROM Categories").fetchone()
        if cats["c"] == 0:
            create_category("General")

        if not self._check_license():
            self.root.current = "license"
        else:
            self.root.current = "main"
            Clock.schedule_once(lambda dt: self.switch_screen("products"), 0.1)

    def _check_license(self):
        db = _get_db()
        last_code = db.execute(
            "SELECT Value FROM AppSettings WHERE Key = 'LicenseLastCode'"
        ).fetchone()
        last_verified = db.execute(
            "SELECT Value FROM AppSettings WHERE Key = 'LicenseLastVerified'"
        ).fetchone()
        if not last_code or not last_verified:
            return False
        try:
            verified_date = datetime.fromisoformat(last_verified["Value"])
            return (datetime.now() - verified_date).days < 30
        except Exception:
            return False

    def activate_license(self):
        license_screen = self.root.get_screen("license")
        code = license_screen.ids.license_code.text.strip()
        valid, error, user_id = verify_code(code)
        if not valid:
            license_screen.ids.license_error.text = error or "Código inválido."
            return

        db = _get_db()
        saved_user_id = db.execute(
            "SELECT Value FROM AppSettings WHERE Key = 'LicenseUserId'"
        ).fetchone()

        if not saved_user_id:
            db.execute("INSERT OR REPLACE INTO AppSettings (Key, Value) VALUES ('LicenseUserId', ?)", (user_id,))
            db.execute("INSERT OR REPLACE INTO AppSettings (Key, Value) VALUES ('LicenseLastCode', ?)", (code,))
            db.execute("INSERT OR REPLACE INTO AppSettings (Key, Value) VALUES ('LicenseLastVerified', ?)", (datetime.now().isoformat(),))
            db.commit()
            self.root.current = "main"
            Clock.schedule_once(lambda dt: self.switch_screen("products"), 0.1)
            return

        if saved_user_id["Value"] != user_id:
            license_screen.ids.license_error.text = "El ID de usuario no coincide con el registrado."
            return

        saved_code = db.execute(
            "SELECT Value FROM AppSettings WHERE Key = 'LicenseLastCode'"
        ).fetchone()
        if saved_code and saved_code["Value"]:
            expected_first8 = compute_next_code(saved_code["Value"])[:8]
            incoming_first8 = code[:8]
            if incoming_first8 != expected_first8:
                license_screen.ids.license_error.text = "Código de renovación incorrecto."
                return

        db.execute("UPDATE AppSettings SET Value = ? WHERE Key = 'LicenseLastCode'", (code,))
        db.execute("UPDATE AppSettings SET Value = ? WHERE Key = 'LicenseLastVerified'", (datetime.now().isoformat(),))
        db.commit()
        self.root.current = "main"
        Clock.schedule_once(lambda dt: self.switch_screen("products"), 0.1)

    def switch_screen(self, name):
        main = self.root.get_screen("main")
        main.ids.screen_manager.current = name
        main.ids.nav_drawer.set_state("close")
        if name == "products":
            self.load_products()
        elif name == "pos":
            self.load_pos()
        elif name == "inventory":
            self.load_inventory()

    # ─── Products ───

    def load_products(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("products")
        search = screen.ids.search_field.text
        products = get_all_products(search=search if search else None)
        data = []
        for p in products:
            data.append({
                "product_id": p.id,
                "sku": p.sku,
                "name": p.name,
                "category": p.category_name,
                "price": format_currency(p.sale_price),
                "stock": str(p.stock_quantity),
            })
        screen.ids.products_list.data = data

    def filter_products(self, *_):
        self.load_products()

    def show_product_dialog(self):
        scroll = ScrollView(size_hint=(1, None), height=dp(320))
        content = MDBoxLayout(orientation="vertical", spacing=16, padding=dp(8), adaptive_height=True)
        fields = {
            "sku": MDTextField(hint_text="SKU", id="sku", size_hint_y=None, height=dp(40)),
            "name": MDTextField(hint_text="Nombre", id="name", size_hint_y=None, height=dp(40)),
            "sale_price": MDTextField(hint_text="Precio venta", input_filter="float", id="sale_price", size_hint_y=None, height=dp(40)),
            "cost_price": MDTextField(hint_text="Costo", input_filter="float", id="cost_price", size_hint_y=None, height=dp(40)),
            "stock": MDTextField(hint_text="Stock inicial", input_filter="int", id="stock", size_hint_y=None, height=dp(40)),
        }
        for w in fields.values():
            content.add_widget(w)
        scroll.add_widget(content)

        dialog = MDDialog(
            title="Nuevo producto",
            type="custom",
            content_cls=scroll,
            buttons=[
                MDRaisedButton(text="Guardar", on_release=lambda x: self._save_new_product(dialog, fields)),
            ],
        )
        dialog.open()

    def _save_new_product(self, dialog, fields):
        try:
            stock_qty = int(fields["stock"].text or 0)
            req = SaveProductRequest(
                sku=fields["sku"].text,
                name=fields["name"].text,
                sale_price=float(fields["sale_price"].text or 0),
                cost_price=float(fields["cost_price"].text or 0),
                category_id=1,
                stock_quantity=stock_qty,
                min_stock=5,
                is_active=True,
            )
            product = save_product(req)
            if stock_qty > 0:
                register_movement(product.id, "Entrada", stock_qty)
            dialog.dismiss()
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    def edit_product(self, product_id):
        p = get_product_by_id(product_id)
        if not p:
            return
        scroll = ScrollView(size_hint=(1, None), height=dp(240))
        content = MDBoxLayout(orientation="vertical", spacing=16, padding=dp(8), adaptive_height=True)
        fields = {
            "sale_price": MDTextField(hint_text="Precio venta", text=str(p.sale_price), input_filter="float", size_hint_y=None, height=dp(40)),
            "cost_price": MDTextField(hint_text="Costo", text=str(p.cost_price), input_filter="float", size_hint_y=None, height=dp(40)),
            "stock": MDTextField(hint_text="Stock", text=str(p.stock_quantity), input_filter="int", size_hint_y=None, height=dp(40)),
        }
        for w in fields.values():
            content.add_widget(w)
        scroll.add_widget(content)

        dialog = MDDialog(
            title=f"Editar {p.name}",
            type="custom",
            content_cls=scroll,
            buttons=[
                MDRaisedButton(text="Guardar", on_release=lambda x: self._save_edit_product(p, fields, dialog)),
                MDRaisedButton(text="Eliminar", on_release=lambda x: self._delete_product(p, dialog)),
            ],
        )
        dialog.open()

    def _save_edit_product(self, p, fields, dialog):
        try:
            req = SaveProductRequest(
                id=p.id,
                category_id=p.category_id,
                sku=p.sku,
                name=p.name,
                sale_price=float(fields["sale_price"].text or 0),
                cost_price=float(fields["cost_price"].text or 0),
                stock_quantity=int(fields["stock"].text or 0),
                min_stock=p.min_stock,
                is_active=p.is_active,
                image_path=p.image_path,
            )
            save_product(req)
            dialog.dismiss()
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    def _delete_product(self, p, dialog):
        try:
            delete_product(p.id)
            dialog.dismiss()
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    def show_category_dialog(self):
        field = MDTextField(hint_text="Nombre", id="cat_name")
        content = MDBoxLayout(orientation="vertical", spacing=12, adaptive_height=True)
        content.add_widget(field)
        dialog = MDDialog(
            title="Nueva categoría",
            type="custom",
            content_cls=content,
            buttons=[
                MDRaisedButton(text="Guardar", on_release=lambda x: self._save_category(field, dialog))
            ],
        )
        dialog.open()

    def _save_category(self, field, dialog):
        try:
            create_category(field.text)
            dialog.dismiss()
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    # ─── POS ───

    def load_pos(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        screen.ids.cuadre_date.text = datetime.now().strftime("%d/%m/%Y")
        summary = get_sales_summary()
        screen.ids.daily_revenue.text = format_currency(summary.daily_revenue)
        screen.ids.daily_profit.text = f"Gan: {format_currency(summary.daily_profit)}"
        screen.ids.monthly_revenue.text = format_currency(summary.monthly_revenue)
        screen.ids.monthly_profit.text = f"Gan: {format_currency(summary.monthly_profit)}"
        self.reload_closure()

    def reload_closure(self, *_args):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        search = screen.ids.pos_search.text
        products = get_all_products(search=search if search else None, for_sale_only=True)
        data = []
        for p in products:
            data.append({
                "product_id": p.id,
                "product_name": p.name,
                "sale_price": p.sale_price,
                "cost_price": p.cost_price,
                "initial_stock": p.stock_quantity,
                "surplus_stock": p.stock_quantity,
                "sold": 0,
                "revenue": 0.0,
            })
        screen.ids.closure_list.data = data
        self.update_payment()

    def update_payment(self, *_args):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        total_revenue = 0.0
        total_profit = 0.0
        for item in screen.ids.closure_list.data:
            sold = item["initial_stock"] - item["surplus_stock"]
            if sold > 0:
                total_revenue += sold * item["sale_price"]
                total_profit += sold * (item["sale_price"] - item["cost_price"])
        screen.ids.total_income.text = format_currency(total_revenue)
        screen.ids.total_profit_pos.text = format_currency(total_profit)

    def update_surplus(self, root, text):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        try:
            surplus = int(text or 0)
        except ValueError:
            surplus = 0
        initial = root.initial_stock
        root.surplus_stock = max(0, min(initial, surplus))
        root.sold = initial - root.surplus_stock
        root.revenue = root.sold * root.sale_price
        # sync to RecycleView data
        for d in screen.ids.closure_list.data:
            if d["product_id"] == root.product_id:
                d["surplus_stock"] = root.surplus_stock
                d["sold"] = root.sold
                d["revenue"] = root.revenue
                break
        self.update_payment()

    def register_closure(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        items = []
        for item in screen.ids.closure_list.data:
            sold = item["initial_stock"] - item["surplus_stock"]
            if sold > 0:
                items.append(CartItemDto(
                    product_id=item["product_id"],
                    name=item["product_name"],
                    quantity=sold,
                    unit_price=item["sale_price"],
                    unit_cost=item["cost_price"],
                ))
        if not items:
            self.show_error("No hay productos con ventas que registrar.")
            return
        try:
            result = complete_sale(items)
            for item in screen.ids.closure_list.data:
                final_stock = item["surplus_stock"]
                if final_stock >= 0:
                    update_product_stock(item["product_id"], final_stock)
            self.show_info(
                f"Cierre registrado — {format_currency(result.total)} "
                f"| Gan: {format_currency(result.total_profit)}"
            )
            self.load_pos()
        except Exception as e:
            self.show_error(str(e))

    # ─── Inventory ───

    def load_inventory(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("inventory")
        now = datetime.now()
        screen.ids.inv_date.text = now.strftime("%d/%m/%Y")
        comparison = get_comparison()
        screen.ids.inv_today_profit.text = format_currency(comparison.today_profit)
        screen.ids.inv_month_profit.text = format_currency(comparison.month_profit)

        all_products = get_all_products()
        total_investment = sum(p.cost_price * p.stock_quantity for p in all_products)
        screen.ids.inv_total_investment.text = format_currency(total_investment)

        movements = get_recent_movements(30)
        screen.ids.movement_list.data = [
            {
                "date": m.created_at[:10] if m.created_at else "",
                "product": m.product_name,
                "mtype": m.type,
                "qty": m.quantity,
            }
            for m in movements
        ]

        now = datetime.now()
        start_of_month = now.replace(day=1, hour=0, minute=0, second=0, microsecond=0)
        top_month = get_top_selling(start_of_month.strftime("%Y-%m-%d"))
        screen.ids.top_list.data = [
            {
                "name": t.product_name,
                "qty": str(t.total_quantity_sold),
                "revenue": format_currency(t.total_revenue),
            }
            for t in top_month
        ]

    def register_movement(self, mtype):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("inventory")
        product_text = screen.ids.movement_product.text
        qty_text = screen.ids.movement_qty.text
        if not product_text or not qty_text:
            return
        try:
            qty = int(qty_text)
            products = get_all_products(search=product_text, for_sale_only=False)
            if not products:
                self.show_error("Producto no encontrado.")
                return
            register_movement(products[0].id, mtype, qty)
            self.load_inventory()
            screen.ids.movement_product.text = ""
            screen.ids.movement_qty.text = ""
        except Exception as e:
            self.show_error(str(e))

    def export_data(self):
        try:
            export_backup()
            self.show_info("Respaldo exportado correctamente.")
        except Exception as e:
            self.show_error(str(e))

    def import_data(self):
        try:
            import_backup()
            self.show_info("Respaldo importado correctamente.")
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    def confirm_reset_data(self):
        dialog = MDDialog(
            title="Restablecer datos",
            text="¿Está seguro? Se eliminarán todos los productos, movimientos y ventas. Esta acción no se puede deshacer.",
            buttons=[
                MDRaisedButton(text="Cancelar", on_release=lambda x: dialog.dismiss()),
                MDRaisedButton(text="Restablecer", md_bg_color="#D32F2F", on_release=lambda x: self._do_reset_data(dialog)),
            ],
        )
        dialog.open()

    def _do_reset_data(self, dialog):
        dialog.dismiss()
        try:
            reset_all_data()
            self.show_info("Datos restablecidos correctamente.")
            self.load_products()
        except Exception as e:
            self.show_error(str(e))

    # ─── Calculator ───

    def calc_input(self, char):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        display = screen.ids.calc_display
        current = display.text if display.text != "0" else ""
        display.text = current + char

    def calc_clear(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        screen.ids.calc_display.text = "0"

    def calc_equals(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        display = screen.ids.calc_display
        try:
            result = eval(display.text)
            display.text = str(result)
        except Exception:
            display.text = "Error"

    def calc_use_cash(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        try:
            val = float(screen.ids.calc_display.text)
            current = float(screen.ids.cash_amount.text or 0)
            screen.ids.cash_amount.text = str(current + val)
            self.update_payment()
        except Exception:
            pass

    def calc_use_digital(self):
        main = self.root.get_screen("main")
        screen = main.ids.screen_manager.get_screen("pos")
        try:
            val = float(screen.ids.calc_display.text)
            current = float(screen.ids.digital_amount.text or 0)
            screen.ids.digital_amount.text = str(current + val)
            self.update_payment()
        except Exception:
            pass

    # ─── Dialogs ───

    def show_error(self, message):
        dialog = MDDialog(
            title="Error",
            text=message,
            buttons=[MDRaisedButton(text="OK", on_release=lambda x: dialog.dismiss())]
        )
        dialog.open()

    def show_info(self, message):
        dialog = MDDialog(
            title="Información",
            text=message,
            buttons=[MDRaisedButton(text="OK", on_release=lambda x: dialog.dismiss())]
        )
        dialog.open()


if __name__ == "__main__":
    LaNieveApp().run()