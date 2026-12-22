"""Exercise the generated offline page in Chromium with Python Playwright."""
from shutil import which
from pathlib import Path
from playwright.sync_api import sync_playwright

html = (Path(__file__).resolve().parents[1] / "Docs/index.html").read_text(encoding="utf-8")
with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=which("chromium"))
    for width in (360, 1100):
        page = browser.new_page(viewport={"width": width, "height": 760}, has_touch=True)
        page.set_content(html)
        fork = page.locator("#stop-fork circle")
        assert 0 <= fork.bounding_box()["x"] < width - 32
        button = page.get_by_role("button")

        def check(diverted):
            assert button.get_attribute("aria-pressed") == str(diverted).lower()
            assert ("Pier / 埠頭" if diverted else "Shed / 車庫") in page.locator("output").inner_text()
            for stop in ("shed", "pier"):
                rail = page.locator("#rail-fork-" + stop)
                assert (rail.get_attribute("color") == "#ffc345") == (diverted == (stop == "pier"))

        check(False)
        fork.tap()
        check(True)
        button.press("Space")
        check(False)
        button.click()
        check(True)
        page.close()
    browser.close()
print("Harbor preview passed at 360 and 1100 pixels")
