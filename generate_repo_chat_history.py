import json
import re
import os
from datetime import datetime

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

def generate_chat_history_files():
    log_path = r'C:\Users\Gustav Fausing\.gemini\antigravity-cli\brain\55f6d4ca-6e97-45cd-9adb-99549e9090da\.system_generated\logs\transcript_full.jsonl'
    
    if not os.path.exists(log_path):
        print("Transcript log file not found!")
        return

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
                            'turn': len(turns) + 1,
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
            'turn': len(turns) + 1,
            'user': current_user,
            'assistant': current_responses
        })

    print(f"Extracted {len(turns)} turns.")

    # 1. Generate CHAT_HISTORY.md
    md_path = r'C:\Users\Gustav Fausing\Desktop\pizzasolution\CHAT_HISTORY.md'
    with open(md_path, 'w', encoding='utf-8') as f:
        f.write("# 🍕 PizzaPlace Solution — Complete Pair-Programming Chat History\n\n")
        f.write("> **Comprehensive chronological record of interactive pair-programming sessions between Gustav Fausing and Antigravity (Google DeepMind AI Coding Assistant).**\n\n")
        f.write("---\n\n")
        f.write("## 📋 Session Metadata\n\n")
        f.write(f"- **Project**: PizzaPlace Automated Smart Oven Solution (.NET 8 C# / Web API / SQLite / Single-Page Web App)\n")
        f.write(f"- **Participants**: Gustav Fausing (User) & Antigravity (Google DeepMind AI)\n")
        f.write(f"- **Total Interactive Turns**: {len(turns)}\n")
        first_time = format_timestamp(turns[0]['user']['time']) if turns else ""
        last_time = format_timestamp(turns[-1]['user']['time']) if turns else ""
        f.write(f"- **Session Duration Range**: {first_time} ➔ {last_time}\n\n")
        
        f.write("---\n\n")
        f.write("## 📑 Quick Navigation Index\n\n")
        f.write("| Turn | Timestamp | User Prompt / Topic Summary |\n")
        f.write("| :--- | :--- | :--- |\n")
        
        for t in turns:
            u_text = t['user']['text'].replace('\n', ' ')
            u_summary = (u_text[:85] + '...') if len(u_text) > 85 else u_text
            # Escape pipe chars
            u_summary = u_summary.replace('|', '\\|')
            t_time = format_timestamp(t['user']['time'])
            f.write(f"| [Turn #{t['turn']}](#turn-{t['turn']}) | `{t_time}` | {u_summary} |\n")
        
        f.write("\n---\n\n")
        f.write("## 📜 Full Turn-by-Turn Transcript\n\n")

        for t in turns:
            t_num = t['turn']
            u_time = format_timestamp(t['user']['time'])
            f.write(f"### <a id=\"turn-{t_num}\"></a>Turn #{t_num}\n\n")
            f.write(f"#### 👤 User ({u_time})\n\n")
            f.write("```text\n")
            f.write(t['user']['text'] + "\n")
            f.write("```\n\n")

            if t['assistant']:
                for a_idx, resp in enumerate(t['assistant']):
                    a_time = format_timestamp(resp['time'])
                    f.write(f"#### 🤖 Antigravity AI Assistant ({a_time})\n\n")
                    f.write(resp['text'] + "\n\n")
            else:
                f.write("*[No assistant response recorded]*\n\n")
            
            f.write("---\n\n")

    print(f"Generated {md_path}")

    # 2. Generate JSON file for Web UI
    json_path = r'C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace\wwwroot\chat_history.json'
    json_data = []
    for t in turns:
        json_data.append({
            'turn': t['turn'],
            'user': {
                'text': t['user']['text'],
                'time': format_timestamp(t['user']['time'])
            },
            'assistant': [
                {
                    'text': resp['text'],
                    'time': format_timestamp(resp['time'])
                } for resp in t['assistant']
            ]
        })

    with open(json_path, 'w', encoding='utf-8') as f:
        json.dump(json_data, f, indent=2, ensure_ascii=False)

    print(f"Generated {json_path}")

if __name__ == "__main__":
    generate_chat_history_files()
