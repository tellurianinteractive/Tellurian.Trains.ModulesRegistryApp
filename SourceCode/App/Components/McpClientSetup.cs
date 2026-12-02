using System.Text.Json;

namespace ModulesRegistry.Components;

/// <summary>
/// What a user copies, or opens, to add the Registry's MCP server (<c>/mcp</c>) to an AI assistant, with their API key in the
/// <c>X-API-Key</c> header (2026-12-02). The terminal commands are the same on Windows (PowerShell and cmd) and Linux/macOS, and the
/// configuration snippets don't depend on the operating system, so the page doesn't need to know it.
/// Web chats (ChatGPT, claude.ai) can't send an API key to a custom connector, only use OAuth: they are shown as not supported (yet).
/// </summary>
/// <param name="Name">The assistant's name, shown as the button label; a product name, not translated.</param>
/// <param name="Kind">Whether the text is a terminal command, a configuration to add to a file, or a link that opens the application.</param>
/// <param name="Text">The text to copy, or the link to open; empty when not supported.</param>
/// <param name="FileName">For a configuration: the file to add it to.</param>
public sealed record McpClientSetup(string Name, McpClientSetupKind Kind, string Text, string? FileName = null)
{
    /// <summary>The name of the server in the assistant's configuration.</summary>
    public const string ServerName = "module-registry";

    /// <summary>The setups for an MCP server address and an API key, in the order the buttons are shown.</summary>
    public static IReadOnlyList<McpClientSetup> For(string mcpAddress, string apiKey) =>
    [
        new("Claude Code", McpClientSetupKind.Command,
            $"claude mcp add --scope user --transport http {ServerName} {mcpAddress} --header \"X-API-Key: {apiKey}\""),
        new("Claude Desktop", McpClientSetupKind.Configuration,
            Json(new { mcpServers = new Dictionary<string, object> { [ServerName] = new { command = "npx", args = new[] { "-y", "mcp-remote", mcpAddress, "--header", $"X-API-Key:{apiKey}" } } } }),
            "claude_desktop_config.json"),
        new("Codex", McpClientSetupKind.Configuration,
            $"[mcp_servers.{ServerName}]\nurl = \"{mcpAddress}\"\nhttp_headers = {{ \"X-API-Key\" = \"{apiKey}\" }}\n",
            "~/.codex/config.toml"),
        new("Gemini CLI", McpClientSetupKind.Command,
            $"gemini mcp add --scope user --transport http {ServerName} {mcpAddress} --header \"X-API-Key: {apiKey}\""),
        new("VS Code", McpClientSetupKind.Link,
            "vscode:mcp/install?" + Uri.EscapeDataString(Json(new { name = ServerName, type = "http", url = mcpAddress, headers = new Dictionary<string, string> { ["X-API-Key"] = apiKey } }, indented: false))),
        new("Cursor", McpClientSetupKind.Configuration,
            Json(new { mcpServers = new Dictionary<string, object> { [ServerName] = new { url = mcpAddress, headers = new Dictionary<string, string> { ["X-API-Key"] = apiKey } } } }),
            "~/.cursor/mcp.json"),
        new("ChatGPT", McpClientSetupKind.NotSupported, string.Empty),
        new("claude.ai", McpClientSetupKind.NotSupported, string.Empty),
    ];

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };

    private static string Json(object value, bool indented = true) =>
        JsonSerializer.Serialize(value, indented ? Indented : JsonSerializerOptions.Default);
}

public enum McpClientSetupKind
{
    Command,
    Configuration,
    Link,
    /// <summary>The assistant can't use an API key; it may be supported later.</summary>
    NotSupported,
}