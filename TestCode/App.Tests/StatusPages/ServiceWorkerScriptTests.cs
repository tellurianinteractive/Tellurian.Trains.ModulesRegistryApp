using Jint;

namespace ModulesRegistry.AppTests.StatusPages;

/// <summary>
/// <c>wwwroot/service-worker.js</c>: a page load gets offline.html when the server doesn't answer as the app (no answer, 502–504,
/// or Azure's own page without the app's security headers), and the server's answer otherwise. The script runs in Jint against
/// minimal stand-ins for the service worker globals; <c>serverAnswer</c> is what the network gives.
/// </summary>
[TestClass]
public sealed class ServiceWorkerScriptTests
{
    private const string Globals = """
        class Headers {
            constructor(values) { this.values = {}; for (const name in (values || {})) this.values[name.toLowerCase()] = values[name]; }
            get(name) { const value = this.values[name.toLowerCase()]; return value === undefined ? null : value; }
            has(name) { return this.values[name.toLowerCase()] !== undefined; }
        }
        class Response {
            constructor(body, init) { this.body = body; this.status = init.status; this.headers = new Headers(init.headers); }
            text() { return Promise.resolve(this.body); }
        }
        class Request { constructor(url, init) { this.url = url; } }
        const listeners = {};
        const self = { addEventListener: (type, listener) => listeners[type] = listener, skipWaiting: () => Promise.resolve(), clients: { claim: () => Promise.resolve() } };
        const caches = { match: url => Promise.resolve(url === '/offline.html' ? new Response('OFFLINE PAGE', { status: 200, headers: {} }) : undefined) };
        let serverAnswer = null;
        function fetch(request) { return serverAnswer === 'down' ? Promise.reject(new TypeError('Failed to fetch')) : Promise.resolve(serverAnswer); }
        function answer(status, headers) { return new Response('SERVER PAGE', { status: status, headers: headers || {} }); }
        const appPage = { 'Content-Type': 'text/html; charset=utf-8', 'Cross-Origin-Embedder-Policy': 'require-corp' };
        let handled = false, result = null, body = null;
        function load(mode, method, accept) {
            handled = false; result = null; body = null;
            listeners.fetch({
                request: { mode: mode, method: method || 'GET', headers: new Headers({ accept: accept || 'text/html' }) },
                respondWith: promise => { handled = true; promise.then(r => { result = r; return r.text(); }).then(t => body = t); },
            });
        }
        const enhanced = 'text/html; blazor-enhanced-nav=on';
        """;

    private static Engine Load()
    {
        var engine = new Engine();
        engine.Execute(Globals);
        engine.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "StatusPages", "service-worker.js")));
        return engine;
    }

    private static (int Status, string Body) PageLoad(string serverAnswer, string mode = "navigate", string method = "GET", string accept = "text/html")
    {
        var engine = Load();
        engine.Execute($"serverAnswer = {serverAnswer}; load('{mode}', '{method}', '{accept}');");
        return ((int)engine.Evaluate("result.status").AsNumber(), engine.Evaluate("body").AsString());
    }

    [TestMethod]
    public void NoAnswerGivesTheOfflinePage()
    {
        var (status, body) = PageLoad("'down'");

        Assert.AreEqual(503, status);
        Assert.AreEqual("OFFLINE PAGE", body);
    }

    [TestMethod]
    [DataRow(502)]
    [DataRow(503)]
    [DataRow(504)]
    public void GatewayErrorsGiveTheOfflinePage(int serverStatus)
    {
        var (_, body) = PageLoad($"answer({serverStatus}, {{ 'Content-Type': 'text/html' }})");

        Assert.AreEqual("OFFLINE PAGE", body);
    }

    [TestMethod]
    public void AzuresWelcomePageGivesTheOfflinePage()
    {
        var (_, body) = PageLoad("answer(200, { 'Content-Type': 'text/html' })");

        Assert.AreEqual("OFFLINE PAGE", body, "Without the app's security headers.");
    }

    [TestMethod]
    public void TheAppsPagesArePassedOn()
    {
        var (status, body) = PageLoad("answer(200, appPage)");

        Assert.AreEqual(200, status);
        Assert.AreEqual("SERVER PAGE", body);
    }

    [TestMethod]
    [DataRow(0, DisplayName = "A redirect")]
    [DataRow(404)]
    [DataRow(500, DisplayName = "The app's error page")]
    public void OtherAnswersArePassedOn(int serverStatus)
    {
        var (status, body) = PageLoad($"answer({serverStatus}, {{ 'Content-Type': 'text/html' }})");

        Assert.AreEqual(serverStatus, status);
        Assert.AreEqual("SERVER PAGE", body);
    }

    [TestMethod]
    public void FailedEnhancedNavigationMakesBlazorLoadThePage()
    {
        var engine = Load();
        engine.Execute("serverAnswer = 'down'; load('cors', 'GET', enhanced);");

        Assert.AreEqual(200, engine.Evaluate("result.status").AsNumber(), "A 200 makes Blazor load the page in full.");
        Assert.IsFalse(engine.Evaluate("result.headers.has('blazor-enhanced-nav')").AsBoolean());
    }

    [TestMethod]
    public void FailedEnhancedFormPostGetsTheOfflinePageAsItIs()
    {
        var (status, body) = PageLoad("'down'", "cors", "POST", "text/html; blazor-enhanced-nav=on");

        Assert.AreEqual(503, status);
        Assert.AreEqual("OFFLINE PAGE", body);
    }

    [TestMethod]
    public void OtherRequestsAreNotHandled()
    {
        var engine = Load();
        engine.Execute("serverAnswer = 'down'; load('no-cors', 'GET', 'image/png');");

        Assert.IsFalse(engine.Evaluate("handled").AsBoolean());
    }
}