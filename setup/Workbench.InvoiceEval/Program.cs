using System.Text.Json;
using Azure;
using Azure.AI.DocumentIntelligence;
using Azure.Identity;

// Slice 5a: measures how well Document Intelligence `prebuilt-invoice` covers Swedish invoices.
// Analyzes every PDF in --samples, compares against expected.json (ground truth written when the
// synthetic invoices were generated) and reports, per invoice and in total, which fields were found.
// Bankgiro / Plusgiro / OCR are not prebuilt fields, so for those we also report whether the
// number appears anywhere in the recognized text or key-value pairs.
// Read-only: nothing is stored anywhere except the raw JSON dumps in --out. Entra-only (ADR 007).

var parsed = ParseArgs(args);
var endpoint = Get("endpoint");
var samples = Get("samples");
var outDir = GetOpt("out", Path.Combine(samples, "eval-output"));
var locale = GetOpt("locale", "sv-SE");
Directory.CreateDirectory(outDir);

// --credential cli forces `az login` identity; default is DefaultAzureCredential (ADR 007).
Azure.Core.TokenCredential credential = GetOpt("credential", "default").Equals("cli", StringComparison.OrdinalIgnoreCase)
    ? new AzureCliCredential()
    : new DefaultAzureCredential();

// Diagnostics: show which identity/audience the credential actually produces.
var probe = await credential.GetTokenAsync(
    new Azure.Core.TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), CancellationToken.None);
var payload = probe.Token.Split('.')[1];
payload = payload.Replace('-', '+').Replace('_', '/').PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
using (var jwt = JsonDocument.Parse(Convert.FromBase64String(payload)))
{
    string C(string n) => jwt.RootElement.TryGetProperty(n, out var v) ? v.ToString() : "-";
    Console.WriteLine($"Token: aud={C("aud")} oid={C("oid")} upn={C("upn")} tid={C("tid")} appid={C("appid")}");
}

var client = new DocumentIntelligenceClient(new Uri(endpoint), credential);
var expected = JsonSerializer.Deserialize<List<Expected>>(
    File.ReadAllText(Path.Combine(samples, "expected.json")),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

var tally = new Dictionary<string, (int hit, int total)>();
void Score(string name, bool hit)
{
    tally.TryGetValue(name, out var t);
    tally[name] = (t.hit + (hit ? 1 : 0), t.total + 1);
}

foreach (var exp in expected)
{
    Console.WriteLine();
    Console.WriteLine($"=== {exp.File} (expected outcome: {exp.ExpectedOutcome}) ===");
    var bytes = await File.ReadAllBytesAsync(Path.Combine(samples, exp.File));

    var options = new AnalyzeDocumentOptions("prebuilt-invoice", BinaryData.FromBytes(bytes))
    {
        Locale = locale,
        Features = { DocumentAnalysisFeature.KeyValuePairs },
    };
    var op = await client.AnalyzeDocumentAsync(WaitUntil.Completed, options);
    var result = op.Value;
    var doc = result.Documents.FirstOrDefault();
    if (doc is null) { Console.WriteLine("  NO DOCUMENT RECOGNIZED"); continue; }

    File.WriteAllText(Path.Combine(outDir, Path.ChangeExtension(exp.File, ".json")),
        JsonSerializer.Serialize(new
        {
            DocType = doc.DocumentType,
            Fields = doc.Fields.ToDictionary(f => f.Key, f => new { f.Value.Content, f.Value.Confidence, Type = f.Value.FieldType.ToString() }),
            KeyValuePairs = result.KeyValuePairs.Select(k => new { Key = k.Key.Content, Value = k.Value?.Content }),
            result.Content,
        }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));

    string? Text(string f) => doc.Fields.TryGetValue(f, out var v) ? v.Content : null;
    decimal? Amount(string f) =>
        doc.Fields.TryGetValue(f, out var v) && v.ValueCurrency is { } c ? (decimal)c.Amount : null;

    void Check(string label, string? actual, string? want, Func<string?, string?, bool>? eq = null)
    {
        eq ??= (a, w) => Norm(a) == Norm(w);
        var ok = want is null ? actual is null : eq(actual, want);
        Console.WriteLine($"  {(ok ? "OK  " : "MISS")} {label,-18} expected={want ?? "(none)"}  got={actual ?? "(none)"}");
        Score(label, ok);
    }
    Func<string?, string?, bool> contains = (a, w) => a is not null && w is not null && Norm(a).Contains(Norm(w));
    Func<string?, string?, bool> money = (a, w) => Money(a) is { } x && Money(w) is { } y && x == y;

    Check("supplierName", Text("VendorName"), exp.SupplierName, contains);
    Check("supplierVatNumber", Text("VendorTaxId"), exp.SupplierVatNumber, (a, w) => Digits(a) == Digits(w) || contains(a, w));
    Check("invoiceNumber", Text("InvoiceId"), exp.InvoiceNumber);
    Check("invoiceDate", doc.Fields.TryGetValue("InvoiceDate", out var d1) ? d1.ValueDate?.ToString("yyyy-MM-dd") : null, exp.InvoiceDate);
    Check("dueDate", doc.Fields.TryGetValue("DueDate", out var d2) ? d2.ValueDate?.ToString("yyyy-MM-dd") : null, exp.DueDate);
    Check("customerName", Text("CustomerName"), exp.CustomerName, contains);
    Check("subTotal", Amount("SubTotal")?.ToString("0.00"), exp.SubTotal, money);
    Check("total", Amount("InvoiceTotal")?.ToString("0.00"), exp.Total, money);

    // Org number is not a prebuilt field: look in the recognized text.
    Check("supplierOrgNumber (text)", result.Content.Contains(exp.SupplierOrgNumber) ? exp.SupplierOrgNumber : null, exp.SupplierOrgNumber);

    // Payment identity: prebuilt field? key-value pair? anywhere in text?
    foreach (var (label, value) in new[] { ("bankgiro", exp.Bankgiro), ("plusgiro", exp.Plusgiro), ("ocr", exp.Ocr) })
    {
        if (value is null) continue;
        var digits = Digits(value);
        var inField = doc.Fields.Where(f => Digits(f.Value.Content).Contains(digits)).Select(f => f.Key).ToList();
        var inKv = result.KeyValuePairs.Where(k => Digits(k.Value?.Content).Contains(digits)).Select(k => k.Key.Content).ToList();
        var inText = Digits(result.Content).Contains(digits);
        Console.WriteLine($"  {label,-9} '{value}': prebuilt field={(inField.Count > 0 ? string.Join(",", inField) : "no")}; key-value={(inKv.Count > 0 ? string.Join(",", inKv) : "no")}; in text={(inText ? "yes" : "no")}");
        Score($"{label} in text", inText);
        Score($"{label} as key-value", inKv.Count > 0);
        Score($"{label} as prebuilt field", inField.Count > 0);
    }

    // Line items
    var items = doc.Fields.TryGetValue("Items", out var itemsField) ? itemsField.ValueList : null;
    Console.WriteLine($"  lines: expected={exp.Lines.Count} got={items?.Count ?? 0}");
    Score("line count", (items?.Count ?? 0) == exp.Lines.Count);
    if (items is not null)
    {
        var matched = 0;
        foreach (var want in exp.Lines)
        {
            var found = items.Any(i =>
            {
                var o = i.ValueDictionary;
                if (o is null) return false;
                var amt = o.TryGetValue("Amount", out var a) && a.ValueCurrency is { } c ? (decimal?)c.Amount : null;
                return amt is not null && amt == decimal.Parse(want.Amount, System.Globalization.CultureInfo.InvariantCulture);
            });
            if (found) matched++;
        }
        Console.WriteLine($"  line amounts matched: {matched}/{exp.Lines.Count}");
        Score("line amounts", matched == exp.Lines.Count);
        var withRate = items.Count(i => i.ValueDictionary is { } o && (o.ContainsKey("TaxRate") || o.ContainsKey("Tax")));
        Console.WriteLine($"  lines with tax rate/tax: {withRate}/{items.Count}");
    }
    var taxDetails = doc.Fields.TryGetValue("TaxDetails", out var td) ? td.ValueList?.Count ?? 0 : 0;
    Console.WriteLine($"  vat summary rows: expected={exp.Vat.Count} got={taxDetails}");
    Score("vat summary rows", taxDetails == exp.Vat.Count);
}

Console.WriteLine();
Console.WriteLine("=== Coverage summary (invoices where the field was correctly found) ===");
foreach (var (name, (hit, total)) in tally.OrderBy(t => t.Key))
    Console.WriteLine($"  {name,-28} {hit}/{total}");
Console.WriteLine($"Raw dumps written to: {outDir}");

static string Norm(string? s) =>
    new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
static string Digits(string? s) => new string((s ?? "").Where(char.IsDigit).ToArray());
static decimal? Money(string? s)
{
    if (string.IsNullOrWhiteSpace(s)) return null;
    var t = new string(s.Where(c => char.IsDigit(c) || c is ',' or '.' or '-').ToArray()).Replace(',', '.');
    return decimal.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
}

Dictionary<string, string> ParseArgs(string[] a)
{
    var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < a.Length - 1; i++)
        if (a[i].StartsWith("--")) d[a[i][2..]] = a[++i];
    return d;
}
string Get(string key) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v)
        ? v : throw new ArgumentException($"Missing required argument --{key}");
string GetOpt(string key, string fallback) =>
    parsed.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;

record ExpectedLine(string Description, string Quantity, string UnitPrice, string VatRate, string Amount);
record ExpectedVat(string Base, string Amount);
record Expected(
    string File, string SupplierName, string SupplierOrgNumber, string SupplierVatNumber, string InvoiceNumber,
    string InvoiceDate, string DueDate, string CustomerName, string Currency, string? Bankgiro, string? Plusgiro,
    string? Ocr, string SubTotal, Dictionary<string, ExpectedVat> Vat, string Total, string ExpectedOutcome,
    List<ExpectedLine> Lines);
