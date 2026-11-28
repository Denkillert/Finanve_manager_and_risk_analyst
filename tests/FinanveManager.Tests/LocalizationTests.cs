using FinanveManager.Data.Localization;
using Xunit;

namespace FinanveManager.Tests;

public class LocalizationTests
{
    [Fact]
    public void Belarusian_dictionary_is_embedded_and_loaded()
    {
        Assert.True(Loc.Translations.Count > 500, $"Загружено переводов: {Loc.Translations.Count}");
        Assert.Equal("Галоўнае меню", Loc.Translations["Главное меню"]);
        Assert.Equal("Плацежныя заяўкі", Loc.Translations["Платёжные заявки"]);
    }

    [Fact]
    public void Russian_is_default_and_not_translated()
    {
        var previous = Loc.Current;
        try
        {
            Loc.Current = AppLanguage.Ru;
            Assert.Equal("Главное меню", Loc.T("Главное меню"));
            Assert.Equal("Найдено: 12", Loc.TranslateText("Найдено: 12"));
        }
        finally
        {
            Loc.Current = previous;
        }
    }

    [Fact]
    public void Translates_exact_labels_and_mixed_text()
    {
        var previous = Loc.Current;
        try
        {
            Loc.Current = AppLanguage.By;
            Assert.Equal("Галоўнае меню", Loc.T("Главное меню"));
            Assert.Equal("Знойдзена: 12", Loc.TranslateText("Найдено: 12"));
            Assert.Equal("Раздзелаў: 5", Loc.TranslateText("Разделов: 5"));
            Assert.Equal("Праект і дамова", Loc.TranslateText("Проект и договор"));
        }
        finally
        {
            Loc.Current = previous;
        }
    }

    [Fact]
    public void Does_not_break_words_that_only_start_like_a_label()
    {
        var previous = Loc.Current;
        try
        {
            Loc.Current = AppLanguage.By;
            // «Проектирование» не должно превращаться в «Праекттирование».
            Assert.Equal("Проектирование", Loc.TranslateText("Проектирование"));
        }
        finally
        {
            Loc.Current = previous;
        }
    }

    [Fact]
    public void Parse_accepts_language_codes()
    {
        Assert.Equal(AppLanguage.By, Loc.Parse("be"));
        Assert.Equal(AppLanguage.By, Loc.Parse("be-BY"));
        Assert.Equal(AppLanguage.By, Loc.Parse("BY"));
        Assert.Equal(AppLanguage.Ru, Loc.Parse("ru"));
        Assert.Equal(AppLanguage.Ru, Loc.Parse(null));
        Assert.Equal(AppLanguage.Ru, Loc.Parse("en"));
    }
}
