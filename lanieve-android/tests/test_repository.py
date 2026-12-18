"""Tests for the repository layer using an in-memory SQLite database."""

import os
import sqlite3
from datetime import datetime
from pathlib import Path

import pytest

# Override connection module before importing repository
import lanieve.database.connection as conn_mod

TEST_DB_PATH = Path("/tmp/lanieve_test.data")


def _test_get_db_path():
    return str(TEST_DB_PATH)


def _test_get_connection():
    conn = sqlite3.connect(str(TEST_DB_PATH))
    conn.row_factory = sqlite3.Row
    return conn


conn_mod.get_db_path = _test_get_db_path
conn_mod.get_connection = _test_get_connection

from lanieve.database.schema import initialize_db
from lanieve.database.repository import (
    get_all_categories, create_category, delete_category,
    get_all_products, get_product_by_id, save_product, delete_product,
    register_movement, get_recent_movements,
    complete_sale, get_sales_summary, get_comparison, get_top_selling,
    export_backup, import_backup, reset_all_data,
    _get_db, close_db,
)
from lanieve.database.models import (
    SaveProductRequest, CartItemDto, StockMovementType,
)


@pytest.fixture(autouse=True)
def setup_db():
    close_db()
    if TEST_DB_PATH.exists():
        TEST_DB_PATH.unlink()
    backup_file = Path("/tmp/LaNieve_backup.data")
    if backup_file.exists():
        backup_file.unlink()
    db = _get_db()
    initialize_db(db)
    db.commit()
    yield
    close_db()
    if TEST_DB_PATH.exists():
        TEST_DB_PATH.unlink()


class TestCategories:
    def test_create_and_list(self):
        cat = create_category("Test Cat")
        assert cat.id > 0
        assert cat.name == "Test Cat"
        cats = get_all_categories()
        assert len(cats) == 4
        names = [c.name for c in cats]
        assert "Test Cat" in names

    def test_create_duplicate_raises(self):
        create_category("Dupe")
        with pytest.raises(ValueError, match="Ya existe"):
            create_category("dupe")

    def test_delete_with_products_raises(self):
        cat = create_category("Has Products")
        req = SaveProductRequest(
            category_id=cat.id, sku="T1", name="Test Product",
            sale_price=10, cost_price=5, stock_quantity=10, min_stock=1,
            is_active=True,
        )
        save_product(req)
        with pytest.raises(ValueError, match="No se puede eliminar"):
            delete_category(cat.id)

    def test_delete_empty_ok(self):
        cat = create_category("Empty")
        delete_category(cat.id)
        cats = get_all_categories()
        assert len(cats) == 3
        assert all(c.name in ("Helados", "Postres", "Bebidas") for c in cats)


class TestProducts:
    def test_create_and_list(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(
            category_id=cat.id, sku="P001", name="Product One",
            sale_price=25.50, cost_price=12.00, stock_quantity=50, min_stock=5,
            is_active=True,
        )
        saved = save_product(req)
        assert saved.id > 0
        assert saved.sku == "P001"
        assert saved.name == "Product One"

        products = get_all_products()
        assert len(products) >= 1
        added = [p for p in products if p.sku == "P001"]
        assert len(added) == 1
        assert added[0].category_name == "Cat1"

    def test_update_product(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(
            category_id=cat.id, sku="P001", name="Original",
            sale_price=10, cost_price=5, stock_quantity=50, min_stock=5,
        )
        saved = save_product(req)
        req2 = SaveProductRequest(
            id=saved.id, category_id=cat.id, sku="P001", name="Updated",
            sale_price=15, cost_price=7, stock_quantity=30, min_stock=3,
            is_active=True,
        )
        updated = save_product(req2)
        assert updated.name == "Updated"
        assert updated.sale_price == 15

    def test_delete_product_cascades(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(
            category_id=cat.id, sku="P001", name="Del Me",
            sale_price=10, cost_price=5, stock_quantity=5, min_stock=1,
        )
        saved = save_product(req)
        delete_product(saved.id)
        assert get_product_by_id(saved.id) is None

    def test_search_products(self):
        cat = create_category("Cat1")
        for i in range(5):
            save_product(SaveProductRequest(
                category_id=cat.id, sku=f"SKU{i:03d}", name=f"Product {i}",
                sale_price=10+i, cost_price=5+i, stock_quantity=10, min_stock=2,
            ))
        results = get_all_products(search="Product 3")
        assert len(results) == 1
        assert results[0].sku == "SKU003"

    def test_filter_by_category(self):
        c1 = create_category("Cat A")
        c2 = create_category("Cat B")
        save_product(SaveProductRequest(category_id=c1.id, sku="A1", name="Alpha", sale_price=10, cost_price=5, stock_quantity=10, min_stock=2))
        save_product(SaveProductRequest(category_id=c2.id, sku="B1", name="Beta", sale_price=10, cost_price=5, stock_quantity=10, min_stock=2))
        cats = get_all_products(category_id=c1.id)
        assert len(cats) == 1
        assert cats[0].sku == "A1"

    def test_for_sale_only(self):
        cat = create_category("Cat1")
        save_product(SaveProductRequest(category_id=cat.id, sku="A1", name="In stock", sale_price=10, cost_price=5, stock_quantity=5, min_stock=2))
        save_product(SaveProductRequest(category_id=cat.id, sku="A2", name="Out of stock", sale_price=10, cost_price=5, stock_quantity=0, min_stock=2))
        save_product(SaveProductRequest(category_id=cat.id, sku="A3", name="Inactive", sale_price=10, cost_price=5, stock_quantity=5, min_stock=2, is_active=False))
        results = get_all_products(for_sale_only=True)
        has_a1 = any(p.sku == "A1" for p in results)
        has_a2 = any(p.sku == "A2" for p in results)
        has_a3 = any(p.sku == "A3" for p in results)
        assert has_a1
        assert not has_a2
        assert not has_a3


class TestStockMovements:
    def test_entrada_adds_stock(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(category_id=cat.id, sku="S1", name="Stock1", sale_price=10, cost_price=5, stock_quantity=10, min_stock=2)
        p = save_product(req)
        register_movement(p.id, StockMovementType.ENTRADA.value, 5)
        updated = get_product_by_id(p.id)
        assert updated.stock_quantity == 15

    def test_salida_reduces_stock(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(category_id=cat.id, sku="S1", name="Stock1", sale_price=10, cost_price=5, stock_quantity=10, min_stock=2)
        p = save_product(req)
        register_movement(p.id, StockMovementType.SALIDA.value, 3)
        updated = get_product_by_id(p.id)
        assert updated.stock_quantity == 7

    def test_salida_insufficient_raises(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(category_id=cat.id, sku="S1", name="Stock1", sale_price=10, cost_price=5, stock_quantity=2, min_stock=2)
        p = save_product(req)
        with pytest.raises(ValueError, match="Stock insuficiente"):
            register_movement(p.id, StockMovementType.SALIDA.value, 5)

    def test_recent_movements(self):
        cat = create_category("Cat1")
        req = SaveProductRequest(category_id=cat.id, sku="S1", name="Movements Test", sale_price=10, cost_price=5, stock_quantity=10, min_stock=2)
        p = save_product(req)
        register_movement(p.id, StockMovementType.ENTRADA.value, 5)
        register_movement(p.id, StockMovementType.SALIDA.value, 3)
        movements = get_recent_movements(10)
        assert len(movements) == 2
        assert movements[0].product_name == "Movements Test"


class TestSales:
    def _setup_product(self, cat, sku="P1", name="Prod", stock=50, sale_price=20, cost_price=10, sale=None, cost=None):
        if sale is not None:
            sale_price = sale
        if cost is not None:
            cost_price = cost
        req = SaveProductRequest(category_id=cat.id, sku=sku, name=name, sale_price=sale_price, cost_price=cost_price, stock_quantity=stock, min_stock=2)
        return save_product(req)

    def test_complete_sale_updates_stock_and_creates_sale(self):
        cat = create_category("Sales Cat")
        p = self._setup_product(cat)
        items = [CartItemDto(product_id=p.id, name=p.name, quantity=3, unit_price=p.sale_price, unit_cost=p.cost_price)]
        result = complete_sale(items)
        assert result.sale_id > 0
        assert result.total == 60.0
        assert result.total_profit == 30.0
        updated = get_product_by_id(p.id)
        assert updated.stock_quantity == 47

    def test_insufficient_stock_raises(self):
        cat = create_category("Sales Cat")
        p = self._setup_product(cat, stock=2)
        items = [CartItemDto(product_id=p.id, name=p.name, quantity=5, unit_price=p.sale_price, unit_cost=p.cost_price)]
        with pytest.raises(ValueError, match="Stock insuficiente"):
            complete_sale(items)

    def test_sales_summary(self):
        cat = create_category("Summary Cat")
        p = self._setup_product(cat)
        items = [CartItemDto(product_id=p.id, name=p.name, quantity=2, unit_price=p.sale_price, unit_cost=p.cost_price)]
        complete_sale(items)
        summary = get_sales_summary()
        assert summary.daily_revenue == 40.0
        assert summary.daily_profit == 20.0

    def test_top_selling(self):
        cat = create_category("Top Cat")
        p1 = self._setup_product(cat, sku="TOP1", name="Top Seller", stock=100, sale=10, cost=5)
        p2 = self._setup_product(cat, sku="TOP2", name="Regular", stock=100, sale=10, cost=5)
        for _ in range(3):
            complete_sale([CartItemDto(product_id=p1.id, name=p1.name, quantity=5, unit_price=p1.sale_price, unit_cost=p1.cost_price)])
        complete_sale([CartItemDto(product_id=p2.id, name=p2.name, quantity=1, unit_price=p2.sale_price, unit_cost=p2.cost_price)])
        today = datetime.now().strftime("%Y-%m-%d")
        top = get_top_selling(today)
        assert len(top) >= 2
        assert top[0].product_name == "Top Seller"

    def test_sale_number_generation(self):
        cat = create_category("Sales Cat")
        p = self._setup_product(cat)
        items = [CartItemDto(product_id=p.id, name=p.name, quantity=1, unit_price=p.sale_price, unit_cost=p.cost_price)]
        r1 = complete_sale(items)
        r2 = complete_sale(items)
        today = datetime.now().strftime("%Y%m%d")
        assert r1.sale_number == f"V-{today}-0001"
        assert r2.sale_number == f"V-{today}-0002"


class TestBackup:
    def test_export_import(self):
        cat = create_category("Backup Cat")
        save_product(SaveProductRequest(category_id=cat.id, sku="B1", name="Backup Test", sale_price=10, cost_price=5, stock_quantity=5, min_stock=2))
        export_backup()
        save_product(SaveProductRequest(category_id=cat.id, sku="B2", name="After Backup", sale_price=10, cost_price=5, stock_quantity=5, min_stock=2))
        assert len(get_all_products()) >= 2
        import_backup()
        products = get_all_products()
        b1 = [p for p in products if p.sku == "B1"]
        b2 = [p for p in products if p.sku == "B2"]
        assert len(b1) >= 1
        assert len(b2) == 0