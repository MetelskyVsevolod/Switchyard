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
        button = page.locator("button[aria-pressed]")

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
        button.click()
        go = page.locator("#go")
        engine = page.locator("#engine")
        go.press("Enter")
        assert button.is_disabled() and go.is_disabled() and page.locator("select").is_disabled()
        page.wait_for_function("document.querySelector('#engine').transform.baseVal[0].matrix.e > 150")
        fork.tap()
        assert button.get_attribute("aria-pressed") == "false"
        page.get_by_text("Wrong stop", exact=False).wait_for(timeout=7000)
        assert "translate(760 96)" in engine.get_attribute("transform")
        go.tap()
        check(False)
        assert "translate(120 160)" in engine.get_attribute("transform")
        button.click()
        check(True)
        if width == 360:
            page.emulate_media(reduced_motion="reduce")
        go.click()
        page.get_by_text("配達完了", exact=False).wait_for(timeout=1000 if width == 360 else 7000)
        assert "translate(760 224)" in engine.get_attribute("transform")
        assert 0 <= engine.bounding_box()["x"] < width - 32
        go.click()
        check(True)
        assert button.is_enabled()
        page.emulate_media(reduced_motion="reduce")
        for index, count, win, goal in [(0, 1, 1, "Pier"), (1, 2, 3, "Ferry"), (2, 3, 5, "Beacon")]:
            page.select_option("select", index=index)
            switches = page.locator("#controls button")
            assert switches.count() == count
            for mask in range(1 << count):
                for i in range(count):
                    control = switches.nth(i)
                    if (control.get_attribute("aria-pressed") == "true") != bool(mask & (1 << i)):
                        control.press("Space")
                expected = "Delivered" if mask == win else "Loop" if index == 2 and mask == 1 else "Wrong stop"
                go.click()
                page.wait_for_function("!document.querySelector('#go').disabled", timeout=2000)
                result = page.locator("output").inner_text()
                assert result.startswith(expected), (index, mask, result)
                if mask == win:
                    assert goal in result
                assert switches.first.is_disabled()
                go.tap()
                assert switches.first.is_enabled()
            assert page.evaluate("document.documentElement.scrollWidth <= innerWidth")
        page.close()
    browser.close()
print("All 14 routes passed at 360 and 1100 pixels")
