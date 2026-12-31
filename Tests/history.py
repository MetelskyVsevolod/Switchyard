"""Compare real browser trip records with direct C# dispatches on the bundled boards."""
from pathlib import Path
from shutil import which
import subprocess

from playwright.sync_api import sync_playwright

root = Path(__file__).resolve().parents[1]
reference = subprocess.check_output(["bash", "Tests/preview.sh", "--dispatch"], cwd=root, text=True)
boards = {}
for line in reference.splitlines():
    key, mask, switches, stops, result = line.split("\t")
    boards.setdefault(key, []).append((int(mask), switches.split(), stops, result))

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=which("chromium"))
    page = browser.new_page(reduced_motion="reduce")
    url = "https://switchyard.test/"
    page.route(url, lambda route: route.fulfill(path=root / "Docs/index.html"))
    controls = page.locator("#controls button")
    for index, (key, cases) in enumerate(boards.items()):
        storage = "switchyard.v1.trips." + key
        for mask, ids, stops, result in cases:
            page.goto(url)
            page.select_option("#level", index=index)
            positions = [bool(mask & (1 << i)) for i in range(len(ids))]
            for i, diverted in enumerate(positions):
                if diverted:
                    controls.nth(i).click()
            page.click("#go")
            page.wait_for_function("!document.querySelector('#go').disabled", timeout=2000)
            entries = page.evaluate("key => JSON.parse(localStorage.getItem(key))", storage)
            assert len(entries) == min(mask + 1, 5)
            assert entries[0][:3] == [mask, stops, result], (key, mask, entries[0])
            assert [switch["id"] for switch in entries[0][3]] == ids

            page.reload()
            page.select_option("#level", index=index)
            page.click("#history summary")
            # Change every bit before restoring, including switches outside the route.
            for i, diverted in enumerate(positions):
                if not diverted:
                    controls.nth(i).click()
            page.locator("#attempts button").first.click()
            actual = controls.evaluate_all("buttons => buttons.map(b => b.ariaPressed === 'true')")
            assert actual == positions, (key, mask, actual)
    browser.close()
assert len(boards) == 3 and sum(map(len, boards.values())) == 14
print("All 14 saved trips match C# Dispatch and restore every switch after reload.")
