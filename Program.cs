using System.Text;
using Microsoft.AspNetCore.Http.Features;
using Porty;

var builder = WebApplication.CreateBuilder(args);

// На хостингах (Render, Railway, Heroku…) адрес задаётся переменной PORT
var портХоста = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(портХоста))
    builder.WebHost.UseUrls($"http://0.0.0.0:{портХоста}");

builder.Services.AddRazorPages();
builder.Services.AddSingleton<Хранилище>();

// Большие архивы портов (до 2 ГБ на запрос)
const long ПределЗапроса = 2L * 1024 * 1024 * 1024;
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = ПределЗапроса);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = ПределЗапроса);

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "хранилище"));
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "картинки"));

app.UseStaticFiles();
app.MapRazorPages();

// Отдача файла — только по ключу, который выдаётся после оплаты
app.MapGet("/файл/{ид}", (string ид, string? ключ, Хранилище х) =>
{
    var п = х.НайтиПорт(ид);
    if (п is null || !п.Опубликован || string.IsNullOrEmpty(п.Файл)) return Results.NotFound("Порт не найден");
    if (!х.ДоступОплачен(ид, ключ))
        return Results.Redirect("/" + Uri.EscapeDataString("купить") + "/" + Uri.EscapeDataString(ид));

    var путь = Path.Combine(х.ПапкаФайлов, п.Файл);
    if (!File.Exists(путь)) return Results.NotFound("Файл пропал с диска");

    х.ЗаписатьСкачивание(ид);
    var имя = п.Название + Path.GetExtension(п.Файл);
    return Results.File(путь, "application/octet-stream", имя, enableRangeProcessing: true);
});

app.MapGet("/robots.txt", (HttpContext ctx, Хранилище х) =>
{
    var адрес = х.АдресСайта(ctx);
    var текст =
        "User-agent: *\n" +
        "Allow: /\n" +
        "Disallow: /админ\n" +
        "Disallow: /файл/\n" +
        "\n" +
        $"Sitemap: {адрес}/sitemap.xml\n";
    return Results.Text(текст, "text/plain; charset=utf-8");
});

app.MapGet("/sitemap.xml", (HttpContext ctx, Хранилище х) =>
{
    var адрес = х.АдресСайта(ctx);
    var sb = new StringBuilder();
    sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
    sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
    sb.Append($"  <url><loc>{адрес}/</loc><changefreq>daily</changefreq><priority>1.0</priority></url>\n");
    sb.Append($"  <url><loc>{адрес}/загрузить</loc><changefreq>monthly</changefreq><priority>0.5</priority></url>\n");
    sb.Append($"  <url><loc>{адрес}/заказать</loc><changefreq>monthly</changefreq><priority>0.5</priority></url>\n");
    sb.Append($"  <url><loc>{адрес}/подержать</loc><changefreq>monthly</changefreq><priority>0.4</priority></url>\n");
    foreach (var п in х.Видимые())
    {
        sb.Append($"  <url><loc>{адрес}/порт/{Uri.EscapeDataString(п.Ид)}</loc>");
        sb.Append($"<lastmod>{п.Добавлен:yyyy-MM-dd}</lastmod><priority>0.8</priority></url>\n");
    }
    sb.Append("</urlset>\n");
    return Results.Text(sb.ToString(), "application/xml; charset=utf-8");
});

app.Run();
