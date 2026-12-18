import sqlite3
import os
from pathlib import Path
from kivy.app import App


def get_db_path() -> str:
    folder = os.environ.get("LANIEVE_DB_DIR")
    if folder:
        path = Path(folder) / "lanieve.data"
    else:
        try:
            app = App.get_running_app()
            if app and hasattr(app, "user_data_dir"):
                path = Path(str(app.user_data_dir)) / "lanieve.data"
            else:
                path = Path.home() / "Documents" / "lanieve.data"
        except Exception:
            path = Path.home() / "Documents" / "lanieve.data"
    path.parent.mkdir(parents=True, exist_ok=True)
    return str(path)


def get_connection() -> sqlite3.Connection:
    db_path = get_db_path()
    conn = sqlite3.connect(db_path, check_same_thread=False)
    conn.row_factory = sqlite3.Row
    conn.execute("PRAGMA journal_mode=WAL")
    conn.execute("PRAGMA foreign_keys=ON")
    return conn