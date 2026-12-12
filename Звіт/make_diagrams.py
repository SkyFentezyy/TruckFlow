# -*- coding: utf-8 -*-
import os, math
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "images")
os.makedirs(OUT, exist_ok=True)

AR = "C:/Windows/Fonts/arial.ttf"
ARB = "C:/Windows/Fonts/arialbd.ttf"


def F(size, bold=False):
    return ImageFont.truetype(ARB if bold else AR, size)


def txt(d, xy, s, f, fill="black", anchor="mm"):
    d.text(xy, s, font=f, fill=fill, anchor=anchor)


def arrow(d, p1, p2, width=3, dashed=False, head=16, color="black"):
    x1, y1 = p1
    x2, y2 = p2
    ang = math.atan2(y2 - y1, x2 - x1)
    bx = x2 - head * 0.9 * math.cos(ang)
    by = y2 - head * 0.9 * math.sin(ang)
    if dashed:
        total = math.hypot(x2 - x1, y2 - y1)
        step = 14
        n = max(1, int(total // step))
        for i in range(n):
            if i % 2 == 0:
                t1 = i / n
                t2 = min(1.0, (i + 1) / n)
                d.line([x1 + (bx - x1) * t1, y1 + (by - y1) * t1,
                        x1 + (bx - x1) * t2, y1 + (by - y1) * t2], fill=color, width=width)
    else:
        d.line([x1, y1, bx, by], fill=color, width=width)
    d.polygon([(x2, y2),
               (x2 - head * math.cos(ang - 0.42), y2 - head * math.sin(ang - 0.42)),
               (x2 - head * math.cos(ang + 0.42), y2 - head * math.sin(ang + 0.42))],
              fill=color)


def polyline(d, pts, width=3):
    d.line(pts, fill="black", width=width, joint="curve")


def actor(d, cx, cy, name, f):
    r = 17
    d.ellipse([cx - r, cy - 62 - r, cx + r, cy - 62 + r], outline="black", width=3, fill="white")
    d.line([cx, cy - 45, cx, cy + 8], fill="black", width=3)
    d.line([cx - 36, cy - 22, cx + 36, cy - 22], fill="black", width=3)
    d.line([cx, cy + 8, cx - 30, cy + 58], fill="black", width=3)
    d.line([cx, cy + 8, cx + 30, cy + 58], fill="black", width=3)
    txt(d, (cx, cy + 88), name, f, anchor="mm")


def usecase():
    W, H = 1600, 1005
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_title = F(36, True)
    f_uc = F(26)
    f_actor = F(28, True)
    f_lbl = F(24, True)

    d.rectangle([430, 60, 1170, 990], outline="black", width=4)
    txt(d, (800, 105), "TruckFlow", f_title, anchor="mm")

    ovals = [
        (190, "Увійти в систему"),
        (278, "Вести замовлення"),
        (366, "Розрахувати рейс"),
        (454, "Керувати клієнтами"),
        (542, "Керувати автопарком"),
        (630, "Завантажити документи"),
        (718, "Переглянути звіти"),
        (806, "Керувати користувачами"),
        (894, "Оновити статус рейсу"),
    ]
    pos = {name: (800, y) for y, name in ovals}

    actors = {
        "Диспетчер": (170, 250),
        "Логіст": (170, 520),
        "Адміністратор": (170, 790),
        "Водій": (1430, 520),
    }

    links = [
        ("Диспетчер", "Увійти в систему"),
        ("Диспетчер", "Вести замовлення"),
        ("Диспетчер", "Розрахувати рейс"),
        ("Диспетчер", "Керувати клієнтами"),
        ("Логіст", "Вести замовлення"),
        ("Логіст", "Керувати автопарком"),
        ("Логіст", "Завантажити документи"),
        ("Логіст", "Переглянути звіти"),
        ("Адміністратор", "Керувати користувачами"),
        ("Адміністратор", "Переглянути звіти"),
        ("Адміністратор", "Увійти в систему"),
        ("Водій", "Оновити статус рейсу"),
        ("Водій", "Завантажити документи"),
    ]

    for a, u in links:
        ax, ay = actors[a]
        ux, uy = pos[u]
        d.line([ax, ay - 10, ux, uy], fill="black", width=2)

    for y, name in ovals:
        d.ellipse([800 - 180, y - 38, 800 + 180, y + 38], fill="white", outline="black", width=3)
        txt(d, (800, y), name, f_uc, anchor="mm")

    for name, (x, y) in actors.items():
        actor(d, x, y, name, f_actor)

    img.save(os.path.join(OUT, "usecase.png"))


def cls_box(d, x, y, w, title, lines, fill="#dbe5f1"):
    f_t = F(28, True)
    f_b = F(22)
    h = 56 + 30 * len(lines) + 14
    d.rectangle([x, y, x + w, y + h], fill="white", outline="black", width=3)
    d.rectangle([x, y, x + w, y + 46], fill=fill, outline="black", width=3)
    txt(d, (x + w / 2, y + 23), title, f_t, anchor="mm")
    yy = y + 62
    for ln in lines:
        txt(d, (x + 14, yy), ln, f_b, anchor="lm")
        yy += 30
    return (x, y, w, h)


def cardinal(d, x, y, s, f):
    txt(d, (x, y), s, f, anchor="mm")


def class_diagram():
    W, H = 1800, 985
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_c = F(22, True)
    f_title = F(28, True)

    boxes = {}
    boxes["Company"] = cls_box(d, 620, 40, 520, "Company",
                               ["Id: Guid", "Name: string", "Phone: string",
                                "DefaultFuelPrice: decimal", "DefaultDriverPercent: decimal"])
    boxes["Client"] = cls_box(d, 60, 320, 360, "Client",
                              ["Id: Guid", "Name: string", "Email: string", "TaxId: string"])
    boxes["Driver"] = cls_box(d, 470, 320, 360, "Driver",
                              ["Id: Guid", "FullName: string", "LicenseNumber: string",
                               "IsActive: bool"])
    boxes["Vehicle"] = cls_box(d, 880, 320, 360, "Vehicle",
                               ["Id: Guid", "RegistrationNumber: string",
                                "MakeModel: string", "Mileage: decimal"])
    boxes["TransportOrder"] = cls_box(d, 1290, 320, 450, "TransportOrder",
                                      ["Id: Guid", "OrderNumber: string", "Cargo: string",
                                       "Status: OrderStatus", "Distance: decimal"])
    boxes["StoredDocument"] = cls_box(d, 60, 760, 380, "StoredDocument",
                                      ["Name: string", "Category: string",
                                       "ValidTo: DateTime?", "FilePath: string"])
    boxes["MaintenanceRecord"] = cls_box(d, 490, 760, 400, "MaintenanceRecord",
                                         ["Description: string", "ServiceDate: DateTime",
                                          "Cost: decimal", "Mileage: decimal"])
    boxes["TripTask"] = cls_box(d, 940, 760, 360, "TripTask",
                                ["Title: string", "DueDate: DateTime",
                                 "Status: TaskStatus", "Priority: TaskPriority"])
    boxes["TripCalculation"] = cls_box(d, 1350, 760, 390, "TripCalculation",
                                       ["Freight: decimal", "TotalExpenses: decimal",
                                        "NetProfit: decimal", "ProfitabilityPercent: decimal"])

    # Company to row 2
    cx = 880
    for key in ["Client", "Driver", "Vehicle", "TransportOrder"]:
        x, y, w, h = boxes[key]
        tx = x + w / 2
        polyline(d, [(cx, 40 + 236), (cx, 285), (tx, 285), (tx, y)])
        cardinal(d, tx + 34, 302, "0..*", f_c)
    cardinal(d, cx + 24, 255, "1", f_c)

    # horizontal associations
    for a, b in [("Client", "Driver"), ("Driver", "Vehicle"), ("Vehicle", "TransportOrder")]:
        xa, ya, wa, ha = boxes[a]
        xb, yb, wb, hb = boxes[b]
        yline = ya + 70
        d.line([xa + wa, yline, xb, yline], fill="black", width=3)

    # Order to TripTask and TripCalculation
    ox, oy, ow, oh = boxes["TransportOrder"]
    ocy = oy + 120
    for key in ["TripTask", "TripCalculation"]:
        x, y, w, h = boxes[key]
        tx = x + w / 2
        polyline(d, [(ox + 120, oy + oh), (ox + 120, 690), (tx, 690), (tx, y)])
        cardinal(d, tx - 26, y - 22, "0..*", f_c)

    # Vehicle to MaintenanceRecord
    vx, vy, vw, vh = boxes["Vehicle"]
    mx, my, mw, mh = boxes["MaintenanceRecord"]
    polyline(d, [(vx + 120, vy + vh), (vx + 120, 725), (mx + mw / 2, 725), (mx + mw / 2, my)])
    cardinal(d, mx + mw / 2 - 24, my - 22, "0..*", f_c)

    # Driver to StoredDocument
    dx, dy, dw, dh = boxes["Driver"]
    sx, sy, sw, sh = boxes["StoredDocument"]
    polyline(d, [(dx + 120, dy + dh), (dx + 120, 715), (sx + sw / 2, 715), (sx + sw / 2, sy)])
    cardinal(d, sx + sw / 2 - 24, sy - 22, "0..*", f_c)

    img.save(os.path.join(OUT, "classes.png"))


def sequence():
    W, H = 1650, 935
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_head = F(25, True)
    f_msg = F(24)
    f_title = F(28, True)

    xs = [150, 480, 810, 1140, 1470]
    names = ["Диспетчер", "CalculatorController", "TripCalculator", "TruckFlowDbContext", "PostgreSQL"]

    for x, n in zip(xs, names):
        w = 260
        d.rectangle([x - w / 2, 30, x + w / 2, 105], fill="#dbe5f1", outline="black", width=3)
        txt(d, (x, 67), n, f_head, anchor="mm")

    for x in xs:
        y = 105
        while y < 860:
            d.line([x, y, x, min(y + 12, 860)], fill="black", width=2)
            y += 22

    def msg(a, b, y, label, dashed=False, shift=0):
        x1, x2 = xs[a] + shift, xs[b]
        arrow(d, (x1, y), (x2, y), dashed=dashed)
        txt(d, ((x1 + x2) / 2, y - 20), label, f_msg, anchor="mm")

    msg(0, 1, 175, "Ввести параметри рейсу")
    msg(1, 2, 245, "Calculate input")
    # self call
    x = xs[2]
    d.line([x, 300, x + 80, 300], fill="black", width=2)
    d.line([x + 80, 300, x + 80, 350], fill="black", width=2)
    arrow(d, (x + 80, 350), (x, 350))
    txt(d, (x + 130, 325), "Розрахунок", f_msg, anchor="lm")
    msg(2, 1, 425, "TripCalculationResult", dashed=True)
    msg(1, 3, 495, "Add calculation")
    msg(3, 4, 565, "INSERT")
    msg(4, 3, 640, "OK", dashed=True)
    msg(3, 1, 710, "Збережено", dashed=True)
    msg(1, 0, 780, "Показати результат", dashed=True)

    txt(d, (825, 900), "Сценарій збереження розрахунку рейсу", f_msg, anchor="mm")
    img.save(os.path.join(OUT, "sequence.png"))


if __name__ == "__main__":
    usecase()
    class_diagram()
    sequence()
    print("OK", OUT)
