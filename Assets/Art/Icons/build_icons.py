#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Фаунария — генератор rich-иконок (Claymorphism / soft 3D).

Выход:
  svg/<id>.svg          — редактируемые исходники, viewBox 0 0 128 128
  png/256/<id>.png      — нарезанные PNG с альфой
  png/128/<id>.png
  png/64/<id>.png
  contact_sheet.png     — контактный лист для визуальной проверки
  manifest.json         — маппинг GlyphId → файлы и цвета

Рендер SVG→PNG: headless Chrome (на Windows нет libcairo для cairosvg).
Никаких внешних ассетов, шрифтов и эмодзи: только векторные формы.

Стиль (проверено ui-ux-pro-max, style=claymorphism):
  мягкий 3D, chunky, bubbly, скругления 16–24, толстые контуры 3–4px,
  двойные тени (внутренняя + внешняя), пастели, верхний блик.
"""
from __future__ import annotations

import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
SVG_DIR = ROOT / "svg"
PNG_DIR = ROOT / "png"
SIZES = (256, 128, 64)
CHROME = Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe")
if not CHROME.exists():
    CHROME = Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe")

# ============================================================================
# Палитра: тёплый off-white + пастели + насыщенные «чернила» для контуров.
# Каждая иконка = ( lighter, base, deep, ink ) — градиент подложки и обводка.
# ============================================================================
P = {
    "gold":   ("#FFE7B8", "#F6C779", "#D89A3E", "#8A5620"),
    "coral":  ("#FFD9CF", "#F6AA97", "#DE7A68", "#9A4438"),
    "mint":   ("#D6F2E4", "#9BDCBF", "#5CB894", "#2A6E56"),
    "sky":    ("#D8ECFB", "#9CCDF0", "#5A9FD8", "#2C6190"),
    "lilac":  ("#EDE2FB", "#C6ACEE", "#9A76CE", "#5B3D8C"),
    "peach":  ("#FFE6D2", "#F8BE97", "#E3905F", "#8E5129"),
    "rose":   ("#FBDDE6", "#F0AFC4", "#D97A9B", "#8C3C5B"),
    "sand":   ("#F3EADB", "#DFCDB2", "#BFA47E", "#7A6242"),
    "stone":  ("#ECE6DC", "#D2C6B4", "#AFA089", "#6E6049"),
    "leaf":   ("#DCF0D2", "#A8D997", "#6FB45E", "#3A7038"),
    "ember":  ("#FFDCCB", "#F79B7C", "#D9603C", "#8C341C"),
    "violet": ("#E4DCFA", "#B6A2E8", "#8569C4", "#493484"),
    "ice":    ("#DCF3F7", "#A4DCE8", "#5FAFC4", "#2B6A7A"),
    "cream":  ("#FFF6E4", "#F4E2BE", "#DCC08A", "#8A6C34"),
    "slate":  ("#E6EAF0", "#C4CCDA", "#96A2B6", "#4E5A70"),
}

# id → (палитра, человекочитаемое имя, категория)
ICONS = [
    # --- Стихии и ресурсы -------------------------------------------------
    ("flame",        "ember",  "Пламя",            "elements"),
    ("water",        "sky",    "Вода",             "elements"),
    ("wind",         "mint",   "Ветер",            "elements"),
    ("stone",        "sand",   "Камень",           "elements"),
    ("spark",        "violet", "Молния",           "elements"),
    ("hybrid",       "lilac",  "Гибрид",           "elements"),
    ("drop",         "ice",    "Капля",            "elements"),
    # --- Узлы мерж-поля ---------------------------------------------------
    ("egg",          "cream",  "Яйцо",             "nodes"),
    ("chammik",      "peach",  "Чаммик",           "nodes"),
    ("pinnacle",     "gold",   "Предел",           "nodes"),
    # --- Экраны / навигация -----------------------------------------------
    ("tap",          "coral",  "Тап",              "nav"),
    ("blueprint",    "ice",    "Чертёж",           "nav"),
    ("book",         "lilac",  "Книга",            "nav"),
    ("rebirth",      "leaf",   "Перерождение",     "nav"),
    ("sliders",      "slate",  "Отладка",          "nav"),
    ("upgrade",      "mint",   "Улучшения",        "nav"),
    # --- Статусы ----------------------------------------------------------
    ("info",         "sky",    "Информация",       "status"),
    ("lock",         "slate",  "Замок",            "status"),
    ("check",        "leaf",   "Готово",           "status"),
    ("warning",      "coral",  "Внимание",         "status"),
    ("reset",        "gold",   "Сброс",            "status"),
    # --- Экраны и состояния (дизайн-система) ------------------------------
    ("gift",         "gold",   "Подарок дня",      "ui"),
    ("gear",         "slate",  "Настройки",        "ui"),
    ("close",        "rose",   "Закрыть",          "ui"),
    ("chevronRight", "sand",   "Далее",            "ui"),
    ("sparkle",      "gold",   "Новый вид",        "ui"),
    ("sound",        "sky",    "Звук",             "ui"),
    ("vibration",    "lilac",  "Вибрация",         "ui"),
    ("motion",       "mint",   "Анимации",         "ui"),
    ("calendar",     "peach",  "Календарь",        "ui"),
    ("clock",        "ice",    "Время",            "ui"),
    ("coin",         "gold",   "Очки",             "ui"),
    ("heart",        "rose",   "Любимчик",         "ui"),
    ("arrowRight",   "mint",   "Стрелка",          "ui"),
    ("plus",         "leaf",   "Добавить",         "ui"),
    ("trophy",       "gold",   "Легендарный",      "ui"),
    ("play",         "coral",  "Начать",           "ui"),
    # --- Бонус: редкости Чаммиков ----------------------------------------
    ("rarity_common",    "slate",  "Обычный",      "rarity"),
    ("rarity_uncommon",  "leaf",   "Необычный",    "rarity"),
    ("rarity_rare",      "sky",    "Редкий",       "rarity"),
    ("rarity_epic",      "lilac",  "Эпический",    "rarity"),
    ("rarity_legendary", "gold",   "Легендарный",  "rarity"),
    # --- Бонус: игровые действия -----------------------------------------
    ("merge",            "lilac",  "Слияние",      "game"),
    ("autoTap",          "peach",  "Смотритель",   "game"),
]


def esc(s: str) -> str:
    return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


# ============================================================================
# Общая «оболочка» иконки: пузырь-подложка, двойная тень, блик, контур.
# ============================================================================
def shell(pal: str, body: str, icon_id: str, title: str, px: int = 256) -> str:
    lighter, base, deep, ink = P[pal]
    gid = f"g_{icon_id}"
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{px}" height="{px}" viewBox="0 0 128 128" role="img" aria-label="{esc(title)}">
  <title>{esc(title)}</title>
  <defs>
    <linearGradient id="{gid}_bg" x1="0" y1="0" x2="0.25" y2="1">
      <stop offset="0" stop-color="{lighter}"/>
      <stop offset="0.52" stop-color="{base}"/>
      <stop offset="1" stop-color="{deep}"/>
    </linearGradient>
    <linearGradient id="{gid}_gl" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#FFFFFF" stop-opacity="0.85"/>
      <stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/>
    </linearGradient>
    <radialGradient id="{gid}_shadow" cx="0.5" cy="0.5" r="0.5">
      <stop offset="0" stop-color="{ink}" stop-opacity="0.30"/>
      <stop offset="1" stop-color="{ink}" stop-opacity="0"/>
    </radialGradient>
    <filter id="{gid}_blur" x="-40%" y="-40%" width="180%" height="180%">
      <feGaussianBlur stdDeviation="3.2"/>
    </filter>
  </defs>

  <!-- Внешняя мягкая тень (double shadow, слой 1) -->
  <ellipse cx="64" cy="112" rx="40" ry="9" fill="url(#{gid}_shadow)" filter="url(#{gid}_blur)"/>

  <!-- Пузырь-подложка: градиент + толстый контур 3.5px + внутренняя тень -->
  <rect x="8" y="6" width="112" height="110" rx="34"
        fill="url(#{gid}_bg)" stroke="{ink}" stroke-opacity="0.42" stroke-width="3.5"/>
  <rect x="12.5" y="10.5" width="103" height="101" rx="29"
        fill="none" stroke="#FFFFFF" stroke-opacity="0.55" stroke-width="2.5"/>
  <path d="M18 40 Q18 14 44 12 Q68 10 92 15 Q108 18 108 34 Q80 26 56 30 Q30 34 18 40 Z"
        fill="url(#{gid}_gl)" opacity="0.62"/>

  <!-- Символ -->
{body}

  <!-- Нижняя внутренняя тень для объёма -->
  <path d="M14 86 Q64 122 114 86 Q114 108 92 112 L36 112 Q14 108 14 86 Z"
        fill="{ink}" opacity="0.10"/>
</svg>
"""


# ============================================================================
# Формы символов. Каждая — объёмная: тёмный «низ» + светлый «верх» + блик.
# Все координаты в системе 128×128, символ занимает примерно 34..94.
# ============================================================================

def sym(pal: str, dark: str, light: str, stroke: float = 3.0) -> tuple[str, str, str]:
    """Вспомогательные цвета для объёмного символа."""
    lighter, base, deep, ink = P[pal]
    return (deep, lighter, ink)


def shape_flame() -> str:
    return """  <path d="M64 30 C48 46 42 56 42 70 C42 86 52 96 64 96 C78 96 88 86 88 70 C88 58 82 50 76 42 C75 55 70 60 66 60 C67 48 64 38 64 30 Z"
      fill="#E9763F" stroke="#8C341C" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 56 C57 66 55 72 55 79 C55 87 59 92 64 92 C71 92 75 87 75 79 C75 71 70 66 64 56 Z"
      fill="#FFD9A0"/>
  <path d="M61 62 C57 70 58 78 61 82" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="3" stroke-linecap="round"/>"""


def shape_water() -> str:
    return """  <path d="M64 30 C50 48 40 62 40 74 C40 88 51 97 64 97 C77 97 88 88 88 74 C88 62 78 48 64 30 Z"
      fill="#6BA9DE" stroke="#2C6190" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 38 C53 54 46 66 46 76 C46 85 53 91 64 91 Z" fill="#C9E7FA" opacity="0.85"/>
  <path d="M50 70 Q48 80 54 86" fill="none" stroke="#FFFFFF" stroke-opacity="0.8" stroke-width="3.5" stroke-linecap="round"/>
  <ellipse cx="64" cy="35" rx="5" ry="3" fill="#FFFFFF" opacity="0.8"/>"""


def shape_wind() -> str:
    return """  <g fill="none" stroke="#2A6E56" stroke-width="3.2" stroke-linecap="round">
    <path d="M36 50 H78 A11 11 0 1 0 67 39"/>
    <path d="M32 66 H88 A11 11 0 1 1 77 77"/>
    <path d="M40 82 H68 A9 9 0 1 1 59 91"/>
  </g>
  <g fill="none" stroke="#D6F2E4" stroke-width="4.5" stroke-linecap="round" opacity="0.9">
    <path d="M38 47 H74"/>
    <path d="M34 63 H84"/>
  </g>
  <g fill="none" stroke="#FFFFFF" stroke-width="2" stroke-linecap="round" opacity="0.85">
    <path d="M40 44 H62"/><path d="M36 60 H58"/>
  </g>"""


def shape_stone() -> str:
    return """  <path d="M64 30 L90 42 L96 74 L64 96 L32 74 L38 42 Z"
      fill="#C6B298" stroke="#7A6242" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 30 L90 42 L64 58 L38 42 Z" fill="#F0E3CC"/>
  <path d="M64 58 L96 74 L64 96 Z" fill="#9C8A70" opacity="0.65"/>
  <path d="M38 42 L64 58 L32 74 Z" fill="#E0CDAE" opacity="0.8"/>
  <path d="M64 30 L64 58" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2.5"/>"""


def shape_spark() -> str:
    # Классический зигзаг-разряд: читается как молния, не как звезда/капля.
    return """  <path d="M72 26 L44 66 H60 L52 100 L88 54 H70 L80 26 Z"
      fill="#A88AE0" stroke="#493484" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M72 26 L60 64 H68 L54 96 L84 56 H70 L78 30 Z" fill="#F0E6FF" opacity="0.92"/>
  <path d="M70 32 L58 62" fill="none" stroke="#FFFFFF" stroke-opacity="0.8" stroke-width="2.6" stroke-linecap="round"/>
  <circle cx="90" cy="34" r="3" fill="#FFFFFF" opacity="0.7"/>
  <circle cx="38" cy="86" r="2.5" fill="#FFFFFF" opacity="0.6"/>"""


def shape_hybrid() -> str:
    return """  <circle cx="49" cy="64" r="24" fill="#C6ACEE" stroke="#5B3D8C" stroke-width="3.2" opacity="0.92"/>
  <circle cx="79" cy="64" r="24" fill="#9CCDF0" stroke="#2C6190" stroke-width="3.2" opacity="0.82"/>
  <path d="M64 44 A24 24 0 0 0 64 84 A24 24 0 0 0 64 44 Z" fill="#E6D8FA" opacity="0.9"/>
  <ellipse cx="42" cy="54" rx="8" ry="5" fill="#FFFFFF" opacity="0.55"/>
  <ellipse cx="72" cy="54" rx="8" ry="5" fill="#FFFFFF" opacity="0.45"/>"""


def shape_drop() -> str:
    return """  <path d="M64 28 C64 28 38 60 38 76 C38 90 49 99 64 99 C79 99 90 90 90 76 C90 60 64 28 64 28 Z"
      fill="#79C4D8" stroke="#2B6A7A" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 34 C58 48 46 66 46 77 C46 86 52 92 60 93 C50 88 48 76 52 66 Z" fill="#D9F4F8" opacity="0.9"/>
  <ellipse cx="54" cy="70" rx="4" ry="7" fill="#FFFFFF" opacity="0.72" transform="rotate(-20 54 70)"/>"""


def shape_egg() -> str:
    return """  <ellipse cx="64" cy="66" rx="27" ry="34" fill="#F4E2BE" stroke="#8A6C34" stroke-width="3.2"/>
  <ellipse cx="64" cy="66" rx="20" ry="27" fill="#FFF6E4" opacity="0.85"/>
  <path d="M40 72 Q48 62 56 72 Q64 82 72 72 Q80 62 88 72" fill="none" stroke="#DCC08A" stroke-width="3.2" stroke-linecap="round"/>
  <ellipse cx="54" cy="48" rx="7" ry="10" fill="#FFFFFF" opacity="0.7" transform="rotate(-25 54 48)"/>"""


def shape_chammik() -> str:
    return """  <circle cx="64" cy="64" r="31" fill="#F8BE97" stroke="#8E5129" stroke-width="3.2"/>
  <path d="M42 46 Q50 32 64 34 Q78 32 86 46" fill="none" stroke="#8E5129" stroke-width="3.2" stroke-linecap="round"/>
  <ellipse cx="64" cy="58" rx="23" ry="20" fill="#FFE6D2" opacity="0.85"/>
  <circle cx="54" cy="60" r="4.6" fill="#5B3A22"/>
  <circle cx="74" cy="60" r="4.6" fill="#5B3A22"/>
  <circle cx="55" cy="58.5" r="1.6" fill="#FFFFFF"/>
  <circle cx="75" cy="58.5" r="1.6" fill="#FFFFFF"/>
  <path d="M56 74 Q64 82 72 74" fill="none" stroke="#8E5129" stroke-width="3" stroke-linecap="round"/>
  <circle cx="44" cy="70" r="4" fill="#F0AFC4" opacity="0.65"/>
  <circle cx="84" cy="70" r="4" fill="#F0AFC4" opacity="0.65"/>"""


def shape_pinnacle() -> str:
    star = "M64 28 L72 50 L95 50 L77 64 L84 88 L64 74 L44 88 L51 64 L33 50 L56 50 Z"
    return f"""  <path d="{star}" fill="#F6C779" stroke="#8A5620" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 34 L70 52 L64 70 L58 52 Z" fill="#FFF0CC" opacity="0.85"/>
  <circle cx="64" cy="62" r="6" fill="#FFFFFF" opacity="0.9"/>
  <circle cx="60" cy="45" r="2.5" fill="#FFFFFF" opacity="0.85"/>"""


def shape_tap() -> str:
    return """  <circle cx="64" cy="64" r="30" fill="#F6AA97" stroke="#9A4438" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="21" fill="#FFD9CF"/>
  <circle cx="64" cy="64" r="11" fill="#DE7A68" stroke="#9A4438" stroke-width="2.6"/>
  <circle cx="64" cy="64" r="4.5" fill="#FFFFFF" opacity="0.9"/>
  <ellipse cx="54" cy="48" rx="9" ry="5" fill="#FFFFFF" opacity="0.55" transform="rotate(-30 54 48)"/>
  <path d="M36 38 A34 34 0 0 1 50 28" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="3" stroke-linecap="round"/>"""


def shape_blueprint() -> str:
    return """  <rect x="34" y="30" width="60" height="68" rx="9" fill="#A4DCE8" stroke="#2B6A7A" stroke-width="3.2"/>
  <rect x="41" y="37" width="46" height="54" rx="5" fill="#E6F7FA" opacity="0.9"/>
  <g stroke="#5FAFC4" stroke-width="2.4">
    <path d="M41 53 H87 M41 69 H87 M41 85 H87 M54 37 V91 M70 37 V91"/>
  </g>
  <rect x="46" y="42" width="14" height="14" rx="3" fill="#79C4D8" stroke="#2B6A7A" stroke-width="2.2"/>
  <rect x="70" y="58" width="14" height="14" rx="3" fill="#79C4D8" stroke="#2B6A7A" stroke-width="2.2"/>
  <path d="M41 37 H87" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.5"/>"""


def shape_book() -> str:
    return """  <path d="M32 34 Q48 28 64 36 Q80 28 96 34 V92 Q80 86 64 94 Q48 86 32 92 Z"
      fill="#C6ACEE" stroke="#5B3D8C" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M36 38 Q50 33 62 40 V89 Q50 83 36 88 Z" fill="#F2EAFD"/>
  <path d="M92 38 Q78 33 66 40 V89 Q78 83 92 88 Z" fill="#E3D4F7"/>
  <path d="M64 36 V94" stroke="#5B3D8C" stroke-width="2.6"/>
  <g stroke="#9A76CE" stroke-width="2.2" stroke-linecap="round">
    <path d="M41 50 H57 M41 60 H57 M71 50 H87 M71 60 H87"/>
  </g>"""


def shape_rebirth() -> str:
    return """  <path d="M64 30 A34 34 0 1 1 34 74" fill="none" stroke="#3A7038" stroke-width="9" stroke-linecap="round"/>
  <path d="M64 30 A34 34 0 0 0 30 64" fill="none" stroke="#A8D997" stroke-width="5" stroke-linecap="round" opacity="0.9"/>
  <path d="M25 60 L34 74 L46 66" fill="#6FB45E" stroke="#3A7038" stroke-width="3" stroke-linejoin="round"/>
  <circle cx="64" cy="64" r="13" fill="#DCF0D2" stroke="#3A7038" stroke-width="3"/>
  <path d="M64 56 V72 M57 64 H71" stroke="#3A7038" stroke-width="3" stroke-linecap="round"/>"""


def shape_sliders() -> str:
    return """  <rect x="34" y="30" width="60" height="68" rx="12" fill="#C4CCDA" stroke="#4E5A70" stroke-width="3.2"/>
  <g stroke="#4E5A70" stroke-width="3" stroke-linecap="round">
    <path d="M44 48 H84 M44 64 H84 M44 80 H84"/>
  </g>
  <g stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2" stroke-linecap="round">
    <path d="M44 45 H84 M44 61 H84 M44 77 H84"/>
  </g>
  <circle cx="56" cy="48" r="7" fill="#F3EADB" stroke="#4E5A70" stroke-width="2.6"/>
  <circle cx="76" cy="64" r="7" fill="#F3EADB" stroke="#4E5A70" stroke-width="2.6"/>
  <circle cx="60" cy="80" r="7" fill="#F3EADB" stroke="#4E5A70" stroke-width="2.6"/>"""


def shape_upgrade() -> str:
    return """  <path d="M64 28 L88 54 H73 V88 H55 V54 H40 Z"
      fill="#9BDCBF" stroke="#2A6E56" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 34 L80 51 H69 V60 H59 V51 H48 Z" fill="#E4F7EC" opacity="0.9"/>
  <rect x="40" y="94" width="48" height="7" rx="3.5" fill="#5CB894" stroke="#2A6E56" stroke-width="2.4"/>
  <path d="M44 94 H84" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2"/>"""


def shape_info() -> str:
    return """  <circle cx="64" cy="64" r="30" fill="#9CCDF0" stroke="#2C6190" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="22" fill="#D8ECFB" opacity="0.9"/>
  <circle cx="64" cy="47" r="5.5" fill="#2C6190"/>
  <rect x="58.5" y="58" width="11" height="26" rx="5.5" fill="#2C6190"/>
  <path d="M60 61 H68" stroke="#FFFFFF" stroke-opacity="0.65" stroke-width="2.4" stroke-linecap="round"/>"""


def shape_lock() -> str:
    return """  <path d="M46 58 V48 A18 18 0 0 1 82 48 V58" fill="none" stroke="#4E5A70" stroke-width="8" stroke-linecap="round"/>
  <path d="M46 58 V48 A18 18 0 0 1 82 48 V58" fill="none" stroke="#D7DEE9" stroke-width="3.5" stroke-linecap="round"/>
  <rect x="38" y="58" width="52" height="38" rx="11" fill="#C4CCDA" stroke="#4E5A70" stroke-width="3.2"/>
  <rect x="43" y="63" width="42" height="28" rx="8" fill="#E9EDF4" opacity="0.85"/>
  <circle cx="64" cy="74" r="5" fill="#4E5A70"/>
  <path d="M64 77 V86" stroke="#4E5A70" stroke-width="4" stroke-linecap="round"/>"""


def shape_check() -> str:
    return """  <circle cx="64" cy="64" r="30" fill="#A8D997" stroke="#3A7038" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="22" fill="#E6F6DF" opacity="0.9"/>
  <path d="M48 65 L59 76 L82 51" fill="none" stroke="#3A7038" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>
  <path d="M48 62 L58 72 L79 49" fill="none" stroke="#DCF0D2" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round"/>"""


def shape_warning() -> str:
    return """  <path d="M64 28 L96 90 H32 Z" fill="#F6AA97" stroke="#9A4438" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 36 L88 84 H40 Z" fill="#FFD9CF" opacity="0.9"/>
  <rect x="59" y="54" width="10" height="20" rx="5" fill="#9A4438"/>
  <circle cx="64" cy="82" r="5.2" fill="#9A4438"/>
  <path d="M64 32 L64 36" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.5"/>"""


def shape_reset() -> str:
    return """  <path d="M64 32 A32 32 0 1 1 34 72" fill="none" stroke="#8A5620" stroke-width="9" stroke-linecap="round"/>
  <path d="M64 32 A32 32 0 0 0 34 58" fill="none" stroke="#FFE7B8" stroke-width="4.5" stroke-linecap="round" opacity="0.9"/>
  <path d="M24 58 L32 74 L46 66" fill="#D89A3E" stroke="#8A5620" stroke-width="3" stroke-linejoin="round"/>
  <circle cx="64" cy="64" r="9" fill="#FFF0CC" stroke="#8A5620" stroke-width="2.6"/>"""


def shape_gift() -> str:
    return """  <rect x="34" y="54" width="60" height="44" rx="9" fill="#F6C779" stroke="#8A5620" stroke-width="3.2"/>
  <rect x="30" y="44" width="68" height="16" rx="6" fill="#FFE7B8" stroke="#8A5620" stroke-width="3.2"/>
  <rect x="58" y="44" width="12" height="54" fill="#D89A3E" opacity="0.85"/>
  <path d="M64 44 C52 30 38 34 42 42 C45 47 56 46 64 44 C72 46 83 47 86 42 C90 34 76 30 64 44 Z"
        fill="#F0AFC4" stroke="#8A5620" stroke-width="2.8" stroke-linejoin="round"/>
  <circle cx="64" cy="42" r="6" fill="#FFE7B8" stroke="#8A5620" stroke-width="2.4"/>
  <path d="M37 50 H57" stroke="#FFFFFF" stroke-opacity="0.65" stroke-width="2.4" stroke-linecap="round"/>"""


def shape_gear() -> str:
    return """  <path d="M56 28 H72 L75 39 A28 28 0 0 1 83 43 L93 38 L101 50 L94 59 A28 28 0 0 1 95 68 L102 75 L94 87 L84 83 A28 28 0 0 1 75 88 L72 99 H56 L53 88 A28 28 0 0 1 44 83 L34 87 L26 75 L33 68 A28 28 0 0 1 34 59 L27 50 L35 38 L45 43 A28 28 0 0 1 53 39 Z"
        fill="#C4CCDA" stroke="#4E5A70" stroke-width="3.2" stroke-linejoin="round"/>
  <circle cx="64" cy="64" r="16" fill="#E9EDF4" stroke="#4E5A70" stroke-width="3"/>
  <circle cx="64" cy="64" r="8" fill="#C4CCDA" stroke="#4E5A70" stroke-width="2.4"/>
  <path d="M56 32 H70" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.6" stroke-linecap="round"/>"""


def shape_close() -> str:
    return """  <circle cx="64" cy="64" r="30" fill="#F0AFC4" stroke="#8C3C5B" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="22" fill="#FBDDE6" opacity="0.9"/>
  <path d="M52 52 L76 76 M76 52 L52 76" fill="none" stroke="#8C3C5B" stroke-width="8" stroke-linecap="round"/>
  <path d="M52 50 L74 72 M74 50 L52 72" fill="none" stroke="#FFFFFF" stroke-opacity="0.55" stroke-width="2.6" stroke-linecap="round"/>"""


def shape_chevron() -> str:
    # Объёмная «подушка»-стрелка: тёмный низ, светлый верх, блик.
    return """  <path d="M46 30 L84 64 L46 98 L38 90 L68 64 L38 38 Z"
        fill="#DFCDB2" stroke="#7A6242" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M46 30 L84 64 L46 98 L44 92 L72 64 L44 36 Z" fill="#F3EADB" opacity="0.9"/>
  <path d="M48 36 L74 64 L48 90" fill="none" stroke="#FFFFFF" stroke-opacity="0.8" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>
  <circle cx="38" cy="64" r="3.5" fill="#FFFFFF" opacity="0.65"/>"""


def shape_sparkle() -> str:
    return """  <path d="M64 26 L72 54 L100 64 L72 74 L64 102 L56 74 L28 64 L56 54 Z"
        fill="#F6C779" stroke="#8A5620" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 34 L69 57 L64 82 L59 57 Z" fill="#FFF0CC" opacity="0.9"/>
  <circle cx="64" cy="64" r="8" fill="#FFFFFF" opacity="0.85"/>
  <circle cx="92" cy="36" r="5" fill="#FFE7B8" stroke="#8A5620" stroke-width="2"/>
  <circle cx="36" cy="92" r="4" fill="#FFE7B8" stroke="#8A5620" stroke-width="2"/>"""


def shape_sound() -> str:
    return """  <path d="M34 52 H50 L70 36 V92 L50 76 H34 Z"
        fill="#9CCDF0" stroke="#2C6190" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M36 54 H49 L67 40 V58 Z" fill="#D8ECFB" opacity="0.9"/>
  <path d="M78 50 A18 18 0 0 1 78 78" fill="none" stroke="#2C6190" stroke-width="5" stroke-linecap="round"/>
  <path d="M86 40 A30 30 0 0 1 86 88" fill="none" stroke="#5A9FD8" stroke-width="5" stroke-linecap="round"/>
  <path d="M80 52 A15 15 0 0 1 80 76" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2.2" stroke-linecap="round"/>"""


def shape_vibration() -> str:
    return """  <rect x="48" y="30" width="32" height="68" rx="10" fill="#C6ACEE" stroke="#5B3D8C" stroke-width="3.2"/>
  <rect x="54" y="36" width="20" height="56" rx="6" fill="#EDE2FB" opacity="0.9"/>
  <circle cx="64" cy="56" r="6" fill="#9A76CE"/>
  <rect x="60" y="68" width="8" height="16" rx="4" fill="#9A76CE"/>
  <g stroke="#5B3D8C" stroke-width="4" stroke-linecap="round">
    <path d="M34 46 L24 46 M34 64 L20 64 M34 82 L24 82"/>
    <path d="M94 46 L104 46 M94 64 L108 64 M94 82 L104 82"/>
  </g>"""


def shape_motion() -> str:
    # «Волны движения» +小手: визуально отличная от кольца Перерождения.
    return """  <g fill="none" stroke="#2A6E56" stroke-width="7" stroke-linecap="round">
    <path d="M30 48 H74"/>
    <path d="M30 66 H62"/>
    <path d="M30 84 H54"/>
  </g>
  <g fill="none" stroke="#9BDCBF" stroke-width="3.2" stroke-linecap="round">
    <path d="M32 45 H72"/>
    <path d="M32 63 H60"/>
    <path d="M32 81 H52"/>
  </g>
  <circle cx="80" cy="66" r="15" fill="#D6F2E4" stroke="#2A6E56" stroke-width="3"/>
  <path d="M80 58 V74 M72 66 H88" stroke="#2A6E56" stroke-width="3.2" stroke-linecap="round"/>
  <path d="M34 42 H58" fill="none" stroke="#FFFFFF" stroke-opacity="0.75" stroke-width="2" stroke-linecap="round"/>"""


def shape_calendar() -> str:
    return """  <rect x="32" y="38" width="64" height="60" rx="10" fill="#F8BE97" stroke="#8E5129" stroke-width="3.2"/>
  <rect x="36" y="42" width="56" height="52" rx="7" fill="#FFE6D2"/>
  <path d="M36 58 H92" stroke="#8E5129" stroke-width="3.2"/>
  <rect x="32" y="38" width="64" height="20" rx="10" fill="#E3905F" stroke="#8E5129" stroke-width="3"/>
  <rect x="46" y="28" width="8" height="18" rx="4" fill="#8E5129"/>
  <rect x="74" y="28" width="8" height="18" rx="4" fill="#8E5129"/>
  <g fill="#E3905F"><circle cx="50" cy="72" r="4"/><circle cx="64" cy="72" r="4"/><circle cx="78" cy="72" r="4"/><circle cx="50" cy="85" r="4"/><circle cx="64" cy="85" r="4"/></g>"""


def shape_clock() -> str:
    return """  <circle cx="64" cy="64" r="31" fill="#A4DCE8" stroke="#2B6A7A" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="23" fill="#E6F7FA"/>
  <g stroke="#2B6A7A" stroke-width="2.6" stroke-linecap="round">
    <path d="M64 43 V47 M64 81 V85 M43 64 H47 M81 64 H85"/>
  </g>
  <path d="M64 64 V48 M64 64 L77 71" fill="none" stroke="#2B6A7A" stroke-width="4.5" stroke-linecap="round"/>
  <circle cx="64" cy="64" r="4" fill="#5FAFC4" stroke="#2B6A7A" stroke-width="2"/>
  <path d="M48 52 A23 23 0 0 1 64 41" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.4" stroke-linecap="round"/>"""


def shape_coin() -> str:
    return """  <circle cx="64" cy="64" r="31" fill="#F6C779" stroke="#8A5620" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="23" fill="#FFE7B8" stroke="#D89A3E" stroke-width="2.6"/>
  <path d="M64 46 L69 59 L83 59 L72 68 L76 82 L64 74 L52 82 L56 68 L45 59 L59 59 Z"
        fill="#D89A3E" stroke="#8A5620" stroke-width="2.4" stroke-linejoin="round"/>
  <path d="M64 50 L67 58 L64 70 L61 58 Z" fill="#FFF0CC" opacity="0.8"/>
  <ellipse cx="52" cy="48" rx="8" ry="4" fill="#FFFFFF" opacity="0.55" transform="rotate(-35 52 48)"/>"""


def shape_heart() -> str:
    return """  <path d="M64 94 C38 76 30 62 30 50 C30 38 40 32 50 34 C57 35 62 41 64 46 C66 41 71 35 78 34 C88 32 98 38 98 50 C98 62 90 76 64 94 Z"
        fill="#F0AFC4" stroke="#8C3C5B" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 88 C44 74 36 62 36 51 C36 43 43 39 50 40 C56 41 61 47 64 52 Z" fill="#FBDDE6" opacity="0.9"/>
  <ellipse cx="47" cy="48" rx="6" ry="4" fill="#FFFFFF" opacity="0.7" transform="rotate(-35 47 48)"/>"""


def shape_arrow() -> str:
    return """  <path d="M32 64 H86" fill="none" stroke="#2A6E56" stroke-width="12" stroke-linecap="round"/>
  <path d="M34 62 H84" fill="none" stroke="#9BDCBF" stroke-width="5" stroke-linecap="round"/>
  <path d="M72 42 L96 64 L72 86 Z" fill="#5CB894" stroke="#2A6E56" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M76 48 L88 64 L76 80 Z" fill="#D6F2E4" opacity="0.85"/>
  <path d="M38 60 H62" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.2" stroke-linecap="round"/>"""


def shape_plus() -> str:
    return """  <circle cx="64" cy="64" r="30" fill="#A8D997" stroke="#3A7038" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="22" fill="#E6F6DF" opacity="0.9"/>
  <path d="M64 46 V82 M46 64 H82" fill="none" stroke="#3A7038" stroke-width="9" stroke-linecap="round"/>
  <path d="M64 48 V80 M48 64 H80" fill="none" stroke="#DCF0D2" stroke-width="3.6" stroke-linecap="round"/>"""


def shape_trophy() -> str:
    return """  <path d="M42 34 H86 V56 C86 74 76 84 64 84 C52 84 42 74 42 56 Z"
        fill="#F6C779" stroke="#8A5620" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M46 38 H62 V78 C54 74 46 66 46 54 Z" fill="#FFE7B8" opacity="0.85"/>
  <path d="M42 42 H30 V52 C30 62 36 66 44 66" fill="none" stroke="#8A5620" stroke-width="4.5" stroke-linecap="round"/>
  <path d="M86 42 H98 V52 C98 62 92 66 84 66" fill="none" stroke="#8A5620" stroke-width="4.5" stroke-linecap="round"/>
  <rect x="59" y="82" width="10" height="12" fill="#D89A3E" stroke="#8A5620" stroke-width="2.4"/>
  <path d="M46 96 H82" stroke="#8A5620" stroke-width="6" stroke-linecap="round"/>
  <path d="M64 44 L68 52 L77 53 L70 59 L72 68 L64 63 L56 68 L58 59 L51 53 L60 52 Z" fill="#FFF0CC" opacity="0.9"/>"""


def shape_play() -> str:
    return """  <circle cx="64" cy="64" r="31" fill="#F6AA97" stroke="#9A4438" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="23" fill="#FFD9CF" opacity="0.9"/>
  <path d="M56 46 L84 64 L56 82 Z" fill="#DE7A68" stroke="#9A4438" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M58 50 L76 63 L58 76 Z" fill="#FFD9CF" opacity="0.85"/>
  <path d="M46 48 A27 27 0 0 1 64 37" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2.6" stroke-linecap="round"/>"""


def shape_merge() -> str:
    # Две капли сливаются в одну: прямое чтение мерж-механики.
    return """  <path d="M42 34 C42 34 28 54 28 64 C28 74 34 80 42 80 C50 80 56 74 56 64 C56 54 42 34 42 34 Z"
        fill="#C6ACEE" stroke="#5B3D8C" stroke-width="3" stroke-linejoin="round"/>
  <path d="M86 34 C86 34 72 54 72 64 C72 74 78 80 86 80 C94 80 100 74 100 64 C100 54 86 34 86 34 Z"
        fill="#9CCDF0" stroke="#2C6190" stroke-width="3" stroke-linejoin="round"/>
  <path d="M64 62 C64 62 48 84 48 94 C48 104 55 110 64 110 C73 110 80 104 80 94 C80 84 64 62 64 62 Z"
        fill="#E6D8FA" stroke="#5B3D8C" stroke-width="3.2" stroke-linejoin="round"/>
  <path d="M64 68 C58 80 52 90 52 95 C52 100 56 104 60 105 C54 100 54 90 58 82 Z" fill="#FFFFFF" opacity="0.6"/>
  <path d="M36 44 C32 52 31 58 32 62" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.4" stroke-linecap="round"/>
  <path d="M80 44 C76 52 75 58 76 62" fill="none" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="2.4" stroke-linecap="round"/>"""


def shape_auto_tap() -> str:
    # Смотритель: круг-тап + маленькие «лучи» авто-повтора.
    return """  <circle cx="64" cy="64" r="26" fill="#F8BE97" stroke="#8E5129" stroke-width="3.2"/>
  <circle cx="64" cy="64" r="17" fill="#FFE6D2"/>
  <circle cx="64" cy="64" r="8.5" fill="#E3905F" stroke="#8E5129" stroke-width="2.6"/>
  <circle cx="64" cy="64" r="3.2" fill="#FFFFFF" opacity="0.9"/>
  <g fill="#8E5129">
    <circle cx="64" cy="26" r="4"/>
    <circle cx="91" cy="37" r="4"/>
    <circle cx="102" cy="64" r="4"/>
    <circle cx="91" cy="91" r="4"/>
    <circle cx="64" cy="102" r="4"/>
    <circle cx="37" cy="91" r="4"/>
    <circle cx="26" cy="64" r="4"/>
    <circle cx="37" cy="37" r="4"/>
  </g>
  <path d="M50 48 A20 20 0 0 1 64 42" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="2.6" stroke-linecap="round"/>"""


def shape_rarity(pal: str, gems: int) -> str:
    lighter, base, deep, ink = P[pal]
    gems_svg = ""
    for i in range(gems):
        x = 64 + (i - (gems - 1) / 2) * 15
        gems_svg += (
            f'  <path d="M{x:.1f} 44 L{x + 9:.1f} 56 L{x:.1f} 76 L{x - 9:.1f} 56 Z" '
            f'fill="{lighter}" stroke="{ink}" stroke-width="2.6" stroke-linejoin="round"/>\n'
            f'  <path d="M{x:.1f} 46 L{x + 6:.1f} 56 L{x:.1f} 62 Z" fill="#FFFFFF" opacity="0.7"/>\n'
        )
    return f"""  <ellipse cx="64" cy="84" rx="30" ry="12" fill="{deep}" stroke="{ink}" stroke-width="3"/>
  <ellipse cx="64" cy="81" rx="26" ry="9" fill="{lighter}" opacity="0.85"/>
{gems_svg}  <circle cx="44" cy="42" r="3.5" fill="#FFFFFF" opacity="0.8"/>
  <circle cx="88" cy="52" r="2.8" fill="#FFFFFF" opacity="0.7"/>"""


SHAPES = {
    "flame": shape_flame, "water": shape_water, "wind": shape_wind,
    "stone": shape_stone, "spark": shape_spark, "hybrid": shape_hybrid,
    "drop": shape_drop, "egg": shape_egg, "chammik": shape_chammik,
    "pinnacle": shape_pinnacle, "tap": shape_tap, "blueprint": shape_blueprint,
    "book": shape_book, "rebirth": shape_rebirth, "sliders": shape_sliders,
    "upgrade": shape_upgrade, "info": shape_info, "lock": shape_lock,
    "check": shape_check, "warning": shape_warning, "reset": shape_reset,
    "gift": shape_gift, "gear": shape_gear, "close": shape_close,
    "chevronRight": shape_chevron, "sparkle": shape_sparkle, "sound": shape_sound,
    "vibration": shape_vibration, "motion": shape_motion, "calendar": shape_calendar,
    "clock": shape_clock, "coin": shape_coin, "heart": shape_heart,
    "arrowRight": shape_arrow, "plus": shape_plus, "trophy": shape_trophy,
    "play": shape_play,
    "merge": shape_merge,
    "autoTap": shape_auto_tap,
}

RARITY_GEMS = {
    "rarity_common": 1, "rarity_uncommon": 2, "rarity_rare": 3,
    "rarity_epic": 4, "rarity_legendary": 5,
}


def build_svg(icon_id: str, pal: str, title: str, px: int = 128) -> str:
    if icon_id in RARITY_GEMS:
        body = shape_rarity(pal, RARITY_GEMS[icon_id])
    else:
        body = SHAPES[icon_id]()
    return shell(pal, body, icon_id, title, px)


def render_png(src: Path, dst: Path, size: int) -> bool:
    """Рендер эталонного SVG в PNG через headless Chrome (прозрачный фон)."""
    if not CHROME.exists():
        print("ERROR: Chrome/Edge not found", file=sys.stderr)
        return False
    # Chrome не масштабирует сам SVG под окно — поэтому исходник отдаётся
    # сразу в нужном пиксельном размере (width/height = size, viewBox 128).
    cmd = [
        str(CHROME), "--headless=new", "--disable-gpu", "--no-sandbox",
        "--hide-scrollbars", "--force-device-scale-factor=1",
        "--default-background-color=00000000",
        f"--window-size={size},{size}",
        f"--screenshot={dst}",
        src.as_uri(),
    ]
    r = subprocess.run(cmd, capture_output=True, timeout=60)
    return r.returncode == 0 and dst.exists() and dst.stat().st_size > 100


def main() -> int:
    SVG_DIR.mkdir(parents=True, exist_ok=True)
    for s in SIZES:
        (PNG_DIR / str(s)).mkdir(parents=True, exist_ok=True)

    manifest = {
        "name": "Faunaria Icon Set",
        "version": "1.0.0",
        "style": "Claymorphism / soft 3D (ui-ux-pro-max style=claymorphism)",
        "viewBox": "0 0 128 128",
        "sizes": list(SIZES),
        "background": "transparent",
        "license": "Project asset — drawn from scratch, no third-party icons",
        "icons": {},
    }

    from PIL import Image

    ok = 0
    hi_dir = PNG_DIR / "256"
    for icon_id, pal, title, category in ICONS:
        # Редактируемый исходник — в дизайн-размере 128.
        svg_path = SVG_DIR / f"{icon_id}.svg"
        svg_path.write_text(build_svg(icon_id, pal, title, px=128), encoding="utf-8")

        # Рендер эталона: тот же SVG, но с width/height=256 (Chrome не умеет
        # масштабировать SVG под --window-size, поэтому задаём размер в файле).
        hi_svg = PNG_DIR / "_render" / f"{icon_id}.svg"
        hi_svg.parent.mkdir(parents=True, exist_ok=True)
        hi_svg.write_text(build_svg(icon_id, pal, title, px=256), encoding="utf-8")

        entry = {
            "glyphId": icon_id[0].upper() + icon_id[1:] if icon_id not in RARITY_GEMS else icon_id,
            "title": title,
            "category": category,
            "palette": pal,
            "colors": {"lighter": P[pal][0], "base": P[pal][1], "deep": P[pal][2], "ink": P[pal][3]},
            "svg": f"svg/{icon_id}.svg",
            "png": {},
        }

        hi_png = hi_dir / f"{icon_id}.png"
        if render_png(hi_svg, hi_png, 256):
            entry["png"]["256"] = f"png/256/{icon_id}.png"
            ok += 1
            # Меньшие размеры — качественный ресайз эталона (Lanczos).
            with Image.open(hi_png) as src_im:
                for s in (128, 64):
                    out = PNG_DIR / str(s) / f"{icon_id}.png"
                    src_im.resize((s, s), Image.LANCZOS).save(out)
                    entry["png"][str(s)] = f"png/{s}/{icon_id}.png"
                    ok += 1
        else:
            print(f"WARN: failed render {icon_id}", file=sys.stderr)
        manifest["icons"][icon_id] = entry

    (ROOT / "manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"SVG: {len(ICONS)} | PNG rendered: {ok}/{len(ICONS) * len(SIZES)}")
    return 0 if ok == len(ICONS) * len(SIZES) else 1


if __name__ == "__main__":
    raise SystemExit(main())
