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

def create_document():
    doc = Document()

    # Page Margins
    for section in doc.sections:
        section.top_margin = Inches(1.0)
        section.bottom_margin = Inches(1.0)
        section.left_margin = Inches(1.0)
        section.right_margin = Inches(1.0)

    # Styles & Fonts
    normal_style = doc.styles['Normal']
    normal_style.font.name = 'Calibri'
    normal_style.font.size = Pt(11)
    normal_style.font.color.rgb = RGBColor(0x33, 0x41, 0x55) # Slate 700

    # Document Header Title
    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run_title = p_title.add_run("PIZZAPLACE SOLUTION")
    run_title.font.name = 'Calibri'
    run_title.font.size = Pt(24)
    run_title.font.bold = True
    run_title.font.color.rgb = RGBColor(0xD9, 0x38, 0x1E) # Pizzeria Terracotta

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run_sub = p_sub.add_run("Comprehensive Architecture, Feature Enhancements & Project Comparison Guide")
    run_sub.font.size = Pt(13)
    run_sub.font.italic = True
    run_sub.font.color.rgb = RGBColor(0x64, 0x74, 0x8B)

    doc.add_paragraph() # Spacing

    # Callout Box: Executive Summary
    tbl_callout = doc.add_table(rows=1, cols=1)
    tbl_callout.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell_c = tbl_callout.cell(0, 0)
    set_cell_background(cell_c, "FFF1EE")
    set_cell_margins(cell_c, top=160, bottom=160, left=200, right=200)
    p_c = cell_c.paragraphs[0]
    r_c_bold = p_c.add_run("EXECUTIVE SUMMARY: ")
    r_c_bold.bold = True
    r_c_bold.font.color.rgb = RGBColor(0xD9, 0x38, 0x1E)
    r_c_text = p_c.add_run(
        "This document details the transformation of the base PizzaPlace application from a simple in-memory demonstration into an enterprise-grade, high-performance pizzeria solution. It contrasts the baseline functionality against the comprehensive backend optimizations, SQLite persistence layer, intelligent multi-oven scheduling, auto-restocking algorithms, multi-day workload simulator, and interactive modern web frontend built for the restaurant."
    )
    r_c_text.font.size = Pt(10.5)

    doc.add_paragraph()

    # -------------------------------------------------------------
    # 1. ORIGINAL BASELINE PROJECT
    # -------------------------------------------------------------
    h1 = doc.add_heading("1. Original Baseline Project (Chapter 1 Starting Point)", level=1)
    h1.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    p1 = doc.add_paragraph(
        "The original base template was an initial prototype designed for simple demonstration purposes with minimal dependencies. Its core characteristics included:"
    )
    
    doc.add_paragraph("• In-Memory / Fake Repositories: Recipes and stock items were stored in volatile in-memory collections without database persistence.", style='List Bullet')
    doc.add_paragraph("• Non-Persistent Orders: Orders placed were not tracked, recorded, or saved to any durable storage.", style='List Bullet')
    doc.add_paragraph("• Baseline Pizza Ovens: Three oven types (Normal, Assembly Line, Giant Revolving) existed with basic time-delay logic but lacked automated intelligent dispatching.", style='List Bullet')
    doc.add_paragraph("• Placeholders & Unrealistic Stock: Included joke/placeholder enum entries (Sulphur, UnicornDust, RayOfSunshine, RottenTomatoes, Chocolate, DoubleBacon, TrippleBacon) and only 2 initial pizza recipes (StandardPizza and ExtremelyTastyPizza).", style='List Bullet')
    doc.add_paragraph("• No User Interface: Interacting with the system required writing raw HTTP requests or executing isolated unit tests.", style='List Bullet')
    doc.add_paragraph("• Individual Stock Queries: Stock queries were executed one-by-one in sequential loops, introducing N+1 latency risks under higher traffic.", style='List Bullet')

    doc.add_paragraph()

    # -------------------------------------------------------------
    # 2. EVERYTHING EXTRA WE ADDED & ENHANCED
    # -------------------------------------------------------------
    h2 = doc.add_heading("2. Comprehensive Enhancements & New Systems Added", level=1)
    h2.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    # 2.1 Database & Performance
    doc.add_heading("2.1 Database Architecture, SQLite WAL Mode & High-Performance Caching", level=2)
    doc.add_paragraph(
        "We completely re-architected the data layer for persistence, atomicity, and sub-millisecond query performance:"
    )
    doc.add_paragraph("• Persistent SQLite Storage: Implemented SQLite-backed OrderRepository, StockRepository, and RecipeRepository storing data durably in pizzaplace.db.", style='List Bullet')
    doc.add_paragraph("• Write-Ahead Logging (WAL Mode): Activated 'PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;' across all database connections, allowing concurrent readers and writers without blocking database locks.", style='List Bullet')
    doc.add_paragraph("• Atomic Multi-Ingredient Stock Deduction: Built TakeStockBatch(IEnumerable<StockDto> items) with automated SQLite transaction rollback. If any single ingredient has insufficient stock, all ingredient reservations are rolled back atomically.", style='List Bullet')
    doc.add_paragraph("• Single-Query Batch Stock Loading: Added GetAllStock() to IStockRepository and StockRepository to query entire warehouse inventory in a single SQL operation, eliminating N+1 database queries.", style='List Bullet')
    doc.add_paragraph("• Thread-Safe In-Memory Recipe Cache: Integrated ConcurrentDictionary<PizzaRecipeType, PizzaRecipeDto> cache in RecipeRepository for zero-latency in-memory recipe lookups.", style='List Bullet')
    doc.add_paragraph("• Dependency Injection Constructor Resolution: Resolved ActivatorUtilitiesConstructor ambiguity in OrderingService with explicit DI factory delegates in Program.cs.", style='List Bullet')

    # 2.2 Business Logic & Dynamic Menus
    doc.add_heading("2.2 Culinary Domain, Dynamic Menus & Business Logic", level=2)
    doc.add_paragraph("• 10-Minute Lunch Grace Buffer: Configured dynamic lunch hours in MenuService from 10:50:00 UTC to 14:10:00 UTC (11am to 2pm UTC with a 10-minute early/late grace buffer).", style='List Bullet')
    doc.add_paragraph("• Refactored Culinary Inventory: Unified duplicate meats into a single Bacon stock item with dynamic quantity multipliers (2× for Pepperoni/extra bacon), separated individual culinary spices (Oregano, Basil, ChiliFlakes, GarlicPowder, BlackPepper), and removed non-food placeholder items.", style='List Bullet')
    doc.add_paragraph("• Full 12-Pizza Standard Recipe Registry: Added verified authentic recipes for all 12 pizza types (Margherita, Pepperoni, Standard, Hawaiian, 4-Cheese, Veggie Delight, Spicy Inferno, Horse Radish, Crust, Extremely Tasty Gourmet, Odd Special, Rare Gourmet).", style='List Bullet')
    doc.add_paragraph("• Intelligent Trait-Matched Combo Suggestions (-15% OFF): Developed dynamic combo generation that provides tailored combo recommendations when filtering by Vegetarian, Meat Lovers (2+ Meats), Spicy, or Classic Standard with live 15% discount calculations.", style='List Bullet')
    doc.add_paragraph("• Category Prioritization & Always-On Badges: Every pizza displays its permanent category tag (🌱 Vegetarian, 🥩 Meat Lovers (2+ Meats), 🌶️ Spicy Specialty, 🍕 Classic Standard). When filtering, category-matching pizzas are pinned to the top followed by a clean divider showing other pizzeria offerings.", style='List Bullet')

    # 2.3 Smart Oven Dispatcher
    doc.add_heading("2.3 Smart Multi-Oven Dispatcher & Parallel Baking Engine", level=2)
    doc.add_paragraph("• SmartOvenDispatcher evaluates incoming orders and automatically selects the optimal oven (NormalPizzaOven, AssemblyLinePizzaOven, or GiantRevolvingPizzaOven) based on batch quantity and recipe cooking times.", style='List Bullet')
    doc.add_paragraph("• Computes exact preparation times and dispatches large catering orders (up to 100+ pizzas) into parallelized oven rotations.", style='List Bullet')

    # 2.4 Auto-Restock & Spoilage Prevention
    doc.add_heading("2.4 Intelligent Auto-Restocking & Freshness Spoilage Safeguards", level=2)
    doc.add_paragraph("• Consolidated Bulk Restocking: AutoRestockService bundles all depleted ingredients into a single consolidated supplier shipment, calculating verified supplier delivery savings ($15 saved per bundled ingredient).", style='List Bullet')
    doc.add_paragraph("• Perishable Freshness Ceiling: Enforces a strict 100-unit ceiling on perishable goods (Dough, Cheeses, Meats, Produce) to prevent food spoilage, while allowing non-perishables (Sodas, Spices, Dry Goods) to maintain larger buffers.", style='List Bullet')
    doc.add_paragraph("• Warehouse Quick Restock: Added single-click '+ Restock (+20)' actions on the live warehouse inventory grid.", style='List Bullet')

    # 2.5 Multi-Day Realistic Simulator
    doc.add_heading("2.5 Multi-Day Realistic Restaurant Workload Simulator", level=2)
    doc.add_paragraph("• Simulation Engine (1-Day, 3-Day, 7-Day): SimulationService simulates realistic customer ordering habits with weighted pizza popularity distributions across daily lunch and dinner rushes.", style='List Bullet')
    doc.add_paragraph("• Live Inventory Depletion & Nightly Restock: Deducts ingredients in real-time and triggers automatic overnight inventory replenishment.", style='List Bullet')
    doc.add_paragraph("• Automated Order Completion: Automatically marks simulated customer orders as 'Ready/Done' with completion timestamps so the live kitchen order board accurately reflects active operations.", style='List Bullet')
    doc.add_paragraph("• Day-by-Day Narrative Report: Produces detailed daily revenue, pizza counts, and delivery savings logs for executive analysis.", style='List Bullet')

    # 2.6 Interactive Web Frontend
    doc.add_heading("2.6 Full Interactive Web Application (wwwroot)", level=2)
    doc.add_paragraph(
        "Created a complete, responsive single-page web interface in PizzaPlace/wwwroot/ featuring:"
    )
    doc.add_paragraph("• Guest View ⇄ Kitchen Management View Toggle: Instant single-click switcher in the header to alternate between guest ordering and staff management views.", style='List Bullet')
    doc.add_paragraph("• Pizza Ingredient Customizer Modal: Allows customers to pick crust styles (Standard, Thin, Stuffed, Gluten-Free), remove unwanted toppings, and add extra toppings with live real-time price calculations.", style='List Bullet')
    doc.add_paragraph("• Live Instant Search & 5-Way Dietary Filter Tags: Instant client-side search across all pizzas, combos, sides, and drinks.", style='List Bullet')
    doc.add_paragraph("• Smooth Non-Intrusive Toast Notifications: Notification toasts on adding items without obstructing user workflow.", style='List Bullet')
    doc.add_paragraph("• Dual Checkout Access: Large bottom menu checkout card and a floating quick-order pill bar that appears when items are in the cart.", style='List Bullet')
    doc.add_paragraph("• Slide-Over Cart with LocalStorage Persistence: Cart items persist across page refreshes and browser reloads.", style='List Bullet')
    doc.add_paragraph("• Order History Drawer with 1-Click Reorder: View past receipts and reorder favorite meals with a single click.", style='List Bullet')
    doc.add_paragraph("• Revenue & Order History Reset Engine: Added single-click '🧹 Reset Orders & Revenue' feature in the Management View with confirmation safety and complete SQLite database cleanup.", style='List Bullet')
    doc.add_paragraph("• Interactive Warehouse Health & Spoilage Alerts: Clicking the Inventory Health KPI card opens an interactive drawer/modal identifying low-stock ingredients, out-of-stock items, and perishable spoilage safeguards, with single-click restock actions.", style='List Bullet')
    doc.add_paragraph("• Dynamic Order Type Handling & Automatic Delivery Fee: Context-aware Takeout/Dine-In/Delivery selector that automatically applies a $3.50 delivery fee when Delivery is chosen and dynamically hides in the Management View to preserve focus on kitchen metrics.", style='List Bullet')

    # 2.7 Automated Test Suite
    doc.add_heading("2.7 Automated Unit, Integration & Simulation Test Suite", level=2)
    doc.add_paragraph(
        "Built a comprehensive test suite of 79 automated tests in Tests/PizzaPlace.Test achieving 100% pass rate:"
    )
    doc.add_paragraph("• Multi-Day End-to-End Simulation Tests (Simulating full week operations).", style='List Bullet')
    doc.add_paragraph("• Atomic SQLite Transaction Rollback Tests (TakeStockBatch).", style='List Bullet')
    doc.add_paragraph("• Time Boundary Verification Tests for 10-Minute Lunch Grace Buffer.", style='List Bullet')
    doc.add_paragraph("• Smart Oven Dispatcher Volume and Baking Duration Tests.", style='List Bullet')
    doc.add_paragraph("• Spoilage Limit and Consolidated Restock Savings Tests.", style='List Bullet')
    doc.add_paragraph("• Persistent SQLite OrderRepository, ClearOrdersAsync, and StockRepository CRUD Tests.", style='List Bullet')

    doc.add_paragraph()

    # -------------------------------------------------------------
    # 3. FEATURE COMPARISON MATRIX TABLE
    # -------------------------------------------------------------
    h3 = doc.add_heading("3. Feature Comparison Matrix: Original vs. Enhanced", level=1)
    h3.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    table_data = [
        ("Feature Area", "Original Base Project (Chapter 1)", "Enhanced Production Project (Chapters 2–4)"),
        ("Data Persistence", "In-memory collections (lost on restart)", "Durable SQLite Database (WAL mode, concurrent reads/writes)"),
        ("Stock Deduction", "Sequential single-item deduction (no rollback)", "Atomic TakeStockBatch() with automatic transaction rollback"),
        ("Stock Loading", "Individual queries (N+1 query risk)", "Single-query batch loading (GetAllStock())"),
        ("Recipe Caching", "No caching (repeated parsing)", "Thread-safe ConcurrentDictionary in-memory cache"),
        ("Lunch Hour Offer", "Strict 11am–2pm UTC", "10:50–14:10 UTC with 10-min grace buffer & dynamic pricing"),
        ("Pizza Recipes", "2 basic recipes (Standard, Tasty)", "12 authentic pizza recipes with full ingredient specs"),
        ("Culinary Inventory", "Mixed with joke items (Sulphur, RottenTomatoes)", "Clean culinary stock (Single Bacon, separated spices, cheeses)"),
        ("Dietary Categorization", "None", "Always-on tags (🌱 Veg, 🥩 Meat 2+, 🌶️ Spicy, 🍕 Classic)"),
        ("Combo Deals", "Static baseline combos only", "Intelligent trait-matched combos with live 15% discount"),
        ("Oven Dispatching", "Manual / single oven call", "SmartOvenDispatcher choosing optimal oven for batch size"),
        ("Inventory Restock", "Manual individual restock", "Intelligent AutoRestock with $15/item savings & spoilage cap"),
        ("Health & Spoilage Alerts", "None", "Interactive Health & Spoilage Modal with 1-click restock actions"),
        ("Revenue & Order Reset", "None", "Secure 1-click Reset Orders & Revenue with SQLite cleanup"),
        ("Workload Simulation", "None", "1-Day, 3-Day, 7-Day realistic customer habit simulation engine"),
        ("Frontend Web UI", "None (API only)", "Modern SPA with Guest/Management views, customizer modal & cart"),
        ("Automated Tests", "Basic initial tests", "79 comprehensive Unit, Integration & Simulation tests (100% pass)"),
    ]

    tbl = doc.add_table(rows=len(table_data), cols=3)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False

    # Widths
    col_widths = [Inches(1.5), Inches(2.4), Inches(2.6)]

    for row_idx, row in enumerate(tbl.rows):
        is_header = (row_idx == 0)
        for col_idx, cell in enumerate(row.cells):
            cell.width = col_widths[col_idx]
            cell.text = table_data[row_idx][col_idx]
            p = cell.paragraphs[0]
            p.runs[0].font.size = Pt(9.5)
            
            if is_header:
                set_cell_background(cell, "0F172A") # Dark Slate
                p.runs[0].font.bold = True
                p.runs[0].font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
                set_cell_margins(cell, top=120, bottom=120, left=120, right=120)
            else:
                bg = "F8FAFC" if row_idx % 2 == 1 else "FFFFFF"
                set_cell_background(cell, bg)
                set_cell_margins(cell, top=80, bottom=80, left=100, right=100)
                if col_idx == 0:
                    p.runs[0].font.bold = True
                    p.runs[0].font.color.rgb = RGBColor(0x1E, 0x29, 0x3B)

    doc.add_paragraph()

    # -------------------------------------------------------------
    # 4. HOW TO RUN & VERIFY
    # -------------------------------------------------------------
    h4 = doc.add_heading("4. Operational Verification Commands", level=1)
    h4.style.font.color.rgb = RGBColor(0x0F, 0x17, 0x2A)

    doc.add_paragraph("To run and verify the complete solution locally:")
    
    p_cmd = doc.add_paragraph()
    set_cell_background(tbl_callout.cell(0,0), "FFF1EE")
    r_c1 = p_cmd.add_run("# 1. Build the Solution:\n")
    r_c1.font.bold = True
    p_cmd.add_run("dotnet build\n\n")
    
    r_c2 = p_cmd.add_run("# 2. Execute Full Automated Test Suite (78 Tests):\n")
    r_c2.font.bold = True
    p_cmd.add_run("dotnet test\n\n")

    r_c3 = p_cmd.add_run("# 3. Launch Web Server:\n")
    r_c3.font.bold = True
    p_cmd.add_run("dotnet run --project PizzaPlace\n\n")

    p_cmd.add_run("Open in Browser: http://localhost:9009/ (or http://localhost:5000/)")

    output_path = r"C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace_Project_Architecture_and_Enhancements.docx"
    try:
        doc.save(output_path)
        print(f"Document successfully created at: {output_path}")
    except PermissionError:
        alt_path = r"C:\Users\Gustav Fausing\Desktop\pizzasolution\PizzaPlace_Project_Architecture_and_Enhancements_v2.docx"
        doc.save(alt_path)
        print(f"Primary file was open in Word. Saved updated copy to: {alt_path}")

if __name__ == "__main__":
    create_document()
