# -*- coding: utf-8 -*-
"""Ve anh ERD schema org tu danh sach cot that.

Nguon: docs/erd/columns.txt (INFORMATION_SCHEMA.COLUMNS) va sys.foreign_keys.
Chay lai: py -3.12 docs/erd/render_erd.py
Khong ve tay tu tri nho — sua cot thi sua o day roi chay lai.
"""
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, Rectangle

OUT = Path(__file__).with_name("erd-org-tuan2.png")

NAVY = "#1F4E79"
BORDER = "#9DB3CC"
STRIPE = "#F2F6FB"
INK = "#1B2A3A"
GREY = "#6B7B8C"
PK = "#B8860B"
FK = "#1E7B34"
UQ = "#5B6B7C"

W = 3.5          # be rong bang
HEADER = 0.46    # chieu cao thanh ten bang
ROWH = 0.40      # chieu cao mot dong cot

# (x, y dinh tren) va danh sach cot: (ten, kieu, nhan)
TABLES = {
    "departments": ((0.15, 10.60), [
        ("id", "uniqueidentifier", "PK"),
        ("code", "nvarchar(20)", "UQ"),
        ("name", "nvarchar(120)", ""),
        ("is_active", "bit", ""),
    ]),
    "employees": ((4.05, 10.60), [
        ("id", "uniqueidentifier", "PK"),
        ("code", "nvarchar(20)", "UQ"),
        ("full_name", "nvarchar(200)", ""),
        ("department_id", "uniqueidentifier", "FK"),
        ("position_name", "nvarchar(120)", ""),
        ("is_active", "bit", ""),
        ("joined_date", "date", ""),
    ]),
    "skills": ((7.95, 10.60), [
        ("id", "uniqueidentifier", "PK"),
        ("name", "nvarchar(80)", "UQ"),
    ]),
    "employee_skills": ((7.95, 8.60), [
        ("employee_id", "uniqueidentifier", "PK FK"),
        ("skill_id", "uniqueidentifier", "PK FK"),
        ("level", "int", ""),
        ("years", "decimal(4,1)", ""),
        ("is_approved", "bit", ""),
    ]),
    "leave_requests": ((4.05, 6.00), [
        ("id", "uniqueidentifier", "PK"),
        ("employee_id", "uniqueidentifier", "FK"),
        ("from_date", "date", ""),
        ("to_date", "date", ""),
        ("status", "nvarchar(20)", ""),
    ]),
}

LINKS = [
    # (bang con, cot con, canh, bang cha, cot cha, canh cha, do cong)
    ("employees", "department_id", "left", "departments", "id", "right", 0.0),
    ("employee_skills", "employee_id", "left", "employees", "id", "right", -0.18),
    ("employee_skills", "skill_id", "top", "skills", "id", "bottom", 0.0),
    ("leave_requests", "employee_id", "top", "employees", "id", "bottom", 0.0),
]


def height(tbl):
    return HEADER + len(TABLES[tbl][1]) * ROWH


def row_y(tbl, col):
    top = TABLES[tbl][0][1]
    idx = [c[0] for c in TABLES[tbl][1]].index(col)
    return top - HEADER - (idx + 0.5) * ROWH


def edge(tbl, col, side):
    x0, top = TABLES[tbl][0]
    y = row_y(tbl, col) if col else top - height(tbl) / 2
    return {
        "left": (x0, y),
        "right": (x0 + W, y),
        "top": (x0 + W / 2, top),
        "bottom": (x0 + W / 2, top - height(tbl)),
    }[side]


def draw_table(ax, tbl):
    (x0, top), cols = TABLES[tbl]
    h = height(tbl)

    ax.add_patch(Rectangle((x0, top - h), W, h, facecolor="white",
                           edgecolor=BORDER, linewidth=1.1, zorder=2))
    ax.add_patch(FancyBboxPatch((x0, top - HEADER), W, HEADER,
                                boxstyle="round,pad=0,rounding_size=0.06",
                                facecolor=NAVY, edgecolor=NAVY,
                                linewidth=0, zorder=3))
    ax.text(x0 + 0.13, top - HEADER / 2, tbl, color="white", fontsize=10.5,
            fontweight="bold", va="center", ha="left", zorder=4,
            family="DejaVu Sans Mono")

    for i, (name, typ, badge) in enumerate(cols):
        y = top - HEADER - (i + 0.5) * ROWH
        if i % 2 == 1:
            ax.add_patch(Rectangle((x0, y - ROWH / 2), W, ROWH,
                                   facecolor=STRIPE, edgecolor="none", zorder=2.1))
        ax.plot([x0, x0 + W], [y - ROWH / 2, y - ROWH / 2],
                color="#E3EAF2", linewidth=0.6, zorder=2.5)
        weight = "bold" if "PK" in badge else "normal"
        ax.text(x0 + 0.13, y, name, color=INK, fontsize=8.6,
                fontweight=weight, va="center", ha="left", zorder=4,
                family="DejaVu Sans Mono")
        ax.text(x0 + W - 0.72, y, typ, color=GREY, fontsize=7.2,
                va="center", ha="right", zorder=4, family="DejaVu Sans Mono")
        if badge:
            color = PK if badge == "PK" else (FK if "FK" in badge else UQ)
            ax.text(x0 + W - 0.62, y, badge, color=color, fontsize=6.8,
                    fontweight="bold", va="center", ha="left", zorder=4)


def draw_link(ax, child, ccol, cside, parent, pcol, pside, rad):
    x1, y1 = edge(child, ccol, cside)
    x2, y2 = edge(parent, pcol, pside)
    ax.annotate("", xy=(x2, y2), xytext=(x1, y1), zorder=5,
                arrowprops=dict(arrowstyle="-|>", color=FK, linewidth=1.3,
                                shrinkA=0, shrinkB=0,
                                connectionstyle=f"arc3,rad={rad}"))
    # dau "nhieu" phia bang con: cham tron nho
    ax.plot([x1], [y1], marker="o", markersize=3.4, color=FK, zorder=6)

    # So 1 dat NGOAI hop cha, so N dat NGOAI hop con — khong de len ten cot.
    lbl = dict(color=FK, fontsize=7.5, fontweight="bold", zorder=6)
    if pside == "right":
        ax.text(x2 + 0.08, y2, "1", ha="left", va="center", **lbl)
    elif pside == "bottom":
        ax.text(x2, y2 - 0.10, "1", ha="center", va="top", **lbl)
    elif pside == "left":
        ax.text(x2 - 0.08, y2, "1", ha="right", va="center", **lbl)
    else:
        ax.text(x2, y2 + 0.10, "1", ha="center", va="bottom", **lbl)

    if cside == "left":
        ax.text(x1 - 0.08, y1, "N", ha="right", va="center", **lbl)
    elif cside == "top":
        ax.text(x1, y1 + 0.10, "N", ha="center", va="bottom", **lbl)
    elif cside == "right":
        ax.text(x1 + 0.08, y1, "N", ha="left", va="center", **lbl)
    else:
        ax.text(x1, y1 - 0.10, "N", ha="center", va="top", **lbl)


def draw_legend(ax):
    x0, y0 = 0.15, 3.50
    w, h = 3.5, 2.36
    ax.add_patch(FancyBboxPatch((x0, y0), w, h,
                                boxstyle="round,pad=0.04,rounding_size=0.08",
                                facecolor="#FBFCFE", edgecolor=BORDER,
                                linewidth=1.0, zorder=2))
    ax.text(x0 + 0.16, y0 + h - 0.28, "KHÓA NGOẠI", color=NAVY, fontsize=9,
            fontweight="bold", va="center", ha="left")

    rows = [
        ("employees.department_id", "departments.id"),
        ("employee_skills.employee_id", "employees.id"),
        ("employee_skills.skill_id", "skills.id"),
        ("leave_requests.employee_id", "employees.id"),
    ]
    for i, (a, b) in enumerate(rows):
        y = y0 + h - 0.62 - i * 0.34
        ax.text(x0 + 0.16, y, a, color=INK, fontsize=7.4, va="center",
                ha="left", family="DejaVu Sans Mono")
        ax.text(x0 + w - 0.16, y, "→ " + b, color=FK, fontsize=7.4,
                va="center", ha="right", family="DejaVu Sans Mono")

    ax.text(x0 + 0.16, y0 + 0.30, "PK khóa chính   UQ duy nhất   FK khóa ngoại",
            color=GREY, fontsize=7.2, va="center", ha="left")
    ax.text(x0 + 0.16, y0 + 0.10, "N:1 — nhiều dòng con trỏ một dòng cha",
            color=GREY, fontsize=7.2, va="center", ha="left")


def main():
    fig, ax = plt.subplots(figsize=(11.7, 8.4), dpi=170)
    ax.set_xlim(-0.05, 11.60)
    ax.set_ylim(3.20, 11.30)
    ax.set_aspect("equal")
    ax.axis("off")
    fig.subplots_adjust(left=0.01, right=0.99, top=0.90, bottom=0.02)

    fig.text(0.5, 0.965, "SƠ ĐỒ QUAN HỆ THỰC THỂ — SCHEMA org", ha="center",
             va="center", fontsize=15, fontweight="bold", color=NAVY)
    fig.text(0.5, 0.928, "hrms · database hrms · xuất ngày 30/11/2026 · "
             "5 bảng, 4 khóa ngoại", ha="center", va="center",
             fontsize=9.5, color=GREY)

    for tbl in TABLES:
        draw_table(ax, tbl)
    for child, ccol, cside, parent, pcol, pside, rad in LINKS:
        draw_link(ax, child, ccol, cside, parent, pcol, pside, rad)
    draw_legend(ax)

    fig.savefig(OUT, facecolor="white")
    print("SAVED:", OUT, OUT.stat().st_size)


if __name__ == "__main__":
    main()
