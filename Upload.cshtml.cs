using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class UploadModel : PageModel
{
    private readonly Хранилище _х;
    public UploadModel(Хранилище х) => _х = х;

    private static readonly string[] РазрешённыеАрхивы = { ".zip", ".rar", ".7z" };
    private static readonly string[] РазрешённыеКартинки = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

    [BindProperty] public string Название { get; set; } = "";
    [BindProperty] public string Автор { get; set; } = "";
    [BindProperty] public string Описание { get; set; } = "";
    [BindProperty] public string ТегиСтрока { get; set; } = "";
    [BindProperty] public decimal Цена { get; set; }
    [BindProperty] public IFormFile? Файл { get; set; }
    [BindProperty] public IFormFile? Картинка { get; set; }
    [BindProperty] public IFormFile? КартинкаВнутри { get; set; }
    [BindProperty] public string? Ловушка { get; set; }

    public bool Отправлено { get; private set; }
    public string? Ошибка { get; private set; }
    public Порт? НовыйПорт { get; private set; }

    // Загружать порты может только админ (владелец сайта).
    public IActionResult OnGet()
    {
        if (!Админ.Вход(HttpContext, _х)) return RedirectToPage("/Admin");
        Цена = _х.Настройки.ЦенаПоУмолчанию;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Админ.Вход(HttpContext, _х)) return RedirectToPage("/Admin");
        if (!string.IsNullOrWhiteSpace(Ловушка)) return Page(); // бот: молча ничего не делаем

        // Если сорвалось на середине (кончилось место, не записался файл) — показываем причину
        // на странице и подчищаем недописанные файлы, а не отдаём немую 500.
        var записанные = new List<string>();
        try
        {
            return await РазобратьЗагрузку(записанные);
        }
        catch (Exception ex)
        {
            Console.WriteLine("ОШИБКА ЗАГРУЗКИ ПОРТА: " + ex);
            foreach (var путь in записанные)
            {
                try { if (System.IO.File.Exists(путь)) System.IO.File.Delete(путь); } catch { }
            }
            Ошибка = $"Не получилось загрузить порт: {ex.GetType().Name} — {ex.Message}";
            return Page();
        }
    }

    private async Task<IActionResult> РазобратьЗагрузку(List<string> записанные)
    {
        if (string.IsNullOrWhiteSpace(Название) || Название.Trim().Length < 2)
        { Ошибка = "Укажи название порта"; return Page(); }
        if (string.IsNullOrWhiteSpace(Автор))
        { Ошибка = "Укажи автора (свой ник)"; return Page(); }
        if (Файл is null || Файл.Length == 0)
        { Ошибка = "Прикрепи архив с банком (.zip, .rar, .7z)"; return Page(); }

        var расш = Path.GetExtension(Файл.FileName).ToLowerInvariant();
        if (!РазрешённыеАрхивы.Contains(расш))
        { Ошибка = "Архив должен быть .zip, .rar или .7z"; return Page(); }

        var макс = _х.Настройки.МаксРазмерФайлаМБ * 1024 * 1024;
        if (Файл.Length > макс)
        { Ошибка = $"Файл больше {_х.Настройки.МаксРазмерФайлаМБ} МБ"; return Page(); }

        if (Цена < 0) { Ошибка = "Цена не может быть отрицательной"; return Page(); }
        if (Цена == 0) Цена = _х.Настройки.ЦенаПоУмолчанию;

        var ид = _х.СвободныйИд(Название);
        var имяФайла = ид + расш;
        var путьФайла = Path.Combine(_х.ПапкаФайлов, имяФайла);
        записанные.Add(путьФайла);
        await using (var поток = System.IO.File.Create(путьФайла))
            await Файл.CopyToAsync(поток);
        _х.СинхронизироватьАрхив(имяФайла);

        var имяКартинки = "";
        if (Картинка is not null && Картинка.Length > 0)
        {
            var imgРасш = Path.GetExtension(Картинка.FileName).ToLowerInvariant();
            if (РазрешённыеКартинки.Contains(imgРасш))
            {
                имяКартинки = ид + imgРасш;
                записанные.Add(Path.Combine(_х.ПапкаКартинок, имяКартинки));
                await using var поток = System.IO.File.Create(Path.Combine(_х.ПапкаКартинок, имяКартинки));
                await Картинка.CopyToAsync(поток);
                _х.СинхронизироватьКартинку(имяКартинки);
            }
        }

        var имяКартинкиВнутри = "";
        if (КартинкаВнутри is not null && КартинкаВнутри.Length > 0)
        {
            var imgРасш = Path.GetExtension(КартинкаВнутри.FileName).ToLowerInvariant();
            if (РазрешённыеКартинки.Contains(imgРасш))
            {
                имяКартинкиВнутри = ид + "-внутри" + imgРасш;
                записанные.Add(Path.Combine(_х.ПапкаКартинок, имяКартинкиВнутри));
                await using var поток = System.IO.File.Create(Path.Combine(_х.ПапкаКартинок, имяКартинкиВнутри));
                await КартинкаВнутри.CopyToAsync(поток);
                _х.СинхронизироватьКартинку(имяКартинкиВнутри);
            }
        }

        var теги = ТегиСтрока
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(т => т.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        НовыйПорт = new Порт
        {
            Ид = ид,
            Название = Название.Trim(),
            Автор = Автор.Trim(),
            Описание = Описание.Trim(),
            Теги = теги,
            Файл = имяФайла,
            Картинка = имяКартинки,
            КартинкаВнутри = имяКартинкиВнутри,
            Размер = Файл.Length,
            Цена = Цена,
            Добавлен = DateTime.Now,
            Опубликован = !_х.Настройки.Модерация,
        };
        _х.ДобавитьПорт(НовыйПорт);
        Отправлено = true;
        return Page();
    }
}
