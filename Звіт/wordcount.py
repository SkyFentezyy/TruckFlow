# -*- coding: utf-8 -*-
import re
from docx import Document
from docx.table import Table
from docx.text.paragraph import Paragraph

path = r"C:\Users\strey\Desktop\Практика\Звіт\Звіт_з_виробничої_практики.docx"
doc = Document(path)
cur = "cover"
counts = {}
order = []
for child in doc.element.body.iterchildren():
    if child.tag.endswith("}p"):
        par = Paragraph(child, doc)
        if par.style.name == "Heading 1":
            cur = par.text
            if cur not in counts:
                counts[cur] = [0, 0]
                order.append(cur)
        if cur not in counts:
            counts[cur] = [0, 0]
            order.append(cur)
        counts[cur][0] += len(par.text.split())
        counts[cur][1] += len(par.text)
    elif child.tag.endswith("}tbl"):
        if cur not in counts:
            counts[cur] = [0, 0]
            order.append(cur)
        t = Table(child, doc)
        for row in t.rows:
            for cell in row.cells:
                counts[cur][0] += len(cell.text.split())
                counts[cur][1] += len(cell.text)

for k in order:
    print(f"{counts[k][0]:5} words {counts[k][1]:6} chars  {k[:60]}")
