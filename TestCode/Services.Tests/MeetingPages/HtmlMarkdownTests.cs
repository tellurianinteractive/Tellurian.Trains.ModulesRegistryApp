using ModulesRegistry.Services.MeetingPages;

namespace ModulesRegistry.Services.Tests.MeetingPages;

/// <summary>Converting a part of an external page to Markdown (<see cref="HtmlMarkdown"/>): its structure is kept, and no HTML is.</summary>
[TestClass]
public sealed class HtmlMarkdownTests
{
    [TestMethod]
    [DataRow("<p>One\n   line</p><p>Another</p>", "One line\n\nAnother", DisplayName = "Paragraphs")]
    [DataRow("One<br>two<br/><br>three", "One  \ntwo\n\nthree", DisplayName = "Line breaks")]
    [DataRow("<h2 class=\"x\"><b>Th<i>e</i>ma</b></h2><p>Text</p>", "## Th*e*ma\n\nText", DisplayName = "Heading")]
    [DataRow("<h3> <img src=\"a.gif\" alt=\"x\"> </h3>Text", "Text", DisplayName = "A heading with only an image")]
    [DataRow("Very <strong>important </strong>text", "Very **important** text", DisplayName = "Spaces outside the marks")]
    [DataRow("<b><br></b>Text", "Text", DisplayName = "Nothing in bold")]
    [DataRow("<ul><li>One</li><li>Two<ul><li>Three</li></ul></li></ul><ol><li>First</li></ol>", "- One\n- Two\n  - Three\n\n1. First", DisplayName = "Lists")]
    [DataRow("<table><tr><th>Day</th><th>Time</th></tr><tr><td>Friday</td><td><p>10:00</p></td></tr></table>", "| Day | Time |\n|---|---|\n| Friday | 10:00 |", DisplayName = "Table")]
    [DataRow("See <a href=\"https://example.com/a?b=1&amp;c=2\">the page</a>.", "See [the page](https://example.com/a?b=1&c=2).", DisplayName = "Web link")]
    [DataRow("<a href=\"https://example.com/long/address\">https://example.com/lo ... ress</a>", "https://example.com/long/address", DisplayName = "A shortened address")]
    [DataRow("<a href=\"javascript:alert(1)\">Click</a> <a href=\"./other.php\">here</a> <a href=\"mailto:a@example.com\">Anna</a>", "Click here Anna", DisplayName = "Other links are only text")]
    [DataRow("Zug&shy;folge &ndash; D&uuml;ren&nbsp;Hbf", "Zug\u00ADfolge – Düren Hbf", DisplayName = "Entities")]
    public void KeepsTheStructure(string html, string expected) => Assert.AreEqual(expected, HtmlMarkdown.Convert(html));

    [TestMethod]
    [DataRow("<style>p { color: red }</style>A<script>if (a < b) alert('x');</script>B<!-- <p>hidden</p> -->", "AB")]
    [DataRow("<p style=\"color:red\" onclick=\"x > 1\">Text</p>", "Text")]
    [DataRow("&lt;script&gt;alert(1)&lt;/script&gt;", "‹script›alert(1)‹/script›")]
    [DataRow("<div><p>Not closed <b>at all", "Not closed at all")]
    [DataRow("</b></ul></a>Text", "Text")]
    public void LeavesNoHtml(string html, string expected) => Assert.AreEqual(expected, HtmlMarkdown.Convert(html));

    [TestMethod]
    public void TheContentOfAnElementEndsAtItsOwnEndTag()
    {
        const string html = "<div id=\"a\">One<div>Two</div>Three</div>Four";
        Assert.AreEqual("One<div>Two</div>Three", HtmlMarkdown.ElementContent(html, 0));
        Assert.AreEqual("One<div>Two", HtmlMarkdown.ElementContent("<div>One<div>Two", 0), "To the end when it isn't closed.");
    }
}