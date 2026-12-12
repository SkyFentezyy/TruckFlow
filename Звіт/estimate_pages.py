# -*- coding: utf-8 -*-
import re
from docx import Document
from docx.table import Table
from docx.text.paragraph import Paragraph
from PIL import ImageFont

path = r"C:\Users\strey\Desktop\Практика\Звіт\Звіт_з_виробничої_практики.docx"
doc = Document(path)
PAGE_H = 257.0
TEXT_W = 165.0
FONTS = {}


def font(size):
    key = round(size * 96 / 72)
    if key not in FONTS:
        FONTS[key] = ImageFont.truetype("C:/Windows/Fonts/times.ttf", key)
    return FONTS[key]


def wrap_lines(text, width_mm, size_pt):
    f = font(size_pt)
    limit = width_mm * 96 / 25.4
    total = 0
    for part in str(text).split("\n"):
        if not part:
            total += 1
            continue
        words = part.split(" ")
        line = ""
        n = 1
        for w in words:
            cand = w if not line else line + " " + w
            if f.getlength(cand) <= limit:
                line = cand
            else:
                if line:
                    n += 1
                    line = w
                else:
                    n += 1
        total += n
    return total


def para_height(par):
    size = 14
    for r in par.runs:
        if r.font.size:
            size = r.font.size.pt
            break
    spacing = par.paragraph_format.line_spacing or 1.0
    line_h = size * 1.15 * spacing * 0.3528
    if not par.text.strip():
        return line_h
    indent = 12.5 if par.paragraph_format.first_line_indent else 0
    n = wrap_lines(par.text, TEXT_W - indent, size)
    return n * line_h + 1


def table_height(table):
    widths = [c.width.mm if c.width else 30 for c in table.columns]
    h = 0
    for row in table.rows:
        rh = 0
        for i, cell in enumerate(row.cells):
            size = 10
            for p in cell.paragraphs:
                for r in p.runs:
                    if r.font.size:
                        size = r.font.size.pt
                        break
                break
            n = wrap_lines(cell.text, widths[i] - 5, size)
            rh = max(rh, n * size * 1.15 * 0.3528 + 3.0)
        h += rh
    return h + 2


pages = 1
y = 0.0
report = []
cur = "Титульна сторінка"
start_page = 1
cur_h = 0.0

body = doc.element.body
for child in body.iterchildren():
    if child.tag.endswith("}p"):
        par = Paragraph(child, doc)
        pb = bool(par.paragraph_format.page_break_before)
        if pb:
            report.append((cur, start_page, pages, cur_h / PAGE_H))
            pages += 1
            y = 0.0
            cur_h = 0.0
            start_page = pages
            cur = "порожньо"
        h = para_height(par)
        if par.style.name == "Heading 1":
            cur = par.text
            start_page = pages
            cur_h = 0.0
        if child.findall(".//{http://schemas.openxmlformats.org/drawingml/2006/main}blip"):
            h = 108.0
            if y + h > PAGE_H:
                pages += 1
                y = 0.0
        remaining = h
        while remaining > 0:
            space = PAGE_H - y
            if space <= 1:
                pages += 1
                y = 0.0
                space = PAGE_H
            take = min(remaining, space)
            y += take
            remaining -= take
            if remaining > 0:
                pages += 1
                y = 0.0
        cur_h += h
    elif child.tag.endswith("}tbl"):
        table = Table(child, doc)
        widths = [c.width.mm if c.width else 30 for c in table.columns]
        for row in table.rows:
            rh = 0
            for i, cell in enumerate(row.cells):
                size = 10
                for pp in cell.paragraphs:
                    for r in pp.runs:
                        if r.font.size:
                            size = r.font.size.pt
                            break
                    break
                n = wrap_lines(cell.text, widths[i] - 5, size)
                rh = max(rh, n * size * 1.15 * 0.3528 + 3.0)
            if y + rh > PAGE_H:
                pages += 1
                y = 0.0
            y += rh
            cur_h += rh

report.append((cur, start_page, pages, cur_h / PAGE_H))
print("PAGES:", pages)
print()
for name, sp, ep, frac in report:
    if name == "порожньо":
        continue
    print(f"p{sp:>2}-{ep:<2} {frac:4.2f}  {name[:70]}")
