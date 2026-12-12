# -*- coding: utf-8 -*-
import re, sys
from docx import Document

path = r"C:\Users\strey\Desktop\Практика\Звіт\Звіт_з_виробничої_практики.docx"
doc = Document(path)

bad_chars = "—–()[]«»"
problems = []
texts = []

for i, par in enumerate(doc.paragraphs):
    texts.append(par.text)
    for ch in bad_chars:
        if ch in par.text:
            problems.append((f"para {i}", ch, par.text[:120]))
            break

for ti, table in enumerate(doc.tables):
    for ri, row in enumerate(table.rows):
        for ci, cell in enumerate(row.cells):
            texts.append(cell.text)
            for ch in bad_chars:
                if ch in cell.text:
                    problems.append((f"table {ti} r{ri} c{ci}", ch, cell.text[:120]))
                    break

words = 0
chars = 0
for t in texts:
    words += len(re.findall(r"[A-Za-zА-Яа-яІіЇїЄєҐґ0-9]+", t))
    chars += len(t)

print("paragraphs:", len(doc.paragraphs))
print("tables:", len(doc.tables))
print("images:", len(doc.inline_shapes))
print("words:", words)
print("chars:", chars)
print("forbidden problems:", len(problems))
for pr in problems[:40]:
    print("  ", pr)
