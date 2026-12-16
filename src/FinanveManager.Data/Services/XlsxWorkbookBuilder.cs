using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace FinanveManager.Data.Services;

/// <summary>
/// Минимальный генератор XLSX (Office Open XML) без внешних NuGet-пакетов.
/// Поддерживает несколько листов, inline-строки, числа, даты, заголовки,
/// итоговые строки, ширины колонок и закрепление шапки.
/// </summary>
public sealed class XlsxWorkbook
{
    private readonly List<XlsxSheet> _sheets = new();

    public XlsxSheet AddSheet(string name)
    {
        var sheet = new XlsxSheet(SanitizeName(name, _sheets.Count + 1));
        _sheets.Add(sheet);
        return sheet;
    }

    public byte[] Build()
    {
        if (_sheets.Count == 0)
            AddSheet("Лист1");

        // Для каждого оформленного листа формируется скрытый лист «Данные · …»
        // с шапкой в первой строке. Такие листы идут первыми, поэтому
        // pandas.read_excel() по умолчанию читает чистую таблицу без колонок
        // «Unnamed» и без служебных строк заголовка/подписей.
        var parts = new List<XlsxPart>();
        foreach (var sheet in _sheets)
        {
            if (sheet.HasDataTable)
                parts.Add(new XlsxPart(NextDataSheetName(sheet.Name, parts), BuildDataSheet(sheet), true));
        }
        int firstVisible = parts.Count;
        foreach (var sheet in _sheets)
            parts.Add(new XlsxPart(sheet.Name, BuildSheet(sheet), false));

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteText(zip, "[Content_Types].xml", BuildContentTypes(parts));
            WriteText(zip, "_rels/.rels", BuildRootRels());
            WriteText(zip, "docProps/core.xml", BuildCoreProps());
            WriteText(zip, "docProps/app.xml", BuildAppProps());
            WriteText(zip, "xl/workbook.xml", BuildWorkbook(parts, firstVisible));
            WriteText(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRels(parts));
            WriteText(zip, "xl/styles.xml", BuildStyles());

            for (int i = 0; i < parts.Count; i++)
                WriteText(zip, $"xl/worksheets/sheet{i + 1}.xml", parts[i].Xml);
        }

        return ms.ToArray();
    }

    private sealed record XlsxPart(string Name, string Xml, bool Hidden);

    private string NextDataSheetName(string baseName, IReadOnlyCollection<XlsxPart> existing)
    {
        string root = $"Данные · {baseName}";
        string name = root.Length > 31 ? root[..31] : root;
        int suffix = 2;
        bool Taken(string candidate) =>
            existing.Any(p => string.Equals(p.Name, candidate, StringComparison.OrdinalIgnoreCase))
            || _sheets.Any(s => string.Equals(s.Name, candidate, StringComparison.OrdinalIgnoreCase));

        while (Taken(name))
        {
            string tail = $" ({suffix++})";
            int keep = Math.Min(root.Length, 31 - tail.Length);
            name = root[..keep] + tail;
        }
        return name;
    }

    private static void WriteText(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string SanitizeName(string name, int index)
    {
        if (string.IsNullOrWhiteSpace(name))
            name = $"Лист{index}";
        foreach (char c in new[] { ':', '\\', '/', '?', '*', '[', ']' })
            name = name.Replace(c, ' ');
        name = name.Trim();
        return name.Length > 31 ? name[..31] : name;
    }

    private static string BuildContentTypes(IReadOnlyList<XlsxPart> parts)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        sb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        sb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        sb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        sb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        sb.Append("<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>");
        sb.Append("<Override PartName=\"/docProps/app.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>");
        for (int i = 0; i < parts.Count; i++)
            sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        sb.Append("</Types>");
        return sb.ToString();
    }

    private static string BuildRootRels() =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
        "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>" +
        "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" Target=\"docProps/app.xml\"/>" +
        "</Relationships>";

    private static string BuildCoreProps()
    {
        string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
               "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" " +
               "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" " +
               "xmlns:dcmitype=\"http://purl.org/dc/dcmitype/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
               "<dc:creator>ОАО «МАПИД»</dc:creator>" +
               "<cp:lastModifiedBy>ОАО «МАПИД»</cp:lastModifiedBy>" +
               $"<dcterms:created xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:created>" +
               $"<dcterms:modified xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:modified>" +
               "</cp:coreProperties>";
    }

    private static string BuildAppProps() =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\" " +
        "xmlns:vt=\"http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes\">" +
        "<Application>FinanveManager</Application><DocSecurity>0</DocSecurity><ScaleCrop>false</ScaleCrop>" +
        "<Company>ОАО «МАПИД»</Company><AppVersion>1.0</AppVersion></Properties>";

    private static string BuildWorkbook(IReadOnlyList<XlsxPart> parts, int activeTab)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ");
        sb.Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        sb.Append($"<bookViews><workbookView activeTab=\"{activeTab}\"/></bookViews><sheets>");
        for (int i = 0; i < parts.Count; i++)
        {
            string state = parts[i].Hidden ? " state=\"hidden\"" : string.Empty;
            sb.Append($"<sheet name=\"{Escape(parts[i].Name)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"{state}/>");
        }
        sb.Append("</sheets></workbook>");
        return sb.ToString();
    }

    private static string BuildWorkbookRels(IReadOnlyList<XlsxPart> parts)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (int i = 0; i < parts.Count; i++)
            sb.Append($"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>");
        sb.Append($"<Relationship Id=\"rId{parts.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        sb.Append("</Relationships>");
        return sb.ToString();
    }

    private static string BuildStyles() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="3">
            <numFmt numFmtId="164" formatCode="#,##0.00"/>
            <numFmt numFmtId="165" formatCode="dd.mm.yyyy"/>
            <numFmt numFmtId="166" formatCode="#,##0.0000"/>
          </numFmts>
          <fonts count="6">
            <font><sz val="10"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="14"/><color rgb="FF0E2A28"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="10"/><color rgb="FF10201E"/><name val="Calibri"/><family val="2"/></font>
            <font><sz val="9"/><color rgb="FF64706D"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="14"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
          </fonts>
          <fills count="6">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF0E7C66"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFE7F1EE"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFFDF3E2"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFF4F9F7"/><bgColor indexed="64"/></patternFill></fill>
          </fills>
          <borders count="3">
            <border><left/><right/><top/><bottom/><diagonal/></border>
            <border>
              <left style="thin"><color rgb="FFD5DDD9"/></left>
              <right style="thin"><color rgb="FFD5DDD9"/></right>
              <top style="thin"><color rgb="FFD5DDD9"/></top>
              <bottom style="thin"><color rgb="FFD5DDD9"/></bottom>
              <diagonal/>
            </border>
            <border>
              <left/><right/>
              <top style="thin"><color rgb="FF0E2A28"/></top>
              <bottom style="double"><color rgb="FF0E2A28"/></bottom>
              <diagonal/>
            </border>
          </borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="14">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1">
              <alignment horizontal="center" vertical="center" wrapText="1"/>
            </xf>
            <xf numFmtId="0" fontId="5" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1">
              <alignment horizontal="left" vertical="center" indent="1"/>
            </xf>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1"/>
            <xf numFmtId="165" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1"/>
            <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1">
              <alignment wrapText="1" vertical="top"/>
            </xf>
            <xf numFmtId="0" fontId="3" fillId="3" borderId="2" xfId="0" applyFont="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="164" fontId="3" fillId="3" borderId="2" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="1" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1"/>
            <xf numFmtId="0" fontId="0" fillId="5" borderId="1" xfId="0" applyFill="1" applyBorder="1" applyAlignment="1">
              <alignment wrapText="1" vertical="top"/>
            </xf>
            <xf numFmtId="164" fontId="0" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="165" fontId="0" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="1" fontId="0" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="0" fontId="4" fillId="0" borderId="0" xfId="0" applyFont="1" applyAlignment="1">
              <alignment horizontal="left" vertical="center" indent="1"/>
            </xf>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;

    private static string BuildSheet(XlsxSheet sheet)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ");
        sb.Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        sb.Append("<sheetPr><pageSetUpPr fitToPage=\"1\"/></sheetPr>");

        sb.Append("<sheetViews><sheetView workbookViewId=\"0\"");
        if (sheet.FrozenRows > 0)
            sb.Append("><pane ySplit=\"").Append(sheet.FrozenRows)
              .Append("\" topLeftCell=\"A").Append(sheet.FrozenRows + 1)
              .Append("\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView>");
        else
            sb.Append("/>");
        sb.Append("</sheetViews>");

        sb.Append("<sheetFormatPr defaultRowHeight=\"15\"/>");

        if (sheet.ColumnWidths.Count > 0)
        {
            sb.Append("<cols>");
            for (int i = 0; i < sheet.ColumnWidths.Count; i++)
            {
                double width = Math.Clamp(sheet.ColumnWidths[i], 6, 80);
                sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{width.ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        int dataRowIndex = 0;
        for (int rowIndex = 0; rowIndex < sheet.Rows.Count; rowIndex++)
        {
            var row = sheet.Rows[rowIndex];
            int r = rowIndex + 1;
            bool banded = false;
            if (row.Kind == XlsxRowKind.Data)
            {
                banded = dataRowIndex % 2 == 1;
                dataRowIndex++;
            }

            sb.Append($"<row r=\"{r}\"");
            if (row.Height.HasValue)
                sb.Append($" ht=\"{row.Height.Value.ToString(CultureInfo.InvariantCulture)}\" customHeight=\"1\"");
            sb.Append('>');

            for (int colIndex = 0; colIndex < row.Cells.Count; colIndex++)
            {
                var cell = row.Cells[colIndex];
                if (cell is null)
                    continue;

                var style = banded ? ToBandStyle(cell.Style) : cell.Style;
                AppendCell(sb, cell, ColumnLetter(colIndex) + r, textDates: false, style);
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData>");

        if (sheet.AutoFilterEnabled && sheet.HeaderRowNumber > 0 && sheet.HeaderColumnCount > 0)
        {
            int lastDataRow = sheet.HeaderRowNumber;
            for (int i = sheet.HeaderRowNumber; i < sheet.Rows.Count; i++)
            {
                if (sheet.Rows[i].Kind == XlsxRowKind.Data)
                    lastDataRow = i + 1;
            }
            if (lastDataRow > sheet.HeaderRowNumber)
            {
                sb.Append($"<autoFilter ref=\"A{sheet.HeaderRowNumber}:{ColumnLetter(sheet.HeaderColumnCount - 1)}{lastDataRow}\"/>");
            }
        }

        if (sheet.MergeRanges.Count > 0)
        {
            sb.Append($"<mergeCells count=\"{sheet.MergeRanges.Count}\">");
            foreach (var merge in sheet.MergeRanges)
                sb.Append($"<mergeCell ref=\"{merge}\"/>");
            sb.Append("</mergeCells>");
        }

        sb.Append("<pageMargins left=\"0.4\" right=\"0.4\" top=\"0.5\" bottom=\"0.5\" header=\"0.3\" footer=\"0.3\"/>");
        sb.Append("<pageSetup paperSize=\"9\" orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
        sb.Append("</worksheet>");
        return sb.ToString();
    }

    /// <summary>
    /// Скрытый лист с чистой табличной структурой: шапка в первой строке,
    /// далее только строки данных. Даты записываются текстом в формате
    /// ДД.ММ.ГГГГ, чтобы pandas/openpyxl не показывали «00:00:00».
    /// </summary>
    private static string BuildDataSheet(XlsxSheet sheet)
    {
        var rows = sheet.Rows
            .Where(r => r.Kind == XlsxRowKind.Header
                        || (r.Kind == XlsxRowKind.Data
                            && r.Cells.Count > 0
                            && r.Cells[0]?.Value is not null
                            && !(r.Cells[0]!.Value is string first && first.Length == 0)))
            .ToList();

        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ");
        sb.Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        sb.Append("<sheetViews><sheetView workbookViewId=\"0\">");
        sb.Append("<pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/>");
        sb.Append("</sheetView></sheetViews>");
        sb.Append("<sheetFormatPr defaultRowHeight=\"15\"/>");

        if (sheet.ColumnWidths.Count > 0)
        {
            sb.Append("<cols>");
            for (int i = 0; i < sheet.ColumnWidths.Count; i++)
            {
                double width = Math.Clamp(sheet.ColumnWidths[i], 6, 80);
                sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{width.ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            int r = rowIndex + 1;
            sb.Append($"<row r=\"{r}\">");
            for (int colIndex = 0; colIndex < row.Cells.Count; colIndex++)
            {
                var cell = row.Cells[colIndex];
                if (cell is null)
                    continue;

                AppendCell(sb, cell, ColumnLetter(colIndex) + r, textDates: true);
            }
            sb.Append("</row>");
        }
        sb.Append("</sheetData>");
        sb.Append("<pageMargins left=\"0.4\" right=\"0.4\" top=\"0.5\" bottom=\"0.5\" header=\"0.3\" footer=\"0.3\"/>");
        sb.Append("</worksheet>");
        return sb.ToString();
    }

    private static XlsxStyle ToBandStyle(XlsxStyle style) => style switch
    {
        XlsxStyle.Text => XlsxStyle.BandText,
        XlsxStyle.Money => XlsxStyle.BandMoney,
        XlsxStyle.Date => XlsxStyle.BandDate,
        XlsxStyle.Integer => XlsxStyle.BandInteger,
        _ => style
    };

    private static void AppendCell(StringBuilder sb, XlsxCell cell, string reference, bool textDates, XlsxStyle? styleOverride = null)
    {
        var style = styleOverride ?? cell.Style;
        if (cell.Value is null || cell.Value is string empty && empty.Length == 0)
        {
            // Пустые ячейки оформленной таблицы всё равно рисуем, чтобы сохранять сетку и заливку строки.
            if (!textDates && style != XlsxStyle.Default)
                sb.Append($"<c r=\"{reference}\" s=\"{(int)style}\"/>");
            return;
        }

        sb.Append($"<c r=\"{reference}\" s=\"{(int)style}\"");
        if (textDates && cell.Value is DateTime textDate)
        {
            sb.Append($" t=\"inlineStr\"><is><t>{Escape(textDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture))}</t></is></c>");
            return;
        }

        switch (cell.Value)
        {
            case DateTime dt:
                sb.Append($" t=\"n\"><v>{dt.ToOADate().ToString("R", CultureInfo.InvariantCulture)}</v></c>");
                break;
            case decimal dec:
                sb.Append($" t=\"n\"><v>{dec.ToString(CultureInfo.InvariantCulture)}</v></c>");
                break;
            case double dbl:
                sb.Append($" t=\"n\"><v>{dbl.ToString("R", CultureInfo.InvariantCulture)}</v></c>");
                break;
            case int or long or short:
                sb.Append($" t=\"n\"><v>{Convert.ToString(cell.Value, CultureInfo.InvariantCulture)}</v></c>");
                break;
            case bool flag:
                sb.Append($" t=\"inlineStr\"><is><t>{Escape(flag ? "Да" : "Нет")}</t></is></c>");
                break;
            default:
                sb.Append($" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(cell.Value.ToString() ?? string.Empty)}</t></is></c>");
                break;
        }
    }

    internal static string ColumnLetter(int index)
    {
        var sb = new StringBuilder();
        int value = index + 1;
        while (value > 0)
        {
            int remainder = (value - 1) % 26;
            sb.Insert(0, (char)('A' + remainder));
            value = (value - 1) / 26;
        }
        return sb.ToString();
    }

    internal static string Escape(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
             .Replace("\"", "&quot;").Replace("'", "&apos;");
}

public enum XlsxStyle
{
    Default = 0,
    Header = 1,
    Title = 2,
    Money = 3,
    Date = 4,
    Text = 5,
    TotalText = 6,
    TotalMoney = 7,
    Integer = 8,
    BandText = 9,
    BandMoney = 10,
    BandDate = 11,
    BandInteger = 12,
    Subtitle = 13
}

public sealed class XlsxCell
{
    public object? Value { get; }
    public XlsxStyle Style { get; }

    public XlsxCell(object? value, XlsxStyle style = XlsxStyle.Text)
    {
        Value = value;
        Style = style;
    }
}

public enum XlsxRowKind
{
    Data,
    Title,
    Subtitle,
    Blank,
    Header,
    Total
}

public sealed class XlsxRow
{
    public List<XlsxCell?> Cells { get; } = new();
    public double? Height { get; set; }
    public XlsxRowKind Kind { get; init; } = XlsxRowKind.Data;
}

public sealed class XlsxSheet
{
    public string Name { get; }
    internal List<XlsxRow> Rows { get; } = new();
    internal List<double> ColumnWidths { get; } = new();
    private readonly List<string> _mergeRanges = new();
    internal IReadOnlyList<string> MergeRanges => _mergeRanges;
    internal int HeaderRowNumber { get; private set; }
    internal int HeaderColumnCount { get; private set; }
    internal bool AutoFilterEnabled { get; private set; }
    public int FrozenRows { get; private set; }

    internal XlsxSheet(string name) => Name = name;

    public int RowCount => Rows.Count;

    internal bool HasDataTable => Rows.Any(r => r.Kind == XlsxRowKind.Header);

    private int ResolveSpan(int requested) =>
        requested > 1 ? requested : Math.Max(1, ColumnWidths.Count);

    public XlsxSheet EnableAutoFilter()
    {
        AutoFilterEnabled = true;
        return this;
    }

    public XlsxSheet SetWidths(params double[] widths)
    {
        ColumnWidths.Clear();
        ColumnWidths.AddRange(widths);
        return this;
    }

    public XlsxSheet FreezeRows(int count)
    {
        FrozenRows = Math.Max(0, count);
        return this;
    }

    public XlsxSheet AddTitle(string text, int columnSpan = 0)
    {
        int span = ResolveSpan(columnSpan);
        var row = new XlsxRow { Height = 28, Kind = XlsxRowKind.Title };
        row.Cells.Add(new XlsxCell(text, XlsxStyle.Title));
        for (int i = 1; i < span; i++)
            row.Cells.Add(new XlsxCell(null, XlsxStyle.Title));
        Rows.Add(row);
        if (span > 1)
            _mergeRanges.Add($"A{Rows.Count}:{XlsxWorkbook.ColumnLetter(span - 1)}{Rows.Count}");
        return this;
    }

    public XlsxSheet AddSubtitle(string text, int columnSpan = 0)
    {
        int span = ResolveSpan(columnSpan);
        var row = new XlsxRow { Height = 16, Kind = XlsxRowKind.Subtitle };
        row.Cells.Add(new XlsxCell(text, XlsxStyle.Subtitle));
        for (int i = 1; i < span; i++)
            row.Cells.Add(new XlsxCell(null, XlsxStyle.Subtitle));
        Rows.Add(row);
        if (span > 1)
            _mergeRanges.Add($"A{Rows.Count}:{XlsxWorkbook.ColumnLetter(span - 1)}{Rows.Count}");
        return this;
    }

    public XlsxSheet AddBlank()
    {
        Rows.Add(new XlsxRow { Kind = XlsxRowKind.Blank });
        return this;
    }

    public XlsxSheet AddHeader(params object?[] cells)
    {
        var row = new XlsxRow { Height = 32, Kind = XlsxRowKind.Header };
        foreach (var cell in cells)
            row.Cells.Add(new XlsxCell(cell, XlsxStyle.Header));
        Rows.Add(row);
        HeaderRowNumber = Rows.Count;
        HeaderColumnCount = cells.Length;
        return this;
    }

    public XlsxSheet AddRow(params object?[] cells)
    {
        var row = new XlsxRow { Kind = XlsxRowKind.Data };
        foreach (var cell in cells)
            row.Cells.Add(new XlsxCell(cell, InferStyle(cell, false)));
        Rows.Add(row);
        return this;
    }

    public XlsxSheet AddTotalRow(params object?[] cells)
    {
        var row = new XlsxRow { Height = 20, Kind = XlsxRowKind.Total };
        foreach (var cell in cells)
            row.Cells.Add(new XlsxCell(cell, cell is decimal or double or int
                ? XlsxStyle.TotalMoney
                : XlsxStyle.TotalText));
        Rows.Add(row);
        return this;
    }

    private static XlsxStyle InferStyle(object? value, bool total) => value switch
    {
        null => XlsxStyle.Text,
        DateTime => XlsxStyle.Date,
        decimal or double => total ? XlsxStyle.TotalMoney : XlsxStyle.Money,
        int or long or short => total ? XlsxStyle.TotalMoney : XlsxStyle.Integer,
        _ => total ? XlsxStyle.TotalText : XlsxStyle.Text
    };
}
