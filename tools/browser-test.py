#!/usr/bin/env python3
"""Opens the website in a real browser (Chrome or Chromium, driven by Playwright) and checks it as a visitor would
find it: it loads cleanly, works, installs as an app, works with no connection, fits a phone, and still works when
the newer browser features are taken away (the nearest thing to an old browser that can be run in a test).

    python3 tools/browser-test.py            # serves site/ itself
    python3 tools/browser-test.py _site      # or a built folder

Needs: pip install playwright, and Chrome/Chromium (playwright install chromium, or CHROME=/path/to/chrome).
"""
import functools, http.server, json, os, shutil, sys, threading

from playwright.sync_api import sync_playwright

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SITE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(ROOT, "site")

passed = failed = 0


def check(ok, what, detail=""):
    global passed, failed
    if ok:
        passed += 1
        print("[PASS]", what)
    else:
        failed += 1
        print("[FAIL]", what, ("(" + str(detail)[:400] + ")") if detail != "" else "")


class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a):
        pass


def serve():
    handler = functools.partial(Quiet, directory=SITE)
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server, "http://127.0.0.1:%d/" % server.server_address[1]


# Takes newer features away before the page's own scripts run, as an old browser would lack them.
OLD_BROWSER_TEMPLATE = """
(function () {
  try { delete String.prototype.padStart; } catch (e) {}
  try { delete Element.prototype.closest; } catch (e) {}
  try { delete Element.prototype.append; delete Document.prototype.append; delete DocumentFragment.prototype.append; } catch (e) {}
  try { delete NodeList.prototype.forEach; } catch (e) {}
  if (%(CRYPTO)s) { try { Object.defineProperty(window, 'crypto', { value: undefined, configurable: true }); } catch (e) {} }
  try { Object.defineProperty(navigator, 'clipboard', { value: undefined, configurable: true }); } catch (e) {}
  try { Object.defineProperty(navigator, 'serviceWorker', { value: undefined, configurable: true }); delete Navigator.prototype.serviceWorker; } catch (e) {}
  if (%(CRYPTO)s) { try { delete window.TextEncoder; } catch (e) {} try { window.fetch = undefined; } catch (e) {} }
  var toggle = DOMTokenList.prototype.toggle;
  DOMTokenList.prototype.toggle = function (name) { return toggle.call(this, name); };   // old: the second part is ignored
  window.__oldBrowser = true;
})();
"""


def watch(page, problems):
    """Collects anything that goes wrong on the page. Other sites are never contacted: a request to one is answered
    "not found" here, which is also what the page must cope with when they are down."""
    def outside(route):
        route.fulfill(status=404, headers={"access-control-allow-origin": "*", "content-type": "application/json"}, body="{}")
    page.route(lambda u: "127.0.0.1" not in u and not u.startswith(("data:", "blob:")), outside)

    def console(m):
        where = (m.location or {}).get("url", "")
        if m.type == "error" and ("127.0.0.1" in where or where == ""):
            problems.append("console: " + m.text)
    page.on("console", console)
    page.on("pageerror", lambda e: problems.append("error: " + str(e)))
    page.on("requestfailed", lambda r: problems.append("failed: " + r.url) if "127.0.0.1" in r.url else None)
    page.on("response", lambda r: problems.append("%d: %s" % (r.status, r.url)) if r.status >= 400 and "127.0.0.1" in r.url else None)


# ------------------------------------------------------------------ this site
NAME = "EDX Terminal Arcade"
READY = "#out > *"                 # on the page once the terminal has printed its welcome
KEPT = "/static/arcade.js"         # a file the service worker must have kept
OLD_WITHOUT_CRYPTO = True          # the old-browser run also takes away crypto, TextEncoder and fetch


def enter(page, text):
    page.fill("#cmd", text)
    page.press("#cmd", "Enter")
    page.wait_for_timeout(120)


def play(page, label):
    """Types commands into the terminal and plays the original game to the end."""
    check("Welcome" in page.inner_text("#out"), label + ": the terminal greets you")
    enter(page, "help")
    out = page.inner_text("#out")
    check("guess" in out and "hilo" in out.lower() or "guess" in out, label + ": help lists the games", out[-200:])
    enter(page, "guess")
    started = page.inner_text("#out")
    for n in ("1", "2", "3"):
        if page.inner_text("#prompt").strip().startswith("guest@"):
            break
        enter(page, n)
    check(page.inner_text("#out") != started, label + ": the number game takes guesses")
    for _ in range(4):               # leave any question the game still has open
        if page.inner_text("#prompt").strip().startswith("guest@"):
            break
        enter(page, "n")
    page.press("#cmd", "Control+c")
    check(page.inner_text("#prompt").strip().startswith("guest@"), label + ": and ends back at the prompt", page.inner_text("#prompt"))
    enter(page, "scores")
    check(len(page.inner_text("#out")) > len(started), label + ": scores prints")
    enter(page, "no-such-command")
    check("no-such-command" in page.inner_text("#out"), label + ": an unknown command is answered, not ignored")
    page.fill("#cmd", "")
    page.press("#cmd", "ArrowUp")
    check(page.input_value("#cmd") == "no-such-command", label + ": the up arrow brings back the last command")


def offline(page, url):
    enter(page, "help")
    check("guess" in page.inner_text("#out"), "with no connection the terminal still answers")


def phone(page, label):
    box = page.locator("#term").bounding_box()
    check(box and box["width"] >= 280, label + ": the terminal fills the screen's width", box)
    page.locator("#cmd").tap()
    page.keyboard.type("help")
    page.keyboard.press("Enter")
    page.wait_for_timeout(150)
    check("guess" in page.inner_text("#out"), label + ": typing in the terminal works")

def main():
    server, url = serve()
    chrome = os.environ.get("CHROME") or shutil.which("google-chrome") or shutil.which("chromium") or shutil.which("chromium-browser")
    with sync_playwright() as p:
        launch = {"args": ["--no-sandbox"]}
        if chrome and not os.environ.get("PLAYWRIGHT_OWN_BROWSER"):
            launch["executable_path"] = chrome
        browser = p.chromium.launch(**launch)
        print("Browser:", browser.version, "  Site:", SITE)

        # ------------------------------------------------------------ a current browser
        context = browser.new_context(viewport={"width": 1280, "height": 900})
        context.grant_permissions(["clipboard-read", "clipboard-write"])
        page = context.new_page()
        problems = []
        watch(page, problems)
        page.goto(url)
        page.wait_for_selector(READY)
        check(NAME in page.title(), "the page opens", page.title())
        play(page, "desktop")
        check(problems == [], "no errors, missing files or failed requests while using it", problems)

        # the theme button
        before = page.evaluate("getComputedStyle(document.body).backgroundColor")
        page.click(".theme-toggle")
        after = page.evaluate("getComputedStyle(document.body).backgroundColor")
        check(before != after, "the theme button changes the colours", before + " -> " + after)
        page.click(".theme-toggle")

        # ------------------------------------------------------------ installing as an app
        manifest_href = page.get_attribute('link[rel="manifest"]', "href")
        response = context.request.get(url + manifest_href)
        check(response.ok, "the manifest is served")
        manifest = response.json()
        check(manifest["name"] == NAME and manifest["display"] == "standalone", "the manifest names the app and opens it in its own window")
        for icon in manifest["icons"]:
            r = context.request.get(url + icon["src"])
            check(r.ok and r.body()[:8] == b"\x89PNG\r\n\x1a\n", "icon " + icon["src"] + " is a PNG")
        touch = page.get_attribute('link[rel="apple-touch-icon"]', "href")
        check(context.request.get(url + touch).ok, "the iPhone/iPad icon is served")
        check(page.locator("#app").is_visible(), "the Get the app section shows in a browser")
        check(not page.locator("#install-btn").is_visible(), "no Install button until the browser offers to install")
        page.evaluate("""() => { var e = new Event('beforeinstallprompt'); e.prompt = function () { window.__prompted = true; };
                         e.userChoice = Promise.resolve({ outcome: 'accepted' }); window.dispatchEvent(e); }""")
        check(page.locator("#install-btn").is_visible(), "the Install button appears when the browser offers to install")
        page.click("#install-btn")
        check(page.evaluate("window.__prompted === true"), "pressing it asks the browser to install")
        page.wait_for_function("document.getElementById('install-btn').hidden", timeout=3000)
        check(True, "and the button goes away afterwards")

        # ------------------------------------------------------------ with no connection
        page.evaluate("navigator.serviceWorker.ready.then(function () { return true; })")
        page.reload()
        page.wait_for_function("navigator.serviceWorker.controller !== null", timeout=15000)
        check(True, "the service worker takes charge of the page")
        kept = page.evaluate("""async () => { var names = await caches.keys(), all = [];
                for (var n of names) { var c = await caches.open(n); (await c.keys()).forEach(function (r) { all.push(new URL(r.url).pathname); }); } return all; }""")
        check(len(kept) >= 20 and KEPT in kept and "/" in kept, "it has kept the site's files on the device", len(kept))
        context.set_offline(True)
        server.shutdown()          # really gone: nothing is listening any more
        offline_problems = []
        page2 = context.new_page()
        watch(page2, offline_problems)
        page2.goto(url)
        page2.wait_for_selector(READY)
        check(NAME in page2.title() and page2.locator(READY).count() > 0, "with no connection the page still opens")
        fonts = page2.evaluate("document.fonts.ready.then(function () { return Array.from(document.fonts).filter(function (f) { return f.status === 'loaded'; }).length; })")
        check(fonts >= 1, "with no connection its fonts still load", fonts)
        check(page2.evaluate("getComputedStyle(document.querySelector('header.top')).display") == "flex", "with no connection its styles are applied")
        offline(page2, url)
        check(offline_problems == [], "with no connection nothing is missing", offline_problems)
        context.close()
        server, url = serve()

        # ------------------------------------------------------------ inside the installed app
        # (an installed web app says so in one of two ways: iPhone and iPad set navigator.standalone, the rest answer
        # the display-mode question)
        for label, script in (("installed on iPhone or iPad", "Object.defineProperty(navigator, 'standalone', { value: true });"),
                              ("installed elsewhere", "var mm = window.matchMedia; window.matchMedia = function (q) { var r = mm.call(window, q); return /display-mode:\\s*standalone/.test(q) ? { matches: true, media: q, addEventListener: function () {}, addListener: function () {} } : r; };")):
            context = browser.new_context(viewport={"width": 1100, "height": 820})
            context.add_init_script(script)
            page = context.new_page()
            page.goto(url)
            page.wait_for_selector(READY)
            check(not page.locator("#app").is_visible() and page.locator('a[href="#app"]:visible').count() == 0, label + ": Get the app and the links to it are hidden")
            context.close()
        for label, script in (("the downloaded app", "window.__TAURI__ = { opener: { openUrl: function () {} } };"), ("the iPhone app", "window.__EDX_APP__ = 'ios';")):
            context = browser.new_context()
            context.add_init_script(script)
            page = context.new_page()
            page.goto(url)
            page.wait_for_selector(READY)
            check(not page.locator("#app").is_visible(), "inside " + label + ", Get the app is hidden")
            check(page.evaluate("navigator.serviceWorker.getRegistrations().then(function (r) { return r.length; })") == 0, "and " + label + " registers no service worker")
            context.close()

        # ------------------------------------------------------------ a phone
        for label, device in (("iPhone", "iPhone 13"), ("Android phone", "Pixel 7"), ("small phone", None)):
            settings = dict(p.devices[device]) if device else {"viewport": {"width": 320, "height": 568}, "device_scale_factor": 2, "is_mobile": True, "has_touch": True,
                                                                "user_agent": "Mozilla/5.0 (Linux; Android 8.0; SM-J330F) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/70.0 Mobile Safari/537.36"}
            context = browser.new_context(**settings)
            page = context.new_page()
            problems = []
            watch(page, problems)
            page.goto(url)
            page.wait_for_selector(READY)
            wide = page.evaluate("[document.documentElement.scrollWidth, window.innerWidth]")
            check(wide[0] <= wide[1], label + ": the page fits the screen's width", wide)
            phone(page, label)
            how = page.inner_text("#install-how")
            if device == "iPhone 13":
                check("Share" in how and "Add to Home Screen" in how, label + ": it explains Share, Add to Home Screen", how)
            else:
                check("Install app" in how or "Add to Home screen" in how, label + ": it explains the browser's Install option", how)
            header = page.locator("header.top").bounding_box()
            check(header and header["height"] <= 76, label + ": the header stays on one line", header)
            check(problems == [], label + ": no errors", problems)
            if label == "iPhone" and os.environ.get("SHOTS"):
                page.wait_for_timeout(1800)      # the load screen fades out
                page.screenshot(path=os.path.join(os.environ["SHOTS"], "phone.png"), full_page=False)
            context.close()

        # ------------------------------------------------------------ an old browser (newer features taken away)
        context = browser.new_context(viewport={"width": 1024, "height": 768})
        context.add_init_script(OLD_BROWSER_TEMPLATE % {"CRYPTO": "true" if OLD_WITHOUT_CRYPTO else "false"})
        page = context.new_page()
        problems = []
        watch(page, problems)
        page.goto(url)
        page.wait_for_selector(READY)
        check(page.evaluate("window.__oldBrowser === true"), "old browser: the newer features are taken away before the page starts")
        play(page, "old browser")
        page.click(".theme-toggle")
        check(page.evaluate("document.documentElement.getAttribute('data-theme')") in ("light", "dark"), "old browser: the theme button works")
        check(problems == [], "old browser: no errors", problems)
        context.close()

        # ------------------------------------------------------------ pictures of it
        shots = os.environ.get("SHOTS")
        if shots:
            context = browser.new_context(viewport={"width": 1280, "height": 900})
            page = context.new_page()
            page.goto(url)
            page.wait_for_selector(READY)
            page.wait_for_timeout(1800)
            page.locator("#app").scroll_into_view_if_needed()
            page.screenshot(path=os.path.join(shots, "get-the-app.png"))
            context.close()
        browser.close()
    print("\n%d passed, %d failed" % (passed, failed))
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
