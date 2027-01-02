"""Exercise the generated offline page in Chromium with Python Playwright."""
import argparse
import subprocess
from tempfile import NamedTemporaryFile
from shutil import which
from pathlib import Path
from playwright.sync_api import sync_playwright

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--build", action="store_true",
                    help="Generate a candidate and replace Docs/index.html only after all checks pass")
args = parser.parse_args()
target = Path(__file__).resolve().parents[1] / "Docs/index.html"
if args.build:
    if not __debug__:
        parser.error("Build requires Python assertions")
    data = subprocess.check_output(["bash", "Tests/preview.sh", "--interactive"], cwd=target.parents[1])
else:
    data = target.read_bytes()
html = data.decode("utf-8")
with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=which("chromium"))
    for width in (360, 1100):
        page = browser.new_page(viewport={"width": width, "height": 760}, has_touch=True)
        errors = []
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.on("request", lambda request: errors.append(request.url))
        page.context.set_offline(True)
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

        progress = page.locator("#progress")
        advance = page.locator("#next")
        assert "0/3" in progress.inner_text() and advance.is_hidden()
        page.locator("#route-title").press("Enter")
        stops = page.locator("#itinerary li")
        assert stops.all_inner_texts() == ["Crane / クレーン", "Switch / 分岐器", "Shed / 車庫"]
        check(False)
        fork.tap()
        assert stops.last.inner_text() == "Pier / 埠頭"
        check(True)
        button.press("Space")
        check(False)
        button.click()
        check(True)
        button.click()
        go = page.locator("#go")
        reset = page.locator("#reset")
        assert reset.is_disabled()
        engine = page.locator("#engine")
        go.press("Enter")
        assert reset.is_disabled() and button.is_disabled() and go.is_disabled() and page.locator("#level").is_disabled()
        history = page.locator("#history")
        attempts = page.locator("#attempts li")
        assert history.is_hidden()
        page.wait_for_function("document.querySelector('#engine').transform.baseVal[0].matrix.e > 150")
        page.select_option("#language", "ja")
        assert page.locator("output").inner_text() == "輸送中"
        assert page.locator("html").get_attribute("lang") == "ja"
        assert page.locator("#stop-shed text").text_content() == "車庫"
        page.select_option("#language", "both")
        fork.tap()
        # Arrival should not interrupt keyboard navigation during a trip.
        page.focus("#route-title")
        assert button.get_attribute("aria-pressed") == "false"
        assert go.is_disabled()
        page.emulate_media(reduced_motion="reduce")
        page.locator("output").filter(has_text="Wrong stop").wait_for(timeout=1000)
        page.emulate_media(reduced_motion="no-preference")
        assert page.locator("#route-title:focus").count() == 1
        history.locator("summary").press("Enter")
        assert attempts.count() == 1 and attempts.first.inner_text().startswith("Wrong stop")
        assert "translate(760 96)" in engine.get_attribute("transform")
        assert "0/3" in progress.inner_text() and advance.is_hidden()
        go.tap()
        check(False)
        assert "translate(120 160)" in engine.get_attribute("transform")
        button.click()
        check(True)
        if width == 360:
            page.emulate_media(reduced_motion="reduce")
        go.click()
        if width == 1100:
            assert attempts.first.locator("button").is_disabled()
        page.locator("output").filter(has_text="配達完了").wait_for(timeout=1000 if width == 360 else 7000)
        assert page.locator("#go:focus").count() == 1
        assert "translate(760 224)" in engine.get_attribute("transform")
        # Recall a failed trip after arrival, then restore the winning plan by keyboard.
        attempts.nth(1).locator("button").tap()
        check(False)
        assert button.is_enabled() and button.evaluate("b => b === document.activeElement")
        assert "translate(120 160)" in engine.get_attribute("transform")
        assert attempts.count() == 2 and advance.is_hidden() and "1/3" in progress.inner_text()
        attempts.first.locator("button").press("Enter")
        check(True)
        assert attempts.count() == 2 and go.inner_text().startswith("Dispatch")
        go.click()
        page.locator("output").filter(has_text="配達完了").wait_for(timeout=7000)
        assert 0 <= engine.bounding_box()["x"] < width - 32
        assert "1/3" in progress.inner_text() and "Freight" in advance.inner_text()
        go.click()
        assert advance.is_hidden()
        check(True)
        assert button.is_enabled()
        reset.press("Enter")
        check(False)
        assert reset.is_disabled() and "1/3" in progress.inner_text()
        assert button.evaluate("b => b === document.activeElement")
        page.emulate_media(reduced_motion="reduce")
        for index, count, win, goal in [(0, 1, 1, "Pier"), (1, 2, 3, "Ferry"), (2, 3, 5, "Beacon")]:
            page.select_option("#level", index=index)
            switches = page.locator("#controls button")
            assert switches.count() == count
            if index:
                assert history.is_hidden() and attempts.count() == 0
            previous = attempts.all_inner_texts()
            for mask in range(1 << count):
                for i in range(count):
                    control = switches.nth(i)
                    if (control.get_attribute("aria-pressed") == "true") != bool(mask & (1 << i)):
                        control.press("Space")
                expected = "Delivered" if mask == win else "Loop" if index == 2 and mask == 1 else "Wrong stop"
                assert stops.count() == page.locator('g[id^="rail-"][color="#ffc345"]').count() + 1
                assert stops.last.inner_text() in page.locator("output").inner_text()
                warning = page.locator("#detour")
                assert warning.is_visible() == (expected == "Loop")
                if expected == "Loop":
                    assert page.locator(".cycle").count() == 4
                    assert page.locator("#rail-dock-inlet.cycle").count() == 0
                    assert page.locator("#stop-inlet.repeat").count() == 1
                    page.select_option("#language", "ja")
                    assert page.locator("#route-title").inner_text() == "通過順"
                    assert stops.all_inner_texts() == ["ドック", "入江", "水門", "砂州", "戻り線", "入江"]
                    assert warning.locator("span").inner_text() == "入江 → 水門 → 砂州 → 戻り線 → 入江"
                    page.select_option("#language", "both")
                else:
                    assert page.locator(".cycle,.repeat").count() == 0
                go.click()
                page.wait_for_function("!document.querySelector('#go').disabled", timeout=2000)
                result = page.locator("output").inner_text()
                assert result.startswith(expected), (index, mask, result)
                previous.insert(0, result.split(" · ")[0] + " · " + " → ".join(stops.all_inner_texts()))
                assert attempts.all_inner_texts() == previous[:5]
                if mask == win:
                    assert goal in result
                assert switches.first.is_disabled()
                go.tap()
                assert switches.first.is_enabled()
            assert page.evaluate("document.documentElement.scrollWidth <= innerWidth")
        assert "3/3" in progress.inner_text() and advance.is_hidden()
        assert page.locator("#level option").evaluate_all("opts => opts.every(o => o.text.startsWith('✓'))")
        page.select_option("#language", "ja")
        assert page.locator("#go").inner_text() == "発車"
        page.select_option("#level", index=0)
        button.click()
        go.click()
        page.wait_for_function("!document.querySelector('#go').disabled")
        assert page.locator("output").inner_text() == "配達完了 · 埠頭"
        assert attempts.count() == 5
        assert attempts.first.inner_text() == "配達完了 · クレーン → 分岐器 → 埠頭"
        page.select_option("#language", "en")
        assert page.locator("output").inner_text() == "Delivered · Pier"
        assert attempts.first.inner_text() == "Delivered · Crane → Switch → Pier"
        assert go.inner_text() == "Play again" and button.is_disabled()
        go.click()
        assert button.inner_text() == "Switch → Pier"
        page.select_option("#language", "both")
        page.select_option("#level", index=2)
        controls = page.locator("#controls button")
        controls.first.focus()
        for key, index in [("ArrowLeft", 2), ("ArrowRight", 0), ("End", 2), ("Home", 0), ("ArrowRight", 1)]:
            page.keyboard.press(key)
            assert controls.nth(index).evaluate("b => b === document.activeElement")
            active = page.locator(".switch.highlight circle").bounding_box()
            assert 0 <= active["x"] <= width - active["width"]
            assert page.locator('#controls [aria-pressed=true]').count() == 0
        page.keyboard.press("Space")
        assert controls.nth(1).get_attribute("aria-pressed") == "true"
        if width == 360:
            page.set_viewport_size({"width": 320, "height": 640})
            for element in page.locator("select,button:visible").all():
                box = element.bounding_box()
                assert box["height"] >= 44 and 0 <= box["x"] <= 320 - box["width"]
                assert element.evaluate("e => e.scrollWidth <= e.clientWidth")
            controls.last.tap()
            assert controls.last.get_attribute("aria-pressed") == "true"
        if width == 1100:
            # Rotate from a fully visible board to portrait while planning and after arrival.
            for level in (1, 2):
                page.select_option("#level", index=level)
                controls.last.focus()
                for subject in (".switch.highlight circle", "#engine"):
                    if subject == "#engine":
                        controls.first.click()
                        controls.last.click()
                        go.click()
                        page.locator("output").filter(has_text="Delivered").wait_for()
                    page.set_viewport_size({"width": 320, "height": 640})
                    page.wait_for_function("""selector => {
                        const box = document.querySelector(selector).getBoundingClientRect();
                        return box.left >= 0 && box.right <= innerWidth;
                    }""", arg=subject, timeout=2000)
                    page.set_viewport_size({"width": width, "height": 760})
        page.select_option("#language", "ja")
        assert reset.inner_text() == "分岐器を初期化"
        reset.tap()
        assert reset.is_disabled() and page.locator("#controls [aria-pressed=true]").count() == 0
        assert "3/3" in progress.inner_text() and go.inner_text() == "発車"
        assert page.locator("#detour").is_hidden()
        # Solve Freight first. The next action must skip it when Harbor is completed.
        page.goto("about:blank")
        page.set_content(html)
        page.select_option("#level", index=1)
        page.select_option("#language", "ja")
        for control in page.locator("#controls button").all():
            control.tap()
        go.tap()
        advance.wait_for(state="visible", timeout=2000)
        assert advance.inner_text() == "次へ · 防波堤"
        page.select_option("#level", index=0)
        button.tap()
        go.tap()
        advance.wait_for(state="visible", timeout=2000)
        assert "2/3" in progress.inner_text()
        advance.press("Enter")
        assert page.locator("#level").evaluate("el => el.selectedIndex") == 2
        assert page.locator("#controls button:focus").count() == 1 and advance.is_hidden()
        assert not errors, errors
        page.close()
    # The guide follows the real plan, even after a skip, wrong stop or language change.
    guide = browser.new_page(reduced_motion="reduce", viewport={"width": 360, "height": 740}, has_touch=True)
    guide.route("https://guide.test/", lambda route: route.fulfill(body=html, content_type="text/html"))
    guide.goto("https://guide.test/")
    tip = guide.locator("#instruction")
    assert "Tap the switch" in tip.inner_text()
    guide.tap("#motion")
    guide.tap("#guide-toggle")
    guide.reload()
    assert tip.is_hidden() and guide.is_checked("#instant")
    guide.emulate_media(reduced_motion="no-preference")
    guide.tap("#go")
    guide.locator("output").filter(has_text="Wrong stop").wait_for(timeout=1000)
    assert guide.locator("#attempts li").count() == 1
    guide.press("#guide-toggle", "Enter")
    assert "Retry" in tip.inner_text()
    guide.tap("#go")
    guide.tap("#controls button")
    assert "Dispatch" in tip.inner_text()
    guide.select_option("#language", "ja")
    assert "省略" in guide.inner_text("#motion")
    guide.press("#instant", "Space")
    assert not guide.is_checked("#instant")
    guide.emulate_media(reduced_motion="reduce")
    assert "発車" in tip.inner_text() and "Dispatch" not in tip.inner_text()
    guide.press("#go", "Enter")
    guide.locator("output").filter(has_text="配達完了").wait_for()
    assert "次のステージ" in tip.inner_text()
    guide.click("#next")
    assert guide.is_hidden("#guide")
    guide.reload()
    guide.select_option("#level", index=0)
    assert tip.is_visible() and "分岐器" in tip.inner_text()
    guide.close()
    # Finishing Freight in another tab must not reset the Harbor arrival screen.
    tabs = browser.new_context(reduced_motion="reduce")
    tabs.route("https://yard.test/", lambda route: route.fulfill(body=html, content_type="text/html"))
    harbor, freight = tabs.new_page(), tabs.new_page()
    for tab in (harbor, freight):
        tab.goto("https://yard.test/")
    freight.select_option("#level", index=1)
    for tab in (harbor, freight):
        for control in tab.locator("#controls button").all():
            control.click()
        tab.click("#go")
        tab.locator("output").filter(has_text="Delivered").wait_for()
    harbor.locator("#next").filter(has_text="Breakwater").wait_for(timeout=2000)
    for tab in (harbor, freight):
        assert "2/3" in tab.inner_text("#progress")
        assert "Delivered" in tab.inner_text("output")
    harbor.click("#next")
    assert harbor.locator("#level").evaluate("el => el.selectedIndex") == 2
    # A stale tab must merge another visit's completed trip with its own
    # unsaved attempt, even if its first write fails.
    freight.select_option("#level", index=0)
    freight.evaluate("""() => {
        const write = Storage.prototype.setItem;
        Storage.prototype.setItem = function(key, value) {
            if (key === 'switchyard.v1.trips.harbor') {
                Storage.prototype.setItem = write;
                throw new Error('quota');
            }
            return write.call(this, key, value);
        };
    }""")
    freight.click("#go")
    freight.locator("output").filter(has_text="Wrong stop").wait_for()
    assert freight.locator("#attempts li").count() == 2
    freight.click("#go")
    freight.click("#controls button")
    freight.click("#go")
    freight.locator("output").filter(has_text="Delivered").wait_for()
    harbor.reload()
    harbor.select_option("#level", index=0)
    assert harbor.locator("#attempts strong").all_text_contents() == [
        "Delivered / 配達完了", "Wrong stop / 行き先が違います", "Delivered / 配達完了"]
    tabs.close()
    # A routed origin supplies real persistent storage without an external server.
    saved = browser.new_page(reduced_motion="reduce")
    saved.route("https://switchyard.test/", lambda route: route.fulfill(body=html, content_type="text/html"))
    saved.goto("https://switchyard.test/")
    saved.evaluate("""() => {
        localStorage.setItem('switchyard.v1.solved.harbor', 'broken');
        localStorage.setItem('switchyard.v1.solved.breakwater', '1');
    }""")
    saved.reload()
    assert saved.locator("#progress").inner_text().endswith("1/3")
    saved.select_option("#level", index=1)
    for switch in saved.locator("#controls button").all():
        switch.click()
    saved.click("#go")
    saved.locator("output").filter(has_text="Delivered").wait_for()
    saved.reload()
    assert saved.locator("#progress").inner_text().endswith("2/3")
    assert saved.locator("#level option").evaluate_all("opts => opts.map(o => o.text.startsWith('✓'))") == [False, True, True]
    # History is independent of wins and validated against the active route table.
    saved.select_option("#level", index=1)
    saved.click("#history summary")
    saved.click("#attempts button")
    assert saved.locator("#controls [aria-pressed=true]").count() == 2
    saved.evaluate("""() => {
        const key = 'switchyard.v1.trips.freight';
        const [entry] = JSON.parse(localStorage.getItem(key));
        const stale = [...entry];
        stale[1] = 'unrelated stops';
        localStorage.setItem(key, JSON.stringify([null, [-1], stale, entry, [999]]));
        localStorage.setItem('switchyard.v1.trips.harbor', '{broken');
    }""")
    saved.reload()
    assert saved.is_hidden("#history")
    saved.select_option("#level", index=1)
    assert saved.locator("#attempts li").count() == 1
    assert saved.locator("#progress").inner_text().endswith("2/3")
    saved.select_option("#level", index=0)
    saved.select_option("#language", "ja")
    saved.evaluate("() => { Storage.prototype.setItem = () => { throw new Error('quota'); }; }")
    saved.click("#controls button")
    saved.click("#go")
    saved.locator("#progress").filter(has_text="今回のみ").wait_for()
    assert "3/3" in saved.locator("#progress").inner_text()
    assert saved.inner_text("#save-again") == "保存を再試行"
    saved.click("#save-again")
    assert saved.is_visible("#save-again")
    saved.reload()
    assert saved.locator("#progress").inner_text().endswith("2/3")
    assert saved.locator("#language").input_value() == "ja"
    assert saved.locator("#go").inner_text() == "発車"
    saved.select_option("#language", "en")
    # Recover from a temporary write failure without replaying Harbor.
    saved.evaluate("""() => {
        const write = Storage.prototype.setItem;
        Storage.prototype.setItem = function(...args) {
            Storage.prototype.setItem = write;
            throw new Error('temporary quota failure');
        };
    }""")
    assert saved.locator("#level").evaluate("el => el.selectedIndex") == 0
    saved.click("#controls button")
    saved.click("#go")
    saved.locator("output").filter(has_text="Delivered").wait_for()
    assert saved.inner_text("#save-again") == "Retry save"
    saved.click("#save-again")
    assert saved.is_hidden("#save-again")
    assert "Session only" not in saved.inner_text("#progress")
    saved.reload()
    assert saved.locator("#progress").inner_text().endswith("3/3")
    assert saved.locator("#level").evaluate("el => el.selectedIndex") == 0
    for key, expected in [("breakwater", 2), ("freight", 1)]:
        saved.evaluate("key => localStorage.removeItem('switchyard.v1.solved.' + key)", key)
        saved.reload()
        assert saved.locator("#level").evaluate("el => el.selectedIndex") == expected
        assert saved.locator("#controls button").count() == expected + 1
        assert saved.locator("#controls [aria-pressed=true]").count() == 0
    assert saved.locator("#language").input_value() == "en"
    saved.select_option("#language", "both")
    saved.reload()
    assert saved.evaluate("localStorage.getItem('switchyard.v1.language')") == "both"
    saved.evaluate("localStorage.setItem('switchyard.v1.language', 'unknown')")
    saved.reload()
    assert saved.locator("#go").inner_text() == "Dispatch / 発車"
    assert saved.locator("#progress").inner_text().endswith("1/3")
    browser.close()
print("All 14 routes passed at 360 and 1100 pixels")

if args.build:
    # Same directory keeps replacement atomic even when /tmp is a different volume.
    with NamedTemporaryFile(dir=target.parent, delete=False) as candidate:
        path = Path(candidate.name)
    try:
        path.write_bytes(data)
        path.chmod(0o644)
        path.replace(target)
    finally:
        path.unlink(missing_ok=True)
    print("Updated Docs/index.html")
