using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;

class CurrencyConverter
{
    // хранит курсы в памяти, полученные из API
    private static Dictionary<string, double> currencyRates = new Dictionary<string, double>();
    private static string baseCurrency = "USD"; // базовая валюта для получения курсов
    private static DateTime lastUpdate = DateTime.MinValue;
    private static bool useInternet = true;
    private static readonly HttpClient httpClient = new HttpClient();

    // словарь единиц измерения
    private static Dictionary<string, double> unitConversions = new Dictionary<string, double>
    {
        // Длина
        {"meter_to_kilometer", 0.001}, {"kilometer_to_meter", 1000},
        {"meter_to_centimeter", 100}, {"centimeter_to_meter", 0.01},
        {"inch_to_centimeter", 2.54}, {"centimeter_to_inch", 0.3937},
        {"mile_to_kilometer", 1.609}, {"kilometer_to_mile", 0.6214},
        
        // Вес
        {"kilogram_to_gram", 1000}, {"gram_to_kilogram", 0.001},
        {"kilogram_to_pound", 2.20462}, {"pound_to_kilogram", 0.453592},
        {"ounce_to_gram", 28.3495}, {"gram_to_ounce", 0.035274},
        
        // Объем
        {"liter_to_milliliter", 1000}, {"milliliter_to_liter", 0.001},
        {"gallon_to_liter", 3.78541}, {"liter_to_gallon", 0.264172},
        
        // Площадь
        {"squaremeter_to_squarekilometer", 0.000001}, {"squarekilometer_to_squaremeter", 1000000},
        {"squaremeter_to_hectare", 0.0001}, {"hectare_to_squaremeter", 10000}
    };

    static async Task Main()
    {
        Console.Title = "Currency and unit converter v2.0";
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
        Console.WriteLine("║             Currency and unit converter v2.0             ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
        Console.ResetColor();

        Console.WriteLine("\nПроверка подключения к Интернету...");
        useInternet = await CheckInternetConnection();

        if (useInternet)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Интернет доступен");
            Console.ResetColor();

            try
            {
                // загружаем начальные курсы при запуске
                await LoadInitialRates();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Не удалось загрузить курсы: {ex.Message}");
                Console.WriteLine(" Использовать ручной ввод курсов");
                Console.ResetColor();
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Интернет недоступен");
            Console.WriteLine(" Используйте ручной ввод курсов");
            Console.ResetColor();
        }

        while (true)
        {
            ShowMainMenu();

            if (!int.TryParse(Console.ReadLine(), out int choice))
            {
                ShowError("Неверный выбор");
                continue;
            }

            switch (choice)
            {
                case 1: await ConvertCurrencyAsync(); break;
                case 2: ConvertUnits(); break;
                case 3:
                    if (useInternet)
                        await UpdateRatesFromAPI();
                    else
                        ShowError("Интернет недоступен");
                    break;
                case 4: AddCustomCurrency(); break;
                case 5: ShowAvailableCurrencies(); break;
                case 6: ShowUnitCategories(); break;
                case 7: ShowRatesTable(); break;
                case 8: await ConvertWithDirectAPI(); break;
                case 9: SaveRatesToFile(); break;
                case 10: LoadRatesFromFile(); break;
                case 0: return;
                default: ShowError("Неверный выбор"); break;
            }

            Console.WriteLine("\nНажмите любую клавишу...");
            Console.ReadKey();
            Console.Clear();
        }
    }

    static async Task LoadInitialRates()
    {
        Console.WriteLine("\nЗагрузка начальных курсов...");

        // популярные валюты
        string[] popularCurrencies = { "USD", "EUR", "RUB", "GBP", "JPY", "CNY", "CAD", "AUD", "CHF", "UAH", "KZT", "BYN" };

        // сначала пробуем загрузить файл
        if (LoadRatesFromFile())
        {
            Console.WriteLine("Загружены сохраненные курсы");
            return;
        }

        // если файла нет, загружаем из API
        await UpdateRatesFromAPI();
    }

    static async Task<bool> CheckInternetConnection()
    {
        try
        {
            httpClient.Timeout = TimeSpan.FromSeconds(3);
            var response = await httpClient.GetAsync("http://www.gstatic.com/generate_204");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    static void ShowMainMenu()
    {
        Console.WriteLine("\n" + new string('═', 60));
        Console.WriteLine("ГЛАВНОЕ МЕНЮ");
        Console.WriteLine(new string('═', 60));

        Console.WriteLine($"Режим: {(useInternet ? "Онлайн" : "Офлайн")}");
        Console.WriteLine($"Базовая валюта: {baseCurrency}");

        if (lastUpdate > DateTime.MinValue)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Курсы обновлены: {lastUpdate:dd.MM.yyyy HH:mm}");
            Console.WriteLine($"Доступно валют: {currencyRates.Count}");
            Console.ResetColor();
        }
        else if (currencyRates.Count > 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Локальные курсы: {currencyRates.Count} валют");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Курсы не загружены!");
            Console.ResetColor();
        }

        Console.WriteLine("\n1. Конвертировать валюту");
        Console.WriteLine("2. Конвертировать единицы измерения");
        Console.WriteLine("3. Обновить все курсы с API");
        Console.WriteLine("4.  Добавить/изменить валюту вручную");
        Console.WriteLine("5. Показать доступные валюты");
        Console.WriteLine("6. Категории единиц измерения");
        Console.WriteLine("7. Таблица курсов");
        Console.WriteLine("8. Прямая конвертация через API");
        Console.WriteLine("9. Сохранить курсы в файл");
        Console.WriteLine("10. Загрузить курсы из файла");
        Console.WriteLine("0. Выход");

        Console.Write("\nВыберите действие: ");
    }

    static async Task UpdateRatesFromAPI()
    {
        Console.Clear();
        Console.WriteLine("ОБНОВЛЕНИЕ КУРСОВ С API");
        Console.WriteLine(new string('─', 40));

        try
        {
            Console.WriteLine("Используем бесплатный API exchangerate.host...");

            // полпучает курсы относительно USD
            string url = "https://api.exchangerate.host/latest?base=USD";

            string json = await httpClient.GetStringAsync(url);
            var jsonDoc = JsonDocument.Parse(json);

            if (jsonDoc.RootElement.TryGetProperty("success", out JsonElement success) &&
                success.GetBoolean() &&
                jsonDoc.RootElement.TryGetProperty("rates", out JsonElement rates))
            {
                // очищает старые курсы
                currencyRates.Clear();

                // добавляет базовую валюту
                currencyRates["USD"] = 1.0;

                // добавляет все полученные курсы
                foreach (var rate in rates.EnumerateObject())
                {
                    if (rate.Value.TryGetDouble(out double value))
                    {
                        currencyRates[rate.Name.ToUpper()] = value;
                    }
                }

                lastUpdate = DateTime.Now;

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nУспешно загружено {currencyRates.Count - 1} валют!");
                Console.WriteLine("Примеры курсов:");

                // показывает несколько популярных валют
                string[] showCurrencies = { "EUR", "RUB", "GBP", "JPY", "CNY", "UAH", "KZT" };
                foreach (var currency in showCurrencies)
                {
                    if (currencyRates.ContainsKey(currency))
                    {
                        Console.WriteLine($"   {currency}: {currencyRates[currency]:F4}");
                    }
                }

                Console.ResetColor();

                // предлагает сохранить
                Console.Write("\nСохранить курсы в файл? (y/n): ");
                if (Console.ReadLine().ToLower() == "y")
                {
                    SaveRatesToFile();
                }
            }
            else
            {
                ShowError("API вернул некорректные данные");
            }
        }
        catch (HttpRequestException ex)
        {
            ShowError($"Ошибка подключения: {ex.Message}");
        }
        catch (JsonException)
        {
            ShowError("Ошибка обработки данных от API");
        }
        catch (Exception ex)
        {
            ShowError($"Неизвестная ошибка: {ex.Message}");
        }
    }

    static async Task ConvertCurrencyAsync()
    {
        Console.Clear();
        Console.WriteLine("💱 КОНВЕРТАЦИЯ ВАЛЮТ");
        Console.WriteLine(new string('─', 40));

        if (currencyRates.Count == 0)
        {
            ShowError("Курсы валют не загружены!");
            Console.WriteLine("Используйте пункты 3, 4 или 10 для загрузки курсов.");
            return;
        }

        ShowAvailableCurrencies();

        Console.Write("\nВведите исходную валюту: ");
        string fromCurrency = Console.ReadLine()?.ToUpper().Trim();

        if (!currencyRates.ContainsKey(fromCurrency))
        {
            ShowError($"Валюта '{fromCurrency}' не найдена");
            Console.WriteLine("Добавьте её через пункт 4 меню");
            return;
        }

        Console.Write("Введите целевую валюту: ");
        string toCurrency = Console.ReadLine()?.ToUpper().Trim();

        if (!currencyRates.ContainsKey(toCurrency))
        {
            ShowError($"Валюта '{toCurrency}' не найдена");
            Console.WriteLine("Добавьте её через пункт 4 меню");
            return;
        }

        Console.Write($"Введите сумму в {fromCurrency}: ");
        if (!double.TryParse(Console.ReadLine(), NumberStyles.Any, CultureInfo.InvariantCulture, out double amount) || amount <= 0)
        {
            ShowError("Неверная сумма");
            return;
        }

        try
        {
            // формула конвертации через базовую валюту
            double fromRate = currencyRates[fromCurrency];
            double toRate = currencyRates[toCurrency];
            double result = amount * (toRate / fromRate);
            double exchangeRate = toRate / fromRate;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\nРЕЗУЛЬТАТ КОНВЕРТАЦИИ:");
            Console.WriteLine(new string('─', 40));
            Console.WriteLine($"Вход: {amount:N2} {fromCurrency}");
            Console.WriteLine($"Выход: {result:N2} {toCurrency}");
            Console.WriteLine($"Курс: 1 {fromCurrency} = {exchangeRate:N4} {toCurrency}");
            Console.WriteLine($"Обратный: 1 {toCurrency} = {1 / exchangeRate:N4} {fromCurrency}");

            // показывает также в USD для понимания
            if (fromCurrency != "USD" && toCurrency != "USD")
            {
                double amountInUSD = amount / fromRate;
                Console.WriteLine($"В долларах: {amount:N2} {fromCurrency} = {amountInUSD:N2} USD = {result:N2} {toCurrency}");
            }

            Console.ResetColor();
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка конвертации: {ex.Message}");
        }
    }

    static async Task ConvertWithDirectAPI()
    {
        if (!useInternet)
        {
            ShowError("Интернет недоступен");
            return;
        }

        Console.Clear();
        Console.WriteLine("ПРЯМАЯ КОНВЕРТАЦИЯ ЧЕРЕЗ API");
        Console.WriteLine(new string('─', 40));
        Console.WriteLine("Получаем самый актуальный курс в реальном времени");

        Console.Write("\nВведите исходную валюту: ");
        string from = Console.ReadLine()?.ToUpper().Trim();

        Console.Write("Введите целевую валюту: ");
        string to = Console.ReadLine()?.ToUpper().Trim();

        Console.Write($"Введите сумму в {from}: ");
        if (!double.TryParse(Console.ReadLine(), out double amount) || amount <= 0)
        {
            ShowError("Неверная сумма");
            return;
        }

        try
        {
            // используется прямой API запрос для конвертации
            string url = $"https://api.exchangerate.host/convert?from={from}&to={to}&amount={amount}";

            Console.WriteLine("Получаем данные...");

            string json = await httpClient.GetStringAsync(url);
            var jsonDoc = JsonDocument.Parse(json);

            if (jsonDoc.RootElement.TryGetProperty("success", out JsonElement success) &&
                success.GetBoolean() &&
                jsonDoc.RootElement.TryGetProperty("result", out JsonElement resultElement) &&
                resultElement.TryGetDouble(out double result) &&
                jsonDoc.RootElement.TryGetProperty("info", out JsonElement info) &&
                info.TryGetProperty("rate", out JsonElement rateElement) &&
                rateElement.TryGetDouble(out double rate))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nРЕАЛЬНОЕ ВРЕМЯ:");
                Console.WriteLine(new string('─', 40));
                Console.WriteLine($"{amount:N2} {from} = {result:N2} {to}");
                Console.WriteLine($"Актуальный курс: 1 {from} = {rate:N6} {to}");
                Console.WriteLine($"Дата: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                Console.ResetColor();

                // обновляет локальный кэш
                if (!currencyRates.ContainsKey(from))
                    currencyRates[from] = 1.0; // базовая для новой валюты
                if (!currencyRates.ContainsKey(to))
                    currencyRates[to] = rate;

                // пересчитываем все курсы относительно USD
                if (from == "USD")
                    currencyRates[to] = rate;
                else if (to == "USD")
                    currencyRates[from] = 1.0 / rate;
            }
            else
            {
                ShowError("API не вернул корректные данные");
            }
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка: {ex.Message}");
        }
    }

    static void AddCustomCurrency()
    {
        Console.Clear();
        Console.WriteLine("РУЧНОЙ ВВОД КУРСА ВАЛЮТЫ");
        Console.WriteLine(new string('─', 40));

        Console.Write("Введите код валюты (3 буквы): ");
        string code = Console.ReadLine()?.ToUpper().Trim();

        if (string.IsNullOrEmpty(code) || code.Length != 3)
        {
            ShowError("Код валюты должен состоять из 3 букв");
            return;
        }

        Console.Write($"Введите курс {code} к {baseCurrency} (1 {code} = X {baseCurrency}): ");
        if (!double.TryParse(Console.ReadLine(), NumberStyles.Any, CultureInfo.InvariantCulture, out double rate) || rate <= 0)
        {
            ShowError("Неверный курс");
            return;
        }

        if (currencyRates.ContainsKey(code))
        {
            Console.Write($"Валюта {code} уже существует. Перезаписать? (y/n): ");
            if (Console.ReadLine().ToLower() != "y") return;
        }

        currencyRates[code] = rate;
        lastUpdate = DateTime.Now;

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\nВалюта {code} добавлена");
        Console.WriteLine($"Курс: 1 {code} = {rate} {baseCurrency}");
        Console.WriteLine($"Обновлено: {lastUpdate:dd.MM.yyyy HH:mm}");
        Console.ResetColor();
    }

    static void ShowAvailableCurrencies()
    {
        if (currencyRates.Count == 0)
        {
            Console.WriteLine("Курсы валют не загружены");
            return;
        }

        Console.WriteLine($"\nДОСТУПНЫЕ ВАЛЮТЫ ({currencyRates.Count}):");
        Console.WriteLine(new string('─', 40));

        var sortedCurrencies = currencyRates.Keys.OrderBy(k => k).ToList();
        int columns = 4;

        for (int i = 0; i < sortedCurrencies.Count; i += columns)
        {
            for (int j = 0; j < columns && i + j < sortedCurrencies.Count; j++)
            {
                string currency = sortedCurrencies[i + j];
                Console.Write($"{currency,-8}");
            }
            Console.WriteLine();
        }
    }

    static void ShowRatesTable()
    {
        Console.Clear();

        if (currencyRates.Count == 0)
        {
            ShowError("Курсы валют не загружены");
            return;
        }

        Console.WriteLine("📈 ТАБЛИЦА КУРСОВ ВАЛЮТ");
        Console.WriteLine(new string('═', 60));
        Console.WriteLine($"Базовая валюта: {baseCurrency}");
        Console.WriteLine(new string('─', 60));

        Console.WriteLine($"{"Валюта",-8} {"Курс",-15} {"1 " + baseCurrency + " =",-20}");
        Console.WriteLine(new string('─', 60));

        // сортирует валюты по алфавиту
        foreach (var rate in currencyRates.OrderBy(kv => kv.Key))
        {
            if (rate.Key != baseCurrency)
            {
                Console.WriteLine($"{rate.Key,-8} {rate.Value,-15:F4} {rate.Value,-20:F2} {rate.Key}");
            }
        }

        Console.WriteLine(new string('═', 60));

        if (lastUpdate > DateTime.MinValue)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"Обновлено: {lastUpdate:dd.MM.yyyy HH:mm}");
            Console.ResetColor();
        }
    }

    static void SaveRatesToFile()
    {
        try
        {
            var data = new
            {
                BaseCurrency = baseCurrency,
                LastUpdate = lastUpdate,
                Rates = currencyRates
            };

            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText("currency_rates.json", json);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Курсы сохранены в файл currency_rates.json");
            Console.WriteLine($"Сохранено {currencyRates.Count} валют");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка сохранения: {ex.Message}");
        }
    }

    static bool LoadRatesFromFile()
    {
        try
        {
            if (!System.IO.File.Exists("currency_rates.json"))
                return false;

            string json = System.IO.File.ReadAllText("currency_rates.json");
            var data = JsonSerializer.Deserialize<CurrencyData>(json);

            if (data != null)
            {
                baseCurrency = data.BaseCurrency;
                lastUpdate = data.LastUpdate;
                currencyRates = data.Rates ?? new Dictionary<string, double>();

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"✅ Загружено {currencyRates.Count} валют из файла");
                Console.WriteLine($"📅 Данные от: {lastUpdate:dd.MM.yyyy HH:mm}");
                Console.ResetColor();
                return true;
            }
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка загрузки: {ex.Message}");
        }
        return false;
    }

    // классы для сериализации
    class CurrencyData
    {
        public string BaseCurrency { get; set; }
        public DateTime LastUpdate { get; set; }
        public Dictionary<string, double> Rates { get; set; }
    }

    // методы для конвертации единиц измерения (остаются без изменений)
    static void ConvertUnits()
    {
        Console.Clear();
        Console.WriteLine("КОНВЕРТАЦИЯ ЕДИНИЦ ИЗМЕРЕНИЯ");
        Console.WriteLine(new string('─', 40));

        Console.WriteLine("Категории:");
        Console.WriteLine("1. Длина (метр, километр, сантиметр, дюйм, миля)");
        Console.WriteLine("2. Вес (килограмм, грамм, фунт, унция)");
        Console.WriteLine("3. Объем (литр, миллилитр, галлон)");
        Console.WriteLine("4. Площадь (м², км², гектар)");
        Console.WriteLine("5. Температура (Цельсий, Фаренгейт, Кельвин)");
        Console.Write("\nВыберите категорию (1-5): ");

        if (!int.TryParse(Console.ReadLine(), out int category) || category < 1 || category > 5)
        {
            ShowError("Неверная категория");
            return;
        }

        // реализация методов конвертации единиц остается без изменений
    }

    static void ShowUnitCategories()
    {
        Console.Clear();
        Console.WriteLine("КАТЕГОРИИ ЕДИНИЦ ИЗМЕРЕНИЯ");
        Console.WriteLine(new string('═', 50));

        Console.WriteLine("\n1. ДЛИНА:");
        Console.WriteLine("   • Метр (m) - основная единица");
        Console.WriteLine("   • Километр (km) = 1000 m");
        Console.WriteLine("   • Сантиметр (cm) = 0.01 m");
        Console.WriteLine("   • Дюйм (inch) = 2.54 cm");
        Console.WriteLine("   • Миля (mile) = 1.609 km");

        Console.WriteLine("\n2. ВЕС:");
        Console.WriteLine("   • Килограмм (kg) - основная единица");
        Console.WriteLine("   • Грамм (g) = 0.001 kg");
        Console.WriteLine("   • Фунт (lb) = 0.4536 kg");
        Console.WriteLine("   • Унция (oz) = 28.35 g");

        Console.WriteLine("\n3. ОБЪЕМ:");
        Console.WriteLine("   • Литр (l) - основная единица");
        Console.WriteLine("   • Миллилитр (ml) = 0.001 l");
        Console.WriteLine("   • Галлон (gal) = 3.785 l");

        Console.WriteLine("\n4. ПЛОЩАДЬ:");
        Console.WriteLine("   • Квадратный метр (m2) - основная единица");
        Console.WriteLine("   • Квадратный километр (km2) = 1,000,000 m²");
        Console.WriteLine("   • Гектар (ha) = 10,000 m²");

        Console.WriteLine("\n5. ТЕМПЕРАТУРА:");
        Console.WriteLine("   • Цельсий (°C)");
        Console.WriteLine("   • Фаренгейт (°F) = (°C × 9/5) + 32");
        Console.WriteLine("   • Кельвин (K) = °C + 273.15");
    }

    static void ShowError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n! {message}");
        Console.ResetColor();
    }
}