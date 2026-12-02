using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using ModelContextProtocol.Protocol;

namespace ModulesRegistry.Api.Mcp;

/// <summary>
/// Limits on what a call to the MCP server may send, so a caller with a key can't make the server parse or search with huge input:
/// the size of a request body (<see cref="MaxRequestBodySize"/>) and the length of each text argument of a tool
/// (<see cref="MaxTextArgumentLength"/>). Real calls are far below both.
/// </summary>
internal static class McpArgumentLimits
{
    public const long MaxRequestBodySize = 64 * 1024;
    public const int MaxTextArgumentLength = 200;

    /// <summary>The name of the first text argument that is longer than <see cref="MaxTextArgumentLength"/>, or that isn't a single value; null when all are within the limits.</summary>
    public static string? FirstTooLong(IDictionary<string, JsonElement>? arguments) =>
        arguments?.FirstOrDefault(a => a.Value.ValueKind switch
        {
            JsonValueKind.String => a.Value.GetString()?.Length > MaxTextArgumentLength,
            JsonValueKind.Array or JsonValueKind.Object => true,
            _ => false,
        }).Key;

    extension(IEndpointConventionBuilder builder)
    {
        /// <summary>
        /// Refuses request bodies longer than <paramref name="maxSize"/> with <c>413 Payload Too Large</c>: at once when the request says
        /// its length, otherwise by the server's own limit (<see cref="IHttpMaxRequestBodySizeFeature"/>) while the body is read.
        /// </summary>
        public IEndpointConventionBuilder LimitRequestBodySize(long maxSize)
        {
            builder.Add(endpoint =>
            {
                if (endpoint.RequestDelegate is not { } next) return;
                endpoint.RequestDelegate = context =>
                {
                    if (context.Request.ContentLength > maxSize)
                    {
                        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                        return Task.CompletedTask;
                    }
                    if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = maxSize;
                    return next(context);
                };
            });
            return builder;
        }
    }

    /// <summary>The answer to a call with an argument that is too long: an error result the AI assistant can read.</summary>
    public static CallToolResult TooLongResult(string argumentName) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = $"The argument '{argumentName}' is too long or not a single value: text arguments may have at most {MaxTextArgumentLength} characters." }],
    };
}