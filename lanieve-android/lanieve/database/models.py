from dataclasses import dataclass
from typing import Optional
from datetime import datetime
from enum import Enum


class StockMovementType(str, Enum):
    ENTRADA = "Entrada"
    SALIDA = "Salida"
    AJUSTE = "Ajuste"


@dataclass
class CategoryDto:
    id: int = 0
    name: str = ""


@dataclass
class ProductDto:
    id: int = 0
    category_id: int = 0
    category_name: str = ""
    sku: str = ""
    name: str = ""
    sale_price: float = 0.0
    cost_price: float = 0.0
    stock_quantity: int = 0
    min_stock: int = 0
    is_active: bool = True
    image_path: Optional[str] = None

    @property
    def is_low_stock(self) -> bool:
        return self.stock_quantity <= self.min_stock


@dataclass
class CartItemDto:
    product_id: int = 0
    name: str = ""
    sku: str = ""
    quantity: int = 0
    unit_price: float = 0.0
    unit_cost: float = 0.0
    available_stock: int = 0

    @property
    def subtotal(self) -> float:
        return self.quantity * self.unit_price


@dataclass
class SaleResultDto:
    sale_id: int = 0
    sale_number: str = ""
    total: float = 0.0
    total_profit: float = 0.0
    created_at: Optional[datetime] = None


@dataclass
class SalesSummaryDto:
    daily_revenue: float = 0.0
    daily_profit: float = 0.0
    monthly_revenue: float = 0.0
    monthly_profit: float = 0.0
    monthly_opening_profit: float = 0.0
    today: Optional[datetime] = None


@dataclass
class SalesComparisonDto:
    today_revenue: float = 0.0
    today_profit: float = 0.0
    yesterday_revenue: float = 0.0
    yesterday_profit: float = 0.0
    month_revenue: float = 0.0
    month_profit: float = 0.0
    prev_month_revenue: float = 0.0
    prev_month_profit: float = 0.0

    @property
    def revenue_day_diff(self) -> float:
        return self.today_revenue - self.yesterday_revenue

    @property
    def profit_day_diff(self) -> float:
        return self.today_profit - self.yesterday_profit

    @property
    def revenue_month_diff(self) -> float:
        return self.month_revenue - self.prev_month_revenue

    @property
    def profit_month_diff(self) -> float:
        return self.month_profit - self.prev_month_profit


@dataclass
class DailySalesDto:
    date: Optional[datetime] = None
    total_revenue: float = 0.0
    total_profit: float = 0.0
    products_sold: int = 0
    transaction_count: int = 0


@dataclass
class TopSellingProductDto:
    product_id: int = 0
    product_name: str = ""
    total_quantity_sold: int = 0
    total_revenue: float = 0.0


@dataclass
class StockMovementDto:
    id: int = 0
    product_id: int = 0
    product_name: str = ""
    type: str = ""
    quantity: int = 0
    notes: Optional[str] = None
    created_at: Optional[datetime] = None


@dataclass
class InventoryInvestmentDto:
    total_invested: float = 0.0
    total_products: int = 0


@dataclass
class ProductInvestmentDto:
    product_id: int = 0
    product_name: str = ""
    cost_price: float = 0.0
    units_to_buy: int = 0
    subtotal_cost: float = 0.0


@dataclass
class SaveProductRequest:
    id: Optional[int] = None
    category_id: int = 0
    sku: str = ""
    name: str = ""
    sale_price: float = 0.0
    cost_price: float = 0.0
    stock_quantity: int = 0
    min_stock: int = 0
    is_active: bool = True
    image_path: Optional[str] = None
    pending_image_source_path: Optional[str] = None


@dataclass
class ClosureItem:
    product_id: int = 0
    product_name: str = ""
    sale_price: float = 0.0
    cost_price: float = 0.0
    initial_stock: int = 0
    surplus_stock: int = 0

    @property
    def sold(self) -> int:
        return self.initial_stock - self.surplus_stock

    @property
    def revenue(self) -> float:
        return self.sold * self.sale_price

    @property
    def cost(self) -> float:
        return self.sold * self.cost_price

    @property
    def profit(self) -> float:
        return self.revenue - self.cost