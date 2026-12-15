#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Генератор реалистичного многолетнего набора данных для БД FinanveManagerDb.

Результат — database/03_realistic_seed.sql: скрипт очищает операционные таблицы
и заново наполняет их согласованными данными за 2022–2026 гг. (24 проекта,
договоры, заявки, платежи, риски, аудит). Справочники ролей и учётные записи
сохраняются, к ним добавляются сотрудники, работавшие с системой в разные годы.

Запуск:  python database/tools/generate_realistic_seed.py
"""
from __future__ import annotations

import random
import re
import uuid
from datetime import date, datetime, timedelta
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path

# ---------------------------------------------------------------------------
# Базовые настройки
# ---------------------------------------------------------------------------
SEED = 20261212
rnd = random.Random(SEED)
TODAY = date(2026, 12, 10)
OUT = Path(__file__).resolve().parents[1] / "03_realistic_seed.sql"

NS = uuid.UUID("6ba7b810-9dad-11d1-80b4-00c04fd430c8")


def gid(key: str) -> str:
    return str(uuid.uuid5(NS, key)).upper()


def D(x) -> Decimal:
    return Decimal(str(x))


def q(x, places: str = "0.0001") -> Decimal:
    return D(x).quantize(D(places), rounding=ROUND_HALF_UP)


def money(x) -> Decimal:
    return q(x, "0.0001")


def money2(x) -> Decimal:
    return q(x, "0.01")


def rate6(x) -> Decimal:
    return q(x, "0.000001")


def dstr(d: date | datetime) -> str:
    return d.strftime("%Y-%m-%d")


def dtstr(d: datetime) -> str:
    return d.strftime("%Y-%m-%dT%H:%M:%S")


def rdate(a: date, b: date) -> date:
    if b <= a:
        return a
    return a + timedelta(days=rnd.randint(0, (b - a).days))


def rdatetime(a: datetime, b: datetime) -> datetime:
    if b <= a:
        return a
    return a + timedelta(minutes=rnd.randint(0, int((b - a).total_seconds() // 60)))


def day_add(d: date, days: int) -> date:
    return d + timedelta(days=days)


def workday(d: date) -> date:
    while d.weekday() >= 5:
        d += timedelta(days=1)
    return d


def trunc(text: str, limit: int) -> str:
    return text if len(text) <= limit else text[: limit - 1] + "…"


def sql_val(v) -> str:
    if v is None:
        return "NULL"
    if isinstance(v, bool):
        return "1" if v else "0"
    if isinstance(v, (int,)):
        return str(v)
    if isinstance(v, Decimal):
        return format(v, "f")
    if isinstance(v, float):
        return format(v, "f")
    if isinstance(v, datetime):
        return "N'" + dtstr(v) + "'"
    if isinstance(v, date):
        return "N'" + dstr(v) + "'"
    s = str(v).replace("'", "''").replace("\x00", "")
    return "N'" + s + "'"


class Writer:
    def __init__(self) -> None:
        self.lines: list[str] = []

    def raw(self, text: str = "") -> None:
        self.lines.append(text)

    def comment(self, text: str) -> None:
        self.lines.append("")
        self.lines.append("-- " + "-" * 74)
        self.lines.append("-- " + text)
        self.lines.append("-- " + "-" * 74)

    def insert(self, table: str, columns: list[str], rows: list[list], batch: int = 80) -> None:
        if not rows:
            return
        cols = ", ".join("[" + c + "]" for c in columns)
        for start in range(0, len(rows), batch):
            chunk = rows[start : start + batch]
            self.lines.append(f"INSERT INTO {table} ({cols}) VALUES")
            body = []
            for row in chunk:
                body.append("(" + ", ".join(sql_val(v) for v in row) + ")")
            self.lines.append(",\n".join(body) + ";")

    def save(self, path: Path) -> None:
        path.write_text("\n".join(self.lines) + "\n", encoding="utf-8")


W = Writer()

# ---------------------------------------------------------------------------
# Пользователи и роли
# ---------------------------------------------------------------------------
ROLE = {
    "CEO": "60000000-0000-0000-0000-000000000001",
    "FIN": "60000000-0000-0000-0000-000000000002",
    "ACC": "60000000-0000-0000-0000-000000000003",
    "PROC": "60000000-0000-0000-0000-000000000004",
    "PM": "60000000-0000-0000-0000-000000000005",
    "RISK": "60000000-0000-0000-0000-000000000006",
    "ADMIN": "60000000-0000-0000-0000-000000000007",
}
PWD = "U3Ryb3lGaW5TYWx0MjAyNg==.j9j+cxMYYr7AsTJ0SDooo1GJTTO4HPopAMoVN81VpFw="

USERS = [
    ("70000000-0000-0000-0000-000000000001", ROLE["CEO"], "director", "Ковалёв Андрей Сергеевич", "director@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000002", ROLE["FIN"], "finmanager", "Петрова Елена Викторовна", "finmanager@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000003", ROLE["ACC"], "accountant", "Сидорова Наталья Ивановна", "accountant@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000004", ROLE["PROC"], "supply", "Новиков Дмитрий Олегович", "supply@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000005", ROLE["PM"], "pm", "Громов Алексей Николаевич", "pm@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000006", ROLE["RISK"], "risk", "Волкова Марина Петровна", "risk@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000007", ROLE["ADMIN"], "admin", "Титов Сергей Владимирович", "admin@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000008", ROLE["PM"], "pm2", "Дубовик Сергей Леонидович", "pm2@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000009", ROLE["PM"], "pm3", "Ковальчук Ирина Дмитриевна", "pm3@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000010", ROLE["PM"], "pm4", "Савицкий Павел Андреевич", "pm4@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000011", ROLE["PM"], "pm5", "Мельникова Ольга Сергеевна", "pm5@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000012", ROLE["FIN"], "finmanager2", "Лашук Владимир Петрович", "finmanager2@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000013", ROLE["ACC"], "accountant2", "Козлова Татьяна Михайловна", "accountant2@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000014", ROLE["PROC"], "supply2", "Бондарь Артём Игоревич", "supply2@stroyfin.by"),
    ("70000000-0000-0000-0000-000000000015", ROLE["RISK"], "risk2", "Гурская Елена Александровна", "risk2@stroyfin.by"),
]
USER_BY_LOGIN = {u[2]: u for u in USERS}
PM_USERS = [u for u in USERS if u[1] == ROLE["PM"]]
FIN_USERS = [u for u in USERS if u[1] == ROLE["FIN"]]
ACC_USERS = [u for u in USERS if u[1] == ROLE["ACC"]]
PROC_USERS = [u for u in USERS if u[1] == ROLE["PROC"]]
RISK_USERS = [u for u in USERS if u[1] == ROLE["RISK"]]
CEO_ID = USERS[0][0]
ADMIN_ID = USERS[6][0]

ORG_ID = "10000000-0000-0000-0000-000000000001"
PORTFOLIO_2026_ID = "20000000-0000-0000-0000-000000000001"
PROJECT1_ID = "30000000-0000-0000-0000-000000000001"
PROJECT2_ID = "30000000-0000-0000-0000-000000000002"
OBJ1_ID = "40000000-0000-0000-0000-000000000001"
OBJ2_ID = "40000000-0000-0000-0000-000000000002"
OBJ3_ID = "40000000-0000-0000-0000-000000000003"

# ---------------------------------------------------------------------------
# Статьи затрат
# ---------------------------------------------------------------------------
COST_ITEMS = [
    ("50000000-0000-0000-0000-000000000001", "ST-01", "Строительные материалы и конструкции (ЖБИ, арматура, цемент)", "Материалы", D("0.30"), True, "materials"),
    ("50000000-0000-0000-0000-000000000002", "ST-02", "Субподрядные монтажные и специальные работы", "Субподряд", D("0.22"), True, "subcontractor"),
    ("50000000-0000-0000-0000-000000000003", "ST-03", "Инженерное и технологическое оборудование", "Оборудование", D("0.10"), True, "equipment"),
    ("50000000-0000-0000-0000-000000000004", "ST-04", "Накладные расходы, транспорт и механизмы", "Накладные", D("0.07"), False, None),
    (gid("item:ST-05"), "ST-05", "Оплата труда рабочих и ИТР", "Оплата труда", D("0.08"), False, None),
    (gid("item:ST-06"), "ST-06", "Проектные, изыскательские и согласовательные работы", "Проектирование", D("0.03"), True, "design"),
    (gid("item:ST-07"), "ST-07", "Благоустройство и озеленение территории", "Благоустройство", D("0.03"), True, "landscaping"),
    (gid("item:ST-08"), "ST-08", "Электромонтажные работы и наружное освещение", "Электромонтаж", D("0.05"), True, "electrical"),
    (gid("item:ST-09"), "ST-09", "Санитарно-технические работы и водоснабжение", "Сантехника", D("0.04"), True, "plumbing"),
    (gid("item:ST-10"), "ST-10", "Отделочные работы и столярные изделия", "Отделка", D("0.04"), True, "finishing"),
    (gid("item:ST-11"), "ST-11", "Транспортные расходы и перебазировка техники", "Транспорт", D("0.02"), False, None),
    (gid("item:ST-12"), "ST-12", "Непредвиденные расходы и резерв на изменение цен", "Резерв", D("0.02"), False, None),
]
ITEM_BY_CODE = {it[1]: it for it in COST_ITEMS}
CONTRACT_ITEMS = [it for it in COST_ITEMS if it[5]]

# ---------------------------------------------------------------------------
# Проекты (24 проекта за 2022–2026 гг.)
# ---------------------------------------------------------------------------
# (id, portfolio_year, code, name, value, start, end, type, street, house)
PROJECTS_RAW = [
    (gid("project:2022-01"), 2022, "PRJ-2022-01", "ЖК «Минск Мир», жилые дома № 12–13", 18600, "2022-01-20", "2023-08-30", "residential", "ул. Братская", 12),
    (gid("project:2022-02"), 2022, "PRJ-2022-02", "Средняя школа на 1 020 мест в м-не Лошица", 12400, "2022-02-15", "2023-06-30", "school", "ул. Игуменский тракт", 18),
    (gid("project:2022-03"), 2022, "PRJ-2022-03", "Реконструкция корпуса БСМП с пристройкой", 9800, "2022-03-10", "2023-03-31", "hospital", "ул. Кижеватова", 58),
    (gid("project:2022-04"), 2022, "PRJ-2022-04", "Жилой дом № 7 в м-не Каменная Горка", 15200, "2022-04-01", "2023-10-31", "residential", "ул. Каменногорская", 7),
    (gid("project:2022-05"), 2022, "PRJ-2022-05", "Инженерные сети и благоустройство м-на Красный Бор", 5600, "2022-06-01", "2023-05-31", "networks", "ул. Красноборская", 4),
    (gid("project:2023-01"), 2023, "PRJ-2023-01", "ЖК «Северный берег», дома № 3–4", 21300, "2023-01-15", "2024-12-20", "residential", "ул. Налибокская", 3),
    (gid("project:2023-02"), 2023, "PRJ-2023-02", "Поликлиника на 600 посещений в смену", 13700, "2023-02-01", "2024-08-31", "polyclinic", "ул. Нёманская", 22),
    (gid("project:2023-03"), 2023, "PRJ-2023-03", "Детский сад на 320 мест в м-не Сухарево", 7900, "2023-03-01", "2023-12-31", "kindergarten", "ул. Сухаревская", 15),
    (gid("project:2023-04"), 2023, "PRJ-2023-04", "Жилой дом повышенной комфортности № 18", 16800, "2023-05-10", "2025-01-31", "residential", "ул. Лебяжий путь", 18),
    (gid("project:2023-05"), 2023, "PRJ-2023-05", "Реконструкция производственной базы ОАО «МАПИД»", 4300, "2023-07-01", "2024-02-29", "industrial", "ул. Социалистическая", 2),
    (gid("project:2024-01"), 2024, "PRJ-2024-01", "ЖК «Минск Мир», квартал 4, дома № 21–22", 24700, "2024-01-10", "2025-12-30", "residential", "ул. Братская", 21),
    (gid("project:2024-02"), 2024, "PRJ-2024-02", "Хирургический корпус городской клинической больницы", 19500, "2024-02-01", "2026-03-31", "hospital", "ул. Кижеватова", 60),
    (gid("project:2024-03"), 2024, "PRJ-2024-03", "Школа на 1 500 мест в м-не Брилевичи", 14900, "2024-03-15", "2025-08-31", "school", "ул. Брилевичская", 9),
    (gid("project:2024-04"), 2024, "PRJ-2024-04", "Жилой дом № 9 в м-не Михалово", 11600, "2024-05-01", "2025-11-30", "residential", "ул. Михаловская", 9),
    (gid("project:2024-05"), 2024, "PRJ-2024-05", "Благоустройство и реконструкция парка Тивали", 3800, "2024-06-01", "2024-12-31", "park", "ул. Кальварийская", 24),
    (gid("project:2025-01"), 2025, "PRJ-2025-01", "ЖК «Лошицкий квартал», жилые дома № 1–3", 27400, "2025-01-10", "2026-09-30", "residential", "ул. Игуменский тракт", 36),
    (gid("project:2025-02"), 2025, "PRJ-2025-02", "Административно-бытовой комплекс «Минск-Сити»", 17200, "2025-02-01", "2026-10-31", "office", "ул. Октябрьская", 5),
    (gid("project:2025-03"), 2025, "PRJ-2025-03", "Детская поликлиника в м-не Серебрянка", 8600, "2025-03-01", "2026-04-30", "polyclinic", "ул. Серебрянская", 11),
    (gid("project:2025-04"), 2025, "PRJ-2025-04", "Жилой дом № 6 в м-не Лебяжий", 13900, "2025-04-15", "2026-12-31", "residential", "ул. Лебяжий путь", 6),
    (gid("project:2025-05"), 2025, "PRJ-2025-05", "Строительство подземного паркинга на 300 мест", 6700, "2025-06-01", "2026-06-30", "parking", "ул. Немига", 14),
    (PROJECT1_ID, 2026, "PRJ-2026-01", "ЖК «Лошицкий квартал», жилые дома № 4 и № 5", 14500, "2026-01-15", "2026-12-30", "residential", "ул. Игуменский тракт", 42),
    (PROJECT2_ID, 2026, "PRJ-2026-02", "Детский сад на 230 мест в м-не Каменная Горка", 8900, "2026-03-01", "2027-06-30", "kindergarten", "ул. Налибокская", 18),
    (gid("project:2026-03"), 2026, "PRJ-2026-03", "ЖК «Северный берег», дом № 5", 12300, "2026-04-01", "2027-12-31", "residential", "ул. Налибокская", 5),
    (gid("project:2026-04"), 2026, "PRJ-2026-04", "Реконструкция здания УП «Минскводоканал»", 7500, "2026-06-01", "2027-05-31", "industrial", "ул. Социалистическая", 8),
]

PROJECTS: list[dict] = []
for idx, (pid, year, code, name, value, start, end, ptype, street, house) in enumerate(PROJECTS_RAW):
    p = {
        "id": pid,
        "year": year,
        "code": code,
        "name": name,
        "value": money(value),
        "start": datetime.strptime(start, "%Y-%m-%d").date(),
        "end": datetime.strptime(end, "%Y-%m-%d").date(),
        "type": ptype,
        "street": street,
        "house": house,
        "pm": PM_USERS[idx % len(PM_USERS)] if code not in ("PRJ-2026-01", "PRJ-2026-02") else PM_USERS[4],
        "fin": FIN_USERS[idx % len(FIN_USERS)],
        "risk": RISK_USERS[idx % len(RISK_USERS)],
        "acc": ACC_USERS[idx % len(ACC_USERS)],
        "proc": PROC_USERS[idx % len(PROC_USERS)],
        "objects": [],
        "versions": [],
        "current_version": None,
        "limits": {},
        "contracts": [],
    }
    PROJECTS.append(p)

PROJECT_BY_ID = {p["id"]: p for p in PROJECTS}

# ---------------------------------------------------------------------------
# Поставщики и их предложения
# ---------------------------------------------------------------------------
SUPPLIER_SEED = [
    ("ОАО «Белорусский цементный завод»", "700012345", "materials", "Ковалёв Пётр Иванович", "+375 (17) 270-00-00", "sales@bcz.by"),
    ("ОАО «Минскжелезобетон»", "100112233", "materials", "Лукашевич Игорь Васильевич", "+375 (17) 245-12-80", "zakaz@mzb.by"),
    ("ОАО «Красносельскстройматериалы»", "500023456", "materials", "Шуст Марина Леонидовна", "+375 (1511) 4-15-20", "sales@ksm.by"),
    ("ООО «СтройБетонКомплекс»", "192789012", "materials", "Гриневич Олег Петрович", "+375 (29) 341-22-18", "info@sbc.by"),
    ("ООО «АрматураСтрой»", "192890123", "materials", "Дрозд Виктор Иванович", "+375 (33) 611-45-90", "sales@armatura.by"),
    ("ООО «МинскСтройМатериалы»", "192901234", "materials", "Пашкевич Анна Сергеевна", "+375 (17) 398-77-12", "opt@msm.by"),
    ("ООО «БелПрофнастил»", "193012345", "materials", "Рудь Дмитрий Олегович", "+375 (29) 777-31-05", "zakaz@profnastil.by"),
    ("ООО «ТехноНИКОЛЬ-Беларусь»", "193123456", "materials", "Семёнова Ольга Викторовна", "+375 (17) 210-44-66", "minsk@tn.by"),
    ("ОАО «Белэнергокомплект»", "100223344", "equipment", "Морозов Андрей Леонидович", "+375 (17) 290-18-40", "sales@bek.by"),
    ("ООО «ВентСтройСистема»", "193234567", "equipment", "Кулик Павел Дмитриевич", "+375 (29) 654-12-70", "info@vss.by"),
    ("ООО «ЛифтСервисМинск»", "193345678", "equipment", "Ярмолич Сергей Петрович", "+375 (17) 344-90-15", "service@lift.by"),
    ("ООО «Промышленные покрытия»", "193456789", "equipment", "Борисевич Ирина Павловна", "+375 (33) 512-88-44", "info@prompok.by"),
    ("ООО «СпецМонтажСтрой»", "191234567", "subcontractor", "Верещако Александр Иванович", "+375 (29) 118-45-22", "sms@tut.by"),
    ("ОАО «СтройТрест № 7»", "100998877", "subcontractor", "Голуб Игорь Станиславович", "+375 (17) 270-55-31", "info@st7.by"),
    ("ООО «Белспецконструкция»", "191876543", "subcontractor", "Ткачук Сергей Михайлович", "+375 (29) 445-90-10", "bsk@mail.by"),
    ("ООО «МинскКровля»", "192567890", "subcontractor", "Лазовская Наталья Игоревна", "+375 (17) 311-22-48", "roof@minsk.by"),
    ("ООО «БелТеплоИзоляция»", "192678901", "subcontractor", "Прохоренко Денис Валерьевич", "+375 (33) 700-18-26", "bti@mail.by"),
    ("ООО «МинскДорСтрой»", "193456780", "subcontractor", "Астапенко Роман Юрьевич", "+375 (17) 255-67-01", "mds@tut.by"),
    ("ООО «ГеоПроектИзыскания»", "193789012", "design", "Бельская Татьяна Николаевна", "+375 (17) 327-14-55", "geo@proekt.by"),
    ("ООО «Белпроектгрупп»", "193890120", "design", "Корзун Виталий Александрович", "+375 (29) 612-33-47", "info@bpg.by"),
    ("ООО «МинскБлагоустройство»", "193901234", "landscaping", "Савчук Елена Петровна", "+375 (17) 284-51-09", "blago@minsk.by"),
    ("ООО «БелГринПарк»", "194012345", "landscaping", "Литвинко Артур Сергеевич", "+375 (33) 901-77-32", "greenpark@mail.by"),
    ("ООО «ЭлектроМонтажСервис»", "192345678", "electrical", "Коваленко Игорь Дмитриевич", "+375 (17) 360-42-18", "ems@tut.by"),
    ("ООО «Белэнергосервис»", "193890123", "electrical", "Макаревич Дмитрий Олегович", "+375 (29) 330-56-71", "bes@mail.by"),
    ("ООО «СантехМонтаж-Минск»", "192456789", "plumbing", "Жуковский Павел Андреевич", "+375 (17) 342-19-60", "santeh@minsk.by"),
    ("ООО «БелОкнаПласт»", "193567890", "finishing", "Купреева Ольга Ивановна", "+375 (29) 188-40-25", "okna@belplast.by"),
    ("ООО «МинскОтделкаСтрой»", "194123456", "finishing", "Гаврилюк Сергей Николаевич", "+375 (33) 455-12-08", "mos@tut.by"),
    ("ООО «СтройЛогистикБел»", "193678901", "logistics", "Рыбак Виктория Олеговна", "+375 (17) 299-33-14", "logistic@slb.by"),
]

OFFER_CATALOG = {
    "materials": [
        ("Цемент ПЦ 500-Д0", "т", 470),
        ("Плиты перекрытия ПК 60-15-8", "шт.", 1820),
        ("Арматура А500С Ø12 мм", "т", 2890),
        ("Бетон товарный B25", "м³", 165),
        ("Кирпич керамический М-150", "тыс. шт.", 420),
        ("Песок строительный", "м³", 28),
        ("Щебень гранитный 5–20", "м³", 42),
        ("Плита минеральная 100 мм", "м²", 18),
        ("Мембрана ПВХ 1,5 мм", "м²", 22),
        ("Окно ПВХ 1500×1500", "шт.", 480),
    ],
    "equipment": [
        ("Лифт пассажирский 1000 кг", "шт.", 78000),
        ("Насосное оборудование 45 кВт", "шт.", 24500),
        ("Вентиляционная установка 10 000 м³/ч", "шт.", 18700),
        ("Щит распределительный ВРУ-1", "шт.", 9800),
        ("Кондиционер кассетный 7 кВт", "шт.", 3200),
    ],
    "subcontractor": [
        ("Монтаж сборного железобетона", "м³", 180),
        ("Устройство кровли ПВХ", "м²", 24),
        ("Монтаж инженерных сетей", "м", 35),
        ("Штукатурные работы", "м²", 12),
    ],
    "design": [
        ("Проектная документация (стадия С)", "компл.", 42000),
        ("Инженерные изыскания", "компл.", 18000),
        ("Экспертиза проекта", "компл.", 9500),
    ],
    "landscaping": [
        ("Озеленение территории", "м²", 14),
        ("Устройство дорожек", "м²", 38),
        ("Малые архитектурные формы", "шт.", 1200),
    ],
    "electrical": [
        ("Кабель ВВГнг 4×25", "м", 18),
        ("Монтаж электрооборудования", "точка", 95),
        ("Наружное освещение", "м", 42),
    ],
    "plumbing": [
        ("Труба ПНД Ø160", "м", 26),
        ("Монтаж системы водоснабжения", "м", 31),
        ("Радиатор отопления", "шт.", 210),
    ],
    "finishing": [
        ("Окно ПВХ 1500×1500", "шт.", 480),
        ("Дверь входная металлическая", "шт.", 650),
        ("Керамическая плитка 600×600", "м²", 31.5),
    ],
    "logistics": [
        ("Доставка ЖБИ манипулятором", "рейс", 180),
        ("Аренда башенного крана", "смена", 950),
        ("Перебазировка техники", "рейс", 420),
    ],
}

MATERIAL_PRICES: dict[str, tuple[str, float]] = {
    material: (unit, price)
    for catalog in OFFER_CATALOG.values()
    for material, unit, price in catalog
}

# ассортимент конкретного поставщика: профильные позиции, а не весь каталог категории
SUPPLIER_ASSORTMENT: dict[int, list[str]] = {
    0: ["Цемент ПЦ 500-Д0", "Бетон товарный B25", "Песок строительный"],
    1: ["Плиты перекрытия ПК 60-15-8", "Бетон товарный B25", "Песок строительный", "Щебень гранитный 5–20"],
    2: ["Кирпич керамический М-150", "Цемент ПЦ 500-Д0", "Щебень гранитный 5–20", "Песок строительный"],
    3: ["Бетон товарный B25", "Песок строительный", "Щебень гранитный 5–20"],
    4: ["Арматура А500С Ø12 мм", "Плиты перекрытия ПК 60-15-8", "Бетон товарный B25"],
    5: ["Кирпич керамический М-150", "Плита минеральная 100 мм", "Песок строительный"],
    6: ["Мембрана ПВХ 1,5 мм", "Плита минеральная 100 мм", "Окно ПВХ 1500×1500"],
    7: ["Плита минеральная 100 мм", "Мембрана ПВХ 1,5 мм", "Кирпич керамический М-150"],
    8: ["Щит распределительный ВРУ-1", "Насосное оборудование 45 кВт", "Лифт пассажирский 1000 кг"],
    9: ["Вентиляционная установка 10 000 м³/ч", "Кондиционер кассетный 7 кВт", "Насосное оборудование 45 кВт"],
    10: ["Лифт пассажирский 1000 кг", "Вентиляционная установка 10 000 м³/ч"],
    11: ["Щит распределительный ВРУ-1", "Кондиционер кассетный 7 кВт"],
    12: ["Монтаж сборного железобетона", "Штукатурные работы", "Монтаж инженерных сетей"],
    13: ["Монтаж сборного железобетона", "Монтаж инженерных сетей"],
    14: ["Монтаж сборного железобетона", "Устройство кровли ПВХ"],
    15: ["Устройство кровли ПВХ", "Монтаж сборного железобетона", "Штукатурные работы"],
    16: ["Устройство кровли ПВХ", "Штукатурные работы", "Монтаж инженерных сетей"],
    17: ["Монтаж инженерных сетей", "Штукатурные работы"],
    18: ["Инженерные изыскания", "Экспертиза проекта"],
    19: ["Проектная документация (стадия С)", "Экспертиза проекта", "Инженерные изыскания"],
    20: ["Озеленение территории", "Устройство дорожек", "Малые архитектурные формы"],
    21: ["Озеленение территории", "Малые архитектурные формы"],
    22: ["Кабель ВВГнг 4×25", "Монтаж электрооборудования", "Наружное освещение"],
    23: ["Наружное освещение", "Кабель ВВГнг 4×25", "Монтаж электрооборудования"],
    24: ["Труба ПНД Ø160", "Монтаж системы водоснабжения", "Радиатор отопления"],
    25: ["Окно ПВХ 1500×1500", "Дверь входная металлическая"],
    26: ["Керамическая плитка 600×600", "Дверь входная металлическая", "Штукатурные работы"],
    27: ["Доставка ЖБИ манипулятором", "Аренда башенного крана", "Перебазировка техники"],
}

SUPPLIERS: list[dict] = []
for i, (name, unp, kind, contact, phone, email) in enumerate(SUPPLIER_SEED):
    supplier = {
        "id": gid(f"supplier:{i}"),
        "name": name,
        "unp": unp,
        "kind": kind,
        "contact": contact,
        "phone": phone,
        "email": email,
        "offers": [],
    }
    assortment = SUPPLIER_ASSORTMENT.get(i) or [m for m, _, _ in OFFER_CATALOG[kind]][:2]
    for j, material in enumerate(assortment):
        unit, price = MATERIAL_PRICES[material]
        supplier["offers"].append(
            {
                "id": gid(f"offer:{i}:{j}"),
                "supplier_id": supplier["id"],
                "supplier_name": name,
                "material": material,
                "unit": unit,
                "kind": kind,
                "price": money2(price),
                "delivery_days": 2 + (i + j) % 12,
                "valid_until": date(2025 + (i % 3), 12, 31),
            }
        )
    SUPPLIERS.append(supplier)

SUPPLIERS_BY_KIND: dict[str, list[dict]] = {}
for s in SUPPLIERS:
    SUPPLIERS_BY_KIND.setdefault(s["kind"], []).append(s)

MATERIAL_OFFERS = [o for s in SUPPLIERS if s["kind"] in ("materials", "equipment") for o in s["offers"]]

# ---------------------------------------------------------------------------
# Объекты, этапы работ, бюджеты
# ---------------------------------------------------------------------------
OBJECT_TEMPLATES = {
    "residential": [("Жилой дом № {n}", 0.44), ("Жилой дом № {n}", 0.40), ("Инженерные сети и благоустройство", 0.16)],
    "school": [("Учебный корпус", 0.60), ("Спортивный блок и столовая", 0.24), ("Инженерные сети и благоустройство", 0.16)],
    "kindergarten": [("Здание детского сада", 0.76), ("Площадки, ограждение и благоустройство", 0.24)],
    "polyclinic": [("Лечебный корпус", 0.64), ("Хозяйственный блок и гараж", 0.16), ("Инженерные сети", 0.20)],
    "hospital": [("Лечебно-диагностический корпус", 0.62), ("Пищеблок и прачечная", 0.17), ("Инженерные сети и благоустройство", 0.21)],
    "industrial": [("Производственный корпус", 0.60), ("Административно-бытовой корпус", 0.22), ("Склад и инженерные сети", 0.18)],
    "park": [("Благоустройство территории", 0.70), ("Малые архитектурные формы и освещение", 0.30)],
    "parking": [("Подземный паркинг", 0.82), ("Въезды, пандусы и сети", 0.18)],
    "office": [("Административно-бытовой комплекс", 0.72), ("Паркинг и инженерные сети", 0.28)],
    "networks": [("Наружные сети водоснабжения", 0.40), ("Канализационные сети", 0.35), ("Благоустройство", 0.25)],
}

STAGE_TEMPLATES = [
    ("Подготовительные работы и снос", 0.08),
    ("Земляные работы и фундамент", 0.17),
    ("Монолитные и железобетонные конструкции", 0.28),
    ("Кровельные работы и ограждающие конструкции", 0.14),
    ("Наружные инженерные сети", 0.12),
    ("Отделочные работы", 0.16),
    ("Благоустройство и сдача объекта", 0.05),
]

for p in PROJECTS:
    if p["code"] == "PRJ-2026-01":
        p["objects"] = [
            {"id": OBJ1_ID, "name": "Жилой дом № 4 (серия М464-У1)", "queue": "1-я очередь", "share": D("0.55"), "start": p["start"], "end": date(2026, 10, 30)},
            {"id": OBJ2_ID, "name": "Жилой дом № 5 и инженерные сети", "queue": "2-я очередь", "share": D("0.45"), "start": date(2026, 6, 1), "end": date(2026, 12, 20)},
        ]
    elif p["code"] == "PRJ-2026-02":
        p["objects"] = [
            {"id": OBJ3_ID, "name": "Здание ДДУ с бассейном", "queue": "1-я очередь", "share": D("1.0"), "start": p["start"], "end": date(2027, 3, 31)},
        ]
    else:
        templates = OBJECT_TEMPLATES[p["type"]]
        total_days = max(180, (p["end"] - p["start"]).days)
        house_numbers = [int(x) for x in re.findall(r"№\s*(\d+)", p["name"])]
        span_match = re.search(r"№\s*(\d+)\s*[–—-]\s*(\d+)", p["name"])
        if span_match:
            first, last = int(span_match.group(1)), int(span_match.group(2))
            if last > first:
                house_numbers = list(range(first, last + 1))
        for i, (tpl, share) in enumerate(templates):
            if house_numbers:
                if i < len(house_numbers):
                    n = house_numbers[i]
                else:
                    n = house_numbers[-1] + (i - len(house_numbers) + 1)
                n1 = n + 1
            else:
                n = 8 + i * 2
                n1 = n + 1
            name = tpl.format(n=n, n1=n1)
            start = p["start"] + timedelta(days=int(total_days * 0.10 * i))
            end = min(p["end"], start + timedelta(days=int(total_days * (0.72 - 0.08 * i))))
            if end <= start:
                end = start + timedelta(days=120)
            p["objects"].append(
                {
                    "id": gid(f"object:{p['code']}:{i}"),
                    "name": name,
                    "queue": f"{i + 1}-я очередь",
                    "share": D(str(share)),
                    "start": start,
                    "end": end,
                }
            )
    # нормализуем доли
    ssum = sum(o["share"] for o in p["objects"])
    for o in p["objects"]:
        o["share"] = (o["share"] / ssum).quantize(D("0.0001"))

# Этапы работ и бюджеты
BUDGET_VERSIONS: list[dict] = []
BUDGET_LIMITS: list[dict] = []
WORK_STAGES: list[dict] = []

for p in PROJECTS:
    progress_days = (TODAY - p["start"]).days
    total_days = max(1, (p["end"] - p["start"]).days)
    progress = min(1.0, max(0.0, progress_days / total_days))
    p["progress"] = progress

    budget_total = money(p["value"] * D(str(rnd.uniform(0.84, 0.90))))
    p["budget_total"] = budget_total

    # базовые лимиты версии 1
    base_limits: dict[tuple[str, str], Decimal] = {}
    for o in p["objects"]:
        for item in COST_ITEMS:
            amount = money(budget_total * o["share"] * item[4] * D(str(rnd.uniform(0.92, 1.08))))
            base_limits[(o["id"], item[0])] = amount

    # этапы работ
    for o in p["objects"]:
        dur = max(60, (o["end"] - o["start"]).days)
        offset = 0
        n_stages = 5 + (1 if dur > 420 else 0)
        stage_weights = STAGE_TEMPLATES[:n_stages]
        wsum = sum(w for _, w in stage_weights)
        for si, (st_name, sw) in enumerate(stage_weights):
            st_start = o["start"] + timedelta(days=int(dur * offset))
            offset += sw / wsum
            st_end = o["start"] + timedelta(days=int(dur * offset)) if si < n_stages - 1 else o["end"]
            if st_end <= st_start:
                st_end = st_start + timedelta(days=10)
            pv = money(budget_total * o["share"] * D(str(sw / wsum)))
            if TODAY >= st_end:
                ev = pv
            elif TODAY <= st_start:
                ev = D("0")
            else:
                frac = (TODAY - st_start).days / max(1, (st_end - st_start).days)
                ev = money(pv * D(str(frac)))
            ac = money(ev * D(str(rnd.uniform(0.96, 1.08)))) if ev > 0 else D("0")
            WORK_STAGES.append(
                {
                    "id": gid(f"stage:{o['id']}:{si}"),
                    "object_id": o["id"],
                    "name": st_name,
                    "start": st_start,
                    "end": st_end,
                    "pv": pv,
                    "ev": ev,
                    "ac": ac,
                    "created": datetime.combine(o["start"], datetime.min.time()) - timedelta(days=7) + timedelta(hours=9),
                }
            )

    # версии бюджета
    v1_id = gid(f"bv:{p['code']}:1")
    v1_created = datetime.combine(p["start"], datetime.min.time()) - timedelta(days=18) + timedelta(hours=10)
    v1_approved = datetime.combine(p["start"], datetime.min.time()) - timedelta(days=10) + timedelta(hours=15)
    versions = [
        {
            "id": v1_id,
            "project": p,
            "number": 1,
            "status": "Approved",
            "approved_at": v1_approved,
            "comment": "Базовый утверждённый бюджет проекта",
            "limits": base_limits,
            "created": v1_created,
        }
    ]

    long_project = (p["end"] - p["start"]).days > 430
    if long_project and rnd.random() < 0.55:
        v2_id = gid(f"bv:{p['code']}:2")
        v2_approved = datetime.combine(p["start"] + timedelta(days=int((p["end"] - p["start"]).days * 0.55)), datetime.min.time()) + timedelta(hours=14)
        if v2_approved.date() > TODAY:
            v2_approved = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=14)
        factor = D(str(rnd.uniform(1.04, 1.10)))
        v2_limits = {k: money(v * factor) for k, v in base_limits.items()}
        versions[0]["status"] = "Archived"
        versions.append(
            {
                "id": v2_id,
                "project": p,
                "number": 2,
                "status": "Approved",
                "approved_at": v2_approved,
                "comment": "Уточнённый бюджет по фактическим объёмам и индексации цен",
                "limits": v2_limits,
                "created": v2_approved - timedelta(days=12),
            }
        )

    current = [v for v in versions if v["status"] == "Approved"][-1]
    p["versions"] = versions
    p["current_version"] = current
    p["limits"] = current["limits"]

    for v in versions:
        BUDGET_VERSIONS.append(v)
        for o in p["objects"]:
            for item in COST_ITEMS:
                BUDGET_LIMITS.append(
                    {
                        "id": gid(f"bl:{v['id']}:{o['id']}:{item[0]}"),
                        "version_id": v["id"],
                        "object_id": o["id"],
                        "item_id": item[0],
                        "amount": v["limits"][(o["id"], item[0])],
                        "period_start": max(p["start"], date(p["start"].year, 1, 1)),
                        "period_end": p["end"],
                        "created": v["created"],
                    }
                )

    # черновик корректировки для текущих проектов 2026 года
    if p["year"] == 2026 and p["end"] > TODAY:
        draft_approved = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=11)
        BUDGET_VERSIONS.append(
            {
                "id": gid(f"bv:{p['code']}:3"),
                "project": p,
                "number": 3,
                "status": "Draft",
                "approved_at": None,
                "comment": "Проект корректировки бюджета на 2027 год (на согласовании)",
                "limits": {},
                "created": draft_approved,
            }
        )

# ---------------------------------------------------------------------------
# Журнал событий, документы и платежи (наполняются по ходу генерации)
# ---------------------------------------------------------------------------
AUDIT: list[tuple] = []
DOCUMENTS: list[dict] = []
PAYMENTS: list[dict] = []
PAYMENT_REQUESTS: list[dict] = []
OBLIGATIONS: list[dict] = []
ADVANCES: list[dict] = []
CONTRACTS: list[dict] = []
SCHEDULE: list[dict] = []
SUPPLEMENTS: list[dict] = []
MATERIAL_REQUESTS: list[dict] = []
RISKS: list[dict] = []
RISK_ASSESSMENTS: list[dict] = []
NOTIFICATIONS: list[dict] = []

SEQ = {"contract": 0, "request": 0, "payment": 0, "doc": 0, "material": 0, "supplement": 0}


def audit(when: datetime, user: tuple | None, obj: str, oid: str, action: str,
          old: str | None = None, new: str | None = None, details: str | None = None) -> None:
    if when > datetime.combine(TODAY, datetime.max.time()):
        when = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=18)
    AUDIT.append((
        user[0] if user else None,
        user[2] if user else "SYSTEM",
        when,
        obj,
        oid,
        action,
        trunc(old, 500) if old else None,
        trunc(new, 500) if new else None,
        trunc(details, 1000) if details else None,
    ))


CUSTOMERS = [
    ("УКС Мингорисполкома", "100234567"),
    ("УКС Заводского района г. Минска", "100345678"),
    ("УКС Ленинского района г. Минска", "100456789"),
    ("ГУ «УКС Партизанского района»", "100567890"),
    ("ОАО «Минскпромстрой»", "100678901"),
    ("КУП «УКС Советского района»", "100789012"),
]

PURPOSE_BY_ITEM = {
    "ST-01": "Оплата поставки материалов и конструкций по спецификации к договору",
    "ST-02": "Оплата выполненных субподрядных работ по акту С-2",
    "ST-03": "Оплата поставки инженерного и технологического оборудования",
    "ST-06": "Оплата проектных и изыскательских работ по договору",
    "ST-07": "Оплата работ по благоустройству и озеленению территории",
    "ST-08": "Оплата электромонтажных работ и наружного освещения",
    "ST-09": "Оплата санитарно-технических работ и водоснабжения",
    "ST-10": "Оплата отделочных работ и столярных изделий",
}

BLOCK_REASONS = [
    "Превышение свободного лимита по статье затрат",
    "Имеется просроченный аванс по договору",
    "Не представлен акт С-2, подтверждающий объём работ",
    "Не пройдена проверка отнесения затрат по Инструкции № 53",
    "Отсутствует подпись заказчика на справке С-3",
]
RETURN_REASONS = [
    "Уточните номер и дату акта С-2",
    "Не приложена спецификация к договору",
    "Сумма заявки не соответствует справке С-3",
    "Требуется повторная фотофиксация выполненных работ",
    "Укажите корректную статью затрат",
]
REJECT_REASONS = [
    "Заявка отклонена: работы не предусмотрены бюджетом",
    "Заявка отклонена: договор расторгнут",
    "Заявка отклонена: отсутствует подтверждение объёма",
    "Заявка отклонена: дублирует ранее исполненный платёж",
]


def choose_counterparty(kind: str) -> dict:
    pool = SUPPLIERS_BY_KIND.get(kind) or SUPPLIERS_BY_KIND["materials"]
    return pool[rnd.randrange(len(pool))]


def choose_status(planned: date, is_advance: bool = False) -> str:
    if is_advance:
        return "Closed" if planned < TODAY - timedelta(days=30) and rnd.random() < 0.7 else "Executed"
    days = (planned - TODAY).days
    if days < -25:
        roll = rnd.random()
        if roll < 0.72:
            return "Executed"
        if roll < 0.93:
            return "Closed"
        if roll < 0.96:
            return "Rejected"
        if roll < 0.985:
            return "Returned"
        return "Blocked"
    if days <= 3:
        roll = rnd.random()
        if roll < 0.18 and days <= -2:
            return "Executed"
        if roll < 0.26:
            return "Closed" if days <= -2 else "Approved"
        if roll < 0.40:
            return "UnderReview"
        if roll < 0.57:
            return "PendingApproval"
        if roll < 0.70:
            return "ApprovedByManagement"
        if roll < 0.90:
            return "Approved"
        if roll < 0.95:
            return "Blocked"
        if roll < 0.98:
            return "Returned"
        return "Rejected"
    if days <= 14:
        roll = rnd.random()
        if roll < 0.15:
            return "Draft"
        if roll < 0.40:
            return "UnderReview"
        if roll < 0.65:
            return "PendingApproval"
        if roll < 0.80:
            return "ApprovedByManagement"
        if roll < 0.95:
            return "Approved"
        return "Blocked"
    return "Draft" if rnd.random() < 0.55 else "UnderReview"


def make_schedule(contract: dict) -> None:
    total = contract["total"]
    if contract["direction"] == "CustomerIncoming":
        n = rnd.randint(5, 7)
        descriptions = ["Авансовый платёж заказчика", "Оплата за выполненные работы", "Оплата по справке С-3",
                        "Поступление целевого финансирования", "Оплата за оборудование"]
    else:
        n = rnd.randint(3, 5)
        descriptions = ["Оплата партии материалов", "Расчёт по акту С-2", "Оплата за выполненные работы",
                        "Оплата оборудования", "Окончательный расчёт по договору"]
    weights = [D(str(rnd.uniform(0.8, 1.4))) for _ in range(n)]
    wsum = sum(weights)
    amounts = [money(total * w / wsum) for w in weights]
    amounts[-1] = money(total - sum(amounts[:-1]))
    span = max(30, (contract["end"] - contract["start"]).days)
    for i in range(n):
        planned = contract["start"] + timedelta(days=int(span * (i + 0.5) / n))
        is_paid = planned < TODAY and rnd.random() < 0.82
        SCHEDULE.append({
            "id": gid(f"schedule:{contract['id']}:{i}"),
            "contract_id": contract["id"],
            "planned": planned,
            "amount": amounts[i],
            "is_incoming": contract["direction"] == "CustomerIncoming",
            "is_paid": is_paid,
            "description": descriptions[i % len(descriptions)],
            "created": contract["created"],
        })


# ---------------------------------------------------------------------------
# Договоры
# ---------------------------------------------------------------------------
for p in PROJECTS:
    # генеральный договор с заказчиком
    cust_name, cust_unp = CUSTOMERS[p["year"] % len(CUSTOMERS)]
    SEQ["contract"] += 1
    c = {
        "id": gid(f"contract:{p['code']}:customer"),
        "project": p,
        "number": f"ГП-{p['start'].year}/{SEQ['contract']:03d}",
        "counterparty": cust_name,
        "unp": cust_unp,
        "direction": "CustomerIncoming",
        "total": p["value"],
        "vat": True,
        "vat_rate": D("20.00"),
        "currency": "BYN",
        "start": p["start"],
        "end": p["end"],
        "retention": D("5.00"),
        "penalty": D("0.1000"),
        "max_penalty": D("10.00"),
        "notes": f"Генподрядный договор по объекту «{p['name']}»",
        "created": datetime.combine(p["start"], datetime.min.time()) - timedelta(days=12) + timedelta(hours=11),
        "overrun": False,
        "item": None,
        "object": None,
    }
    c["updated"] = c["created"] + timedelta(hours=2)
    CONTRACTS.append(c)
    make_schedule(c)
    audit(c["created"], p["pm"], "Contract", c["number"], "CREATE_CONTRACT", None,
          f"{c['number']}: {c['total']} BYN", c["notes"])

    for oi, o in enumerate(p["objects"]):
        used_items = 0
        for item in CONTRACT_ITEMS:
            force = used_items < 2
            if not force and rnd.random() < 0.16:
                continue
            limit = p["limits"][(o["id"], item[0])]
            if limit < D("8"):
                continue
            used_items += 1
            overrun = rnd.random() < 0.055
            ratio = D(str(rnd.uniform(1.02, 1.14))) if overrun else D(str(rnd.uniform(0.55, 0.96)))
            total = money(limit * ratio)
            if total < D("5"):
                continue

            obj_days = max(45, (o["end"] - o["start"]).days)
            start = o["start"] + timedelta(days=rnd.randint(0, int(obj_days * 0.45)))
            end = min(p["end"], start + timedelta(days=max(60, int(obj_days * rnd.uniform(0.45, 0.9)))))
            if end <= start:
                end = start + timedelta(days=60)

            supplier = choose_counterparty(item[6])
            retention = D("5.00") if item[6] not in ("materials", "equipment") else (D("2.00") if item[6] == "equipment" else D("0.00"))
            SEQ["contract"] += 1
            contract = {
                "id": gid(f"contract:{p['code']}:{oi}:{item[0]}"),
                "project": p,
                "number": f"СП-{start.year}/{SEQ['contract']:04d}",
                "counterparty": supplier["name"],
                "unp": supplier["unp"],
                "direction": "SupplierSubcontractorOutgoing",
                "total": total,
                "vat": True,
                "vat_rate": D("20.00"),
                "currency": "BYN",
                "start": start,
                "end": end,
                "retention": retention,
                "penalty": D("0.1000"),
                "max_penalty": D("10.00"),
                "notes": f"{item[2]}. {PURPOSE_BY_ITEM.get(item[1], 'Работы по договору')}",
                "created": datetime.combine(start, datetime.min.time()) - timedelta(days=rnd.randint(7, 18)) + timedelta(hours=10),
                "overrun": overrun,
                "item": item,
                "object": o,
            }
            contract["updated"] = contract["created"] + timedelta(hours=rnd.randint(1, 30))

            # дополнительное соглашение
            if rnd.random() < 0.18:
                delta = money(total * D(str(rnd.uniform(-0.06, 0.10))))
                if delta != 0 and total + delta > total * D("0.65"):
                    SEQ["supplement"] += 1
                    signed = min(end - timedelta(days=5), start + timedelta(days=rnd.randint(25, max(30, obj_days // 2))))
                    if signed > TODAY - timedelta(days=1):
                        signed = TODAY - timedelta(days=1)
                    SUPPLEMENTS.append({
                        "id": gid(f"supplement:{contract['id']}:1"),
                        "contract_id": contract["id"],
                        "number": "ДС-1",
                        "delta": delta,
                        "signed": signed,
                        "reason": "Уточнение объёмов работ и стоимости материалов по результатам согласования",
                        "created": datetime.combine(signed, datetime.min.time()) - timedelta(days=3),
                    })
                    total = money(total + delta)
                    contract["total"] = total
                    audit(datetime.combine(signed, datetime.min.time()) + timedelta(hours=12), p["proc"],
                          "Contract", contract["number"], "UPDATE_CONTRACT", None,
                          f"ДС-1 на {delta} BYN", "Подписано дополнительное соглашение")

            CONTRACTS.append(contract)
            make_schedule(contract)
            audit(contract["created"], p["proc"], "Contract", contract["number"], "CREATE_CONTRACT", None,
                  f"{contract['number']}: {contract['total']} BYN", contract["notes"])

            # аванс
            advance = None
            if item[6] in ("subcontractor", "electrical", "plumbing", "finishing", "landscaping", "design") and rnd.random() < 0.42:
                adv_amount = money(total * D(str(rnd.uniform(0.08, 0.18))))
                issued = start + timedelta(days=rnd.randint(5, 20))
                due = issued + timedelta(days=rnd.randint(60, 150))
                advance = {
                    "id": gid(f"advance:{contract['id']}"),
                    "contract": contract,
                    "object": o,
                    "item": item,
                    "amount": adv_amount,
                    "used": D("0"),
                    "issued": issued,
                    "due": due,
                    "status": "Active",
                    "source": rnd.choice(["Собственные средства", "Кредитная линия", "Целевое финансирование заказчика"]),
                    "created": datetime.combine(issued, datetime.min.time()) - timedelta(days=4),
                    "executed": issued < TODAY - timedelta(days=2),
                    "target": adv_amount,
                }
                if advance["executed"]:
                    ADVANCES.append(advance)
                contract["advance"] = advance
            else:
                contract["advance"] = None
    p["contracts"] = [c for c in CONTRACTS if c["project"] is p and c["direction"] == "SupplierSubcontractorOutgoing"]

# договоры, начинающиеся в будущем, оформлены (подписаны) в текущем периоде
for c in CONTRACTS:
    if c["created"].date() > TODAY:
        c["created"] = datetime.combine(TODAY - timedelta(days=rnd.randint(2, 12)), datetime.min.time()) + timedelta(hours=rnd.randint(9, 17))
        c["updated"] = c["created"] + timedelta(hours=rnd.randint(1, 20))

# ---------------------------------------------------------------------------
# Платёжные заявки, платежи, документы, обязательства
# ---------------------------------------------------------------------------
def add_payment(req: dict, requested: date, p: dict) -> None:
    if req["payable"] <= 0:
        return
    pay_date = requested + timedelta(days=rnd.randint(-2, 4))
    approved_day = req["approved"].date() if req.get("approved") else requested
    if pay_date <= approved_day:
        pay_date = approved_day + timedelta(days=1)
    if pay_date > TODAY:
        pay_date = TODAY - timedelta(days=1)
    if pay_date < req["contract"]["start"]:
        pay_date = req["contract"]["start"]
    SEQ["payment"] += 1
    payment = {
        "id": gid(f"payment:{req['id']}"),
        "request_id": req["id"],
        "bank_op": f"BY{pay_date.year}{SEQ['payment']:07d}",
        "date": pay_date,
        "amount": req["payable"],
        "currency": "BYN",
        "rate": D("1.000000"),
        "amount_byn": req["payable"],
        "fx": D("0.0000"),
        "status": "Reconciled" if pay_date < TODAY - timedelta(days=45) or rnd.random() < 0.25 else "Executed",
        "order_no": f"ПП-{pay_date.year}-{SEQ['payment']:05d}",
        "account": f"BY{20 + pay_date.year % 10:02d}AKBB{3012 + SEQ['payment'] % 7000:04d}{SEQ['payment'] % 10000000:07d}",
        "created": datetime.combine(pay_date, datetime.min.time()) + timedelta(hours=17),
    }
    payment["updated"] = payment["created"] + timedelta(minutes=20)
    PAYMENTS.append(payment)
    req["payment"] = payment
    req["paid"] = payment["amount_byn"]

    SEQ["doc"] += 1
    DOCUMENTS.append({
        "id": gid(f"doc:bank:{payment['id']}"),
        "request_id": req["id"],
        "contract_id": req["contract"]["id"],
        "object_id": req["contract"]["object"]["id"],
        "type": "BankStatement",
        "number": f"ВБ-{pay_date.year}-{SEQ['doc']:05d}",
        "date": pay_date,
        "gross": payment["amount"],
        "net": payment["amount"],
        "vat": False,
        "currency": "BYN",
        "advance": D("0"),
        "retention": D("0"),
        "description": "Банковская выписка по исполненному платёжному поручению",
        "contractor": req["contract"]["counterparty"],
        "customer": p["pm"][3],
        "verified": False,
        "created": payment["created"],
    })
    audit(payment["created"], p["acc"], "BankStatement", payment["doc_number"] if "doc_number" in payment else payment["bank_op"],
          "IMPORT_BANK_STATEMENT", None, f"{payment['amount']} BYN",
          f"Загружена выписка, операция {payment['bank_op']}")


def create_request(p: dict, contract: dict, amount: Decimal, planned: date, req_type: str,
                   status: str, purpose: str, advance_offset: Decimal = D("0"),
                   retention: Decimal = D("0"), act_amount: Decimal | None = None,
                   sequence_note: str = "") -> dict:
    SEQ["request"] += 1
    created = datetime.combine(planned, datetime.min.time()) - timedelta(days=rnd.randint(8, 16)) + timedelta(hours=rnd.randint(9, 11))
    if created < datetime.combine(contract["start"], datetime.min.time()) - timedelta(days=20):
        created = datetime.combine(contract["start"], datetime.min.time()) - timedelta(days=10) + timedelta(hours=10)
    # заявки на будущие периоды заводятся заранее, но не ранее вчерашнего дня
    latest_created = datetime.combine(TODAY - timedelta(days=1), datetime.min.time()) + timedelta(hours=17)
    if created > latest_created:
        created = latest_created
    if planned > TODAY:
        status = "Draft" if rnd.random() < 0.6 else ("UnderReview" if status != "Draft" else "Draft")
    number = f"ЗП-{created.year}-{SEQ['request']:05d}"
    submitted = created + timedelta(days=rnd.randint(1, 3), hours=rnd.randint(0, 5))
    if submitted > datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=18):
        submitted = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=12)
    approved = submitted + timedelta(days=rnd.randint(1, 4), hours=rnd.randint(0, 4))
    if approved > datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=10):
        approved = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=9)
    if approved <= submitted:
        approved = submitted + timedelta(hours=1)
    if approved > datetime.combine(planned, datetime.min.time()):
        approved = datetime.combine(planned, datetime.min.time()) - timedelta(hours=4)
    blocked_at = submitted + timedelta(days=1) if status == "Blocked" else None
    executed_at = None
    closed_at = None
    if status in ("Executed", "Closed"):
        executed_at = datetime.combine(planned, datetime.min.time()) + timedelta(hours=15)
        if executed_at > datetime.combine(TODAY, datetime.max.time()):
            executed_at = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=16)
        if status == "Closed":
            closed_at = executed_at + timedelta(days=rnd.randint(1, 8))
            if closed_at.date() > TODAY:
                closed_at = datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=17)
    has_overdue = False
    adv = contract.get("advance")
    if adv and adv.get("executed") and adv["due"] < TODAY and adv["used"] < adv["amount"]:
        has_overdue = True
    overrun = contract.get("overrun", False)
    req = {
        "id": gid(f"req:{contract['id']}:{sequence_note or SEQ['request']}"),
        "project": p,
        "contract": contract,
        "number": number,
        "amount": money(amount),
        "act_amount": money(act_amount if act_amount is not None else (amount if req_type == "CurrentPayment" else 0)),
        "advance_offset": money(advance_offset),
        "retention": money(retention),
        "payable": money(amount - advance_offset - retention),
        "vat": True,
        "vat_rate": D("20.00"),
        "vat_amount": money(amount * D("20") / D("120")),
        "currency": "BYN",
        "rate": D("1.000000"),
        "amount_byn": money(amount),
        "type": req_type,
        "status": status,
        "planned": planned,
        "purpose": trunc(purpose, 500),
        "block_reason": trunc(rnd.choice(BLOCK_REASONS), 500) if status == "Blocked" else None,
        "return_reason": trunc(rnd.choice(RETURN_REASONS if status == "Returned" else REJECT_REASONS), 500)
        if status in ("Returned", "Rejected") else None,
        "overrun_justification": "Согласовано руководством в пределах резерва на непредвиденные расходы (UC04)."
        if overrun and status in ("Approved", "ApprovedByManagement", "Executed", "Closed") else None,
        "has_overdue": has_overdue,
        "overrun_approved": bool(overrun and rnd.random() < 0.7),
        "eds": (uuid.uuid4().hex.upper()[:40] if status in ("Approved", "Executed", "Closed") and rnd.random() < 0.8 else None),
        "eds_at": (approved + timedelta(minutes=15)) if status in ("Approved", "Executed", "Closed") and rnd.random() < 0.75 else None,
        "idempotency": f"idem-{number}" if status in ("Executed", "Closed") else None,
        "submitted": None if status == "Draft" else submitted,
        "blocked_at": blocked_at,
        "approved": approved if status in ("Approved", "Executed", "Closed", "ApprovedByManagement") else None,
        "executed_at": executed_at,
        "closed_at": closed_at,
        "created": created,
        "updated": closed_at or executed_at or blocked_at or approved or submitted or created,
        "payment": None,
        "paid": D("0"),
    }
    if req["payable"] < 0:
        req["payable"] = D("0.0000")
    PAYMENT_REQUESTS.append(req)

    audit(created, p["pm"], "PaymentRequest", number, "CREATE_REQUEST", None,
          f"{number}:{status}:{req['amount']} BYN", req["purpose"])
    if req["submitted"]:
        audit(req["submitted"], p["pm"], "PaymentRequest", number, "SUBMIT_REQUEST", "Draft", status, number)
    if status == "Blocked" and blocked_at:
        audit(blocked_at, p["fin"], "PaymentRequest", number, "BLOCK_REQUEST", "UnderReview", "Blocked", req["block_reason"])
    elif status == "Returned":
        audit(req["updated"], p["fin"], "PaymentRequest", number, "RETURN_REQUEST", "UnderReview", "Returned", req["return_reason"])
    elif status == "Rejected":
        audit(req["updated"], p["fin"], "PaymentRequest", number, "REJECT_REQUEST", "UnderReview", "Rejected", req["return_reason"])
    elif status in ("Approved", "Executed", "Closed"):
        audit(req["approved"] or approved, p["fin"], "PaymentRequest", number, "APPROVE_REQUEST",
              "PendingApproval", "Approved", "Подписано ЭЦП" if req["eds"] else "Без ЭЦП")

    if status in ("Executed", "Closed"):
        pay_date = planned
        add_payment(req, pay_date, p)
        if req["payment"]:
            req["executed_at"] = datetime.combine(req["payment"]["date"], datetime.min.time()) + timedelta(hours=16)
            if req["closed_at"] is not None:
                closed = req["executed_at"] + timedelta(hours=rnd.randint(2, 30))
                if closed > datetime.combine(TODAY, datetime.max.time()):
                    closed = req["executed_at"] + timedelta(hours=1)
                req["closed_at"] = closed
            req["updated"] = req["closed_at"] or req["executed_at"]
            audit(req["executed_at"], p["acc"], "PaymentRequest", number, "EXECUTE_PAYMENT",
                  "Approved", "Executed", f"Платёж {req['payment']['order_no']} на {req['payment']['amount']} BYN")
    return req


for contract in CONTRACTS:
    if contract["direction"] != "SupplierSubcontractorOutgoing":
        continue
    p = contract["project"]
    o = contract["object"]
    item = contract["item"]
    adv = contract.get("advance")
    total = contract["total"]
    act_total = money(total * D(str(rnd.uniform(0.82, 0.96))))
    close_obligation = p["end"] < TODAY and rnd.random() < 0.5

    if adv and adv.get("executed"):
        act_total = money(total - adv["amount"]) if close_obligation else money(min(act_total, total - adv["amount"]))
        act_total = max(D("1"), act_total)

    if close_obligation:
        act_total = money(total - adv["amount"]) if adv and adv.get("executed") else total

    # авансовая заявка
    if adv and adv.get("executed"):
        create_request(
            p, contract, adv["amount"], adv["issued"], "Advance", "Executed",
            f"Авансовый платёж по договору {contract['number']} на {PURPOSE_BY_ITEM.get(item[1], 'работы')}",
            sequence_note="advance",
        )
        advance_request = PAYMENT_REQUESTS[-1]
        if adv["issued"] < TODAY - timedelta(days=40) and rnd.random() < 0.5:
            advance_request["status"] = "Closed"
            advance_request["closed_at"] = min(
                (advance_request["executed_at"] or datetime.combine(adv["issued"], datetime.min.time())) + timedelta(days=2),
                datetime.combine(TODAY, datetime.min.time()) + timedelta(hours=19),
            )
            advance_request["updated"] = advance_request["closed_at"]

    n = max(2, min(6, int(round(float(act_total / max(D("1"), total / D("4.5")))))))
    weights = [D(str(rnd.uniform(0.75, 1.3))) for _ in range(n)]
    wsum = sum(weights)
    parts = [money(act_total * w / wsum) for w in weights]
    parts[-1] = money(act_total - sum(parts[:-1]))

    span_start = contract["start"] + timedelta(days=25)
    span_end = max(span_start + timedelta(days=20), contract["end"] - timedelta(days=8))
    span_days = max(20, (span_end - span_start).days)
    retention_total = D("0")
    offset_total = D("0")

    for i, part in enumerate(parts):
        if part <= 0:
            continue
        planned = span_start + timedelta(days=int(span_days * (i + 0.5) / n))
        planned += timedelta(days=rnd.randint(-4, 4))
        if planned < contract["start"]:
            planned = contract["start"] + timedelta(days=10)
        if planned > contract["end"]:
            planned = contract["end"]
        # работы, оплата которых запланирована далеко вперёд, отражаются только в графике платежей
        if planned > TODAY + timedelta(days=20):
            continue
        status = choose_status(planned)
        if status in ("Executed", "Closed") and planned > TODAY - timedelta(days=2):
            status = "Approved"
        retention = money(part * contract["retention"] / D("100"))
        offset = D("0")
        if adv and adv.get("executed") and status in ("Executed", "Closed"):
            target = money(adv["amount"] * part / max(D("1"), act_total))
            remaining = money(adv["amount"] - offset_total)
            offset = min(target, remaining, money(part - retention - D("0.01")))
            if offset < 0:
                offset = D("0")
        retention_total += retention
        offset_total += offset
        req = create_request(
            p, contract, part, planned, "CurrentPayment", status,
            f"{PURPOSE_BY_ITEM.get(item[1], 'Оплата по договору')} {contract['number']}. {o['name']}",
            advance_offset=offset, retention=retention, act_amount=part,
            sequence_note=f"current:{i}",
        )
        if req.get("payment"):
            # уточняем сумму фактического платежа с учётом удержаний
            req["payment"]["amount"] = req["payable"]
            req["payment"]["amount_byn"] = req["payable"]
            req["paid"] = req["payable"]

    # возврат гарантийного удержания по завершённым договорам
    if close_obligation and retention_total > 0 and contract["end"] + timedelta(days=20) <= TODAY:
        refund_planned = contract["end"] + timedelta(days=rnd.randint(10, 30))
        if refund_planned > TODAY - timedelta(days=1):
            refund_planned = TODAY - timedelta(days=1)
        req = create_request(
            p, contract, retention_total, refund_planned, "CurrentPayment", "Closed",
            f"Возврат гарантийного удержания по договору {contract['number']} после устранения замечаний",
            advance_offset=D("0"), retention=D("0"), act_amount=D("0"),
            sequence_note="retention-refund",
        )
        # у такой заявки нет акта С-2: корректируем тип основания
        req["refund"] = True

    paid = money(sum(x["amount_byn"] for x in PAYMENTS if x["request_id"] in {r["id"] for r in PAYMENT_REQUESTS if r["contract"] is contract}))
    if paid > total:
        paid = total
    status = "Open" if paid <= 0 else ("Closed" if paid >= total - D("0.05") else "PartiallyPaid")
    OBLIGATIONS.append({
        "id": gid(f"obligation:{contract['id']}"),
        "contract_id": contract["id"],
        "object_id": o["id"],
        "item_id": item[0],
        "gross": total,
        "paid": paid,
        "status": status,
        "created": datetime.combine(contract["start"], datetime.min.time()) + timedelta(hours=10),
    })

    if adv and adv.get("executed"):
        used = min(adv["amount"], money(offset_total))
        adv["used"] = used
        if used >= adv["amount"] - D("0.01"):
            adv["status"] = "Closed"
        elif adv["due"] < TODAY:
            adv["status"] = "Overdue"
        else:
            adv["status"] = "Active"
        # если заявки ещё не исполнены, фактически использованная сумма меньше
        executed_offsets = sum(r["advance_offset"] for r in PAYMENT_REQUESTS
                               if r["contract"] is contract and r["type"] == "CurrentPayment"
                               and r["status"] in ("Executed", "Closed"))
        adv["used"] = min(adv["amount"], executed_offsets)
        if adv["used"] >= adv["amount"] - D("0.01"):
            adv["status"] = "Closed"
        elif adv["due"] < TODAY:
            adv["status"] = "Overdue"
        else:
            adv["status"] = "Active"

# документы по договорам
for contract in CONTRACTS:
    contract_doc_date = contract["start"] if contract["start"] <= TODAY else contract["created"].date()
    contract_doc_created = min(contract["created"],
                               datetime.combine(contract_doc_date, datetime.min.time()) + timedelta(hours=11))
    SEQ["doc"] += 1
    DOCUMENTS.append({
        "id": gid(f"doc:contract:{contract['id']}"),
        "request_id": None,
        "contract_id": contract["id"],
        "object_id": contract["object"]["id"] if contract["object"] else None,
        "type": "Contract",
        "number": contract["number"],
        "date": contract_doc_date,
        "gross": contract["total"],
        "net": money(contract["total"] / D("1.2")) if contract["vat"] else contract["total"],
        "vat": contract["vat"],
        "currency": "BYN",
        "advance": D("0"),
        "retention": contract["retention"],
        "description": contract["notes"],
        "contractor": contract["counterparty"],
        "customer": "ОАО «МАПИД»",
        "verified": False,
        "created": contract_doc_created,
    })
    SEQ["doc"] += 1
    DOCUMENTS.append({
        "id": gid(f"doc:spec:{contract['id']}"),
        "request_id": None,
        "contract_id": contract["id"],
        "object_id": contract["object"]["id"] if contract["object"] else None,
        "type": "Specification",
        "number": f"СПЕЦ-{SEQ['doc']:05d}",
        "date": contract_doc_date,
        "gross": contract["total"],
        "net": money(contract["total"] / D("1.2")) if contract["vat"] else contract["total"],
        "vat": contract["vat"],
        "currency": "BYN",
        "advance": D("0"),
        "retention": D("0"),
        "description": "Спецификация материалов, объёмов и стоимости работ",
        "contractor": contract["counterparty"],
        "customer": "ОАО «МАПИД»",
        "verified": False,
        "created": contract_doc_created + timedelta(hours=1),
    })

# акты, справки и счета по заявкам
for req in PAYMENT_REQUESTS:
    if req["amount"] <= 0:
        continue
    if req["status"] not in ("Executed", "Closed", "Approved", "ApprovedByManagement", "PendingApproval"):
        continue
    if req["planned"] > TODAY + timedelta(days=25):
        continue
    contract = req["contract"]
    p = req["project"]
    doc_date = req["planned"] - timedelta(days=5)
    if doc_date > TODAY:
        doc_date = TODAY - timedelta(days=1)
    if doc_date < contract["start"]:
        doc_date = contract["start"]
    if req["type"] == "Advance":
        SEQ["doc"] += 1
        DOCUMENTS.append({
            "id": gid(f"doc:invoice:{req['id']}"),
            "request_id": req["id"],
            "contract_id": contract["id"],
            "object_id": contract["object"]["id"],
            "type": "Invoice",
            "number": f"СФ-{doc_date.year}-{SEQ['doc']:05d}",
            "date": doc_date,
            "gross": req["amount"],
            "net": money(req["amount"] / D("1.2")),
            "vat": True,
            "currency": "BYN",
            "advance": D("0"),
            "retention": D("0"),
            "description": "Счёт на авансовый платёж по договору",
            "contractor": contract["counterparty"],
            "customer": p["pm"][3],
            "verified": False,
            "created": datetime.combine(doc_date, datetime.min.time()) + timedelta(hours=10),
        })
        continue
    for dtype, prefix, dd, desc, verified in (
        ("ActS2", "С2", doc_date, "Акт сдачи-приёмки выполненных строительных работ (форма С-2)", True),
        ("CertificateS3", "С3", doc_date + timedelta(days=1), "Справка о стоимости выполненных работ и затрат (форма С-3)", True),
        ("Invoice", "СФ", doc_date, "Счёт-фактура к акту выполненных работ", False),
    ):
        if dd > TODAY:
            dd = TODAY
        if dd < contract["start"]:
            dd = contract["start"]
        SEQ["doc"] += 1
        DOCUMENTS.append({
            "id": gid(f"doc:{dtype}:{req['id']}"),
            "request_id": req["id"],
            "contract_id": contract["id"],
            "object_id": contract["object"]["id"],
            "type": dtype,
            "number": f"{prefix}-{dd.year}-{SEQ['doc']:05d}",
            "date": dd,
            "gross": req["amount"],
            "net": money(req["amount"] / D("1.2")),
            "vat": True,
            "currency": "BYN",
            "advance": req["advance_offset"] if dtype == "ActS2" else D("0"),
            "retention": req["retention"] if dtype == "ActS2" else D("0"),
            "description": desc,
            "contractor": contract["counterparty"],
            "customer": p["pm"][3],
            "verified": verified,
            "created": datetime.combine(dd, datetime.min.time()) + timedelta(hours=11),
        })

# ---------------------------------------------------------------------------
# Заявки на материалы
# ---------------------------------------------------------------------------
MATERIAL_PURPOSE = {
    "Цемент ПЦ 500-Д0": "Кладка внутренних перегородок и подготовка растворов",
    "Плиты перекрытия ПК 60-15-8": "Монтаж перекрытий жилого дома",
    "Арматура А500С Ø12 мм": "Армирование монолитных участков и перекрытий",
    "Бетон товарный B25": "Заливка фундаментной плиты и монолитных поясов",
    "Кирпич керамический М-150": "Кладка наружных стен и вентиляционных каналов",
    "Песок строительный": "Обратная засыпка и подготовка оснований",
    "Щебень гранитный 5–20": "Устройство основания под полы и проезды",
    "Плита минеральная 100 мм": "Утепление наружных ограждающих конструкций",
    "Мембрана ПВХ 1,5 мм": "Устройство кровельного покрытия",
    "Окно ПВХ 1500×1500": "Заполнение оконных проёмов",
    "Лифт пассажирский 1000 кг": "Монтаж вертикального транспорта",
    "Насосное оборудование 45 кВт": "Комплектация индивидуального теплового пункта",
    "Вентиляционная установка 10 000 м³/ч": "Монтаж приточной вентиляции",
    "Щит распределительный ВРУ-1": "Электромонтаж вводно-распределительного устройства",
    "Кондиционер кассетный 7 кВт": "Монтаж системы кондиционирования",
}

MATERIAL_SPECS = [
    "Сертификат соответствия СТБ, паспорт качества, дата изготовления — не ранее 2026 года",
    "Поставка партиями по заявке прораба, разгрузка на объекте силами поставщика",
    "Соответствие ГОСТ и ТУ, наличие протоколов испытаний",
    "Марка и класс должны соответствовать проектной документации, замена — по согласованию",
]

for i in range(270):
    p = PROJECTS[rnd.randrange(len(PROJECTS))]
    o = p["objects"][rnd.randrange(len(p["objects"]))]
    offer = MATERIAL_OFFERS[rnd.randrange(len(MATERIAL_OFFERS))]
    unit = offer["unit"]
    price = offer["price"]
    if price > D("10000"):
        qty = D(str(rnd.randint(1, 4)))
    elif price > D("3000"):
        qty = D(str(rnd.randint(2, 20)))
    elif unit == "т":
        qty = D(str(rnd.randint(4, 45)))
    elif unit == "шт.":
        qty = D(str(rnd.randint(5, 120)))
    elif unit == "м³":
        qty = D(str(rnd.randint(20, 400)))
    elif unit == "м²":
        qty = D(str(rnd.randint(80, 1500)))
    elif unit == "тыс. шт.":
        qty = D(str(rnd.randint(1, 15)))
    elif unit in ("компл.",):
        qty = D(str(rnd.randint(1, 3)))
    elif unit == "м":
        qty = D(str(rnd.randint(50, 800)))
    elif unit == "точка":
        qty = D(str(rnd.randint(20, 200)))
    else:
        qty = D(str(rnd.randint(2, 30)))
    qty = qty.quantize(D("0.001"))

    earliest = max(p["start"] + timedelta(days=20), date(2022, 2, 1))
    latest = min(TODAY - timedelta(days=3), p["end"] - timedelta(days=5))
    if latest <= earliest:
        latest = earliest + timedelta(days=30)
    created = rdate(earliest, latest)
    created_dt = datetime.combine(created, datetime.min.time()) + timedelta(hours=rnd.randint(8, 17), minutes=rnd.randint(0, 59))
    age = (TODAY - created).days
    if age > 120:
        roll = rnd.random()
        status = "Delivered" if roll < 0.72 else "Rejected" if roll < 0.82 else "Ordered" if roll < 0.94 else "Approved"
    elif age > 30:
        roll = rnd.random()
        status = ("Delivered" if roll < 0.45 else "Ordered" if roll < 0.67 else
                  "Approved" if roll < 0.85 else "Rejected" if roll < 0.93 else "Submitted")
    else:
        roll = rnd.random()
        status = ("Submitted" if roll < 0.30 else "Approved" if roll < 0.55 else
                  "Draft" if roll < 0.70 else "Ordered" if roll < 0.85 else
                  "Delivered" if roll < 0.97 else "Rejected")

    submitted = created_dt + timedelta(days=rnd.randint(1, 2), hours=rnd.randint(1, 6)) if status != "Draft" else None
    approved = submitted + timedelta(days=rnd.randint(1, 3), hours=rnd.randint(0, 5)) if status in ("Approved", "Ordered", "Delivered") else None
    ordered = approved + timedelta(days=rnd.randint(1, 4)) if status in ("Ordered", "Delivered") else None
    delivered = ordered + timedelta(days=offer["delivery_days"] + rnd.randint(0, 4)) if status == "Delivered" else None
    rejected = submitted + timedelta(days=rnd.randint(1, 3)) if status == "Rejected" else None
    for stamp in (submitted, approved, ordered, delivered, rejected):
        if stamp and stamp.date() > TODAY:
            stamp = datetime.combine(TODAY - timedelta(days=1), datetime.min.time()) + timedelta(hours=12)

    est_price = D("0")
    est_total = D("0")
    if created < date(2026, 1, 1):
        est_price = money2(price * D(str(rnd.uniform(0.93, 1.08))))
        est_total = money2(qty * est_price)
    agreed_price = None
    agreed_total = None
    if status in ("Approved", "Ordered", "Delivered"):
        agreed_price = money2(price * D(str(rnd.uniform(0.97, 1.05))))
        agreed_total = money2(qty * agreed_price)

    contract = None
    if status in ("Approved", "Ordered", "Delivered") and p["contracts"] and rnd.random() < 0.6:
        candidates = [c for c in p["contracts"] if c["object"] is o and c["item"][0] in ("ST-01", "ST-03")]
        if candidates:
            contract = candidates[rnd.randrange(len(candidates))]

    payment_request_id = None
    if status == "Delivered" and rnd.random() < 0.22:
        candidates = [r for r in PAYMENT_REQUESTS
                      if r["project"] is p and r["contract"]["direction"] == "SupplierSubcontractorOutgoing"
                      and r["contract"]["item"][0] in ("ST-01", "ST-03")
                      and r["status"] in ("Executed", "Closed")]
        if candidates:
            payment_request_id = candidates[rnd.randrange(len(candidates))]["id"]

    SEQ["material"] += 1
    number = f"МЗ-{created:%Y%m%d}-{SEQ['material']:04d}"
    comment = None
    if status in ("Approved", "Ordered", "Delivered"):
        comment = f"Согласовано с поставщиком, срок поставки {offer['delivery_days']} дн.; доставка на объект включена"
    elif status == "Rejected":
        comment = rnd.choice(["Уточните марку материала и условия хранения",
                              "Цена превышает согласованную по договору",
                              "Поставщик не подтвердил наличие на складе"])
    MATERIAL_REQUESTS.append({
        "id": gid(f"material:{i}"),
        "project_id": p["id"],
        "object_id": o["id"],
        "author_id": p["pm"][0],
        "item_id": ITEM_BY_CODE["ST-03"][0] if offer.get("kind") == "equipment" else ITEM_BY_CODE["ST-01"][0],
        "contract_id": contract["id"] if contract else None,
        "supplier_id": offer["supplier_id"],
        "offer_id": offer["id"],
        "payment_request_id": payment_request_id,
        "number": number,
        "material": offer["material"],
        "unit": unit,
        "qty": qty,
        "est_price": est_price,
        "est_total": est_total,
        "required": created + timedelta(days=rnd.randint(3, 25)),
        "purpose": MATERIAL_PURPOSE.get(offer["material"], "Обеспечение строительно-монтажных работ материалами"),
        "spec": rnd.choice(MATERIAL_SPECS),
        "status": status,
        "supplier_name": offer["supplier_name"],
        "agreed_price": agreed_price,
        "agreed_total": agreed_total,
        "comment": comment,
        "submitted": submitted,
        "approved": approved,
        "ordered": ordered,
        "delivered": delivered,
        "rejected": rejected,
        "created": created_dt,
        "updated": delivered or rejected or ordered or approved or submitted or created_dt,
    })
    audit(created_dt, p["pm"], "MaterialRequest", number, "CREATE_MATERIAL_REQUEST", None,
          f"{offer['material']} — {qty} {unit}", "Заявка на обеспечение строительства")
    if submitted:
        audit(submitted, p["pm"], "MaterialRequest", number, "SUBMIT_MATERIAL_REQUEST", "Draft", "Submitted", number)
    if approved:
        audit(approved, p["proc"], "MaterialRequest", number, "APPROVE_MATERIAL_REQUEST", "Submitted", "Approved", comment)
    if rejected:
        audit(rejected, p["proc"], "MaterialRequest", number, "REJECT_MATERIAL_REQUEST", "Submitted", "Rejected", comment)

# ---------------------------------------------------------------------------
# Реестр рисков и версии оценок
# ---------------------------------------------------------------------------
RISK_TEMPLATES = [
    ("Задержка финансирования", "Сезонность поступлений, несогласованный график оплаты заказчиком",
     "Кассовый разрыв, остановка работ и рост накладных расходов", "Финансовый менеджер",
     "Резервный кредитный лимит, приоритизация платежей, ежедневный контроль платёжного календаря",
     "Остаток денежных средств ниже минимального порога", 0.30, 0.030),
    ("Рост цен на материалы", "Инфляция, отказ поставщика от зафиксированной цены",
     "Превышение бюджета проекта, необходимость корректировки лимитов", "Специалист по снабжению",
     "Фиксация цены в договоре, закупка партии, альтернативные поставщики",
     "Рост цены более 5 % к прайс-листу", 0.46, 0.025),
    ("Срыв поставки материалов", "Отсутствие товара на складе, транспортные ограничения",
     "Простой бригад, удорожание работ и сдвиг графика", "Специалист по снабжению",
     "Страховой запас, два альтернативных поставщика, контроль сроков поставки",
     "Просрочка поставки более 3 дней", 0.25, 0.020),
    ("Просроченный аванс подрядчика", "Непредставление актов С-2, нарушение подрядчиком сроков",
     "Иммобилизация средств, необходимость претензионной работы", "Финансовый менеджер",
     "Удержание из очередных платежей, претензионная работа, контроль Kисп",
     "Kисп ниже 100 % при истёкшем сроке аванса", 0.35, 0.018),
    ("Отставание от графика работ", "Недостаток ресурсов, ошибки календарного планирования",
     "Рост накладных расходов, сдвиг сроков сдачи объекта", "Руководитель проекта",
     "Перепланирование, дополнительные ресурсы, еженедельный контроль EVM",
     "Отставание более 5 % по SPIt", 0.30, 0.022),
    ("Ошибка проектного решения", "Неполные исходные данные, несогласованность разделов проекта",
     "Переделки, дополнительные затраты и задержка работ", "Руководитель проекта",
     "Экспертиза решений до закупки, авторский надзор, контроль коллизий",
     "Замечания к проектной документации при экспертизе", 0.15, 0.030),
    ("Изменение требований заказчика", "Уточнение объёмов, смена архитектурных и технологических решений",
     "Дополнительные затраты, сдвиг сроков, корректировка бюджета", "Руководитель проекта",
     "Фиксация объёма работ, дополнительное соглашение, управление изменениями",
     "Поступление изменения задания от заказчика", 0.25, 0.018),
    ("Неплатёж заказчика", "Финансовые трудности заказчика, задержка бюджетного финансирования",
     "Нехватка оборотных средств, остановка финансирования", "Финансовый менеджер",
     "График авансирования, банковская гарантия, контроль дебиторской задолженности",
     "Просрочка поступления более 10 дней", 0.20, 0.040),
    ("Авария, форс-мажор", "Природные условия, отказ грузоподъёмной техники",
     "Перенос сроков, восстановительные работы, травматизм", "Руководитель организации",
     "Страхование строительно-монтажных рисков, резерв времени, планы реагирования",
     "Страховое событие или предписание надзорного органа", 0.10, 0.045),
    ("Ошибка классификации затрат", "Расхождение справочников статей и аналитики Инструкции № 53",
     "Искажение себестоимости, замечания при проверке", "Бухгалтер",
     "Справочник статей, четырёхглазая проверка, сверка с 1С",
     "Расхождение аналитики объект + статья", 0.30, 0.010),
    ("Компрометация учётной записи", "Слабая аутентификация, ошибка прав доступа",
     "Ущерб от несанкционированных платежей, блокировка операций", "Администратор системы",
     "Двухфакторная аутентификация, аудит доступа, ограничение прав",
     "Неудачные входы и аномальные права пользователя", 0.15, 0.035),
    ("Отказ ИТ-инфраструктуры", "Сбой сервера, ошибка резервного копирования",
     "Простой системы, потеря платёжных данных", "Администратор системы",
     "Резервное копирование, географическая репликация, контроль восстановления",
     "Сбой репликации или ошибка backup", 0.10, 0.030),
]

for p in PROJECTS:
    count = rnd.randint(6, 10)
    picks = rnd.sample(RISK_TEMPLATES, count)
    max_versions = 1
    for ri, (event, cause, consequence, owner, mitigation, indicator, pbase, frac) in enumerate(picks):
        code = f"R-{ri + 1:02d}"
        created = datetime.combine(p["start"], datetime.min.time()) + timedelta(days=rnd.randint(5, 75), hours=rnd.randint(9, 16))
        if created.date() > TODAY:
            created = datetime.combine(TODAY, datetime.min.time()) - timedelta(days=20)
        prob = D(str(max(0.03, min(0.75, pbase * rnd.uniform(0.8, 1.2)))))
        impact = money(p["value"] * D(str(frac * rnd.uniform(0.85, 1.2))))
        pscore = max(1, min(5, int(prob * 5 + D("0.9999"))))
        rel = float(impact / p["value"])
        iscore = 2 if rel < 0.012 else 3 if rel < 0.022 else 4 if rel < 0.038 else 5
        integral = pscore * iscore
        emv = money(prob * impact)
        nver = 1
        if rnd.random() < 0.55:
            nver += 1
        if nver == 2 and rnd.random() < 0.18:
            nver += 1
        max_versions = max(max_versions, nver)
        versions = []
        vp = prob
        vi = impact
        vdate = created
        for v in range(1, nver + 1):
            if v > 1:
                vp = D(str(max(0.03, min(0.8, float(vp) * rnd.uniform(0.78, 1.12)))))
                vi = money(vi * D(str(rnd.uniform(1.0, 1.15))))
                vdate = vdate + timedelta(days=rnd.randint(150, 260))
                if vdate.date() > TODAY:
                    vdate = datetime.combine(TODAY, datetime.min.time()) - timedelta(days=5)
            versions.append({
                "version": v,
                "prob": vp,
                "impact": vi,
                "emv": money(vp * vi),
                "date": vdate,
            })
        latest = versions[-1]
        status = "Identified"
        if p["end"] < TODAY:
            roll = rnd.random()
            status = ("Closed" if roll < 0.45 else "Monitoring" if roll < 0.75 else
                      "Realized" if roll < 0.85 else "Treating" if roll < 0.95 else "Analyzed")
        else:
            roll = rnd.random()
            status = ("Treating" if roll < 0.35 else "Monitoring" if roll < 0.70 else
                      "Analyzed" if roll < 0.85 else "Identified" if roll < 0.95 else "Realized")
        residual_prob = D(str(max(0.01, min(0.8, float(latest["prob"]) * rnd.uniform(0.35, 0.7)))))
        residual_emv = money(residual_prob * latest["impact"])
        linked = None
        if p["contracts"] and rnd.random() < 0.7:
            linked = p["contracts"][rnd.randrange(len(p["contracts"]))]
        risk = {
            "id": gid(f"risk:{p['code']}:{code}"),
            "project": p,
            "code": code,
            "event": event,
            "cause": cause,
            "consequence": consequence,
            "prob": latest["prob"],
            "impact": latest["impact"],
            "pscore": max(1, min(5, int(latest["prob"] * 5 + D("0.9999")))),
            "iscore": iscore,
            "integral": 0,
            "emv": latest["emv"],
            "owner": owner,
            "mitigation": mitigation,
            "indicator": indicator,
            "trigger": rnd.random() < 0.08,
            "res_prob": residual_prob,
            "res_emv": residual_emv,
            "status": status,
            "linked_contract": linked["id"] if linked else None,
            "linked_item": linked["item"][1] if linked else None,
            "current_version": nver,
            "created": created,
            "updated": latest["date"],
            "versions": versions,
        }
        risk["integral"] = risk["pscore"] * risk["iscore"]
        mintegral = risk["pscore"] * risk["iscore"]
        if mintegral > 25:
            risk["iscore"] = max(1, 25 // risk["pscore"])
            risk["integral"] = risk["pscore"] * risk["iscore"]
        RISKS.append(risk)
        audit(created, p["risk"], "Risk", f"{p['code']}:{code}", "CREATE_RISK", None,
              f"{event}; EMV={emv}", cause)
        for v in versions:
            audit(v["date"], p["risk"], "Risk", f"{p['code']}:{code}", "ASSESS_RISK",
                  None, f"P={v['prob']}, I={v['impact']}, EMV={v['emv']}", "Переоценка риска")

# согласованный резерв P80 на каждом шаге оценки
for p in PROJECTS:
    pr = [r for r in RISKS if r["project"] is p]
    if not pr:
        continue
    maxv = max(len(r["versions"]) for r in pr)
    for v in range(1, maxv + 1):
        total_emv = sum((r["versions"][min(v, len(r["versions"])) - 1]["emv"] for r in pr), D("0"))
        reserve = money(total_emv * D("1.35"))
        for r in pr:
            if len(r["versions"]) >= v:
                RISK_ASSESSMENTS.append({
                    "id": gid(f"ra:{r['id']}:{v}"),
                    "risk_id": r["id"],
                    "version": v,
                    "prob": r["versions"][v - 1]["prob"],
                    "impact": r["versions"][v - 1]["impact"],
                    "emv": r["versions"][v - 1]["emv"],
                    "res_prob": (D(str(max(0.01, min(0.8, float(r["versions"][v - 1]["prob"]) * rnd.uniform(0.4, 0.75)))))
                                 if v == len(r["versions"]) else None),
                    "res_emv": None,
                    "p80": reserve,
                    "date": r["versions"][v - 1]["date"],
                    "user": p["risk"][0],
                    "comment": "Плановая переоценка по итогам мониторинга" if v > 1 else "Первичная оценка при регистрации риска",
                    "created": r["versions"][v - 1]["date"],
                })
                ra = RISK_ASSESSMENTS[-1]
                if ra["res_prob"] is not None:
                    ra["res_emv"] = money(ra["res_prob"] * ra["impact"])

# ---------------------------------------------------------------------------
# Уведомления, журнал аудита, курсы валют и нормативные правила
# ---------------------------------------------------------------------------
# уведомления по сработавшим триггерам рисков
triggered = [r for r in RISKS if r["trigger"]]
for r in triggered[:12]:
    when = datetime.combine(max(r["created"].date(), TODAY - timedelta(days=rnd.randint(5, 90))), datetime.min.time()) + timedelta(hours=rnd.randint(9, 18))
    NOTIFICATIONS.append({
        "id": gid(f"notification:risk:{r['id']}"),
        "user_id": r["project"]["risk"][0],
        "role": None,
        "title": f"Сработал триггер риска {r['code']}",
        "message": f"Проект «{r['project']['name']}»: {r['event']}. Ранний индикатор: {r['indicator']}. Требуется переоценка EMV и плана реагирования.",
        "severity": "Critical" if r["emv"] > r["project"]["value"] * D("0.02") else "Warning",
        "category": "RiskTrigger",
        "is_read": rnd.random() < 0.4,
        "created": when,
        "link": f"/projects/{r['project']['id']}/risks/{r['id']}",
    })

# кассовые разрывы и перерасход лимитов
gap_count = 0
for p in PROJECTS:
    obligations = [o for o in OBLIGATIONS if o["object_id"] in {x["id"] for x in p["objects"]}]
    if not obligations:
        continue
    spent = sum((o["gross"] for o in obligations), D("0"))
    budget = sum(p["limits"].values(), D("0"))
    if spent > budget * D("0.98"):
        gap_count += 1
        when = datetime.combine(TODAY - timedelta(days=rnd.randint(10, 150)), datetime.min.time()) + timedelta(hours=rnd.randint(9, 18))
        NOTIFICATIONS.append({
            "id": gid(f"notification:cash:{p['id']}"),
            "user_id": None,
            "role": "FIN",
            "title": "Риск кассового разрыва по проекту",
            "message": f"По проекту «{p['name']}» обязательства ({spent} тыс. BYN) приблизились к утверждённому бюджету ({budget} тыс. BYN). Требуется пересмотр платёжного календаря.",
            "severity": "Critical" if spent > budget else "Warning",
            "category": "CashGap",
            "is_read": rnd.random() < 0.5,
            "created": when,
            "link": f"/projects/{p['id']}",
        })
    if gap_count >= 8:
        break

pending = [r for r in PAYMENT_REQUESTS if r["status"] in ("PendingApproval", "ApprovedByManagement") and r["planned"] >= TODAY - timedelta(days=30)]
for r in pending[:14]:
    when = r["submitted"] or r["created"]
    if when.date() > TODAY:
        continue
    NOTIFICATIONS.append({
        "id": gid(f"notification:approval:{r['id']}"),
        "user_id": None,
        "role": "FIN",
        "title": "Заявка ожидает согласования",
        "message": f"Заявка {r['number']} на {r['amount']} тыс. BYN по проекту «{r['project']['name']}» находится в статусе {r['status']} более трёх дней.",
        "severity": "Warning",
        "category": "ApprovalDue",
        "is_read": rnd.random() < 0.45,
        "created": when,
        "link": f"/requests/{r['id']}",
    })

overdue_adv = [a for a in ADVANCES if a["status"] == "Overdue"]
for a in overdue_adv[:10]:
    when = datetime.combine(min(TODAY, a["due"] + timedelta(days=rnd.randint(1, 20))), datetime.min.time()) + timedelta(hours=10)
    NOTIFICATIONS.append({
        "id": gid(f"notification:advance:{a['id']}"),
        "user_id": None,
        "role": "FIN",
        "title": "Просроченный аванс по договору",
        "message": f"По договору {a['contract']['number']} не закрыт аванс: использовано {a['used']} из {a['amount']} тыс. BYN, срок истёк {dstr(a['due'])}.",
        "severity": "Critical",
        "category": "OverdueAdvance",
        "is_read": rnd.random() < 0.3,
        "created": when,
        "link": f"/contracts/{a['contract']['id']}",
    })

# системные уведомления (резервное копирование, интеграция, регламентные работы)
for i in range(18):
    when = datetime.combine(TODAY - timedelta(days=rnd.randint(0, 300)), datetime.min.time()) + timedelta(hours=rnd.randint(1, 6))
    NOTIFICATIONS.append({
        "id": gid(f"notification:system:{i}"),
        "user_id": ADMIN_ID if i % 3 == 0 else None,
        "role": None if i % 3 == 0 else "ADMIN",
        "title": rnd.choice(["Резервное копирование завершено", "Обновлены нормативные правила", "Загружена банковская выписка", "Плановая проверка журнала аудита"]),
        "message": rnd.choice([
            "Ежедневная резервная копия базы данных успешно создана, проверка восстановления пройдена.",
            "Справочник нормативных правил обновлён, изменения вступили в силу с текущей даты.",
            "Импорт выписки MT940 выполнен, дубли операций не обнаружены.",
            "Регламентная проверка целостности журнала аудита завершена без замечаний.",
        ]),
        "severity": "Info",
        "category": "System",
        "is_read": rnd.random() < 0.8,
        "created": when,
        "link": "/audit",
    })

# события аутентификации и работы с отчётами
for i in range(420):
    user = USERS[rnd.randrange(len(USERS))]
    day = rdate(date(2022, 1, 10), TODAY)
    when = datetime.combine(day, datetime.min.time()) + timedelta(hours=rnd.randint(8, 19), minutes=rnd.randint(0, 59))
    success = rnd.random() > 0.06
    AUDIT.append((
        user[0],
        user[2],
        when,
        "Auth",
        user[2],
        "LOGIN_SUCCESS" if success else "LOGIN_FAILED",
        None,
        rnd.choice(["WPF", "Web"]),
        f"IP 10.10.{rnd.randint(1, 30)}.{rnd.randint(2, 250)}" if success else "Неверный пароль или истёк срок действия учётной записи",
    ))

for i in range(120):
    user = USERS[rnd.randrange(len(USERS))]
    when = datetime.combine(rdate(date(2022, 2, 1), TODAY), datetime.min.time()) + timedelta(hours=rnd.randint(9, 18))
    AUDIT.append((
        user[0],
        user[2],
        when,
        "Report",
        rnd.choice(["Платёжный календарь", "Реестр рисков", "Исполнение бюджета", "Реестр договоров", "Отчёт по авансам"]),
        "EXPORT_REPORT",
        None,
        rnd.choice(["XLSX", "PDF"]),
        f"Экспортировано строк: {rnd.randint(20, 900)}",
    ))

for i in range(36):
    when = datetime.combine(rdate(date(2022, 3, 1), TODAY), datetime.min.time()) + timedelta(hours=rnd.randint(9, 18))
    AUDIT.append((
        ADMIN_ID,
        "admin",
        when,
        "System",
        rnd.choice(["Нормативные правила", "Резервное копирование", "Интеграция 1С", "Права доступа"]),
        "UPDATE_SETTINGS",
        None,
        None,
        rnd.choice(["Изменены параметры регламентного задания", "Обновлён справочник", "Проверены права ролей"]),
    ))

for s in SUPPLIERS:
    when = datetime.combine(date(2022, 1, 20), datetime.min.time()) + timedelta(days=SUPPLIERS.index(s) * 9, hours=11)
    audit(when, USER_BY_LOGIN["supply"], "Supplier", s["name"], "CREATE_SUPPLIER", None, s["unp"],
          "Поставщик добавлен в реестр, проверены УНП и банковские реквизиты")

# ---------------------------------------------------------------------------
# Курсы валют Национального банка (рабочие дни 2022–2026)
# ---------------------------------------------------------------------------
ANCHORS_USD = [
    (date(2022, 1, 3), 2.55),
    (date(2023, 1, 2), 2.98),
    (date(2024, 1, 2), 3.22),
    (date(2025, 1, 2), 3.30),
    (date(2026, 1, 5), 3.48),
    (date(2026, 12, 10), 3.62),
]


def usd_base(day: date) -> float:
    for i in range(len(ANCHORS_USD) - 1):
        a, av = ANCHORS_USD[i]
        b, bv = ANCHORS_USD[i + 1]
        if a <= day <= b:
            frac = (day - a).days / max(1, (b - a).days)
            return av + (bv - av) * frac
    return ANCHORS_USD[-1][1]


CURRENCY_RATES: list[dict] = []
cur_state = {"USD": 1.0, "EUR": 1.0, "PLN": 1.0, "CNY": 1.0}
cur = date(2022, 1, 3)
while cur <= TODAY:
    if cur.weekday() < 5:
        usd = usd_base(cur)
        eur_ratio = 1.035 + 0.035 * ((cur.month - 1) / 11.0)
        for code, base in (
            ("USD", usd),
            ("EUR", usd * eur_ratio),
            ("PLN", usd * eur_ratio / 4.32),
            ("CNY", usd / 7.18),
        ):
            cur_state[code] *= 1 + rnd.uniform(-0.0035, 0.0035)
            value = base * cur_state[code]
            CURRENCY_RATES.append({
                "id": gid(f"rate:{code}:{cur.isoformat()}"),
                "currency": code,
                "date": cur,
                "rate": rate6(value),
                "created": datetime.combine(cur, datetime.min.time()) + timedelta(hours=12),
            })
    cur += timedelta(days=1)

# ---------------------------------------------------------------------------
# Нормативные правила
# ---------------------------------------------------------------------------
NORM_RULES = [
    ("VAT_RATE", "Базовая ставка НДС", "Налоговый кодекс Республики Беларусь", "20 %", 20, date(2022, 1, 1), None, "Бухгалтер", 1),
    ("RETENTION_DEFAULT", "Гарантийное удержание по договору подряда", "Кодекс Республики Беларусь № 289-З / договор подряда", "5 % от суммы акта", 5, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("PENALTY_DAILY", "Типовая пеня за просрочку обязательства", "Договор / п. 1.3.4", "0,1 % в день, максимально 10 %", 0.1, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("RESERVE_Z_P80", "Квантиль обеспеченности резерва на риски P80", "СТБ ISO 31000-2020 / методика оценки рисков", "z = 0,84 (уровень 80 %)", 0.84, date(2022, 1, 1), None, "Специалист по рискам", 1),
    ("COST_RULE_53", "Отнесение фактических затрат строго на объект и статью", "Постановление МАиС № 53 от 30.05.2024", "Обязательная аналитика: объект + статья затрат", 1, date(2024, 5, 30), None, "Бухгалтер", 1),
    ("ACT_FORMS_29", "Применение форм актов С-2 и справок С-3", "Постановление МАиС № 29 от 20.07.2018", "Формы С-2а, С-2б, С-3а", 1, date(2018, 7, 20), date(2026, 10, 28), "Руководитель проекта", 1),
    ("ACT_FORMS_29", "Применение форм актов С-2 и справок С-3 (редакция 2026 г.)", "Постановление МАиС № 29 от 20.07.2018 (ред. 29.10.2026)", "Формы С-2, С-3 с обязательной фотофиксацией", 1, date(2026, 10, 29), None, "Руководитель проекта", 2),
    ("CURRENCY_NBRB", "Источник официальных курсов валют", "Закон Республики Беларусь о валютном регулировании", "Официальный курс Национального банка", 1, date(2022, 1, 1), None, "Бухгалтер", 1),
    ("ADVANCE_MAX_PERCENT", "Максимальный размер аванса по договору подряда", "Договор подряда / локальный регламент", "Не более 20 % суммы договора", 20, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("ADVANCE_DUE_DAYS", "Типовой срок закрытия аванса актами", "Локальный регламент контроля авансов", "90 календарных дней", 90, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("BUDGET_OVERRUN_LIMIT", "Порог допустимого перерасхода лимита", "Методика бюджетирования", "Не более 5 % без согласования руководства", 5, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("APPROVAL_TIMEOUT_DAYS", "Срок согласования платёжной заявки", "Регламент платёжного календаря", "3 рабочих дня", 3, date(2022, 1, 1), None, "Финансовый менеджер", 1),
    ("EDS_REQUIRED", "Обязательность электронной цифровой подписи", "Регламент ЭДО / договор с банком", "ЭЦП обязательна для утверждённых заявок", 1, date(2022, 1, 1), None, "Администратор системы", 1),
    ("RISK_REVIEW_DAYS", "Периодичность переоценки рисков", "СТБ ISO 31000-2020", "Не реже одного раза в 90 дней", 90, date(2022, 1, 1), None, "Специалист по рискам", 1),
    ("BACKUP_RETENTION_DAYS", "Срок хранения резервных копий", "Политика информационной безопасности", "365 дней", 365, date(2022, 1, 1), None, "Администратор системы", 1),
    ("AUDIT_RETENTION_YEARS", "Срок хранения журнала аудита", "Политика информационной безопасности", "5 лет", 5, date(2022, 1, 1), None, "Администратор системы", 1),
    ("PAYMENT_ORDER_UNIQUE", "Уникальность номера платёжного поручения", "Регламент интеграции с банком", "Повтор номера запрещён", 1, date(2022, 1, 1), None, "Бухгалтер", 1),
    ("MATERIAL_INDEX", "Индекс роста цен на строительные материалы", "Прогноз социально-экономического развития", "8 % к предыдущему году", 8, date(2022, 1, 1), date(2023, 12, 31), "Финансовый менеджер", 1),
    ("MATERIAL_INDEX", "Индекс роста цен на строительные материалы", "Прогноз социально-экономического развития", "11 % к предыдущему году", 11, date(2024, 1, 1), date(2025, 12, 31), "Финансовый менеджер", 2),
    ("MATERIAL_INDEX", "Индекс роста цен на строительные материалы", "Прогноз социально-экономического развития", "9 % к предыдущему году", 9, date(2026, 1, 1), None, "Финансовый менеджер", 3),
]

# ---------------------------------------------------------------------------
# Формирование SQL-скрипта
# ---------------------------------------------------------------------------
W.raw("-- ============================================================================")
W.raw("-- Реалистичный многолетний набор данных (2022–2026 гг.)")
W.raw("-- Сгенерирован database/tools/generate_realistic_seed.py")
W.raw("-- Организация: ОАО «МАПИД», 24 проекта, полный цикл договоров, заявок, платежей,")
W.raw("-- бюджетов, рисков, заявок на материалы и журнала аудита.")
W.raw("-- ВНИМАНИЕ: скрипт заменяет операционные данные, роли и учётные записи сохраняются.")
W.raw("-- ============================================================================")
W.raw("SET NOCOUNT ON;")
W.raw("SET XACT_ABORT ON;")
W.raw("SET DATEFORMAT ymd;")
W.raw("SET QUOTED_IDENTIFIER ON;")
W.raw("SET ANSI_NULLS ON;")
W.raw("GO")
W.raw("")
W.raw("SET NOCOUNT ON;")
W.raw("SET XACT_ABORT ON;")
W.raw("SET QUOTED_IDENTIFIER ON;")
W.raw("SET ANSI_NULLS ON;")
W.raw("")
W.raw("BEGIN TRY")
W.raw("    BEGIN TRANSACTION;")
W.raw("")
W.raw("    -- Очистка операционных таблиц в порядке, безопасном для внешних ключей")
for table in [
    "audit.AuditLogs", "audit.Notifications",
    "finance.MaterialRequests", "finance.Documents", "finance.Payments", "finance.PaymentRequests",
    "finance.Advances", "finance.Obligations", "finance.ContractScheduleItems", "finance.ContractSupplements",
    "risk.RiskAssessments", "risk.Risks", "finance.Contracts",
    "finance.BudgetLimits", "finance.BudgetVersions", "finance.WorkStages", "finance.ConstructionObjects",
    "finance.ProjectAssignments", "finance.Projects", "finance.Portfolios", "finance.Organizations",
    "finance.CostItems", "finance.SupplierOffers", "finance.Suppliers",
    "finance.CurrencyRates", "finance.NormRules",
]:
    W.raw(f"    DELETE FROM {table};")

extra_ids = ", ".join("'" + u[0] + "'" for u in USERS[7:])
W.raw(f"    DELETE FROM security.Users WHERE [Id] IN ({extra_ids});")
W.raw("    UPDATE security.Users SET [CreatedAt] = '2021-12-01T09:00:00', [UpdatedAt] = '2021-12-01T09:00:00', [ConsentDate] = '2021-12-01T09:00:00' WHERE [Id] IN (" +
      ", ".join("'" + u[0] + "'" for u in USERS[:7]) + ");")
W.raw("")

# --- организации и портфели ---
W.comment("Организация и портфели проектов")
org_created = datetime(2022, 1, 5, 9, 0)
W.insert("finance.Organizations",
         ["Id", "Name", "Unp", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[ORG_ID, "ОАО «МАПИД»", "100582333", org_created, org_created, 0]])

portfolio_rows = []
for year in range(2022, 2027):
    pid = PORTFOLIO_2026_ID if year == 2026 else gid(f"portfolio:{year}")
    created = datetime(year, 1, 5, 9, 30)
    name = ("Жилищное и гражданское строительство 2026" if year == 2026
            else f"Портфель проектов {year} года")
    portfolio_rows.append([pid, ORG_ID, name, created, created, 0])
W.insert("finance.Portfolios", ["Id", "OrganizationId", "Name", "CreatedAt", "UpdatedAt", "IsDeleted"], portfolio_rows)

# --- пользователи ---
W.comment("Сотрудники, работавшие с системой в 2022–2026 гг.")
user_rows = []
for i, (uid, rid, login, fullname, email) in enumerate(USERS[7:], start=1):
    created = datetime(2021, 12, 5, 9, 0) + timedelta(days=i)
    user_rows.append([uid, rid, login, PWD, fullname, email, 1, 0, None, 0, None, 1, created, created, created, 0])
W.insert("security.Users",
         ["Id", "RoleId", "Login", "PasswordHash", "FullName", "Email", "IsActive",
          "FailedLoginCount", "LockedUntil", "TwoFactorEnabled", "TwoFactorSecret",
          "PersonalDataConsentGiven", "ConsentDate", "CreatedAt", "UpdatedAt", "IsDeleted"],
         user_rows)

# --- проекты ---
W.comment("Проекты 2022–2026 гг.")
project_rows = []
assignment_rows = []
for p in PROJECTS:
    initial = money(p["value"] * D(str(rnd.uniform(0.08, 0.14))))
    mincash = money(p["value"] * D(str(rnd.uniform(0.03, 0.06))))
    created = datetime.combine(p["start"] - timedelta(days=25), datetime.min.time()) + timedelta(hours=10)
    updated = created + timedelta(days=3)
    pid = PORTFOLIO_2026_ID if p["year"] == 2026 else gid(f"portfolio:{p['year']}")
    project_rows.append([
        p["id"], pid, p["code"], p["name"], p["value"], "BYN", initial, mincash,
        p["start"], p["end"], created, updated, 0,
    ])
    assigned = datetime.combine(p["start"] - timedelta(days=20), datetime.min.time()) + timedelta(hours=9)
    assignment_rows.append([
        gid(f"assignment:{p['id']}"), p["id"], p["pm"][0], "Руководитель проекта (прораб)", 1,
        CEO_ID, assigned, assigned, assigned, 0,
    ])
    for suffix, user, role_name, day_shift in (
        ("fin", p["fin"], "Финансовый менеджер проекта", 21),
        ("acc", p["acc"], "Бухгалтер по проекту", 22),
        ("proc", p["proc"], "Специалист по снабжению", 23),
        ("risk", p["risk"], "Специалист по рискам", 24),
    ):
        extra_at = assigned + timedelta(days=day_shift)
        assignment_rows.append([
            gid(f"assignment:{p['id']}:{suffix}"), p["id"], user[0], role_name, 0,
            CEO_ID, extra_at, extra_at, extra_at, 0,
        ])
W.insert("finance.Projects",
         ["Id", "PortfolioId", "Code", "Name", "ContractValue", "Currency", "InitialCash",
          "MinCashBalance", "PlannedStartDate", "PlannedEndDate", "CreatedAt", "UpdatedAt", "IsDeleted"],
         project_rows)
W.insert("finance.ProjectAssignments",
         ["Id", "ProjectId", "UserId", "ProjectRole", "IsPrimaryManager", "AssignedByUserId",
          "AssignedAt", "CreatedAt", "UpdatedAt", "IsDeleted"],
         assignment_rows)

# --- объекты и etapы ---
W.comment("Объекты строительства")
object_rows = []
for p in PROJECTS:
    for oi, o in enumerate(p["objects"]):
        if p["code"] == "PRJ-2026-01":
            address = "г. Минск, ул. Игуменский тракт, 42" if oi == 0 else "г. Минск, ул. Игуменский тракт, 44"
        elif p["code"] == "PRJ-2026-02":
            address = "г. Минск, ул. Налибокская, 18"
        else:
            address = f"г. Минск, {p['street']}, {p['house'] + oi}"
        created = datetime.combine(o["start"] - timedelta(days=15), datetime.min.time()) + timedelta(hours=10)
        object_rows.append([o["id"], p["id"], o["queue"], o["name"], address, created, created, 0])
W.insert("finance.ConstructionObjects",
         ["Id", "ProjectId", "QueueName", "Name", "Address", "CreatedAt", "UpdatedAt", "IsDeleted"],
         object_rows)

W.comment("Этапы работ и освоение (EVM)")
stage_rows = [[s["id"], s["object_id"], s["name"], s["start"], s["end"], s["pv"], s["ev"], s["ac"],
               s["created"], s["created"], 0] for s in WORK_STAGES]
W.insert("finance.WorkStages",
         ["Id", "ConstructionObjectId", "Name", "PlannedStartDate", "PlannedEndDate",
          "PlannedValuePV", "EarnedValueEV", "ActualCostAC", "CreatedAt", "UpdatedAt", "IsDeleted"],
         stage_rows)

W.comment("Статьи затрат")
item_rows = [[it[0], it[1], it[2], it[3], org_created, org_created, 0] for it in COST_ITEMS]
W.insert("finance.CostItems", ["Id", "Code", "Name", "Category", "CreatedAt", "UpdatedAt", "IsDeleted"], item_rows)

# --- бюджеты ---
W.comment("Версии бюджетов и лимиты")
version_rows = []
for v in BUDGET_VERSIONS:
    version_rows.append([
        v["id"], v["project"]["id"], v["number"], v["status"], v["approved_at"],
        CEO_ID if v["status"] == "Approved" else None, v["comment"], v["created"], v["created"], 0,
    ])
W.insert("finance.BudgetVersions",
         ["Id", "ProjectId", "VersionNumber", "Status", "ApprovedAt", "ApprovedByUserId",
          "Comment", "CreatedAt", "UpdatedAt", "IsDeleted"],
         version_rows)

limit_rows = [[l["id"], l["version_id"], l["object_id"], None, l["item_id"], l["period_start"],
               l["period_end"], l["amount"], l["created"], l["created"], 0] for l in BUDGET_LIMITS]
W.insert("finance.BudgetLimits",
         ["Id", "BudgetVersionId", "ConstructionObjectId", "WorkStageId", "CostItemId",
          "PeriodStart", "PeriodEnd", "Amount", "CreatedAt", "UpdatedAt", "IsDeleted"],
         limit_rows)

# --- поставщики ---
W.comment("Поставщики и предложения")
SUPPLIER_NOTES = {
    "materials": "Поставка строительных материалов, отсрочка 30 дней",
    "subcontractor": "Субподрядные работы, гарантийное удержание 5 %",
    "equipment": "Поставка оборудования, пусконаладка включена",
    "design": "Проектные и изыскательские работы",
    "landscaping": "Благоустройство и озеленение территории",
    "electrical": "Электромонтажные работы и наружное освещение",
    "plumbing": "Санитарно-технические работы",
    "finishing": "Отделочные работы и столярные изделия",
    "logistics": "Транспортные услуги и аренда техники",
}
supplier_rows = []
offer_rows = []
for i, s in enumerate(SUPPLIERS):
    created = datetime(2022, 1, 20, 11, 0) + timedelta(days=i * 9)
    supplier_rows.append([s["id"], s["name"], s["unp"], s["contact"], s["phone"], s["email"],
                          SUPPLIER_NOTES.get(s["kind"], "Поставщик строительных ресурсов"), 1,
                          created, created, 0])
    for o in s["offers"]:
        offer_rows.append([o["id"], o["supplier_id"], o["material"], o["unit"], o["price"],
                           o["delivery_days"], o["valid_until"], "Цена действительна при заказе партии",
                           1, created + timedelta(days=1), created + timedelta(days=1), 0])
W.insert("finance.Suppliers",
         ["Id", "Name", "Unp", "ContactPerson", "Phone", "Email", "Notes", "IsActive",
          "CreatedAt", "UpdatedAt", "IsDeleted"],
         supplier_rows)
W.insert("finance.SupplierOffers",
         ["Id", "SupplierId", "MaterialName", "Unit", "UnitPrice", "DeliveryDays", "ValidUntil",
          "Notes", "IsActive", "CreatedAt", "UpdatedAt", "IsDeleted"],
         offer_rows)

# --- договоры ---
W.comment("Договоры, дополнительные соглашения и графики платежей")
contract_rows = [[
    c["id"], c["project"]["id"], c["number"], c["counterparty"], c["unp"], c["direction"],
    c["total"], 1, c["vat_rate"], c["currency"], c["start"], c["end"], c["retention"],
    c["penalty"], c["max_penalty"], c["notes"], c["created"], c["updated"], 0,
] for c in CONTRACTS]
W.insert("finance.Contracts",
         ["Id", "ProjectId", "Number", "Counterparty", "CounterpartyUnp", "Direction", "TotalAmount",
          "VatIncluded", "VatRate", "Currency", "StartDate", "EndDate", "RetentionPercent",
          "PenaltyRatePerDay", "MaxPenaltyPercent", "SpecificationNotes", "CreatedAt", "UpdatedAt", "IsDeleted"],
         contract_rows)

W.insert("finance.ContractSupplements",
         ["Id", "ContractId", "Number", "AmountDelta", "SignedDate", "Reason", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[s["id"], s["contract_id"], s["number"], s["delta"], s["signed"], s["reason"],
           s["created"], s["created"], 0] for s in SUPPLEMENTS])

W.insert("finance.ContractScheduleItems",
         ["Id", "ContractId", "PlannedDate", "Amount", "IsIncoming", "IsPaid", "Description",
          "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[s["id"], s["contract_id"], s["planned"], s["amount"], 1 if s["is_incoming"] else 0,
           1 if s["is_paid"] else 0, s["description"], s["created"], s["created"], 0] for s in SCHEDULE])

# --- заявки и платежи ---
W.comment("Платёжные заявки")
request_rows = [[
    r["id"], r["project"]["id"], r["contract"]["object"]["id"], r["contract"]["id"],
    r["contract"]["item"][0], r["project"]["current_version"]["id"], r["project"]["pm"][0],
    r["number"], r["amount"], r["act_amount"], r["advance_offset"], r["retention"], r["payable"],
    1, r["vat_rate"], r["vat_amount"], r["currency"], r["rate"], r["amount_byn"], r["type"],
    r["status"], r["planned"], r["purpose"], r["block_reason"], r["return_reason"],
    r["overrun_justification"], 1 if r["has_overdue"] else 0, 1 if r["overrun_approved"] else 0,
    r["eds"], r["eds_at"], r["idempotency"], r["submitted"], r["blocked_at"], r["approved"],
    r["executed_at"], r["closed_at"], r["created"], r["updated"], 0,
] for r in PAYMENT_REQUESTS]
W.insert("finance.PaymentRequests",
         ["Id", "ProjectId", "ConstructionObjectId", "ContractId", "CostItemId", "BudgetVersionId",
          "AuthorUserId", "Number", "Amount", "ActAmount", "AdvanceOffset", "RetentionAmount",
          "PayableAmount", "VatIncluded", "VatRate", "VatAmount", "Currency", "ExchangeRate",
          "AmountInByn", "Type", "Status", "PlannedPaymentDate", "Purpose", "BlockReason",
          "ReturnOrRejectReason", "OverrunJustification", "HasOverdueAdvanceWarning",
          "IsOverrunApproved", "EdsSignatureThumbprint", "EdsSignedAt", "IdempotencyKey",
          "SubmittedAt", "BlockedAt", "ApprovedAt", "ExecutedAt", "ClosedAt", "CreatedAt",
          "UpdatedAt", "IsDeleted"],
         request_rows)

W.comment("Первичные документы (договоры, акты С-2, справки С-3, счета, выписки)")
doc_rows = []
for d in DOCUMENTS:
    year = d["date"].year
    photos = None
    if d["type"] in ("ActS2", "CertificateS3"):
        photos = (f'["documents/{year}/photo_{d["number"]}_1.jpg",'
                  f'"documents/{year}/photo_{d["number"]}_2.jpg",'
                  f'"documents/{year}/photo_{d["number"]}_3.jpg"]')
    doc_rows.append([
        d["id"], d["request_id"], d["contract_id"], d["object_id"], d["type"], d["number"], d["date"],
        d["gross"], d["net"], 1 if d["vat"] else 0, d["currency"], d["advance"], d["retention"],
        f"documents/{year}/{d['number']}.pdf", photos, trunc(d["description"], 1000),
        trunc(d["contractor"], 200), trunc(d["customer"], 200), 1 if d["verified"] else 0,
        d["created"], d["created"], 0,
    ])
W.insert("finance.Documents",
         ["Id", "PaymentRequestId", "ContractId", "ConstructionObjectId", "Type", "Number", "Date",
          "GrossAmount", "NetAmount", "VatIncluded", "Currency", "AdvanceOffset", "RetentionAmount",
          "FilePath", "PhotoEvidencePaths", "ActWorkDescription", "ContractorSigner", "CustomerSigner",
          "IsVerifiedByInstruction53", "CreatedAt", "UpdatedAt", "IsDeleted"],
         doc_rows)

W.comment("Исполненные платежи и банковские операции")
payment_rows = [[
    p["id"], p["request_id"], p["bank_op"], p["date"], p["amount"], p["currency"], p["rate"],
    p["amount_byn"], p["fx"], p["status"], p["order_no"], p["account"], p["created"], p["updated"], 0,
] for p in PAYMENTS]
W.insert("finance.Payments",
         ["Id", "PaymentRequestId", "BankOperationId", "PaymentDate", "Amount", "Currency",
          "ExchangeRate", "AmountInByn", "FxDifference", "Status", "PaymentOrderNumber",
          "CounterpartyAccount", "CreatedAt", "UpdatedAt", "IsDeleted"],
         payment_rows)

W.comment("Обязательства по договорам")
W.insert("finance.Obligations",
         ["Id", "ContractId", "ConstructionObjectId", "CostItemId", "GrossAmount", "PaidAmount",
          "Status", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[o["id"], o["contract_id"], o["object_id"], o["item_id"], o["gross"], o["paid"],
           o["status"], o["created"], o["created"], 0] for o in OBLIGATIONS])

W.comment("Авансы и их использование")
W.insert("finance.Advances",
         ["Id", "ContractId", "ConstructionObjectId", "CostItemId", "Amount", "UsedAmount",
          "IssuedDate", "DueDate", "Status", "FundingSource", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[a["id"], a["contract"]["id"], a["object"]["id"], a["item"][0], a["amount"], a["used"],
           a["issued"], a["due"], a["status"], a["source"], a["created"], a["created"], 0]
          for a in ADVANCES])

# --- материалы ---
W.comment("Заявки на материалы и оборудование")
material_rows = [[
    m["id"], m["project_id"], m["object_id"], m["author_id"], m["item_id"], m["contract_id"],
    m["number"], m["material"], m["unit"], m["qty"], m["est_price"], m["est_total"], m["required"],
    trunc(m["purpose"], 1000), trunc(m["spec"], 2000), m["status"], m["supplier_name"],
    m["agreed_price"], m["agreed_total"], trunc(m["comment"], 1000) if m["comment"] else None,
    m["submitted"], m["approved"], m["ordered"], m["delivered"], m["rejected"], m["created"],
    m["updated"], 0, m["supplier_id"], m["offer_id"], m["payment_request_id"],
] for m in MATERIAL_REQUESTS]
W.insert("finance.MaterialRequests",
         ["Id", "ProjectId", "ConstructionObjectId", "AuthorUserId", "CostItemId", "ContractId",
          "Number", "MaterialName", "Unit", "Quantity", "EstimatedUnitPrice", "EstimatedTotal",
          "RequiredDate", "Purpose", "SpecificationNotes", "Status", "SupplierName",
          "AgreedUnitPrice", "AgreedTotal", "SupplyComment", "SubmittedAt", "ApprovedAt",
          "OrderedAt", "DeliveredAt", "RejectedAt", "CreatedAt", "UpdatedAt", "IsDeleted",
          "SupplierId", "SupplierOfferId", "PaymentRequestId"],
         material_rows)

# --- риски ---
W.comment("Реестр рисков (СТБ ISO 31000-2020)")
risk_rows = []
for r in RISKS:
    linked_item_id = None
    if r["linked_item"]:
        linked_item_id = ITEM_BY_CODE[r["linked_item"]][0]
    risk_rows.append([
        r["id"], r["project"]["id"], r["code"], trunc(r["event"], 300), trunc(r["cause"], 500),
        trunc(r["consequence"], 500), r["prob"], r["impact"], r["pscore"], r["iscore"],
        r["integral"], r["emv"], r["owner"], trunc(r["mitigation"], 500),
        trunc(r["indicator"], 300), 1 if r["trigger"] else 0, r["res_prob"], r["res_emv"],
        r["status"], r["linked_contract"], linked_item_id, r["current_version"],
        r["created"], r["updated"], 0,
    ])
W.insert("risk.Risks",
         ["Id", "ProjectId", "Code", "Event", "Cause", "Consequence", "Probability",
          "MonetaryImpact", "ProbabilityScore", "ImpactScore", "IntegralScore", "Emv",
          "OwnerRole", "Mitigation", "EarlyIndicator", "TriggerFired", "ResidualProbability",
          "ResidualEmv", "Status", "LinkedContractId", "LinkedCostItemId",
          "CurrentAssessmentVersion", "CreatedAt", "UpdatedAt", "IsDeleted"],
         risk_rows)

W.comment("Версии оценок рисков и резерв P80")
W.insert("risk.RiskAssessments",
         ["Id", "RiskId", "Version", "Probability", "MonetaryImpact", "Emv",
          "ResidualProbability", "ResidualEmv", "ProjectReserveP80Snapshot", "AssessedAt",
          "AssessedByUserId", "Comment", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[a["id"], a["risk_id"], a["version"], a["prob"], a["impact"], a["emv"],
           a["res_prob"], a["res_emv"], a["p80"], a["date"], a["user"], a["comment"],
           a["created"], a["created"], 0] for a in RISK_ASSESSMENTS])

# --- уведомления ---
W.comment("Уведомления")
W.insert("audit.Notifications",
         ["Id", "TargetUserId", "TargetRoleCode", "Title", "Message", "Severity", "Category",
          "IsRead", "CreatedAt", "EntityLink"],
         [[n["id"], n["user_id"], n["role"], trunc(n["title"], 200), trunc(n["message"], 1000),
           n["severity"], n["category"], 1 if n["is_read"] else 0, n["created"], n["link"]]
          for n in NOTIFICATIONS])

# --- курсы ---
W.comment("Официальные курсы валют")
W.insert("finance.CurrencyRates",
         ["Id", "Currency", "RateDate", "RateToByn", "CreatedAt", "UpdatedAt", "IsDeleted"],
         [[c["id"], c["currency"], c["date"], c["rate"], c["created"], c["created"], 0]
          for c in CURRENCY_RATES])

W.comment("Нормативные правила")
norm_rows = []
for code, name, source, value_text, numeric, valid_from, valid_to, role, revision in NORM_RULES:
    created = datetime.combine(valid_from, datetime.min.time()) - timedelta(days=15) + timedelta(hours=10)
    norm_rows.append([gid(f"norm:{code}:{revision}"), code, name, source, value_text,
                      D(str(numeric)), valid_from, valid_to, role, revision, created, created, 0])
W.insert("finance.NormRules",
         ["Id", "Code", "Name", "DocumentSource", "ValueText", "NumericValue", "ValidFrom",
          "ValidTo", "ResponsibleRole", "Revision", "CreatedAt", "UpdatedAt", "IsDeleted"],
         norm_rows)

# --- аудит ---
W.comment("Журнал аудита")
AUDIT.sort(key=lambda x: x[2])
W.insert("audit.AuditLogs",
         ["UserId", "UserLogin", "Timestamp", "ObjectName", "ObjectId", "Action",
          "OldValue", "NewValue", "Details"],
         [list(a) for a in AUDIT], batch=120)

W.raw("")
W.raw("    COMMIT TRANSACTION;")
W.raw("END TRY")
W.raw("BEGIN CATCH")
W.raw("    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;")
W.raw("    THROW;")
W.raw("END CATCH;")
W.raw("GO")
W.raw("")
W.raw("-- Контрольные количества записей")
W.raw("SELECT 'Projects' AS Entity, COUNT(*) AS [Count] FROM finance.Projects")
W.raw("UNION ALL SELECT 'Objects', COUNT(*) FROM finance.ConstructionObjects")
W.raw("UNION ALL SELECT 'Contracts', COUNT(*) FROM finance.Contracts")
W.raw("UNION ALL SELECT 'PaymentRequests', COUNT(*) FROM finance.PaymentRequests")
W.raw("UNION ALL SELECT 'Payments', COUNT(*) FROM finance.Payments")
W.raw("UNION ALL SELECT 'Documents', COUNT(*) FROM finance.Documents")
W.raw("UNION ALL SELECT 'Risks', COUNT(*) FROM risk.Risks")
W.raw("UNION ALL SELECT 'AuditLogs', COUNT(*) FROM audit.AuditLogs;")
W.raw("GO")

# ---------------------------------------------------------------------------
# Самопроверка целостности перед записью скрипта
# ---------------------------------------------------------------------------
errors: list[str] = []


def check(cond: bool, message: str) -> None:
    if not cond:
        errors.append(message)


req_numbers = [r["number"] for r in PAYMENT_REQUESTS]
check(len(req_numbers) == len(set(req_numbers)), "Дубли номеров платёжных заявок")
for r in PAYMENT_REQUESTS:
    check(r["amount"] > 0, f"Сумма заявки <= 0: {r['number']}")
    check(r["advance_offset"] >= 0 and r["retention"] >= 0, f"Отрицательное удержание: {r['number']}")
    check(r["advance_offset"] + r["retention"] <= r["amount"], f"offset+retention > amount: {r['number']}")
    check(abs((r["amount"] - r["advance_offset"] - r["retention"]) - r["payable"]) <= D("0.01"),
          f"Payable не сходится: {r['number']}")
    check(r["payable"] >= 0, f"Payable < 0: {r['number']}")
    check(r["status"] in ("Draft", "UnderReview", "Returned", "Blocked", "PendingApproval",
                          "ApprovedByManagement", "Approved", "Executed", "Closed", "Rejected"),
          f"Недопустимый статус заявки: {r['number']}")
    check(r["type"] in ("Advance", "CurrentPayment"), f"Недопустимый тип заявки: {r['number']}")
    if r["status"] in ("Executed", "Closed"):
        check(r.get("payment") is not None, f"Нет платежа у исполненной заявки: {r['number']}")

bank_ops = [p["bank_op"] for p in PAYMENTS]
order_nos = [p["order_no"] for p in PAYMENTS]
check(len(bank_ops) == len(set(bank_ops)), "Дубли BankOperationId")
check(len(order_nos) == len(set(order_nos)), "Дубли номеров платёжных поручений")
for p in PAYMENTS:
    check(p["amount"] > 0 and p["amount_byn"] > 0, f"Платёж <= 0: {p['bank_op']}")

for o in OBLIGATIONS:
    check(o["paid"] <= o["gross"], f"PaidAmount > GrossAmount: {o['id']}")
    check(o["status"] in ("Open", "PartiallyPaid", "Closed"), f"Недопустимый статус обязательства: {o['id']}")

for a in ADVANCES:
    check(a["used"] <= a["amount"], f"UsedAmount > Amount: {a['id']}")
    check(a["issued"] <= a["due"], f"Дата аванса позже срока: {a['id']}")

for r in PAYMENT_REQUESTS:
    check(r["created"].date() <= TODAY, f"Заявка создана в будущем: {r['number']}")
    check(r["planned"] <= TODAY + timedelta(days=21), f"Слишком далёкая дата платежа: {r['number']}")
    if r["submitted"] is not None:
        check(r["created"] <= r["submitted"], f"Заявка подана раньше создания: {r['number']}")
        check(r["submitted"].date() <= TODAY, f"Заявка подана в будущем: {r['number']}")
    if r["approved"] is not None:
        check(r["submitted"] is not None and r["submitted"] <= r["approved"],
              f"Заявка утверждена раньше подачи: {r['number']}")
    if r["executed_at"] is not None:
        check(r["approved"] is not None and r["approved"] <= r["executed_at"],
              f"Платёж исполнен раньше утверждения: {r['number']}")
    if r["closed_at"] is not None:
        check(r["executed_at"] is not None and r["executed_at"] <= r["closed_at"],
              f"Заявка закрыта раньше исполнения: {r['number']}")
        check(r["closed_at"].date() <= TODAY, f"Заявка закрыта в будущем: {r['number']}")

for p in PAYMENTS:
    check(p["date"] <= TODAY, f"Платёж датирован в будущем: {p['bank_op']}")
    check(p["created"].date() <= TODAY, f"Платёж создан в будущем: {p['bank_op']}")

for d in DOCUMENTS:
    check(d["date"] <= TODAY, f"Документ датирован в будущем: {d['number']}")

for a in AUDIT:
    check(a[2].date() <= TODAY, f"Событие аудита в будущем: {a[4]}")

doc_keys = [(d["type"], d["number"], d["date"]) for d in DOCUMENTS]
check(len(doc_keys) == len(set(doc_keys)), "Дубли документов (Type, Number, Date)")

for c in CONTRACTS:
    check(c["end"] >= c["start"], f"Дата окончания договора раньше начала: {c['number']}")
    check(c["total"] >= 0, f"Отрицательная сумма договора: {c['number']}")
    check(c["created"].date() <= TODAY, f"Договор создан в будущем: {c['number']}")

for s in SUPPLEMENTS:
    check(s["signed"] <= TODAY, f"Допсоглашение подписано в будущем: {s['number']}")

check(len({(x["supplier_id"], x["material"], x["unit"]) for x in [o for s in SUPPLIERS for o in s["offers"]]})
      == len([o for s in SUPPLIERS for o in s["offers"]]), "Дубли предложений поставщиков")

for r in RISKS:
    check(0 <= r["prob"] <= 1, f"Вероятность риска вне диапазона: {r['code']}")
    check(1 <= r["pscore"] <= 5 and 1 <= r["iscore"] <= 5, f"Оценка риска вне 1..5: {r['code']}")
    check(1 <= r["integral"] <= 25, f"Интегральная оценка вне 1..25: {r['code']}")
    check(r["integral"] == r["pscore"] * r["iscore"], f"Интегральная оценка не равна произведению: {r['code']}")

ra_keys = [(a["risk_id"], a["version"]) for a in RISK_ASSESSMENTS]
check(len(ra_keys) == len(set(ra_keys)), "Дубли версий оценок рисков")

if errors:
    print("VALIDATION ERRORS:")
    for e in errors[:80]:
        print(" -", e)
    raise SystemExit(1)
print("Validation: OK")

OUT.parent.mkdir(parents=True, exist_ok=True)
W.save(OUT)

print(f"Generated: {OUT}")
print(f"Projects: {len(PROJECTS)}")
print(f"Objects: {len(object_rows)}")
print(f"Work stages: {len(WORK_STAGES)}")
print(f"Budget versions: {len(BUDGET_VERSIONS)}, limits: {len(BUDGET_LIMITS)}")
print(f"Contracts: {len(CONTRACTS)}, supplements: {len(SUPPLEMENTS)}, schedule items: {len(SCHEDULE)}")
print(f"Payment requests: {len(PAYMENT_REQUESTS)}, payments: {len(PAYMENTS)}, documents: {len(DOCUMENTS)}")
print(f"Obligations: {len(OBLIGATIONS)}, advances: {len(ADVANCES)}")
print(f"Material requests: {len(MATERIAL_REQUESTS)}")
print(f"Risks: {len(RISKS)}, assessments: {len(RISK_ASSESSMENTS)}")
print(f"Notifications: {len(NOTIFICATIONS)}, audit: {len(AUDIT)}, rates: {len(CURRENCY_RATES)}, norms: {len(NORM_RULES)}")

