using Jint;

namespace ModulesRegistry.AppTests.Forms;

/// <summary>
/// <c>wwwroot/js/hidden-by.js</c>: a field with <c>data-hidden-by</c> is hidden while the list has a value and shown when it has none.
/// The script runs in Jint against a minimal stand-in for the DOM: a meeting's city, hidden by its venue.
/// </summary>
[TestClass]
public sealed class HiddenByScriptTests
{
    private const string Dom = """
        const CSS = { escape: s => s };
        class Element {
            constructor(tag, attributes) { this.tagName = tag; this.attributes = attributes || {}; this.children = []; this.parentNode = null; this.value = ''; this.hidden = false; this.name = this.attributes.name || ''; }
            getAttribute(name) { return Object.prototype.hasOwnProperty.call(this.attributes, name) ? this.attributes[name] : null; }
            appendChild(child) { child.parentNode = this; this.children.push(child); return child; }
            closest(tag) { let e = this; while (e && e.tagName !== tag) e = e.parentNode; return e; }
            all() { return this.children.flatMap(c => [c, ...c.all()]); }
            querySelector(selector) {
                const name = /select\[name="(.*)"\]/.exec(selector)[1];
                return this.all().find(e => e.tagName === 'select' && e.name === name) || null;
            }
        }
        const form = new Element('form');
        const venue = form.appendChild(new Element('select', { name: 'Form.VenueLocalityId' }));
        const city = form.appendChild(new Element('div', { 'data-hidden-by': 'Form.VenueLocalityId' }));
        let handler = null;
        const document = {
            readyState: 'complete',
            addEventListener: (type, listener) => { if (type === 'change') handler = listener; },
            querySelectorAll: selector => ({ forEach: f => form.all().filter(e => e.getAttribute('data-hidden-by') !== null).forEach(f) }),
        };
        const window = {};
        function choose(value) { venue.value = value; handler({ target: venue }); }
        """;

    private static Engine Load()
    {
        var engine = new Engine();
        engine.Execute(Dom);
        engine.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Forms", "hidden-by.js")));
        return engine;
    }

    [TestMethod]
    public void AVenueHidesTheField()
    {
        var engine = Load();
        engine.Execute("choose('6');");

        Assert.IsTrue(engine.Evaluate("city.hidden").AsBoolean());
    }

    [TestMethod]
    public void NoVenueShowsTheField()
    {
        var engine = Load();
        engine.Execute("choose('6'); choose('');");

        Assert.IsFalse(engine.Evaluate("city.hidden").AsBoolean());
    }

    [TestMethod]
    public void OtherListsAreIgnored()
    {
        var engine = Load();
        engine.Execute("city.hidden = true; handler({ target: { name: 'Form.Other' } });");

        Assert.IsTrue(engine.Evaluate("city.hidden").AsBoolean());
    }
}