using FinanveManager.Data.Localization;
using FinanveManager.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace FinanveManager.Web.Controllers;

/// <summary>Переключение языка интерфейса с сохранением выбора в cookie.</summary>
public class LanguageController : Controller
{
    [HttpGet]
    public IActionResult Set(string lang = "ru", string? returnUrl = null)
    {
        var language = Loc.Parse(lang);
        Response.Cookies.Append(
            LocalizationMiddleware.CookieName,
            language == AppLanguage.By ? "be" : "ru",
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = false,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(RemoveLanguageParameter(returnUrl));
        }

        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Убирает из адреса возврата параметр lang, чтобы он не перебивал только что
    /// сохранённый выбор языка.
    /// </summary>
    private static string RemoveLanguageParameter(string returnUrl)
    {
        var queryStart = returnUrl.IndexOf('?');
        if (queryStart < 0)
        {
            return returnUrl;
        }

        var path = returnUrl[..queryStart];
        var query = QueryHelpers.ParseQuery(returnUrl[queryStart..]);
        var remaining = query
            .Where(pair => !string.Equals(pair.Key, "lang", StringComparison.OrdinalIgnoreCase))
            .SelectMany(pair => pair.Value.Select(value =>
                $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(value ?? string.Empty)}"))
            .ToList();

        return remaining.Count == 0 ? path : path + "?" + string.Join("&", remaining);
    }
}
