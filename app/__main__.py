import os

from app.server import app, wait_for_db

if __name__ == "__main__":
    wait_for_db()
    app.run(
        host="127.0.0.1",
        port=int(os.environ.get("PORT", "5055")),
        debug=True,
    )
