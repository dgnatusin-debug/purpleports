using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class SupportModel : PageModel
{
    private readonly Хранилище _х;
    public SupportModel(Хранилище х) => _х = х;

    [BindProperty] public decimal Сумма { get; set; }
    [BindProperty] public string Валюта { get; set; } = "RUB";
    [BindProperty] public string Имя { get; set; } = "";
    [BindProperty] public string Сообщение { get; set; } = "";
    [BindProperty] public string? Ловушка { get; set; }

    public bool Отправлено { get; private set; }
    public string? Ошибка { get; private set; }
    public decimal СуммаВРублях { get; private set; }

    public void OnGet() { }

    public void OnPost()
    {
        if (!string.IsNullOrWhiteSpace(Ловушка)) return;
        if (Сумма <= 0)
        {
            Ошибка = "Впиши сумму — сколько хочешь поддержать";
            return;
        }
        if (Сумма > 1_000_000)
        {
            Ошибка = "Слишком много, так не бывает 🙂";
            return;
        }

        var валюта = Валюта == "USD" ? "USD" : "RUB";
        var рубли = валюта == "USD"
            ? Math.Round(Сумма * _х.Настройки.КурсДоллара, 2)
            : Math.Round(Сумма, 2);
        СуммаВРублях = рубли;

        _х.ДобавитьДонат(new Донат
        {
            Имя = Имя.Trim(),
            Сумма = Сумма,
            Валюта = валюта,
            СуммаРуб = рубли,
            Сообщение = Сообщение.Trim(),
            Дата = DateTime.Now,
        });
        Отправлено = true;
    }
}
