import UIKit
import WebKit

// EDX Terminal Arcade for iPhone and iPad: the website's own files, carried inside the app and shown in the system's web
// view, so it opens with no connection. Links to other sites open in Safari, never inside the app.

@main
final class AppDelegate: UIResponder, UIApplicationDelegate {
    var window: UIWindow?

    func application(_ app: UIApplication, didFinishLaunchingWithOptions options: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        let w = UIWindow(frame: UIScreen.main.bounds)
        w.rootViewController = Page()
        w.makeKeyAndVisible()
        window = w
        return true
    }
}

final class Page: UIViewController, WKNavigationDelegate, WKUIDelegate, WKScriptMessageHandler, WKURLSchemeHandler {
    private var web: WKWebView!
    private let home = "app://local/"
    private let trying = CommandLine.arguments.contains("--try")

    override func viewDidLoad() {
        super.viewDidLoad()
        let c = WKWebViewConfiguration()
        c.setURLSchemeHandler(self, forURLScheme: "app")
        c.userContentController.add(self, name: "app")
        // tells the page it is inside the app, so it leaves out "Get the app"
        // and gives it a way to copy text, which web views only allow on https pages
        let start = """
        window.__EDX_APP__ = 'ios';
        if (!navigator.clipboard) { try { Object.defineProperty(navigator, 'clipboard', { value: { writeText: function (t) {
          window.webkit.messageHandlers.app.postMessage({ copy: String(t) }); return Promise.resolve(); } } }); } catch (e) {} }
        """
        c.userContentController.addUserScript(WKUserScript(source: start, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        if trying, let u = Bundle.main.url(forResource: "try", withExtension: "js"), let s = try? String(contentsOf: u, encoding: .utf8) {
            c.userContentController.addUserScript(WKUserScript(source: s, injectionTime: .atDocumentEnd, forMainFrameOnly: true))
        }
        web = WKWebView(frame: .zero, configuration: c)
        web.translatesAutoresizingMaskIntoConstraints = false
        web.navigationDelegate = self
        web.uiDelegate = self
        web.isOpaque = false
        web.allowsLinkPreview = false
        view.addSubview(web)
        // below the clock and the notch, and down to the very bottom
        NSLayoutConstraint.activate([
            web.topAnchor.constraint(equalTo: view.safeAreaLayoutGuide.topAnchor),
            web.bottomAnchor.constraint(equalTo: view.bottomAnchor),
            web.leadingAnchor.constraint(equalTo: view.safeAreaLayoutGuide.leadingAnchor),
            web.trailingAnchor.constraint(equalTo: view.safeAreaLayoutGuide.trailingAnchor),
        ])
        look()
        load()
    }

    private func load() { web.load(URLRequest(url: URL(string: home + "index.html")!)) }

    func webViewWebContentProcessDidTerminate(_ v: WKWebView) { load() }

    // The page's own colours behind it, so the edges of the screen match in light and dark.
    private func look() {
        let dark = traitCollection.userInterfaceStyle != .light
        view.backgroundColor = dark ? UIColor(red: 0x0f / 255, green: 0x08 / 255, blue: 0x0c / 255, alpha: 1)
                                    : UIColor(red: 0xef / 255, green: 0xe2 / 255, blue: 0xe5 / 255, alpha: 1)
        web?.backgroundColor = view.backgroundColor
        web?.scrollView.backgroundColor = view.backgroundColor
    }

    override func traitCollectionDidChange(_ previous: UITraitCollection?) {
        super.traitCollectionDidChange(previous)
        look()
    }

    // ---- the site's files, from inside the app
    func webView(_ v: WKWebView, start task: WKURLSchemeTask) {
        guard let url = task.request.url else { task.didFailWithError(URLError(.badURL)); return }
        var path = url.path
        if path.isEmpty || path == "/" { path = "/index.html" }
        let file = Bundle.main.bundleURL.appendingPathComponent("web" + path)
        guard !path.contains(".."), let data = try? Data(contentsOf: file) else {
            task.didFailWithError(URLError(.fileDoesNotExist)); return
        }
        let types = ["html": "text/html; charset=utf-8", "js": "text/javascript; charset=utf-8", "css": "text/css; charset=utf-8",
                     "json": "application/json", "webmanifest": "application/manifest+json", "svg": "image/svg+xml", "png": "image/png",
                     "jpg": "image/jpeg", "woff": "font/woff", "woff2": "font/woff2", "txt": "text/plain; charset=utf-8", "tsv": "text/plain; charset=utf-8"]
        let type = types[file.pathExtension.lowercased()] ?? "application/octet-stream"
        let r = HTTPURLResponse(url: url, statusCode: 200, httpVersion: "HTTP/1.1",
                                headerFields: ["Content-Type": type, "Content-Length": String(data.count), "Cache-Control": "no-cache"])!
        task.didReceive(r)
        task.didReceive(data)
        task.didFinish()
    }

    func webView(_ v: WKWebView, stop task: WKURLSchemeTask) {}

    // ---- links: the app's own pages stay, everything else goes to Safari (or whichever app takes it)
    func webView(_ v: WKWebView, decidePolicyFor a: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        guard let url = a.request.url else { decisionHandler(.cancel); return }
        if url.scheme == "app" || url.scheme == "about" { decisionHandler(.allow); return }
        if a.navigationType == .linkActivated || a.targetFrame == nil { UIApplication.shared.open(url) }
        decisionHandler(.cancel)
    }

    func webView(_ v: WKWebView, createWebViewWith c: WKWebViewConfiguration, for a: WKNavigationAction, windowFeatures: WKWindowFeatures) -> WKWebView? {
        if let url = a.request.url, url.scheme != "app" { UIApplication.shared.open(url) }
        return nil
    }

    // ---- the page's own message boxes
    func webView(_ v: WKWebView, runJavaScriptAlertPanelWithMessage message: String, initiatedByFrame f: WKFrameInfo, completionHandler: @escaping () -> Void) {
        let box = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        box.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler() })
        present(box, animated: true)
    }

    func webView(_ v: WKWebView, runJavaScriptConfirmPanelWithMessage message: String, initiatedByFrame f: WKFrameInfo, completionHandler: @escaping (Bool) -> Void) {
        let box = UIAlertController(title: nil, message: message, preferredStyle: .alert)
        box.addAction(UIAlertAction(title: "Cancel", style: .cancel) { _ in completionHandler(false) })
        box.addAction(UIAlertAction(title: "OK", style: .default) { _ in completionHandler(true) })
        present(box, animated: true)
    }

    // ---- messages from the page: copying text, and the test's result
    func userContentController(_ u: WKUserContentController, didReceive m: WKScriptMessage) {
        guard let said = m.body as? [String: Any] else { return }
        if let text = said["copy"] as? String { UIPasteboard.general.string = text }
        if trying, let result = said["result"] as? String {
            let docs = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0]
            try? result.write(to: docs.appendingPathComponent("result.txt"), atomically: true, encoding: .utf8)
        }
    }
}
