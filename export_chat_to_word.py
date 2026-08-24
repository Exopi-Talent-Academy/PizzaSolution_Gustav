import json
import re
import os
from datetime import datetime
import docx
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

def set_cell_background(cell, hex_color):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{hex_color}"/>')
    tcPr.append(shd)

def set_cell_margins(cell, top=100, bottom=100, left=150, right=150):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = parse_xml(f'''
        <w:tcMar {nsdecls("w")}>
            <w:top w:w="{top}" w:type="dxa"/>
            <w:bottom w:w="{bottom}" w:type="dxa"/>
            <w:left w:w="{left}" w:type="dxa"/>
            <w:right w:w="{right}" w:type="dxa"/>
        </w:tcMar>
    ''')
    tcPr.append(tcMar)

def set_cell_left_border(cell, hex_color="3B82F6", sz="36"):
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(f'''
        <w:tcBorders {nsdecls("w")}>
            <w:top w:val="none"/>
            <w:left w:val="single" w:sz="{sz}" w:space="0" w:color="{hex_color}"/>
            <w:bottom w:val="none"/>
            <w:right w:val="none"/>
        </w:tcBorders>
    ''')
    tcPr.append(borders)

def format_timestamp(iso_str):
    if not iso_str:
        return ""
    try:
        dt = datetime.fromisoformat(iso_str.replace("Z", "+00:00"))
        return dt.strftime("%B %d, %Y - %H:%M:%S UTC")
    except Exception:
        return iso_str

def clean_user_content(content):
    m = re.search(r'<USER_REQUEST>(.*?)</USER_REQUEST>', content, re.DOTALL)
    if m:
        return m.group(1).strip()
    clean = re.sub(r'<[^>]+>', '', content)
    return clean.strip()

def add_formatted_text_run(paragraph, text, default_font_size=Pt(10.5), is_assistant=False):
    # Regex to split on inline formatting: **bold**, *italic*, `code`, [link](url)
    tokens = re.split(r'(\*\*.*?\*\*|\*.*?\*|`.*?`|\[.*?\]\(.*?\))', text)
    for token in tokens:
        if not token:
            continue
        if token.startswith('**') and token.endswith('**') and len(token) >= 4:
            run = paragraph.add_run(token[2:-2])
            run.font.bold = True
            run.font.size = default_font_size
            run.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)
        elif token.startswith('*') and token.endswith('*') and len(token) >= 2:
            run = paragraph.add_run(token[1:-1])
            run.font.italic = True
            run.font.size = default_font_size
            run.font.color.rgb = RGBColor(0x33, 0x41, 0x55)
        elif token.startswith('`') and token.endswith('`') and len(token) >= 2:
            run = paragraph.add_run(token[1:-1])
            run.font.name = 'Consolas'
            run.font.size = Pt(9.5)
            run.font.color.rgb = RGBColor(0xB9, 0x1C, 0x1C) if is_assistant else RGBColor(0x1E, 0x40, 0xAF)
        elif token.startswith('[') and '](' in token and token.endswith(')'):
            m = re.match(r'\[(.*?)\]\((.*?)\)', token)
            if m:
                label, url = m.groups()
                run = paragraph.add_run(label)
                run.font.underline = True
                run.font.size = default_font_size
                run.font.color.rgb = RGBColor(0x02, 0x84, 0xC7)
            else:
                run = paragraph.add_run(token)
                run.font.size = default_font_size
        else:
            run = paragraph.add_run(token)
            run.font.size = default_font_size
            run.font.color.rgb = RGBColor(0x33, 0x41, 0x55)

def render_markdown_block(doc, text, is_assistant=True):
    lines = text.split('\n')
    i = 0
    while i < len(lines):
        line = lines[i]
        stripped = line.strip()

        # Empty line
        if not stripped:
            i += 1
            continue

        # Code block
        if stripped.startswith('```'):
            code_lines = []
            lang = stripped[3:].strip()
            i += 1
            while i < len(lines) and not lines[i].strip().startswith('```'):
                code_lines.append(lines[i])
                i += 1
            i += 1 # skip closing ```

            code_text = '\n'.join(code_lines)
            tbl = doc.add_table(rows=1, cols=1)
            tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
            tbl.autofit = False
            cell = tbl.cell(0, 0)
            cell.width = Inches(6.8)
            set_cell_background(cell, "F8FAFC")
            set_cell_left_border(cell, hex_color="94A3B8", sz="24")
            set_cell_margins(cell, top=100, bottom=100, left=140, right=140)
            
            p_code = cell.paragraphs[0]
            p_code.paragraph_format.space_before = Pt(2)
            p_code.paragraph_format.space_after = Pt(2)
            p_code.paragraph_format.line_spacing = 1.15
            run = p_code.add_run(code_text)
            run.font.name = 'Consolas'
            run.font.size = Pt(9.0)
            run.font.color.rgb = RGBColor(0x1E, 0x29, 0x3B)
            
            p_space = doc.add_paragraph()
            p_space.paragraph_format.space_before = Pt(0)
            p_space.paragraph_format.space_after = Pt(4)
            continue

        # Headings
        if stripped.startswith('#### '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(8)
            p.paragraph_format.space_after = Pt(2)
            add_formatted_text_run(p, stripped[5:], default_font_size=Pt(11), is_assistant=is_assistant)
            p.runs[0].font.bold = True
            p.runs[0].font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)
            i += 1
            continue
        elif stripped.startswith('### '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(10)
            p.paragraph_format.space_after = Pt(3)
            add_formatted_text_run(p, stripped[4:], default_font_size=Pt(12), is_assistant=is_assistant)
            p.runs[0].font.bold = True
            p.runs[0].font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)
            i += 1
            continue
        elif stripped.startswith('## '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(12)
            p.paragraph_format.space_after = Pt(4)
            add_formatted_text_run(p, stripped[3:], default_font_size=Pt(13), is_assistant=is_assistant)
            p.runs[0].font.bold = True
            p.runs[0].font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)
            i += 1
            continue
        elif stripped.startswith('# '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(14)
            p.paragraph_format.space_after = Pt(5)
            add_formatted_text_run(p, stripped[2:], default_font_size=Pt(14), is_assistant=is_assistant)
            p.runs[0].font.bold = True
            p.runs[0].font.color.rgb = RGBColor(0xD9, 0x38, 0x1E)
            i += 1
            continue

        # Bullet lists
        if stripped.startswith('* ') or stripped.startswith('- ') or stripped.startswith('• '):
            bullet_text = stripped[2:].strip()
            p = doc.add_paragraph(style='List Bullet')
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(2)
            p.paragraph_format.line_spacing = 1.15
            add_formatted_text_run(p, bullet_text, default_font_size=Pt(10), is_assistant=is_assistant)
            i += 1
            continue

        # Numbered lists
        m_num = re.match(r'^(\d+)\.\s+(.*)$', stripped)
        if m_num:
            num, item_text = m_num.groups()
            p = doc.add_paragraph(style='List Number')
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(2)
            p.paragraph_format.line_spacing = 1.15
            add_formatted_text_run(p, item_text, default_font_size=Pt(10), is_assistant=is_assistant)
            i += 1
            continue

        # Divider (---)
        if stripped.startswith('---') or stripped.startswith('***'):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(6)
            p.paragraph_format.space_after = Pt(6)
            run = p.add_run("―" * 45)
            run.font.color.rgb = RGBColor(0xCB, 0xD5, 0xE1)
            i += 1
            continue

        # Standard paragraph
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(4)
        p.paragraph_format.line_spacing = 1.15
        add_formatted_text_run(p, stripped, default_font_size=Pt(10.5), is_assistant=is_assistant)
        i += 1

def build_full_transcript_doc():
    log_path = r'C:\Users\Gustav Fausing\.gemini\antigravity-cli\brain\55f6d4ca-6e97-45cd-9adb-99549e9090da\.system_generated\logs\transcript_full.jsonl'
    
    if not os.path.exists(log_path):
        print("Transcript log file not found!")
        return

    # Parse and extract conversation turns
    turns = []
    current_user = None
    current_responses = []

    with open(log_path, 'r', encoding='utf-8') as f:
        for line in f:
            data = json.loads(line)
            src = data.get('source')
            stype = data.get('type')
            content = data.get('content', '')
            time_str = data.get('created_at', '')
            
            if src == 'USER_EXPLICIT' and stype == 'USER_INPUT':
                user_msg = clean_user_content(content)
                if user_msg:
                    if current_user:
                        turns.append({
                            'user': current_user,
                            'assistant': current_responses
                        })
                    current_user = {'text': user_msg, 'time': time_str}
                    current_responses = []
            elif src == 'MODEL' and stype == 'PLANNER_RESPONSE':
                if content and content.strip():
                    current_responses.append({'text': content.strip(), 'time': time_str})

    if current_user:
        turns.append({
            'user': current_user,
            'assistant': current_responses
        })

    print(f"Total conversational turns extracted: {len(turns)}")

    # Initialize Word Document
    doc = Document()

    # Page Margins
    for section in doc.sections:
        section.top_margin = Inches(0.8)
        section.bottom_margin = Inches(0.8)
        section.left_margin = Inches(0.8)
        section.right_margin = Inches(0.8)

    # Styles
    normal_style = doc.styles['Normal']
    normal_style.font.name = 'Calibri'
    normal_style.font.size = Pt(10.5)
    normal_style.font.color.rgb = RGBColor(0x33, 0x41, 0x55)

    # Title & Metadata Header
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run_title = p_title.add_run("PIZZAPLACE SOLUTION — COMPLETE CHAT HISTORY")
    run_title.font.name = 'Calibri'
    run_title.font.size = Pt(22)
    run_title.font.bold = True
    run_title.font.color.rgb = RGBColor(0xD9, 0x38, 0x1E) # Terracotta

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run_sub = p_sub.add_run("Full Chronological Record of Interactive Pair Programming Sessions")
    run_sub.font.size = Pt(12)
    run_sub.font.italic = True
    run_sub.font.color.rgb = RGBColor(0x64, 0x74, 0x8B)

    # Metadata Info Box
    tbl_meta = doc.add_table(rows=1, cols=1)
    tbl_meta.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl_meta.autofit = False
    cell_m = tbl_meta.cell(0, 0)
    cell_m.width = Inches(6.8)
    set_cell_background(cell_m, "F1F5F9")
    set_cell_left_border(cell_m, hex_color="0284C7", sz="32")
    set_cell_margins(cell_m, top=120, bottom=120, left=160, right=160)

    p_m = cell_m.paragraphs[0]
    p_m.paragraph_format.line_spacing = 1.2
    
    r1 = p_m.add_run("Project: "); r1.font.bold = True
    p_m.add_run("PizzaPlace Automated Smart Oven Solution (.NET 8 C# / Web API / SQLite / Single-Page App)\n")
    
    r2 = p_m.add_run("Participants: "); r2.font.bold = True
    p_m.add_run("Gustav Fausing (User) & Antigravity (Google DeepMind AI Coding Assistant)\n")
    
    r3 = p_m.add_run("Total Turns: "); r3.font.bold = True
    p_m.add_run(f"{len(turns)} Interleaved Conversational Turns\n")
    
    r4 = p_m.add_run("Session Date Range: "); r4.font.bold = True
    first_time = format_timestamp(turns[0]['user']['time']) if turns else ""
    last_time = format_timestamp(turns[-1]['user']['time']) if turns else ""
    p_m.add_run(f"{first_time}  ➔  {last_time}")

    doc.add_paragraph() # Spacing

    # Section 1: Executive Overview of Topics & Turns
    h_idx = doc.add_heading("Session Index & Topic Breakdown", level=1)
    h_idx.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    tbl_idx = doc.add_table(rows=len(turns) + 1, cols=3)
    tbl_idx.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl_idx.autofit = False

    idx_widths = [Inches(0.8), Inches(1.8), Inches(4.2)]
    headers = ["Turn #", "Timestamp (UTC)", "User Request / Core Topic Summary"]

    for col_idx, text in enumerate(headers):
        cell = tbl_idx.cell(0, col_idx)
        cell.width = idx_widths[col_idx]
        cell.text = text
        set_cell_background(cell, "0F172A")
        set_cell_margins(cell, top=100, bottom=100, left=100, right=100)
        p = cell.paragraphs[0]
        p.runs[0].font.bold = True
        p.runs[0].font.size = Pt(9.5)
        p.runs[0].font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    for idx, turn in enumerate(turns):
        row_idx = idx + 1
        u_text = turn['user']['text'].replace('\n', ' ')
        u_summary = u_text[:110] + ('...' if len(u_text) > 110 else '')
        
        cells = [
            f"Turn {row_idx}",
            format_timestamp(turn['user']['time']).split(' - ')[-1] if ' - ' in format_timestamp(turn['user']['time']) else format_timestamp(turn['user']['time']),
            u_summary
        ]

        bg_col = "F8FAFC" if row_idx % 2 == 1 else "FFFFFF"
        for col_idx, val in enumerate(cells):
            cell = tbl_idx.cell(row_idx, col_idx)
            cell.width = idx_widths[col_idx]
            cell.text = val
            set_cell_background(cell, bg_col)
            set_cell_margins(cell, top=60, bottom=60, left=80, right=80)
            p = cell.paragraphs[0]
            p.runs[0].font.size = Pt(8.5)
            if col_idx == 0:
                p.runs[0].font.bold = True
                p.runs[0].font.color.rgb = RGBColor(0x1E, 0x29, 0x3B)

    doc.add_page_break()

    # Section 2: Turn-by-Turn Full Conversation Transcript
    h_body = doc.add_heading("Full Conversational Transcript", level=1)
    h_body.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    for idx, turn in enumerate(turns):
        turn_num = idx + 1
        user_time = format_timestamp(turn['user']['time'])

        # User Request Card
        tbl_u = doc.add_table(rows=1, cols=1)
        tbl_u.alignment = WD_TABLE_ALIGNMENT.CENTER
        tbl_u.autofit = False
        cell_u = tbl_u.cell(0, 0)
        cell_u.width = Inches(6.8)
        set_cell_background(cell_u, "EFF6FF") # Soft Blue
        set_cell_left_border(cell_u, hex_color="2563EB", sz="36")
        set_cell_margins(cell_u, top=100, bottom=100, left=140, right=140)

        p_u_hdr = cell_u.paragraphs[0]
        r_u_icon = p_u_hdr.add_run("👤 USER ")
        r_u_icon.font.bold = True
        r_u_icon.font.size = Pt(10.5)
        r_u_icon.font.color.rgb = RGBColor(0x1D, 0x4E, 0xD8)

        r_u_turn = p_u_hdr.add_run(f" | Turn #{turn_num} ")
        r_u_turn.font.bold = True
        r_u_turn.font.size = Pt(9.5)
        r_u_turn.font.color.rgb = RGBColor(0x1E, 0x3A, 0x8A)

        if user_time:
            r_u_time = p_u_hdr.add_run(f"({user_time})")
            r_u_time.font.size = Pt(8.5)
            r_u_time.font.color.rgb = RGBColor(0x64, 0x74, 0x8B)

        # User Request Body
        p_u_body = cell_u.add_paragraph()
        p_u_body.paragraph_format.space_before = Pt(4)
        p_u_body.paragraph_format.space_after = Pt(2)
        p_u_body.paragraph_format.line_spacing = 1.15
        add_formatted_text_run(p_u_body, turn['user']['text'], default_font_size=Pt(10.5), is_assistant=False)

        p_space = doc.add_paragraph()
        p_space.paragraph_format.space_before = Pt(0)
        p_space.paragraph_format.space_after = Pt(4)

        # Assistant Responses
        if turn['assistant']:
            for a_idx, resp in enumerate(turn['assistant']):
                resp_text = resp['text']
                resp_time = format_timestamp(resp['time'])

                # Assistant Header Badge
                p_a_hdr = doc.add_paragraph()
                p_a_hdr.paragraph_format.space_before = Pt(6)
                p_a_hdr.paragraph_format.space_after = Pt(2)

                r_a_icon = p_a_hdr.add_run("🤖 ANTIGRAVITY (AI ASSISTANT)")
                r_a_icon.font.bold = True
                r_a_icon.font.size = Pt(10.5)
                r_a_icon.font.color.rgb = RGBColor(0xD9, 0x38, 0x1E)

                if resp_time:
                    r_a_time = p_a_hdr.add_run(f"  ―  {resp_time}")
                    r_a_time.font.size = Pt(8.5)
                    r_a_time.font.color.rgb = RGBColor(0x64, 0x74, 0x8B)

                # Render Assistant Markdown Content
                render_markdown_block(doc, resp_text, is_assistant=True)

        # Separator line between turns
        p_div = doc.add_paragraph()
        p_div.paragraph_format.space_before = Pt(10)
        p_div.paragraph_format.space_after = Pt(10)
        r_div = p_div.add_run("―" * 55)
        r_div.font.color.rgb = RGBColor(0xE2, 0xE8, 0xF0)

    # Save Word Document
    output_path = r"C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace_Complete_Chat_History.docx"
    try:
        doc.save(output_path)
        print(f"Document successfully created at: {output_path}")
    except PermissionError:
        alt_path = r"C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace_Complete_Chat_History_v1.docx"
        doc.save(alt_path)
        print(f"Primary file locked. Saved copy to: {alt_path}")

if __name__ == "__main__":
    build_full_transcript_doc()
