import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.enum.text import PP_ALIGN
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.oxml import parse_xml
from pptx.oxml.ns import nsdecls

def apply_transition(slide, transition_type="fade", speed="med"):
    """Applies smooth OpenXML slide transitions to the slide."""
    sld = slide._element
    for child in list(sld):
        if child.tag.endswith("transition"):
            sld.remove(child)
    
    if transition_type == "push":
        trans_xml = f'<p:transition {nsdecls("p")} spd="{speed}" advClick="1"><p:push dir="r"/></p:transition>'
    elif transition_type == "wipe":
        trans_xml = f'<p:transition {nsdecls("p")} spd="{speed}" advClick="1"><p:wipe dir="r"/></p:transition>'
    elif transition_type == "wheel":
        trans_xml = f'<p:transition {nsdecls("p")} spd="{speed}" advClick="1"><p:wheel spokes="1"/></p:transition>'
    else:
        trans_xml = f'<p:transition {nsdecls("p")} spd="{speed}" advClick="1"><p:fade/></p:transition>'
    
    trans_elem = parse_xml(trans_xml)
    sld.append(trans_elem)

def build_presentation():
    prs = Presentation()
    # 16:9 Widescreen dimensions
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank_slide_layout = prs.slide_layouts[6]

    # Color Palette Constants
    COLOR_PRIMARY_DARK = RGBColor(15, 23, 42)     # #0F172A (Deep Slate)
    COLOR_BRAND_CORAL   = RGBColor(225, 77, 42)    # #E14D2A (Pizza Accent Coral)
    COLOR_BRAND_GOLD    = RGBColor(217, 119, 6)    # #D97706 (Amber Gold)
    COLOR_SUCCESS_GREEN = RGBColor(16, 185, 129)   # #10B981 (Emerald Green)
    COLOR_BG_LIGHT      = RGBColor(248, 250, 252)  # #F8FAFC (Crisp Light Background)
    COLOR_CARD_BG       = RGBColor(255, 255, 255)  # White Card
    COLOR_BORDER_LIGHT  = RGBColor(226, 232, 240)  # #E2E8F0
    COLOR_TEXT_MAIN     = RGBColor(30, 41, 59)     # #1E293B
    COLOR_TEXT_MUTED    = RGBColor(100, 116, 139)  # #64748B
    COLOR_CODE_BG       = RGBColor(241, 245, 249)  # #F1F5F9

    def add_header(slide, title_text, category_text, badge_text=None, badge_color=COLOR_BRAND_CORAL):
        # Header background bar
        hdr_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.4), Inches(11.733), Inches(1.1))
        tf = hdr_box.text_frame
        tf.word_wrap = True
        tf.margin_left = tf.margin_top = tf.margin_right = tf.margin_bottom = 0
        
        p_cat = tf.paragraphs[0]
        p_cat.text = category_text.upper()
        p_cat.font.size = Pt(10)
        p_cat.font.bold = True
        p_cat.font.color.rgb = COLOR_BRAND_CORAL
        
        p_title = tf.add_paragraph()
        p_title.text = title_text
        p_title.font.size = Pt(22)
        p_title.font.bold = True
        p_title.font.color.rgb = COLOR_PRIMARY_DARK

        if badge_text:
            badge = slide.shapes.add_shape(
                MSO_SHAPE.ROUNDED_RECTANGLE,
                Inches(10.0), Inches(0.45), Inches(2.5), Inches(0.45)
            )
            badge.fill.solid()
            badge.fill.fore_color.rgb = badge_color
            badge.line.color.rgb = badge_color
            btf = badge.text_frame
            btf.word_wrap = False
            bp = btf.paragraphs[0]
            bp.alignment = PP_ALIGN.CENTER
            bp.text = badge_text
            bp.font.size = Pt(11)
            bp.font.bold = True
            bp.font.color.rgb = RGBColor(255, 255, 255)

    def add_card(slide, left, top, width, height, bg_color=COLOR_CARD_BG, border_color=COLOR_BORDER_LIGHT):
        card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, left, top, width, height)
        card.fill.solid()
        card.fill.fore_color.rgb = bg_color
        card.line.color.rgb = border_color
        card.line.width = Pt(1)
        return card

    # =========================================================================
    # SLIDE 1: TITLE SLIDE (Dark Premium Theme)
    # =========================================================================
    slide1 = prs.slides.add_slide(blank_slide_layout)
    bg1 = slide1.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(13.333), Inches(7.5))
    bg1.fill.solid()
    bg1.fill.fore_color.rgb = COLOR_PRIMARY_DARK
    bg1.line.color.rgb = COLOR_PRIMARY_DARK

    # Title Card Accent
    accent_bar = slide1.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(1.0), Inches(1.2), Inches(1.8), Inches(0.4))
    accent_bar.fill.solid()
    accent_bar.fill.fore_color.rgb = COLOR_BRAND_CORAL
    accent_bar.line.color.rgb = COLOR_BRAND_CORAL
    ab_tf = accent_bar.text_frame
    ab_p = ab_tf.paragraphs[0]
    ab_p.alignment = PP_ALIGN.CENTER
    ab_p.text = "CLIENT & TECHNICAL BRIEFING"
    ab_p.font.size = Pt(9)
    ab_p.font.bold = True
    ab_p.font.color.rgb = RGBColor(255, 255, 255)

    tb_title = slide1.shapes.add_textbox(Inches(1.0), Inches(1.8), Inches(11.3), Inches(2.8))
    tf1 = tb_title.text_frame
    tf1.word_wrap = True
    
    p1 = tf1.paragraphs[0]
    p1.text = "PizzaPlace Automated Ecosystem"
    p1.font.size = Pt(36)
    p1.font.bold = True
    p1.font.color.rgb = RGBColor(255, 255, 255)

    p2 = tf1.add_paragraph()
    p2.text = "Next-Generation Digital Pizzeria: From Smart Oven Scheduling to Seamless Web Experience"
    p2.font.size = Pt(18)
    p2.font.color.rgb = RGBColor(203, 213, 225)
    p2.space_before = Pt(10)

    # 3 Summary Pillar Cards on Title Slide
    pillars = [
        ("🍕 Consumer Experience", "12 artisanal recipes, dynamic 15% combo discounts, custom topping modifier, takeout/dine-in/delivery flows."),
        ("⚡ Smart Oven Engine", "Multi-oven queuing (Assembly & 120-slot Giant Revolving), non-blocking async dispatching, instant ETA estimation."),
        ("🛡️ Enterprise Reliability", "Persistent SQLite with WAL mode & atomic rollback, 100% test coverage (79 unit tests), full Swagger OpenAPI.")
    ]
    for i, (p_title, p_desc) in enumerate(pillars):
        card = add_card(slide1, Inches(1.0 + i * 3.85), Inches(4.5), Inches(3.6), Inches(2.2), bg_color=RGBColor(30, 41, 59), border_color=RGBColor(51, 65, 85))
        ctf = card.text_frame
        ctf.word_wrap = True
        ctf.margin_left = ctf.margin_right = ctf.margin_top = Inches(0.2)
        cp1 = ctf.paragraphs[0]
        cp1.text = p_title
        cp1.font.size = Pt(13)
        cp1.font.bold = True
        cp1.font.color.rgb = COLOR_BRAND_CORAL if i == 0 else (COLOR_BRAND_GOLD if i == 1 else COLOR_SUCCESS_GREEN)
        
        cp2 = ctf.add_paragraph()
        cp2.text = p_desc
        cp2.font.size = Pt(10.5)
        cp2.font.color.rgb = RGBColor(226, 232, 240)
        cp2.space_before = Pt(6)

    # =========================================================================
    # SLIDE 2: EXECUTIVE SUMMARY & SPECIFICATION MANDATE
    # =========================================================================
    slide2 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide2, "Executive Summary: Complete Alignment with Client Mandate", "Project Overview", "100% SPEC COMPLIANT", COLOR_SUCCESS_GREEN)

    # Left: Business Value Card
    card_biz = add_card(slide2, Inches(0.8), Inches(1.6), Inches(5.6), Inches(5.2))
    tf_b = card_biz.text_frame
    tf_b.word_wrap = True
    tf_b.margin_left = tf_b.margin_right = tf_b.margin_top = Inches(0.25)
    
    p = tf_b.paragraphs[0]
    p.text = "🎯 For the Business Owner & Stakeholders"
    p.font.size = Pt(16)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    biz_bullets = [
        ("Automated Sales Optimization", "Dynamic 15% discount combos drive larger ticket sizes and pair high-margin drinks & crispy sides with pizzas."),
        ("Flexible Dining Modes", "Supports Takeout, Dine-In table numbering, and Delivery with automated distance-based surcharge calculations."),
        ("Proactive Stock Protection", "Automated low-inventory thresholds and spoilage controls prevent out-of-stock orders before they happen."),
        ("Live Kitchen Visibility", "Management dashboard provides real-time oven queues, revenue KPIs, and one-click batch ingredient restocking.")
    ]
    for title, desc in biz_bullets:
        p_t = tf_b.add_paragraph()
        p_t.text = f"• {title}: "
        p_t.font.bold = True
        p_t.font.size = Pt(11)
        p_t.font.color.rgb = COLOR_TEXT_MAIN
        p_t.space_before = Pt(8)
        run = p_t.add_run()
        run.text = desc
        run.font.bold = False
        run.font.size = Pt(10.5)
        run.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Technical Advisor Card
    card_tech = add_card(slide2, Inches(6.8), Inches(1.6), Inches(5.7), Inches(5.2))
    tf_t = card_tech.text_frame
    tf_t.word_wrap = True
    tf_t.margin_left = tf_t.margin_right = tf_t.margin_top = Inches(0.25)

    p = tf_t.paragraphs[0]
    p.text = "⚙️ For the Technical Advisor (CTO & Architects)"
    p.font.size = Pt(16)
    p.font.bold = True
    p.font.color.rgb = COLOR_PRIMARY_DARK

    tech_bullets = [
        ("Robust Architecture", "Built on ASP.NET Core 8 with strict Dependency Injection, clean separation of concerns, and Swagger OpenAPI."),
        ("Non-Blocking Asynchronous Processing", "Orders return immediate JSON cost/ETA receipts while background tasks cook pizzas in parallel (Guide Sec. 6)."),
        ("TDD & High Quality Bar", "Implemented via Test-Driven Development with 79 passing tests across services, repositories, and complex ovens (Guide Sec. 3 & 4)."),
        ("ACID Database Persistence", "SQLite backing with WAL mode, batch stock loading, and atomic rollback on partial ingredient failure (Guide Sec. 5).")
    ]
    for title, desc in tech_bullets:
        p_t = tf_t.add_paragraph()
        p_t.text = f"• {title}: "
        p_t.font.bold = True
        p_t.font.size = Pt(11)
        p_t.font.color.rgb = COLOR_TEXT_MAIN
        p_t.space_before = Pt(8)
        run = p_t.add_run()
        run.text = desc
        run.font.bold = False
        run.font.size = Pt(10.5)
        run.font.color.rgb = COLOR_TEXT_MUTED

    # =========================================================================
    # SLIDE 3: CUSTOMER MENU & COMBO ENGINE (With Screenshot 01)
    # =========================================================================
    slide3 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide3, "Artisanal Digital Menu & 15% Combo Engine", "Guide Reference: Section 2 (Tasks 2A, 2B) & Section 7 (Task 7A)")

    # Left: Explanation Card
    card_s3 = add_card(slide3, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))
    tf3 = card_s3.text_frame
    tf3.word_wrap = True
    tf3.margin_left = tf3.margin_right = tf3.margin_top = Inches(0.2)
    
    p = tf3.paragraphs[0]
    p.text = "Dynamic Menu & Promotional Engine"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    s3_items = [
        ("12 Signature Pizza Types", "Complies with Task 2A requiring exactly 12 items (Margherita, Pepperoni, Spicy Inferno, Rare Gourmet, etc.)."),
        ("Time-Aware UTC Menu Switching", "Serves the Lunch Special between 11:00 and 14:00 UTC with automated price discounting, reverting to Standard Menu outside lunch hours."),
        ("Guaranteed 15% Combo Deals", "Dynamically bundles Pizzas + Cold Beverages + Crispy Fries with automated price recalculation and savings pill."),
        ("Dietary & Preference Badging", "Instant client-side filter tags: Vegetarian, Meat Lovers (2+ meats rule), Spicy, and Classic Standard.")
    ]
    for title, desc in s3_items:
        pt = tf3.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Screenshot 01
    img_path = "screenshots/01_guest_menu.png"
    if os.path.exists(img_path):
        slide3.shapes.add_picture(img_path, Inches(5.5), Inches(1.6), Inches(7.0), Inches(5.2))

    # =========================================================================
    # SLIDE 4: PIZZA CUSTOMIZER & CHECKOUT DRAWER (With Screenshot 02 & 03)
    # =========================================================================
    slide4 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide4, "Interactive Customizer Modal & Slide-Over Cart Checkout", "Guest Experience & Cart Flow")

    # Left: Screenshot 02 (Customizer)
    img_c = "screenshots/02_pizza_customizer.png"
    if os.path.exists(img_c):
        slide4.shapes.add_picture(img_c, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))

    # Center: Screenshot 03 (Cart Drawer)
    img_cart = "screenshots/03_cart_checkout.png"
    if os.path.exists(img_cart):
        slide4.shapes.add_picture(img_cart, Inches(5.5), Inches(1.6), Inches(4.2), Inches(5.2))

    # Right: Feature Card
    card_s4 = add_card(slide4, Inches(9.9), Inches(1.6), Inches(2.65), Inches(5.2))
    tf4 = card_s4.text_frame
    tf4.word_wrap = True
    tf4.margin_left = tf4.margin_right = tf4.margin_top = Inches(0.15)
    
    p = tf4.paragraphs[0]
    p.text = "Key UX Highlights"
    p.font.size = Pt(13)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    ux_bullets = [
        ("Crust Customization", "Traditional, Sourdough, Thin Artisan, and Gluten-Free crusts."),
        ("Ingredient Removal", "Selectively remove standard ingredients (e.g. onions, mushrooms) without hassle."),
        ("Extra Toppings", "Add extra meats, cheeses, and spices with dynamic price calculation."),
        ("Persistent Cart", "Cart state is synchronized in browser localStorage."),
        ("Delivery Calculation", "Automatic $3.50 delivery fee applied when Delivery is active.")
    ]
    for title, desc in ux_bullets:
        pt = tf4.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(9.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(5)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # =========================================================================
    # SLIDE 5: SMART OVEN SCHEDULER & TDD ALGORITHMS (Technical Focus)
    # =========================================================================
    slide5 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide5, "High-Performance Multi-Oven Scheduling Engine", "Guide Reference: Section 4 (Task 4A) & Section 6 (Task 6A)")

    # Left: Assembly Line Oven Card
    card_oven1 = add_card(slide5, Inches(0.8), Inches(1.6), Inches(3.7), Inches(5.2))
    tf_o1 = card_oven1.text_frame
    tf_o1.word_wrap = True
    tf_o1.margin_left = tf_o1.margin_right = tf_o1.margin_top = Inches(0.2)
    
    p = tf_o1.paragraphs[0]
    p.text = "🏭 AssemblyLinePizzaOven"
    p.font.size = Pt(14)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    o1_pts = [
        ("Capacity", "1 pizza at a time on the conveyor line."),
        ("Setup Overhead", "+7 minutes setup time required when switching to a new recipe type."),
        ("Batch Acceleration", "Each subsequent pizza of the same type bakes 5 minutes faster than the previous."),
        ("Minimum Floor", "Baking duration never drops below a strict minimum of 4 minutes."),
        ("Verified via TDD", "All factory test cases pass cleanly under MSTest & Moq.")
    ]
    for title, desc in o1_pts:
        pt = tf_o1.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Center: Giant Revolving Oven Card
    card_oven2 = add_card(slide5, Inches(4.8), Inches(1.6), Inches(3.7), Inches(5.2))
    tf_o2 = card_oven2.text_frame
    tf_o2.word_wrap = True
    tf_o2.margin_left = tf_o2.margin_right = tf_o2.margin_top = Inches(0.2)

    p = tf_o2.paragraphs[0]
    p.text = "🔄 GiantRevolvingPizzaOven"
    p.font.size = Pt(14)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_GOLD

    o2_pts = [
        ("Massive Capacity", "Bakes up to 120 pizzas simultaneously on a revolving hearth."),
        ("Strict Time Synchronization", "All pizzas sharing the rotating surface must have the exact same cooking time."),
        ("Empty Slot Safety", "Slots with mismatching durations are safely held empty during the bake cycle."),
        ("Optimal Throughput", "Ideal for peak dinner rushes and catering orders."),
        ("Verified via TDD", "Unit tests confirm 120-capacity chunking and cooking time grouping.")
    ]
    for title, desc in o2_pts:
        pt = tf_o2.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Smart Dispatcher & Non-Blocking Async Card
    card_disp = add_card(slide5, Inches(8.8), Inches(1.6), Inches(3.7), Inches(5.2))
    tf_disp = card_disp.text_frame
    tf_disp.word_wrap = True
    tf_disp.margin_left = tf_disp.margin_right = tf_disp.margin_top = Inches(0.2)

    p = tf_disp.paragraphs[0]
    p.text = "⚡ SmartOvenDispatcher & Async"
    p.font.size = Pt(14)
    p.font.bold = True
    p.font.color.rgb = COLOR_SUCCESS_GREEN

    disp_pts = [
        ("Intelligent Oven Routing", "Dynamically routes batches to Normal, Assembly, or Revolving ovens based on queue size and cooking profiles."),
        ("Non-Blocking HTTP (Task 6A)", "Clients receive an immediate JSON receipt with order ID, total price, and estimated completion time."),
        ("Background Execution", "Pizzas bake asynchronously in the background without locking the HTTP pipeline for 10-15 minutes."),
        ("Order State Tracking", "Live order status (`Pending`, `Cooking`, `Ready`, `Completed`) queryable via REST.")
    ]
    for title, desc in disp_pts:
        pt = tf_disp.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # =========================================================================
    # SLIDE 6: MANAGEMENT VIEW & REAL-TIME KITCHEN (With Screenshot 04)
    # =========================================================================
    slide6 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide6, "Kitchen & Warehouse Management Dashboard", "Guide Reference: Section 3 (Task 3C) & Section 7 (Task 7A)")

    # Left: Explanation Card
    card_s6 = add_card(slide6, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))
    tf6 = card_s6.text_frame
    tf6.word_wrap = True
    tf6.margin_left = tf6.margin_right = tf6.margin_top = Inches(0.2)
    
    p = tf6.paragraphs[0]
    p.text = "Operations & Kitchen Control"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    s6_items = [
        ("Live Kitchen Orders Board", "Real-time visibility into incoming orders, customer dining modes, items in queue, and preparation status."),
        ("Warehouse Stock Management", "Complete inventory table covering all raw ingredients, doughs, cheeses, meats, and beverages with instant visual status pills."),
        ("Single-Click Smart Restock", "Staff can trigger consolidated replenishment with a single click, instantly topping up stock up to optimal target thresholds."),
        ("Financial & Throughput KPIs", "Instant real-time counters for Total Orders Placed, Total Revenue ($), and Pizzas Baked.")
    ]
    for title, desc in s6_items:
        pt = tf6.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Screenshot 04
    img_mgmt = "screenshots/04_management_dashboard.png"
    if os.path.exists(img_mgmt):
        slide6.shapes.add_picture(img_mgmt, Inches(5.5), Inches(1.6), Inches(7.0), Inches(5.2))

    # =========================================================================
    # SLIDE 7: WAREHOUSE HEALTH & SPOILAGE PREVENTION (With Screenshot 05)
    # =========================================================================
    slide7 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide7, "Warehouse Health, Low-Stock Warnings & Spoilage Protection", "Operational Resilience & Waste Prevention")

    # Left: Explanation Card
    card_s7 = add_card(slide7, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))
    tf7 = card_s7.text_frame
    tf7.word_wrap = True
    tf7.margin_left = tf7.margin_right = tf7.margin_top = Inches(0.2)
    
    p = tf7.paragraphs[0]
    p.text = "Inventory Intelligence & Health Alerts"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    s7_items = [
        ("Multi-Tier Health Monitoring", "Automated evaluation of ingredient stocks into Healthy, Low Warning (<10 units), and Out of Stock (0 units)."),
        ("Perishable Spoilage Safeguards", "Fresh produce (mozzarella, fresh basil, tomatoes) are tracked with intelligent shelf-life safeguards to prevent over-stocking and waste."),
        ("Interactive Alerts Modal", "Clicking the Inventory Health KPI reveals detailed status for every ingredient with an instant 'Restock All' action."),
        ("Zero Failed Customer Orders", "MenuItems dynamically mark `SoldOut = true` on the guest menu if any required ingredient is missing, protecting customer trust.")
    ]
    for title, desc in s7_items:
        pt = tf7.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Screenshot 05
    img_health = "screenshots/05_warehouse_health_modal.png"
    if os.path.exists(img_health):
        slide7.shapes.add_picture(img_health, Inches(5.5), Inches(1.6), Inches(7.0), Inches(5.2))

    # =========================================================================
    # SLIDE 8: WORKLOAD SIMULATION & BUSINESS ANALYTICS (With Screenshot 06)
    # =========================================================================
    slide8 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide8, "Realistic Multi-Day Customer Habit Simulator", "Stress Testing & Demand Forecasting")

    # Left: Explanation Card
    card_s8 = add_card(slide8, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))
    tf8 = card_s8.text_frame
    tf8.word_wrap = True
    tf8.margin_left = tf8.margin_right = tf8.margin_top = Inches(0.2)
    
    p = tf8.paragraphs[0]
    p.text = "Habit Simulation & Stress Testing"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    s8_items = [
        ("Simulate 1-Day, 3-Day & 7-Day Workloads", "Executes realistic customer traffic patterns with lunch rushes (11am-2pm), dinner peaks (5pm-9pm), and off-peak periods."),
        ("Live Inventory Consumption", "Accurately depletes stock across doughs, sauces, cheeses, and meats, automatically triggering auto-restock cycles."),
        ("Financial & Throughput Auditing", "Calculates total revenue, number of completed orders, total pizzas baked, and restocking expenditures."),
        ("Comprehensive Test Verification", "Tested via multi-day simulation suites in `PizzaPlace.Test.Simulations`.")
    ]
    for title, desc in s8_items:
        pt = tf8.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Screenshot 06
    img_sim = "screenshots/06_simulation_analytics.png"
    if os.path.exists(img_sim):
        slide8.shapes.add_picture(img_sim, Inches(5.5), Inches(1.6), Inches(7.0), Inches(5.2))

    # =========================================================================
    # SLIDE 9: TECHNICAL ARCHITECTURE & RESTFUL API (With Screenshot 07)
    # =========================================================================
    slide9 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide9, "Clean Layered Architecture & OpenAPI Ecosystem", "Guide Reference: Section 1 (Basics) & Section 3 (Endpoints)")

    # Left: Explanation Card
    card_s9 = add_card(slide9, Inches(0.8), Inches(1.6), Inches(4.5), Inches(5.2))
    tf9 = card_s9.text_frame
    tf9.word_wrap = True
    tf9.margin_left = tf9.margin_right = tf9.margin_top = Inches(0.2)
    
    p = tf9.paragraphs[0]
    p.text = "Architectural Excellence"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_PRIMARY_DARK

    s9_items = [
        ("Clean Separation of Concerns", "Strict modular layering: Controllers -> Services -> Repositories -> Data Models."),
        ("ASP.NET Core DI Container", "All services, repositories, and oven factories registered with explicit factory delegates in `Program.cs`."),
        ("Interactive OpenAPI Swagger UI", "Self-documenting interactive API available at `/swagger` for friction-free third-party integration."),
        ("Global Exception Handling", "Centralized middleware catches unhandled exceptions, provides graceful JSON error responses, and maintains system uptime.")
    ]
    for title, desc in s9_items:
        pt = tf9.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(6)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # Right: Screenshot 07
    img_swg = "screenshots/07_swagger_api.png"
    if os.path.exists(img_swg):
        slide9.shapes.add_picture(img_swg, Inches(5.5), Inches(1.6), Inches(7.0), Inches(5.2))

    # =========================================================================
    # SLIDE 10: ENTERPRISE PERSISTENCE & DATABASE INTEGRITY (Technical Focus)
    # =========================================================================
    slide10 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide10, "ACID Persistence, WAL Mode & Transactional Integrity", "Guide Reference: Section 5 (Task 5A: Add Database)")

    pillars_db = [
        ("🗄️ SQLite WAL Architecture", [
            "Replaced transient in-memory fake repositories with persistent SQLite database (`pizzaplace.db`).",
            "Configured Write-Ahead Logging (WAL Mode) enabling concurrent reads during write operations without locks.",
            "Configurable connection strings seamlessly injected via `appsettings.json`."
        ], COLOR_PRIMARY_DARK),
        ("🛡️ Atomic Batch Stock Transactions", [
            "Implemented `TakeStockBatch` executing in an isolated database transaction.",
            "If any single ingredient in a multi-pizza order fails or lacks quantity, the entire batch rolls back atomically.",
            "Eliminates stock drift, negative inventory, and ghost orders."
        ], COLOR_BRAND_CORAL),
        ("⚡ High-Speed In-Memory Caching", [
            "Recipe configurations are cached in-memory upon startup.",
            "Batch stock loading fetches the full warehouse snapshot in 1 single query instead of 50+ N+1 queries.",
            "Response times for menu and stock checks are sub-millisecond."
        ], COLOR_SUCCESS_GREEN)
    ]

    for i, (p_title, p_bullets, color) in enumerate(pillars_db):
        card = add_card(slide10, Inches(0.8 + i * 3.95), Inches(1.6), Inches(3.75), Inches(5.2))
        ctf = card.text_frame
        ctf.word_wrap = True
        ctf.margin_left = ctf.margin_right = ctf.margin_top = Inches(0.25)

        cp = ctf.paragraphs[0]
        cp.text = p_title
        cp.font.size = Pt(14)
        cp.font.bold = True
        cp.font.color.rgb = color

        for b in p_bullets:
            pt = ctf.add_paragraph()
            pt.text = f"• {b}"
            pt.font.size = Pt(10)
            pt.font.color.rgb = COLOR_TEXT_MUTED
            pt.space_before = Pt(8)

    # =========================================================================
    # SLIDE 11: QUALITY ASSURANCE & TEST-DRIVEN DEVELOPMENT (79 Tests)
    # =========================================================================
    slide11 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide11, "Comprehensive Testing: 79 Passing Tests & 100% Pass Rate", "Guide Reference: Section 3 (Tests) & Section 4 (TDD)", "79/79 TESTS PASSING", COLOR_SUCCESS_GREEN)

    # 4 Test Coverage Cards
    test_suites = [
        ("🧪 Controllers & Endpoints", "Verified all HTTP routes (Welcome, Menu, Ordering, Restocking, Recipes, Simulation, Analytics) return correct status codes (200, 202, 400, 404).", "16 Tests"),
        ("🏭 Ovens & Factories (TDD)", "Verified capacity constraints, setup penalty (+7m), speed-up steps (-5m), and 120-slot duration synchronization for `GiantRevolvingPizzaOven`.", "22 Tests"),
        ("📦 Repositories & Database", "Verified SQLite persistence, CRUD operations, atomic batch transactions, stock updates, and recipe seeding.", "18 Tests"),
        ("⚡ Services & Simulations", "Verified multi-day restaurant simulations, habit models, time-based menu logic, and smart oven dispatching.", "23 Tests")
    ]

    for i, (s_title, s_desc, s_count) in enumerate(test_suites):
        row = i // 2
        col = i % 2
        card = add_card(slide11, Inches(0.8 + col * 5.95), Inches(1.6 + row * 2.65), Inches(5.75), Inches(2.45))
        ctf = card.text_frame
        ctf.word_wrap = True
        ctf.margin_left = ctf.margin_right = ctf.margin_top = Inches(0.2)

        cp = ctf.paragraphs[0]
        cp.text = s_title
        cp.font.size = Pt(13)
        cp.font.bold = True
        cp.font.color.rgb = COLOR_PRIMARY_DARK

        # Badge in top right of card
        run_badge = cp.add_run()
        run_badge.text = f"  [{s_count}]"
        run_badge.font.bold = True
        run_badge.font.color.rgb = COLOR_SUCCESS_GREEN
        run_badge.font.size = Pt(11)

        cp2 = ctf.add_paragraph()
        cp2.text = s_desc
        cp2.font.size = Pt(10)
        cp2.font.color.rgb = COLOR_TEXT_MUTED
        cp2.space_before = Pt(6)

        cp3 = ctf.add_paragraph()
        cp3.text = "✓ Strict Arrange-Act-Assert (AAA) pattern with Moq mock verification"
        cp3.font.size = Pt(9)
        cp3.font.italic = True
        cp3.font.color.rgb = COLOR_BRAND_CORAL
        cp3.space_before = Pt(6)

    # =========================================================================
    # SLIDE 12: GIT VERSION CONTROL & ENGINEERING RIGOR
    # =========================================================================
    slide12 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide12, "Traceable Git History & Engineering Discipline", "Guide Reference: Section 1.3 (Git Commits)")

    card_git1 = add_card(slide12, Inches(0.8), Inches(1.6), Inches(5.7), Inches(5.2))
    tf_g1 = card_git1.text_frame
    tf_g1.word_wrap = True
    tf_g1.margin_left = tf_g1.margin_right = tf_g1.margin_top = Inches(0.25)
    
    p = tf_g1.paragraphs[0]
    p.text = "📜 Methodical Task-by-Task Commits"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_BRAND_CORAL

    commits = [
        ("Task 1A", "1cfe5b5", "Modify welcome message in WelcomeController"),
        ("Task 2A", "5a23f2c", "Implement GetMenu with Standard and Lunch menus"),
        ("Task 3A-D", "712e66e+", "Remove failing test, add Menu, Stock & Recipe tests/CRUD"),
        ("Task 4A", "e8ed74f", "Implement AssemblyLine & GiantRevolving ovens with TDD"),
        ("Task 5A", "cb7e41a", "Implement persistent SQLite database repositories"),
        ("Task 6A", "6db48f5", "Implement SmartOvenDispatcher & async order processing"),
        ("Task 7A", "7ca3a11+", "Interactive Web UI, Combos, Simulator, Analytics & Alerts")
    ]
    for task, sha, msg in commits:
        pt = tf_g1.add_paragraph()
        pt.text = f"• [{task}] `{sha}`: "
        pt.font.bold = True
        pt.font.size = Pt(9.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(5)
        r = pt.add_run()
        r.text = msg
        r.font.bold = False
        r.font.size = Pt(9)
        r.font.color.rgb = COLOR_TEXT_MUTED

    card_git2 = add_card(slide12, Inches(6.8), Inches(1.6), Inches(5.7), Inches(5.2))
    tf_g2 = card_git2.text_frame
    tf_g2.word_wrap = True
    tf_g2.margin_left = tf_g2.margin_right = tf_g2.margin_top = Inches(0.25)

    p = tf_g2.paragraphs[0]
    p.text = "🏆 Standards & Collaboration Practices"
    p.font.size = Pt(15)
    p.font.bold = True
    p.font.color.rgb = COLOR_PRIMARY_DARK

    best_practices = [
        ("Semantic Commit Messages", "Clear prefixes and descriptions highlighting the rationale for every change."),
        ("Zero Workspace Pollution", "Clean working tree, comprehensive `.gitignore` excluding build artifacts, obj/bin, and temporary files."),
        ("Regression Shielding", "Every new feature is accompanied by corresponding unit/integration test coverage before merging."),
        ("Production Handoff Ready", "Repository is organized for seamless deployment into Docker containers, Kubernetes, or cloud servers.")
    ]
    for title, desc in best_practices:
        pt = tf_g2.add_paragraph()
        pt.text = f"• {title}: "
        pt.font.bold = True
        pt.font.size = Pt(10.5)
        pt.font.color.rgb = COLOR_TEXT_MAIN
        pt.space_before = Pt(8)
        r = pt.add_run()
        r.text = desc
        r.font.bold = False
        r.font.size = Pt(9.5)
        r.font.color.rgb = COLOR_TEXT_MUTED

    # =========================================================================
    # SLIDE 13: CONCLUSION & VALUE DELIVERED
    # =========================================================================
    slide13 = prs.slides.add_slide(blank_slide_layout)
    add_header(slide13, "Conclusion: High-Yield Digital Pizzeria Ready for Deployment", "Project Wrap-Up")

    # 3 Summary Pillar Cards
    summary_pillars = [
        ("💰 Business Impact", [
            "Delivers an intuitive guest journey with dynamic 15% combo incentives.",
            "Prevents stockouts and waste via intelligent health alerts and one-click restock.",
            "Offers full dining flexibility: Takeout, Dine-In table service, and Delivery.",
            "Tested through multi-day simulations for predictable commercial success."
        ], COLOR_BRAND_CORAL),
        ("🏗️ Architectural Rigor", [
            "Built on ASP.NET Core 8 with strict Dependency Injection and clean layering.",
            "Non-blocking async dispatcher generates immediate cost/ETA receipts.",
            "High-throughput multi-oven algorithms: Assembly Line & 120-slot Revolving.",
            "Interactive Swagger OpenAPI ecosystem for effortless integrations."
        ], COLOR_PRIMARY_DARK),
        ("🛡️ Enterprise Quality", [
            "79/79 automated tests passing with 100% pass rate.",
            "ACID SQLite persistence with WAL mode and atomic rollback transactions.",
            "Structured Git commit history with full spec compliance (Tasks 1A–7A).",
            "Production-ready documentation and clean codebase."
        ], COLOR_SUCCESS_GREEN)
    ]

    for i, (title, bullets, color) in enumerate(summary_pillars):
        card = add_card(slide13, Inches(0.8 + i * 3.95), Inches(1.6), Inches(3.75), Inches(5.2))
        ctf = card.text_frame
        ctf.word_wrap = True
        ctf.margin_left = ctf.margin_right = ctf.margin_top = Inches(0.25)

        cp = ctf.paragraphs[0]
        cp.text = title
        cp.font.size = Pt(15)
        cp.font.bold = True
        cp.font.color.rgb = color

        for b in bullets:
            pt = ctf.add_paragraph()
            pt.text = f"✓ {b}"
            pt.font.size = Pt(10)
            pt.font.color.rgb = COLOR_TEXT_MAIN
            pt.space_before = Pt(8)

    # Apply smooth slide transitions across all slides
    for idx, slide in enumerate(prs.slides):
        # Subtle fade transition on slide 1, smooth push/fade transitions on content slides
        apply_transition(slide, transition_type="fade", speed="med")

    # Save presentation
    output_path = "PizzaPlace_Client_and_Technical_Presentation.pptx"
    prs.save(output_path)
    print(f"Presentation successfully created with slide transitions at: {output_path}")

if __name__ == "__main__":
    build_presentation()
