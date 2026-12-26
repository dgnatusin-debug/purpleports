using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Porty;

public class Порт
{
    public string Ид { get; set; } = "";
    public string Название { get; set; } = "";
    public string Автор { get; set; } = "";
    public string Описание { get; set; } = "";
    public List<string> Теги { get; set; } = new();
    public string Файл { get; set; } = "";
    public string Картинка { get; set; } = "";
    /// <summary>Картинка для страницы порта (внутри карточки). Если пусто — показывается Картинка.</summary>
    public string КартинкаВнутри { get; set; } = "";
    public long Размер { get; set; }
    public decimal Цена { get; set; } = 150;
    public DateTime Добавлен { get; set; }
    public int Скачивания { get; set; }
    public bool Опубликован { get; set; } = true;
    public bool ВКорзине { get; set; }
}

public class Оплата
{
    public string Ключ { get; set; } = "";
    public string ИдПорта { get; set; } = "";
    /// <summary>Сколько заплатили в выбранной валюте.</summary>
    public decimal Сумма { get; set; }
    public string Валюта { get; set; } = "RUB";
    /// <summary>Сколько это в рублях (по курсу из настроек).</summary>
    public decimal СуммаРуб { get; set; }
    public DateTime Дата { get; set; }
    public bool Демо { get; set; } = true;
}

public class Донат
{
    public string Имя { get; set; } = "";
    public decimal Сумма { get; set; }
    public string Валюта { get; set; } = "RUB";
    public decimal СуммаРуб { get; set; }
    public string Сообщение { get; set; } = "";
    public DateTime Дата { get; set; }
}

public class Настройки
{
    public string НазваниеСайта { get; set; } = "PurplePorts";
    public string Подзаголовок { get; set; } = "Каталог портов голосовых банков UTAU и Synthesizer V";
    public string ОписаниеСайта { get; set; } = "Готовые порты голосовых банков для UTAU и Synthesizer V. Скачивание за небольшую плату, заказ нового порта — в личку автору.";
    public string ПарольАдмина { get; set; } = "";
    public string ТекстДоната { get; set; } = "Сайт и порты живут на голом энтузиазме. Если портал помог — подержи автора, сумму выбираешь сам.";
    public string ТекстЗаказа { get; set; } = "Нужен порт любого банка для UTAU или Synthesizer V? Напиши в личку — обсудим цену и сроки.";
    /// <summary>Куда ведёт кнопка «Заказать порт» — например https://t.me/твой_ник</summary>
    public string СсылкаНаЛичку { get; set; } = "";
    public decimal ЦенаПоУмолчанию { get; set; } = 150;
    /// <summary>Курс доллара: сколько рублей в одном долларе. Донат в $ пересчитывается в рубли по нему.</summary>
    public decimal КурсДоллара { get; set; } = 90;
    public string АдресСайта { get; set; } = "";
    public long МаксРазмерФайлаМБ { get; set; } = 1024;
    public bool Модерация { get; set; } = false;
}

public sealed class Хранилище
{
    private readonly object _блок = new();
    private static readonly JsonSerializerOptions Опции = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _файлПортов;
    private readonly string _файлОплат;
    private readonly string _файлДонатов;
    private readonly string _файлНастроек;

    /// <summary>Приватная папка с архивами — наружу раздаётся только через /файл/{ид}?ключ=…</summary>
    public string ПапкаФайлов { get; }
    /// <summary>Публичная папка с превью (wwwroot/картинки).</summary>
    public string ПапкаКартинок { get; }

    public List<Порт> Порты { get; private set; } = new();
    public List<Оплата> Оплаты { get; private set; } = new();
    public List<Донат> Донаты { get; private set; } = new();
    public Настройки Настройки { get; private set; } = new();

    /// <summary>Автосохранение в GitHub (включено, если задан GITHUB_TOKEN).</summary>
    public GitHubСинхронизация Гитхаб { get; }

    private readonly Dictionary<string, string> _отправленоВГитхаб = new();

    public Хранилище(IHostEnvironment env)
    {
        var корень = env.ContentRootPath;
        var папкаДанных = Path.Combine(корень, "данные");
        _файлПортов = Path.Combine(папкаДанных, "порты.json");
        _файлОплат = Path.Combine(папкаДанных, "оплаты.json");
        _файлДонатов = Path.Combine(папкаДанных, "донаты.json");
        _файлНастроек = Path.Combine(папкаДанных, "настройки.json");
        ПапкаФайлов = Path.Combine(корень, "хранилище");
        ПапкаКартинок = Path.Combine(корень, "wwwroot", "картинки");

        Directory.CreateDirectory(папкаДанных);
        Directory.CreateDirectory(ПапкаФайлов);
        Directory.CreateDirectory(ПапкаКартинок);
        Гитхаб = new GitHubСинхронизация();
        ПодтянутьИзGitHub();
        Загрузить();
    }

    private void Загрузить()
    {
        if (File.Exists(_файлПортов))
            Порты = JsonSerializer.Deserialize<List<Порт>>(File.ReadAllText(_файлПортов), Опции) ?? new();
        if (File.Exists(_файлОплат))
            Оплаты = JsonSerializer.Deserialize<List<Оплата>>(File.ReadAllText(_файлОплат), Опции) ?? new();
        if (File.Exists(_файлДонатов))
            Донаты = JsonSerializer.Deserialize<List<Донат>>(File.ReadAllText(_файлДонатов), Опции) ?? new();
        if (File.Exists(_файлНастроек))
            Настройки = JsonSerializer.Deserialize<Настройки>(File.ReadAllText(_файлНастроек), Опции) ?? new();

        // Пароль администратора можно зафиксировать переменной окружения.
        // Нужно на хостинге, где файлы между перезапусками не сохраняются (например, Render free).
        var парольИзПеременной = Environment.GetEnvironmentVariable("PORTY_ADMIN_PASSWORD");
        if (!string.IsNullOrWhiteSpace(парольИзПеременной))
            Настройки.ПарольАдмина = парольИзПеременной.Trim();

        if (string.IsNullOrWhiteSpace(Настройки.ПарольАдмина))
        {
            Настройки.ПарольАдмина = СлучайныйПароль(10);
            Сохранить();
            Console.WriteLine();
            Console.WriteLine("  Вход в админку: /админ");
            Console.WriteLine($"  Пароль администратора: {Настройки.ПарольАдмина}  (смени его в админке!)");
            Console.WriteLine();
        }
    }

    private static string СлучайныйПароль(int длина)
    {
        const string алфавит = "abcdefghjkmnpqrstuvwxyz23456789";
        var р = new Random();
        return new string(Enumerable.Range(0, длина).Select(_ => алфавит[р.Next(алфавит.Length)]).ToArray());
    }

    public void Сохранить()
    {
        lock (_блок)
        {
            var тПорты = JsonSerializer.Serialize(Порты, Опции);
            var тОплаты = JsonSerializer.Serialize(Оплаты, Опции);
            var тДонаты = JsonSerializer.Serialize(Донаты, Опции);
            var тНастройки = JsonSerializer.Serialize(Настройки, Опции);

            File.WriteAllText(_файлПортов, тПорты);
            File.WriteAllText(_файлОплат, тОплаты);
            File.WriteAllText(_файлДонатов, тДонаты);
            File.WriteAllText(_файлНастроек, тНастройки);

            // Автосохранение в GitHub — чтобы данные выживали перезапуск бесплатного Render.
            if (Гитхаб.Включена)
            {
                // Пароль в репозиторий не пишем (он задаётся переменной PORTY_ADMIN_PASSWORD).
                var н = JsonSerializer.Deserialize<Настройки>(тНастройки, Опции)!;
                н.ПарольАдмина = "";
                var тНастройкиБезПароля = JsonSerializer.Serialize(н, Опции);

                ОтправитьЕслиНовое("данные/порты.json", тПорты, "Сайт: порты");
                ОтправитьЕслиНовое("данные/оплаты.json", тОплаты, "Сайт: оплаты");
                ОтправитьЕслиНовое("данные/донаты.json", тДонаты, "Сайт: донаты");
                ОтправитьЕслиНовое("данные/настройки.json", тНастройкиБезПароля, "Сайт: настройки");
            }
        }
    }

    private void ОтправитьЕслиНовое(string путь, string текст, string сообщение)
    {
        if (_отправленоВГитхаб.TryGetValue(путь, out var было) && было == текст) return;
        if (Гитхаб.Отправить(путь, Encoding.UTF8.GetBytes(текст), сообщение))
            _отправленоВГитхаб[путь] = текст;
    }

    /// <summary>Подтянуть данные из GitHub при старте — после перезапуска контейнера на Render.</summary>
    private void ПодтянутьИзGitHub()
    {
        if (!Гитхаб.Включена) return;
        try
        {
            СкачатьВ("данные/порты.json", _файлПортов);
            СкачатьВ("данные/оплаты.json", _файлОплат);
            СкачатьВ("данные/донаты.json", _файлДонатов);
            СкачатьВ("данные/настройки.json", _файлНастроек);

            foreach (var имя in Гитхаб.СписокФайлов("wwwroot/картинки"))
            {
                var данные = Гитхаб.Скачать("wwwroot/картинки/" + имя);
                if (данные is null || данные.Length == 0) continue;
                var местный = Path.Combine(ПапкаКартинок, имя);
                if (!File.Exists(местный) || !File.ReadAllBytes(местный).SequenceEqual(данные))
                    File.WriteAllBytes(местный, данные);
            }
        }
        catch { /* синхронизация не должна ронять запуск */ }
    }

    private void СкачатьВ(string путьВРепо, string файл)
    {
        var данные = Гитхаб.Скачать(путьВРепо);
        if (данные is not null && данные.Length > 0) File.WriteAllBytes(файл, данные);
    }

    /// <summary>После сохранения картинки в wwwroot/картинки — отправить её в GitHub.</summary>
    public void СинхронизироватьКартинку(string имя)
    {
        if (!Гитхаб.Включена || string.IsNullOrEmpty(имя)) return;
        try
        {
            var путь = Path.Combine(ПапкаКартинок, имя);
            if (File.Exists(путь))
                Гитхаб.Отправить("wwwroot/картинки/" + имя, File.ReadAllBytes(путь), "Сайт: картинка " + имя);
        }
        catch { /* синхронизация не должна ломать сохранение */ }
    }

    /// <summary>После загрузки архива — отправить его в GitHub, если он не слишком большой (до 40 МБ).</summary>
    public void СинхронизироватьАрхив(string имя)
    {
        if (!Гитхаб.Включена || string.IsNullOrEmpty(имя)) return;
        try
        {
            var путь = Path.Combine(ПапкаФайлов, имя);
            if (!File.Exists(путь)) return;
            if (new FileInfo(путь).Length > 40L * 1024 * 1024) return; // GitHub через API больше не примет
            Гитхаб.Отправить("хранилище/" + имя, File.ReadAllBytes(путь), "Сайт: архив " + имя);
        }
        catch { }
    }

    // ---------- порты ----------

    public List<Порт> Видимые(string? поиск = null, string? тег = null, string? сортировка = null)
    {
        lock (_блок)
        {
            IEnumerable<Порт> q = Порты.Where(п => !п.ВКорзине && п.Опубликован);
            if (!string.IsNullOrWhiteSpace(поиск))
            {
                var с = поиск.Trim().ToLowerInvariant();
                q = q.Where(п => п.Название.ToLowerInvariant().Contains(с)
                               || п.Автор.ToLowerInvariant().Contains(с)
                               || п.Описание.ToLowerInvariant().Contains(с)
                               || п.Теги.Any(т => т.ToLowerInvariant().Contains(с)));
            }
            if (!string.IsNullOrWhiteSpace(тег))
                q = q.Where(п => п.Теги.Any(т => т.Equals(тег, StringComparison.OrdinalIgnoreCase)));

            q = сортировка switch
            {
                "скачивания" => q.OrderByDescending(п => п.Скачивания).ThenByDescending(п => п.Добавлен),
                "название" => q.OrderBy(п => п.Название),
                "цена" => q.OrderBy(п => п.Цена),
                _ => q.OrderByDescending(п => п.Добавлен),
            };
            return q.ToList();
        }
    }

    public Порт? НайтиПорт(string ид)
    {
        lock (_блок)
            return Порты.FirstOrDefault(п => п.Ид == ид && !п.ВКорзине);
    }

    public List<Порт> ВсеПорты()
    {
        lock (_блок)
            return Порты.Where(п => !п.ВКорзине).OrderByDescending(п => п.Добавлен).ToList();
    }

    public List<string> ВсеТеги()
    {
        lock (_блок)
            return Порты.Where(п => !п.ВКорзине && п.Опубликован)
                        .SelectMany(п => п.Теги)
                        .GroupBy(т => т, StringComparer.OrdinalIgnoreCase)
                        .Select(г => г.Key)
                        .OrderBy(т => т)
                        .ToList();
    }

    public static string Слаг(string название)
    {
        var с = название.Trim().ToLowerInvariant();
        с = Regex.Replace(с, @"[^\p{L}\p{Nd}]+", "-");
        с = Regex.Replace(с, "-{2,}", "-").Trim('-');
        if (с.Length > 60) с = с[..60].Trim('-');
        return с.Length == 0 ? "порт" : с;
    }

    public string СвободныйИд(string название)
    {
        lock (_блок)
        {
            var базовый = Слаг(название);
            var ид = базовый;
            var н = 2;
            while (Порты.Any(п => п.Ид == ид)) ид = $"{базовый}-{н++}";
            return ид;
        }
    }

    public Порт ДобавитьПорт(Порт п)
    {
        lock (_блок)
        {
            Порты.Add(п);
            Сохранить();
        }
        return п;
    }

    /// <summary>Изменить существующий порт (карточку) и сохранить.</summary>
    public Порт? ИзменитьПорт(string ид, Action<Порт> изменить)
    {
        lock (_блок)
        {
            var п = Порты.FirstOrDefault(x => x.Ид == ид);
            if (п is null) return null;
            изменить(п);
            Сохранить();
            return п;
        }
    }

    public void Скрыть(string ид, bool скрыть)
    {
        lock (_блок)
        {
            var п = Порты.FirstOrDefault(x => x.Ид == ид);
            if (п is null) return;
            п.Опубликован = !скрыть;
            Сохранить();
        }
    }

    public void ВКорзину(string ид)
    {
        lock (_блок)
        {
            var п = Порты.FirstOrDefault(x => x.Ид == ид);
            if (п is null) return;
            п.ВКорзине = true;
            Сохранить();
        }
    }

    public void ВернутьИзКорзины(string ид)
    {
        lock (_блок)
        {
            var п = Порты.FirstOrDefault(x => x.Ид == ид);
            if (п is null) return;
            п.ВКорзине = false;
            Сохранить();
        }
    }

    // ---------- оплата и скачивание ----------

    /// <summary>Создаёт запись об оплате (в рублях или долларах — всё сводится к рублям) и возвращает её ключ доступа.</summary>
    public Оплата Оплатить(string идПорта, decimal суммаРуб, string? валюта = "RUB")
    {
        var валютаОплаты = валюта == "USD" ? "USD" : "RUB";
        var курс = Настройки.КурсДоллара > 0 ? Настройки.КурсДоллара : 90;
        var суммаВВалюте = валютаОплаты == "USD"
            ? Math.Round(суммаРуб / курс, 2)
            : Math.Round(суммаРуб, 2);
        var оп = new Оплата
        {
            Ключ = Guid.NewGuid().ToString("N"),
            ИдПорта = идПорта,
            Сумма = суммаВВалюте,
            Валюта = валютаОплаты,
            СуммаРуб = Math.Round(суммаРуб, 2),
            Дата = DateTime.Now,
            Демо = true,
        };
        lock (_блок)
        {
            Оплаты.Add(оп);
            Сохранить();
        }
        return оп;
    }

    public Оплата? НайтиОплату(string? ключ)
    {
        if (string.IsNullOrWhiteSpace(ключ)) return null;
        lock (_блок)
            return Оплаты.FirstOrDefault(о => о.Ключ == ключ);
    }

    /// <summary>Оплачен ли доступ к порту этим ключом.</summary>
    public bool ДоступОплачен(string идПорта, string? ключ)
    {
        var оп = НайтиОплату(ключ);
        return оп is not null && оп.ИдПорта == идПорта;
    }

    public void ЗаписатьСкачивание(string ид)
    {
        lock (_блок)
        {
            var п = Порты.FirstOrDefault(x => x.Ид == ид);
            if (п is null) return;
            п.Скачивания++;
            Сохранить();
        }
    }

    // ---------- донаты ----------

    public Донат ДобавитьДонат(Донат д)
    {
        lock (_блок)
        {
            Донаты.Add(д);
            Сохранить();
        }
        return д;
    }

    // ---------- сводка ----------

    public decimal СуммаОплат()
    {
        lock (_блок) return Оплаты.Sum(о => о.СуммаРуб);
    }

    public decimal СуммаДонатов()
    {
        lock (_блок) return Донаты.Sum(д => д.СуммаРуб);
    }

    /// <summary>Сколько всего «накапало» в рублях: оплаты портов + донаты.</summary>
    public decimal Касса() => СуммаОплат() + СуммаДонатов();

    public int ВсегоСкачиваний()
    {
        lock (_блок) return Порты.Where(п => !п.ВКорзине).Sum(п => п.Скачивания);
    }

    public string АдресСайта(HttpContext ctx)
    {
        if (!string.IsNullOrWhiteSpace(Настройки.АдресСайта)) return Настройки.АдресСайта.TrimEnd('/');
        return $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    }

    /// <summary>Ссылка на картинку с меткой версии — чтобы браузер не показывал старую после замены.</summary>
    public string КартинкаСсылка(string имя)
    {
        if (string.IsNullOrEmpty(имя)) return "";
        var путь = Path.Combine(ПапкаКартинок, имя);
        var версия = File.Exists(путь) ? File.GetLastWriteTimeUtc(путь).Ticks.ToString() : "0";
        return $"/картинки/{Uri.EscapeDataString(имя)}?v={версия}";
    }

    public static string ФорматРазмера(long байт)
    {
        if (байт >= 1L << 30) return $"{байт / (double)(1L << 30):0.##} ГБ";
        if (байт >= 1L << 20) return $"{байт / (double)(1L << 20):0.#} МБ";
        if (байт >= 1024) return $"{байт / 1024.0:0.#} КБ";
        return $"{байт} Б";
    }
}
