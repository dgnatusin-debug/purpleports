using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class AdminModel : PageModel
{
    private readonly Хранилище _х;
    public AdminModel(Хранилище х) => _х = х;

    public bool Вход { get; private set; }
    public string? Ошибка { get; private set; }

    public bool ГитхабВключен => _х.Гитхаб.Включена;
    public string? ГитхабСохранено => _х.Гитхаб.ПоследнееСохранение;
    public string? ГитхабОшибка => _х.Гитхаб.ПоследняяОшибка;

    [BindProperty] public string Пароль { get; set; } = "";
    [BindProperty] public string НазваниеСайта { get; set; } = "";
    [BindProperty] public string Подзаголовок { get; set; } = "";
    [BindProperty] public string ОписаниеСайта { get; set; } = "";
    [BindProperty] public string ТекстДоната { get; set; } = "";
    [BindProperty] public string ТекстЗаказа { get; set; } = "";
    [BindProperty] public string СсылкаНаЛичку { get; set; } = "";
    [BindProperty] public decimal ЦенаПоУмолчанию { get; set; }
    [BindProperty] public decimal КурсДоллара { get; set; }
    [BindProperty] public string АдресСайта { get; set; } = "";
    [BindProperty] public long МаксРазмерФайлаМБ { get; set; }
    [BindProperty] public bool Модерация { get; set; }
    [BindProperty] public string? НовыйПароль { get; set; }

    private bool ПроверкаВхода() => Админ.Вход(HttpContext, _х);

    private void ЗаполнитьФорму()
    {
        var н = _х.Настройки;
        НазваниеСайта = н.НазваниеСайта;
        Подзаголовок = н.Подзаголовок;
        ОписаниеСайта = н.ОписаниеСайта;
        ТекстДоната = н.ТекстДоната;
        ТекстЗаказа = н.ТекстЗаказа;
        СсылкаНаЛичку = н.СсылкаНаЛичку;
        ЦенаПоУмолчанию = н.ЦенаПоУмолчанию;
        КурсДоллара = н.КурсДоллара;
        АдресСайта = н.АдресСайта;
        МаксРазмерФайлаМБ = н.МаксРазмерФайлаМБ;
        Модерация = н.Модерация;
    }

    public void OnGet()
    {
        Вход = ПроверкаВхода();
        if (Вход) ЗаполнитьФорму();
    }

    public IActionResult OnPostВойти()
    {
        if (Пароль == _х.Настройки.ПарольАдмина)
        {
            Response.Cookies.Append(Админ.Кука, Админ.Хэш(Пароль), new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                MaxAge = TimeSpan.FromDays(90),
            });
            return RedirectToPage();
        }
        Ошибка = "Неверный пароль";
        return Page();
    }

    public IActionResult OnPostВыйти()
    {
        Response.Cookies.Delete(Админ.Кука);
        return RedirectToPage();
    }

    public IActionResult OnPostСкрыть(string ид)
    {
        if (!ПроверкаВхода()) return RedirectToPage();
        _х.Скрыть(ид, true);
        return RedirectToPage();
    }

    public IActionResult OnPostПоказать(string ид)
    {
        if (!ПроверкаВхода()) return RedirectToPage();
        _х.Скрыть(ид, false);
        return RedirectToPage();
    }

    public IActionResult OnPostВКорзину(string ид)
    {
        if (!ПроверкаВхода()) return RedirectToPage();
        _х.ВКорзину(ид);
        return RedirectToPage();
    }

    public IActionResult OnPostВернуть(string ид)
    {
        if (!ПроверкаВхода()) return RedirectToPage();
        _х.ВернутьИзКорзины(ид);
        return RedirectToPage();
    }

    public IActionResult OnPostСохранить()
    {
        if (!ПроверкаВхода()) return RedirectToPage();
        var н = _х.Настройки;
        н.НазваниеСайта = (НазваниеСайта ?? "").Trim();
        н.Подзаголовок = (Подзаголовок ?? "").Trim();
        н.ОписаниеСайта = (ОписаниеСайта ?? "").Trim();
        н.ТекстДоната = (ТекстДоната ?? "").Trim();
        н.ТекстЗаказа = (ТекстЗаказа ?? "").Trim();
        н.СсылкаНаЛичку = (СсылкаНаЛичку ?? "").Trim();
        if (ЦенаПоУмолчанию >= 0) н.ЦенаПоУмолчанию = ЦенаПоУмолчанию;
        if (КурсДоллара > 0) н.КурсДоллара = КурсДоллара;
        н.АдресСайта = (АдресСайта ?? "").Trim();
        if (МаксРазмерФайлаМБ > 0) н.МаксРазмерФайлаМБ = МаксРазмерФайлаМБ;
        н.Модерация = Модерация;
        if (!string.IsNullOrWhiteSpace(НовыйПароль)) н.ПарольАдмина = НовыйПароль.Trim();
        _х.Сохранить();
        return RedirectToPage();
    }
}
