import asyncio
import os
from playwright.async_api import async_playwright

async def capture_all():
    os.makedirs("screenshots", exist_ok=True)
    async with async_playwright() as p:
        browser = await p.chromium.launch(headless=True)
        context = await browser.new_context(viewport={"width": 1440, "height": 900}, device_scale_factor=2)
        page = await context.new_page()

        print("Navigating to http://localhost:9009/...")
        await page.goto("http://localhost:9009/")
        await page.wait_for_timeout(1500)

        # 1. Guest Home View / Hero & Combos
        print("Capturing 01_guest_menu.png...")
        await page.screenshot(path="screenshots/01_guest_menu.png", full_page=False)

        # 2. Open Customizer Modal on the first pizza
        print("Opening customizer modal...")
        customize_btns = page.locator("button.btn-customize")
        if await customize_btns.count() > 0:
            await customize_btns.first.click()
            await page.wait_for_timeout(800)
            print("Capturing 02_pizza_customizer.png...")
            await page.screenshot(path="screenshots/02_pizza_customizer.png")
            # Close modal
            await page.locator("#btn-close-customizer").click()
            await page.wait_for_timeout(500)

        # 3. Add an item to cart and open cart drawer / checkout
        print("Adding item to cart...")
        order_btns = page.locator(".card button.btn-primary")
        if await order_btns.count() > 0:
            await order_btns.first.click()
            await page.wait_for_timeout(500)

        # Click view cart
        print("Opening cart drawer...")
        await page.locator("#btn-open-cart").click()
        await page.wait_for_timeout(800)
        print("Capturing 03_cart_checkout.png...")
        await page.screenshot(path="screenshots/03_cart_checkout.png")
        # close cart
        await page.locator("#btn-close-cart").click()
        await page.wait_for_timeout(500)

        # 4. Switch to Management View
        print("Switching to Management View...")
        await page.locator("#btn-toggle-view-mode").click()
        await page.wait_for_timeout(1200)
        print("Capturing 04_management_dashboard.png...")
        await page.screenshot(path="screenshots/04_management_dashboard.png")

        # 5. Open Warehouse Health Modal
        print("Opening Warehouse Health Modal...")
        await page.locator(".kpi-clickable").click()
        await page.wait_for_timeout(800)
        print("Capturing 05_warehouse_health_modal.png...")
        await page.screenshot(path="screenshots/05_warehouse_health_modal.png")
        # close health modal via JS
        await page.evaluate("closeHealthAlertsModal()")
        await page.wait_for_timeout(500)

        # 6. Run 1-day Simulation to show live analytics
        print("Running 1-day simulation...")
        await page.evaluate("runSimulation(1)")
        await page.wait_for_timeout(3500)
        print("Capturing 06_simulation_analytics.png...")
        await page.screenshot(path="screenshots/06_simulation_analytics.png")

        # 7. Swagger Documentation Page
        print("Navigating to Swagger UI...")
        await page.goto("http://localhost:9009/swagger/index.html")
        await page.wait_for_timeout(2500)
        print("Capturing 07_swagger_api.png...")
        await page.screenshot(path="screenshots/07_swagger_api.png")

        await browser.close()
        print("All screenshots successfully captured!")

if __name__ == "__main__":
    asyncio.run(capture_all())
