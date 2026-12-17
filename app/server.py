"""A one-page task list backed by Postgres."""

import os
import time

import psycopg
from flask import Flask, abort, redirect, render_template, request, url_for
from psycopg.rows import dict_row

DATABASE_URL = os.environ.get(
    "DATABASE_URL", "postgresql://app:app@localhost:5432/appstate"
)

app = Flask(__name__)


def connect():
    return psycopg.connect(DATABASE_URL, row_factory=dict_row)


def wait_for_db():
    for _ in range(30):
        try:
            with psycopg.connect(DATABASE_URL) as conn:
                conn.execute("SELECT 1")
            return
        except psycopg.OperationalError:
            time.sleep(1)
    raise SystemExit(f"Postgres did not become ready at {DATABASE_URL}")


@app.get("/health")
def health():
    with connect() as conn:
        count = conn.execute("SELECT COUNT(*) AS n FROM tasks").fetchone()["n"]
    return {"ok": True, "tasks": count}


@app.get("/")
def index():
    with connect() as conn:
        tasks = conn.execute(
            "SELECT id, title, done FROM tasks ORDER BY done, id"
        ).fetchall()
    return render_template("index.html", tasks=tasks)


@app.post("/tasks")
def create_task():
    title = (request.form.get("title") or "").strip()
    if not title:
        abort(400)
    with connect() as conn:
        conn.execute("INSERT INTO tasks (title) VALUES (%s)", (title,))
        conn.commit()
    return redirect(url_for("index"))


@app.post("/tasks/<int:task_id>/toggle")
def toggle_task(task_id):
    with connect() as conn:
        row = conn.execute(
            "UPDATE tasks SET done = NOT done WHERE id = %s RETURNING id",
            (task_id,),
        ).fetchone()
        if row is None:
            abort(404)
        conn.commit()
    return redirect(url_for("index"))


@app.post("/tasks/<int:task_id>/delete")
def delete_task(task_id):
    with connect() as conn:
        row = conn.execute(
            "DELETE FROM tasks WHERE id = %s RETURNING id", (task_id,)
        ).fetchone()
        if row is None:
            abort(404)
        conn.commit()
    return redirect(url_for("index"))
