using Jint;

namespace ModulesRegistry.AppTests.Forms;

/// <summary>
/// <c>wwwroot/js/busy-form.js</c> (Migration step 3.6): submitting a posted form marks it busy, makes the icon of its submit button
/// a spinner, shows its message (with <c>data-busy</c>) and ignores a second submit; GET forms and forms posted to another window
/// are left alone. The script runs in Jint against a minimal stand-in for the DOM.
/// </summary>
[TestClass]
public sealed class BusyFormScriptTests
{
    private const string Dom = """
        class HTMLFormElement {
            constructor(method, busy, target) { this.attributes = { method: method }; if (target) this.attributes.target = target;
                this.dataset = busy ? { busy: busy } : {}; this.classes = [];
                this.classList = { add: c => this.classes.push(c), contains: c => this.classes.includes(c) }; }
            getAttribute(name) { return this.attributes[name] ?? null; }
            setAttribute(name, value) { this.attributes[name] = value; }
        }
        class Button {
            constructor() { this.icon = { className: 'fa fa-save', attributes: {}, setAttribute(n, v) { this.attributes[n] = v; } }; }
            getAttribute() { return null; }
            querySelector(selector) { return selector === '.fa' ? this.icon : null; }
        }
        const message = { hidden: true };
        const handlers = { capture: null, bubble: null };
        const document = {
            addEventListener: (type, listener, useCapture) => { if (type === 'submit') handlers[useCapture ? 'capture' : 'bubble'] = listener; },
            getElementById: id => id === 'updating' ? message : null,
        };
        const window = { addEventListener: () => {} };
        function submit(form, submitter) {
            const event = { target: form, submitter: submitter ?? null, prevented: false, stopped: false,
                preventDefault() { this.prevented = true; }, stopImmediatePropagation() { this.stopped = true; } };
            handlers.capture(event);
            if (!event.stopped) handlers.bubble(event);
            return event;
        }
        """;

    private static Engine Load()
    {
        var engine = new Engine();
        engine.Execute(Dom);
        engine.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Forms", "busy-form.js")));
        return engine;
    }

    [TestMethod]
    public void SubmittingAPostedFormMarksItBusyWithASpinner()
    {
        var engine = Load();
        engine.Execute("const form = new HTMLFormElement('post'); const button = new Button(); const first = submit(form, button);");

        Assert.IsTrue(engine.Evaluate("form.classList.contains('form-busy')").AsBoolean());
        Assert.AreEqual("true", engine.Evaluate("form.attributes['aria-busy']").AsString());
        Assert.AreEqual("fa fa-spinner fa-spin", engine.Evaluate("button.icon.className").AsString());
        Assert.AreEqual("fa fa-save", engine.Evaluate("button.icon.attributes['data-busy-icon']").AsString(), "Kept for the back button.");
        Assert.IsFalse(engine.Evaluate("first.prevented").AsBoolean(), "The first submit goes through.");
    }

    [TestMethod]
    public void SubmittingAFormWithABusyMessageShowsIt()
    {
        var engine = Load();
        engine.Execute("const form = new HTMLFormElement('POST', 'updating'); submit(form);");

        Assert.IsFalse(engine.Evaluate("message.hidden").AsBoolean());
    }

    [TestMethod]
    public void ASecondSubmitIsIgnoredBeforeBlazor()
    {
        var engine = Load();
        engine.Execute("const form = new HTMLFormElement('post'); submit(form); const second = submit(form);");

        Assert.IsTrue(engine.Evaluate("second.prevented").AsBoolean());
        Assert.IsTrue(engine.Evaluate("second.stopped").AsBoolean(), "Blazor's enhanced form handling doesn't post it again.");
    }

    [TestMethod]
    [DataRow("get", null, DisplayName = "A filter form")]
    [DataRow("post", "_blank", DisplayName = "A form posted to another window")]
    public void OtherFormsAreLeftAlone(string method, string? target)
    {
        var engine = Load();
        engine.SetValue("method", method).SetValue("target", target);
        engine.Execute("const form = new HTMLFormElement(method, 'updating', target); const result = submit(form); submit(form);");

        Assert.IsTrue(engine.Evaluate("message.hidden").AsBoolean());
        Assert.IsFalse(engine.Evaluate("form.classList.contains('form-busy')").AsBoolean());
        Assert.IsFalse(engine.Evaluate("result.prevented").AsBoolean());
    }
}