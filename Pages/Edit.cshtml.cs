using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

/// <summary>Редактирование карточки порта (только для админа).</summary>
public class EditModel : PageModel
{
    private readonly Хранилище _х;
    public EditModel(Хранилище х) => _х = х;

    private static readonly string[] РазрешённыеАрхивы = { ".zip", ".rar", ".7z" };
    private static readonly string[] РазрешённыеКартинки = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

    public Порт? Порт { get; private set; }

    [BindProperty] public string Название { get; set; } = "";
    [BindProperty] public string Автор { get; set; } = "";
    [BindProperty] public string Описание { get; set; } = "";
    [BindProperty] public string ТегиСтрока { get; set; } = "";
    [BindProperty] public decimal Цена { get; set; }
    [BindProperty] public bool Опубликован { get; set; }
    [BindProperty] public bool УбратьКартинку { get; set; }
    [BindProperty] public bool УбратьКартинкуВнутри { get; set; }
    [BindProperty] public IFormFile? Картинка { get; set; }
    [BindProperty] public IFormFile? КартинкаВнутри { get; set; }
    [BindProperty] public IFormFile? НовыйФайл { get; set; }

    public string? Ошибка { get; private set; }

    public IActionResult OnGet(string ид)
    {
        if (!Админ.Вход(HttpContext, _х)) return RedirectToPage("/Admin");
        Порт = _х.НайтиПорт(ид);
        if (Порт is null) return NotFound();

        Название = Порт.Название;
        Автор = Порт.Автор;
        Описание = Порт.Описание;
        ТегиСтрока = string.Join(", ", Порт.Теги);
        Цена = Порт.Цена;
        Опубликован = Порт.Опубликован;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string ид)
    {
        if (!Админ.Вход(HttpContext, _х)) return RedirectToPage("/Admin");
        Порт = _х.НайтиПорт(ид);
        if (Порт is null) return NotFound();

        if (string.IsNullOrWhiteSpace(Название)) { Ошибка = "Название не может быть пустым"; return Page(); }
        if (string.IsNullOrWhiteSpace(Автор)) { Ошибка = "Укажи автора"; return Page(); }
        if (Цена < 0) { Ошибка = "Цена не может быть отрицательной"; return Page(); }

        var картинка = Порт.Картинка;
        if (Картинка is not null && Картинка.Length > 0)
        {
            var расш = Path.GetExtension(Картинка.FileName).ToLowerInvariant();
            if (!РазрешённыеКартинки.Contains(расш))
            { Ошибка = "Картинка: .png, .jpg, .jpeg, .webp или .gif"; return Page(); }
            картинка = ид + расш;
            await using (var поток = System.IO.File.Create(Path.Combine(_х.ПапкаКартинок, картинка)))
                await Картинка.CopyToAsync(поток);
            _х.СинхронизироватьКартинку(картинка);
        }
        if (УбратьКартинку) картинка = "";

        var картинкаВнутри = Порт.КартинкаВнутри;
        if (КартинкаВнутри is not null && КартинкаВнутри.Length > 0)
        {
            var расш = Path.GetExtension(КартинкаВнутри.FileName).ToLowerInvariant();
            if (!РазрешённыеКартинки.Contains(расш))
            { Ошибка = "Картинка внутри: .png, .jpg, .jpeg, .webp или .gif"; return Page(); }
            картинкаВнутри = ид + "-внутри" + расш;
            await using (var поток = System.IO.File.Create(Path.Combine(_х.ПапкаКартинок, картинкаВнутри)))
                await КартинкаВнутри.CopyToAsync(поток);
            _х.СинхронизироватьКартинку(картинкаВнутри);
        }
        if (УбратьКартинкуВнутри) картинкаВнутри = "";

        var файл = Порт.Файл;
        var размер = Порт.Размер;
        if (НовыйФайл is not null && НовыйФайл.Length > 0)
        {
            var расш = Path.GetExtension(НовыйФайл.FileName).ToLowerInvariant();
            if (!РазрешённыеАрхивы.Contains(расш))
            { Ошибка = "Архив должен быть .zip, .rar или .7z"; return Page(); }
            var макс = _х.Настройки.МаксРазмерФайлаМБ * 1024 * 1024;
            if (НовыйФайл.Length > макс)
            { Ошибка = $"Файл больше {_х.Настройки.МаксРазмерФайлаМБ} МБ"; return Page(); }
            файл = ид + расш;
            await using (var поток = System.IO.File.Create(Path.Combine(_х.ПапкаФайлов, файл)))
                await НовыйФайл.CopyToAsync(поток);
            размер = НовыйФайл.Length;
            _х.СинхронизироватьАрхив(файл);
        }

        var теги = ТегиСтрока
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(т => т.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        _х.ИзменитьПорт(ид, п =>
        {
            п.Название = Название.Trim();
            п.Автор = Автор.Trim();
            п.Описание = Описание.Trim();
            п.Теги = теги;
            п.Цена = Цена;
            п.Опубликован = Опубликован;
            п.Картинка = картинка;
            п.КартинкаВнутри = картинкаВнутри;
            п.Файл = файл;
            п.Размер = размер;
        });

        return RedirectToPage("/Port", new { ид });
    }
}
