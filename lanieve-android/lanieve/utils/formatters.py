"""Utilities for formatting currency and dates."""

import locale

try:
    locale.setlocale(locale.LC_ALL, "es_ES.UTF-8")
except Exception:
    pass


def format_currency(value: float) -> str:
    return f"${value:,.0f}"


def format_date_spanish(dt) -> str:
    from datetime import datetime
    if isinstance(dt, str):
        from datetime import datetime
        dt = dt[:10]
        parts = dt.split("-")
        dt = datetime(int(parts[0]), int(parts[1]), int(parts[2]))

    dias = ["lunes", "martes", "miércoles", "jueves", "viernes", "sábado", "domingo"]
    meses = ["enero", "febrero", "marzo", "abril", "mayo", "junio",
             "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"]
    return f"{dias[dt.weekday()]} {dt.day} de {meses[dt.month - 1]} {dt.year}"