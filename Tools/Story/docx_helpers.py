# -*- coding: utf-8 -*-
"""Sinh Kich_Ban_Game_v3.docx (kịch bản mở rộng vùng chơi) bằng python-docx."""
import sys
from docx import Document
from docx.shared import Pt, RGBColor, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

OUT = sys.argv[1]
FONT = "Arial"
ACCENT = RGBColor(0x5A, 0x1A, 0x1A)   # đỏ sẫm
MUTED = RGBColor(0x55, 0x55, 0x55)

doc = Document()
sec = doc.sections[0]
sec.page_width, sec.page_height = Cm(21), Cm(29.7)
for side in ("left_margin", "right_margin"):
    setattr(sec, side, Cm(2.2))
sec.top_margin = sec.bottom_margin = Cm(2)


def set_font(style, size, bold=False, color=None):
    style.font.name = FONT
    style.font.size = Pt(size)
    style.font.bold = bold
    if color is not None:
        style.font.color.rgb = color
    rpr = style.element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts"); rpr.append(rfonts)
    for a in ("w:asciiTheme", "w:hAnsiTheme", "w:cstheme", "w:eastAsiaTheme"):
        if rfonts.get(qn(a)) is not None:
            del rfonts.attrib[qn(a)]
    for a in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rfonts.set(qn(a), FONT)


set_font(doc.styles["Normal"], 10.5)
doc.styles["Normal"].paragraph_format.space_after = Pt(4)
doc.styles["Normal"].paragraph_format.line_spacing = 1.15
for name, size in (("Title", 22), ("Heading 1", 15), ("Heading 2", 12.5), ("Heading 3", 11)):
    st = doc.styles[name]
    set_font(st, size, bold=True, color=ACCENT if name != "Heading 3" else RGBColor(0x22, 0x22, 0x22))
    pf = st.paragraph_format
    pf.space_before = Pt(14 if name == "Heading 1" else 10)
    pf.space_after = Pt(6)
    pf.keep_with_next = True
for name in ("List Bullet", "List Number"):
    set_font(doc.styles[name], 10.5)
    doc.styles[name].paragraph_format.space_after = Pt(2)


def H(text, level=1):
    return doc.add_heading(text, level=level)


def P(text="", bold_lead=None, italic=False, color=None, align=None):
    p = doc.add_paragraph()
    if bold_lead:
        r = p.add_run(bold_lead); r.bold = True
    r = p.add_run(text); r.italic = italic
    if color is not None:
        r.font.color.rgb = color
    if align is not None:
        p.alignment = align
    return p


def B(text, bold_lead=None, level=0):
    p = doc.add_paragraph(style="List Bullet")
    if level:
        p.paragraph_format.left_indent = Cm(0.63 + 0.63 * level)
    if bold_lead:
        r = p.add_run(bold_lead); r.bold = True
    p.add_run(text)
    return p


def shade(cell, hex_fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear"); shd.set(qn("w:color"), "auto"); shd.set(qn("w:fill"), hex_fill)
    tcPr.append(shd)


def fix_widths(t, widths_cm):
    """Cột cố định: tblLayout fixed + tblW + gridCol, để Word/WPS/Google Docs đều giữ đúng độ rộng."""
    tblPr = t._tbl.tblPr
    lay = OxmlElement("w:tblLayout"); lay.set(qn("w:type"), "fixed"); tblPr.append(lay)
    tw = tblPr.find(qn("w:tblW"))
    if tw is None:
        tw = OxmlElement("w:tblW"); tblPr.append(tw)
    tw.set(qn("w:w"), str(int(sum(widths_cm) * 567))); tw.set(qn("w:type"), "dxa")
    for i, gc in enumerate(t._tbl.tblGrid.findall(qn("w:gridCol"))):
        gc.set(qn("w:w"), str(int(widths_cm[i] * 567)))
    for i, w in enumerate(widths_cm):
        t.columns[i].width = Cm(w)


def T(headers, rows, widths_cm):
    t = doc.add_table(rows=1, cols=len(headers))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = False
    fix_widths(t, widths_cm)
    for i, h in enumerate(headers):
        c = t.rows[0].cells[i]
        c.text = ""
        r = c.paragraphs[0].add_run(h); r.bold = True; r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
        shade(c, "5A1A1A")
    for ri, row in enumerate(rows):
        cells = t.add_row().cells
        for i, val in enumerate(row):
            cells[i].text = ""
            parts = val if isinstance(val, list) else [val]
            for pi, part in enumerate(parts):
                para = cells[i].paragraphs[0] if pi == 0 else cells[i].add_paragraph()
                if isinstance(part, tuple):  # (đậm, thường)
                    rb = para.add_run(part[0]); rb.bold = True
                    para.add_run(part[1])
                else:
                    para.add_run(part)
            if ri % 2 == 1:
                shade(cells[i], "F4EDED")
    for row in t.rows:
        for i, w in enumerate(widths_cm):
            row.cells[i].width = Cm(w)
            for para in row.cells[i].paragraphs:
                para.paragraph_format.space_after = Pt(2)
                for run in para.runs:
                    run.font.size = Pt(9.5)
    doc.add_paragraph()
    return t


def NOTE(label, text):
    t = doc.add_table(rows=1, cols=1)
    t.style = "Table Grid"
    t.autofit = False
    fix_widths(t, [16.6])
    c = t.rows[0].cells[0]
    c.width = Cm(16.6)
    shade(c, "F3F0E6")
    p = c.paragraphs[0]
    r = p.add_run(label + "  "); r.bold = True; r.font.color.rgb = ACCENT
    p.add_run(text)
    for run in p.runs:
        run.font.size = Pt(9.5)
    doc.add_paragraph()

