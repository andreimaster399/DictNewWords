"""Простой консольный словарь современных слов."""

import json
import queue
import re
import threading
import urllib.request
import webbrowser

VERSION = "1.1"
RELEASE_URL = "https://github.com/andreimaster399/DictNewWords/releases/tag/dnw"
API_URL = "https://api.github.com/repos/andreimaster399/DictNewWords/releases/tags/dnw"
updates = queue.Queue()


def version_tuple(value):
    match = re.search(r"(?<!\d)v?(\d+(?:\.\d+)+)(?!\d)", value, re.IGNORECASE)
    return tuple(map(int, match.group(1).split("."))) if match else None


def check_update():
    try:
        request = urllib.request.Request(API_URL, headers={"User-Agent": "DictNewWords/1.1"})
        with urllib.request.urlopen(request, timeout=5) as response:
            release = json.load(response)
        names = [release.get("name", ""), release.get("tag_name", "")]
        names.extend(asset.get("name", "") for asset in release.get("assets", []))
        versions = [version_tuple(name) for name in names]
        versions = [version for version in versions if version]
        if versions and max(versions) > version_tuple(VERSION):
            updates.put(".".join(map(str, max(versions))))
    except (OSError, ValueError, KeyError, TypeError):
        pass


threading.Thread(target=check_update, daemon=True).start()

words = {
    "КРИНЖ": "Что-то неловкое, странное или стыдное.",
    "ЛОЛ": "Выражение смеха: очень смешно.",
    "РОФЛ": "Шутка или весёлый розыгрыш.",
    "ИМБА": "Что-то очень сильное или крутое.",
    "БАЗА": "То, с чем полностью согласны; верная мысль.",
    "ЖИЗА": "Знакомая жизненная ситуация.",
    "ВАЙБ": "Атмосфера или настроение.",
    "СИГМА": "Человек, который держится независимо и уверенно.",
    "СКИБИДИ": "Шутливое слово из интернет-мемов без одного точного значения.",
    "СЛЕЙ": "Восхищение: очень круто, отлично получилось.",
    "ФЛЕКС": "Хвастовство или демонстрация успеха.",
    "ТИЛЬТ": "Раздражение или потеря спокойствия после неудачи.",
    "КРАШ": "Человек, который очень нравится.",
    "РЕД ФЛАГ": "Тревожный признак в поведении человека.",
    "ДЕЛУЛУ": "Шутливое название нереалистичных ожиданий.",
}

print(f"Привет! Это DictNewWords {VERSION} — словарь новых слов.")
print("Введите слово, 'список' для всех слов или 'выход' для завершения.")

while True:
    try:
        newer = updates.get_nowait()
    except queue.Empty:
        newer = None
    if newer:
        print(f"\nДоступна новая версия DictNewWords {newer}!")
        try:
            answer = input("Открыть страницу обновления? (да/нет): ").strip().lower()
        except (EOFError, KeyboardInterrupt):
            answer = "нет"
        if answer in ("да", "д", "yes", "y"):
            webbrowser.open(RELEASE_URL)
    try:
        word = input("\nКакое слово объяснить? ").strip().upper().replace("Ё", "Е")
    except (EOFError, KeyboardInterrupt):
        print("\nДо встречи!")
        break

    if word == "ВЫХОД":
        print("До встречи!")
        break
    if word == "СПИСОК":
        print(", ".join(sorted(words)))
    elif word in words:
        print(f"{word}: {words[word]}")
    elif word:
        print("В нашем словаре ещё нет этого слова.")
    else:
        print("Введите слово или команду.")
