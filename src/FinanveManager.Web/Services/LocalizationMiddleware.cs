using System.Text;
using FinanveManager.Data.Localization;

namespace FinanveManager.Web.Services;

/// <summary>
/// Определяет язык интерфейса по cookie/параметру запроса и переводит HTML-ответ.
/// Для остальных типов содержимого ответ передаётся без изменений.
/// </summary>
public sealed class LocalizationMiddleware
{
    public const string CookieName = "fm_lang";

    private readonly RequestDelegate _next;
    private readonly ILogger<LocalizationMiddleware> _logger;

    public LocalizationMiddleware(RequestDelegate next, ILogger<LocalizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requested = context.Request.Query.TryGetValue("lang", out var queryLang)
            ? queryLang.ToString()
            : context.Request.Cookies[CookieName];

        Loc.Current = Loc.Parse(requested);

        if (!Loc.IsBy)
        {
            await _next(context);
            return;
        }

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
            buffer.Position = 0;

            var contentType = context.Response.ContentType ?? string.Empty;
            if (!contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Body = originalBody;
                await buffer.CopyToAsync(originalBody, context.RequestAborted);
                return;
            }

            var encoding = HtmlLocalizer.ResponseEncoding(contentType);
            string html;
            using (var reader = new StreamReader(buffer, encoding, detectEncodingFromByteOrderMarks: true,
                       bufferSize: 1024, leaveOpen: true))
            {
                html = await reader.ReadToEndAsync(context.RequestAborted);
            }

            var translated = HtmlLocalizer.Translate(html);
            var bytes = encoding.GetBytes(translated);

            context.Response.Body = originalBody;
            context.Response.ContentLength = bytes.Length;
            await originalBody.WriteAsync(bytes, context.RequestAborted);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Не удалось перевести ответ на белорусский язык");
            context.Response.Body = originalBody;
            throw;
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }
}
