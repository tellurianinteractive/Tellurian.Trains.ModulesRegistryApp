using Jint;

namespace ModulesRegistry.AppTests.Forms;

/// <summary>
/// <c>wwwroot/js/shown-by.js</c>: an element with <c>data-shown-by</c> is shown only while the list has one of its
/// <c>data-shown-values</c>. The script runs in Jint against a minimal stand-in for the DOM: an item's accommodation type, shown for
/// the category Accommodation.
/// </summary>
[TestClass]
public sealed class ShownByScriptTests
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
        const category = form.appendChild(new Element('select', { name: 'Form.Category' }));
        const type = form.appendChild(new Element('div', { 'data-shown-by': 'Form.Category', 'data-shown-values': '3' }));
        const days = form.appendChild(new Element('div', { 'data-shown-by': 'Form.Category', 'data-shown-values': ',0,1,2' }));
        let handler = null;
        const document = {
            readyState: 'complete',
            addEventListener: (type, listener) => { if (type === 'change') handler = listener; },
            querySelectorAll: selector => ({ forEach: f => form.all().filter(e => e.getAttribute('data-shown-by') !== null).forEach(f) }),
        };
        const window = {};
        function choose(value) { category.value = value; handler({ target: category }); }
        """;

    private static Engine Load()
    {
        var engine = new Engine();
        engine.Execute(Dom);
        engine.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Forms", "shown-by.js")));
        return engine;
    }

    [TestMethod]
    public void TheCategoryShowsItsElementsAndHidesTheOthers()
    {
        var engine = Load();
        engine.Execute("choose('3');");

        Assert.IsFalse(engine.Evaluate("type.hidden").AsBoolean());
        Assert.IsTrue(engine.Evaluate("days.hidden").AsBoolean());
    }

    [TestMethod]
    public void AnotherCategoryOrNoneHidesTheElement()
    {
        var engine = Load();
        engine.Execute("choose('3'); choose('2');");
        Assert.IsTrue(engine.Evaluate("type.hidden").AsBoolean());
        Assert.IsFalse(engine.Evaluate("days.hidden").AsBoolean());

        engine.Execute("choose('');");
        Assert.IsTrue(engine.Evaluate("type.hidden").AsBoolean());
        Assert.IsFalse(engine.Evaluate("days.hidden").AsBoolean(), "No category chosen.");
    }

    [TestMethod]
    public void OtherListsAreIgnored()
    {
        var engine = Load();
        engine.Execute("type.hidden = true; handler({ target: { name: 'Form.Other' } });");

        Assert.IsTrue(engine.Evaluate("type.hidden").AsBoolean());
    }
}