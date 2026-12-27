"""Recreate the README images from the checked-in offline game."""
from pathlib import Path
from shutil import which

from playwright.sync_api import sync_playwright

docs = Path(__file__).resolve().parents[1] / "Docs"
with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=which("chromium"))
    page = browser.new_page(viewport={"width": 1100, "height": 800}, reduced_motion="reduce")
    page.context.set_offline(True)
    page.set_content((docs / "index.html").read_text(encoding="utf-8"))
    page.select_option("#language", "en")
    page.select_option("#level", index=1)
    for switch in page.locator("#controls button").all():
        switch.click()
    page.click("#go")
    page.locator("output").filter(has_text="Delivered").wait_for()
    page.mouse.move(0, 0)
    page.locator("main").screenshot(path=docs / "freight-en.png")

    page.select_option("#language", "ja")
    page.select_option("#level", index=2)
    page.locator("#controls button").first.click()
    page.locator("#detour").filter(has_text="入江").wait_for()
    page.mouse.move(0, 0)
    page.locator("main").screenshot(path=docs / "breakwater-ja.png")
    browser.close()
