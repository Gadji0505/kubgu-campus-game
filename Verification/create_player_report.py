"""Build the illustrated player guide from captures of the current Windows build."""
import re
import sys
from pathlib import Path

from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

honest, retry, strict, distraction, output = (Path(arg) for arg in sys.argv[1:6])
result = (honest / "result.txt").read_text(encoding="utf-8")
retry_result = (retry / "result.txt").read_text(encoding="utf-8")
strict_result = (strict / "result.txt").read_text(encoding="utf-8")
distraction_result = (distraction / "result.txt").read_text(encoding="utf-8")
assert all(key in result for key in ("State=Won", "answered=5; suspicion=0.000", "grade=5", "checks=4", "published=True")), result
assert all(key in retry_result for key in ("State=Won", "retry=True", "checks=4", "backup=True", "published=False")), retry_result
assert "State=Won" in strict_result and "strict=True" in strict_result, strict_result
assert "State=Won" in distraction_result and "distraction=True" in distraction_result, distraction_result
score = re.search(r"score=(\d+)", result)[1]
retained_risk = float(re.search(r"suspicion=(\d+\.\d+)", retry_result)[1])
risk_text = f"{retained_risk:.1f}".replace(".", ",")
doc = Document()
doc.core_properties.title = "Отчёт и руководство игрока КубГУ Campus 3D"
doc.core_properties.subject = "Запуск управление и прохождение"
section = doc.sections[0]
section.page_width, section.page_height = Cm(21), Cm(29.7)
section.top_margin, section.bottom_margin = Cm(1.7), Cm(1.65)
section.left_margin, section.right_margin = Cm(2.1), Cm(2.1)
section.footer_distance = Cm(.65)
for name, size in (("Normal", 12), ("Title", 24), ("Heading 1", 20),
                   ("Heading 2", 14), ("Caption", 10)):
    style = doc.styles[name]
    style.font.name = "Times New Roman"
    style.font.size = Pt(size)
    style.font.color.rgb = RGBColor(0, 0, 0)
    style.font.italic = False
    fonts = style.element.get_or_add_rPr().rFonts
    for key in ("ascii", "hAnsi", "eastAsia", "cs"):
        fonts.set(qn("w:" + key), "Times New Roman")
    for item in list(fonts.attrib):
        if "theme" in item.lower():
            del fonts.attrib[item]
    ppr = style.element.get_or_add_pPr()
    border = ppr.find(qn("w:pBdr"))
    if border is not None:
        ppr.remove(border)
    style.paragraph_format.space_after = Pt(6)
doc.styles["Normal"].paragraph_format.line_spacing = 1.12
doc.styles["Title"].font.bold = True
doc.styles["Heading 1"].font.bold = True
footer = section.footer.paragraphs[0]
footer.alignment = WD_ALIGN_PARAGRAPH.RIGHT
footer.add_run("КубГУ Campus 3D   |   ").font.size = Pt(10)
field = OxmlElement("w:fldSimple")
field.set(qn("w:instr"), "PAGE")
footer._p.append(field)

def paragraph(text):
    doc.add_paragraph(text)

def picture(path, caption, alt):
    p = doc.add_paragraph()
    p.paragraph_format.keep_with_next = True
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    shape = p.add_run().add_picture(str(path), width=Cm(16.8))
    shape._inline.docPr.set("descr", alt)
    caption_p = doc.add_paragraph(caption, "Caption")
    caption_p.alignment = WD_ALIGN_PARAGRAPH.CENTER

def table(headers, rows, widths):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.autofit = False
    for column, width in zip(t.columns, widths):
        column.width = Cm(width)
    for cell, label in zip(t.rows[0].cells, headers):
        cell.paragraphs[0].add_run(label).bold = True
        shading = OxmlElement("w:shd")
        shading.set(qn("w:fill"), "E9EDEF")
        cell._tc.get_or_add_tcPr().append(shading)
    t.rows[0]._tr.get_or_add_trPr().append(OxmlElement("w:tblHeader"))
    for row in rows:
        cells = t.add_row().cells
        for cell, value in zip(cells, row):
            cell.text = value
    for row in t.rows:
        row._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
        for cell, width in zip(row.cells, widths):
            cell.width = Cm(width)
            for p in cell.paragraphs:
                p.paragraph_format.space_before = Pt(3)
                p.paragraph_format.space_after = Pt(3)

doc.add_paragraph("Отчёт и руководство игрока", "Title")
doc.add_heading("КубГУ Последняя пересдача", level=1)
paragraph("Из-за старого расписания герой получил отметку о неявке. За три главы предстоит добраться до аудитории 101, сдать экзамен и восстановить ведомость группы. Иллюстрации сняты в Windows-сборке.")
picture(honest / "00-menu.png", "Рисунок 1. Главное меню на фоне корпуса КубГУ", "Кнопки истории, свободной прогулки и тренировки")
doc.add_heading("Запуск игры", level=2)
paragraph("Распакуйте архив KubGU_Campus3D.zip. Откройте папку KubGU_Quest, затем Build3D и запустите KubGU_Campus3D.exe. Для запуска готовой игры достаточно Windows. Оставьте файлы сборки в одной папке.")
paragraph("Выберите «Начать историю». Свободная прогулка позволяет осмотреть кампус без таймера. Тренировка сразу открывает экзамен. Для строгого режима отметьте «Строгая тренировка» перед запуском тренировки.")

doc.add_page_break()
doc.add_heading("Управление и маршрут по кампусу", level=1)
picture(honest / "02-campus.png", "Рисунок 2. Маршрут через кампус и мини-карта", "Студент идёт к главному корпусу вдоль бирюзовой линии A*")
table(("Клавиша", "Действие"), [
    ("WASD и Shift", "Движение и бег. Бег расходует запас сил."),
    ("Мышь и колёсико", "Обзор и расстояние до персонажа."),
    ("V и Tab", "Смена вида и освобождение курсора."),
    ("E", "Вход в аудиторию рядом с дверью 101."),
    ("H и M", "Подсказка маршрута и показ мини-карты."),
    ("Esc", "Пауза и продолжение игры."),
], (4.5, 12.3))
doc.add_heading("Путь в аудиторию", level=2)
paragraph("После сообщения Ани идите через главный вход. Аудитория 101 находится справа в конце холла. До закрытия ведомости 75 секунд. Подготовка с Аней тратит 18 секунд и открывает конспект на экзамене.")
paragraph("Золотая метка показывает цель, бирюзовая — игрока и направление камеры. Бег привлекает внимание охраны. Игра сохраняется после выбора в начале, у аудитории и после сдачи экзамена.")

doc.add_page_break()
doc.add_heading("Экзамен в аудитории", level=1)
picture(retry / "07-warning.png", "Рисунок 3. Предупреждение перед взглядом преподавателя", "Преподаватель, студенты за партами и шкала подозрения")
table(("Ситуация", "Действие игрока"), [
    ("Преподаватель отвернулся", "Удерживайте пробел или левую кнопку мыши, чтобы списывать."),
    ("Преподаватель смотрит на игрока", "Спрячьте шпаргалку. Рост подозрения остановится, накопленное значение сохранится."),
    ("Появилась подсказка F", "Аня один раз отвлечёт преподавателя примерно на три секунды."),
    ("Работа готова на 100%", "Экзамен завершится автоматически, если время и подозрение не достигли предела."),
    ("Провал экзамена", "Нажмите «Пересдать экзамен» на экране результата."),
], (5.2, 11.6))
paragraph("На экзамен даётся 90 секунд. При 45% подозрения преподаватель ускоряется, при 100% попытка заканчивается. В строгой тренировке даётся 65 секунд, обход быстрее и помощи Ани нет.")

doc.add_page_break()
doc.add_heading("Самостоятельные ответы", level=1)
picture(honest / "05-exam.png", "Рисунок 4. Вопрос с вариантами ответа и подсказкой из конспекта", "Открытая панель вопроса рядом с преподавателем и партами")
paragraph("Нажмите Q, чтобы открыть вопросы. Выберите ответ клавишей 1, 2 или 3 либо щёлкните по варианту. Таймер продолжает идти. Нажмите Q ещё раз, чтобы свернуть панель и вернуться к обзору.")
paragraph("Верный ответ заполняет очередную часть работы. За ошибку теряются пять секунд. Если повторили материал с Аней, рядом с вариантами появится подсказка из конспекта.")
paragraph("Можно сочетать ответы со шпаргалкой. При пересдаче меняется билет, всего их три. Для пятёрки нужно не меньше четырёх самостоятельных ответов и подозрение ниже 20%. Для четвёрки нужны два ответа и подозрение ниже 45%.")

doc.add_page_break()
doc.add_heading("Финал Последняя строка", level=1)
picture(honest / "09-archive-choice.png", "Рисунок 5. Выбор маршрута после экзамена", "Аня предлагает терминал в холле и резервный пункт у цветников")
paragraph("После сдачи экзамена Аня сообщает о сбое при выгрузке. Нажмите 1, чтобы идти к ближайшей стойке в холле, или 2, чтобы добраться до резервного пункта у цветников.")
table(("Маршрут", "Условия"), [
    ("Стойка в холле", "Короткий путь и 55 секунд на дорогу и проверку."),
    ("Резервный пункт", "Путь через главный вход к цветникам. Даётся 85 секунд и подсказки Ани."),
], (5.2, 11.6))
paragraph("Следуйте к метке. H строит маршрут, E открывает терминал. При истечении времени можно повторить финал с контрольной точки после экзамена.")

doc.add_page_break()
doc.add_heading("Головоломки ведомости", level=1)
picture(retry / "14-digit.png", "Рисунок 6. Проверка контрольной цифры", "Последняя проверка в резервном пункте с подсказкой Ани")
paragraph("В терминале четыре проверки. Найдите запись нужной группы, сверьте подпись или порядок восстановления, сравните код с бумажной копией и вычислите последнюю цифру суммы оценок.")
paragraph("Выбирайте запись клавишами 1–3 или мышью. Ошибка отнимает пять секунд. После проверок выберите, опубликовать ведомость сразу или передать подписанную копию преподавателю. От этого зависит последняя реплика.")

doc.add_page_break()
doc.add_heading("Результат и устройство игры", level=1)
picture(honest / "result.png", "Рисунок 7. Итог истории после восстановления ведомости", "Итоговый экран с оценкой, очками и статистикой экзамена")
paragraph(f"В контрольном прогоне игрок ответил на пять вопросов, получил оценку 5 и завершил историю с {score} очками. Второй прогон прошёл через поимку, пересдачу с подозрением {risk_text}% и резервный пункт.")
doc.add_heading("Алгоритмы", level=2)
paragraph("Поиск A* строит маршрут по сетке проходимых участков. Эвристика оценивает расстояние до цели и направляет поиск, чтобы сначала проверить перспективные клетки. Сетка также используется для мини-карты и маршрутов прохожих.")
paragraph("Обзор преподавателя рассчитывается по расстоянию и углу. Модель просматривает ближайшие 0,8 секунды обхода и предупреждает о взгляде. Для контрольной цифры терминал вычисляет остаток от деления суммы оценок на 10.")
paragraph("CampusAdventure управляет состояниями истории, ExamRules рассчитывает экзамен, CampusExam показывает аудиторию, а CampusArchive проверяет записи терминала.")
doc.add_heading("Проверка сборки", level=2)
paragraph("В Unity проверены маршруты к аудитории и обоим терминалам, камера у препятствий и правила экзамена. В Windows-сборке пройдены оба финала, строгая тренировка и попытка с помощью Ани.")
doc.save(output)
