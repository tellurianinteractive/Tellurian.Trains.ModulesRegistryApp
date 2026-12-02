using System.Text.Json;
using ModulesRegistry.Components;

namespace ModulesRegistry.AppTests.Components;

/// <summary>
/// <see cref="McpClientSetup"/>: every assistant gets the Registry's address and the API key in the <c>X-API-Key</c> header, and the
/// JSON configurations and the VS Code link are valid.
/// </summary>
[TestClass]
public sealed class McpClientSetupTests
{
    private const string Address = "https://moduleregistry.azurewebsites.net/mcp";
    private const string Key = "0f8fad5b-d9cb-469f-a165-70867728950e";

    private static IReadOnlyList<McpClientSetup> Setups => McpClientSetup.For(Address, Key);

    [TestMethod]
    public void EverySetupHasTheAddressAndTheKey()
    {
        foreach (var setup in Setups.Where(s => s.Kind != McpClientSetupKind.NotSupported))
        {
            var text = setup.Kind == McpClientSetupKind.Link ? Uri.UnescapeDataString(setup.Text) : setup.Text;
            Assert.Contains(Address, text, setup.Name);
            Assert.Contains(Key, text, setup.Name);
            Assert.Contains("X-API-Key", text, setup.Name);
        }
    }

    [TestMethod]
    public void WebChatsAreNotSupportedYet()
    {
        var notSupported = Setups.Where(s => s.Kind == McpClientSetupKind.NotSupported).ToList();
        CollectionAssert.AreEqual(new[] { "ChatGPT", "claude.ai" }, notSupported.Select(s => s.Name).ToArray());
        Assert.IsTrue(notSupported.All(s => s.Text.Length == 0), "Nothing to copy.");
    }

    [TestMethod]
    public void ConfigurationsHaveAFile()
    {
        foreach (var setup in Setups.Where(s => s.Kind == McpClientSetupKind.Configuration))
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(setup.FileName), setup.Name);
        }
    }

    [TestMethod]
    public void ClaudeCodeCommand()
    {
        var setup = Setups.Single(s => s.Name == "Claude Code");
        Assert.AreEqual($"claude mcp add --scope user --transport http module-registry {Address} --header \"X-API-Key: {Key}\"", setup.Text);
    }

    [TestMethod]
    public void ClaudeDesktopUsesMcpRemoteWithTheHeader()
    {
        var setup = Setups.Single(s => s.Name == "Claude Desktop");
        using var json = JsonDocument.Parse(setup.Text);
        var server = json.RootElement.GetProperty("mcpServers").GetProperty("module-registry");
        Assert.AreEqual("npx", server.GetProperty("command").GetString());
        string?[] args = [.. server.GetProperty("args").EnumerateArray().Select(a => a.GetString())];
        CollectionAssert.AreEqual(new[] { "-y", "mcp-remote", Address, "--header", $"X-API-Key:{Key}" }, args);
    }

    [TestMethod]
    public void CodexTable()
    {
        var setup = Setups.Single(s => s.Name == "Codex");
        Assert.AreEqual($"[mcp_servers.module-registry]\nurl = \"{Address}\"\nhttp_headers = {{ \"X-API-Key\" = \"{Key}\" }}\n", setup.Text);
    }

    [TestMethod]
    public void VsCodeLinkHoldsTheServerAsJson()
    {
        var setup = Setups.Single(s => s.Name == "VS Code");
        const string prefix = "vscode:mcp/install?";
        Assert.StartsWith(prefix, setup.Text);
        using var json = JsonDocument.Parse(Uri.UnescapeDataString(setup.Text[prefix.Length..]));
        Assert.AreEqual("module-registry", json.RootElement.GetProperty("name").GetString());
        Assert.AreEqual("http", json.RootElement.GetProperty("type").GetString());
        Assert.AreEqual(Address, json.RootElement.GetProperty("url").GetString());
        Assert.AreEqual(Key, json.RootElement.GetProperty("headers").GetProperty("X-API-Key").GetString());
    }

    [TestMethod]
    public void CursorConfiguration()
    {
        var setup = Setups.Single(s => s.Name == "Cursor");
        using var json = JsonDocument.Parse(setup.Text);
        var server = json.RootElement.GetProperty("mcpServers").GetProperty("module-registry");
        Assert.AreEqual(Address, server.GetProperty("url").GetString());
        Assert.AreEqual(Key, server.GetProperty("headers").GetProperty("X-API-Key").GetString());
    }
}