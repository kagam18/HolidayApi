using System.Text;
using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace HolidayApi
{
    
    public class TelegramBotService : BackgroundService
    {
        private static readonly string TelegramBotToken = "8623904487:AAEFQqo_B1ECHxovQQCAbFNVSU2OtE70b_4";
        private static readonly string geminiApiKey = "AIzaSyC1Ue0t8OzfuEUjVxdEoWYive-blQxntSk";

        private readonly ITelegramBotClient _botClient;

        public TelegramBotService()
        {
            _botClient = new TelegramBotClient(TelegramBotToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            ReceiverOptions receiverOptions = new() { AllowedUpdates = Array.Empty<UpdateType>() };

            _botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: stoppingToken
            );

            var me = await _botClient.GetMeAsync(stoppingToken);
            Console.WriteLine($"Бот з ШІ запущено! Слухаю @{me.Username}");
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            if (update.Message is not { } message) return;
            if (message.Text is not { } messageText) return;

            long chatId = message.Chat.Id;
            string lowerText = messageText.ToLower();

            if (lowerText == "/start")
            {
                string welcomeText = "👋 Привіт! Я бот 'Яке сьогодні свято?'.\n\n" +
                                     "🔹 Напиши /today, щоб дізнатися свято на сьогодні.\n" +
                                     "🔹 Або напиши дату у форматі ДД.ММ (наприклад, 24.08).";
                await botClient.SendTextMessageAsync(chatId, welcomeText, cancellationToken: cancellationToken);
                return;
            }

            if (lowerText == "/today" || lowerText.Contains("яке сьогодні свято"))
            {
                var today = DateTime.Now;
                await botClient.SendTextMessageAsync(chatId, "⏳ Шукаю інформацію...", cancellationToken: cancellationToken);
                string holiday = await GetHolidaysFromOurApiAsync($"{today:dd.MM}");
                await botClient.SendTextMessageAsync(chatId, $"📅 Сьогодні {today:dd.MM}:\n\n{holiday}", cancellationToken: cancellationToken);
                return;
            }

            string[] dateFormats = { "dd.MM", "d.M", "dd.MM.yyyy", "d.M.yyyy" };

            if (DateTime.TryParseExact(messageText, dateFormats, null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
            {
                await botClient.SendTextMessageAsync(chatId, "⏳ Шукаю інформацію...", cancellationToken: cancellationToken);

                
                string holiday = await GetHolidaysFromOurApiAsync($"{parsedDate:dd.MM}");

                await botClient.SendTextMessageAsync(chatId, $"📅 На {parsedDate:dd.MM}:\n\n{holiday}", cancellationToken: cancellationToken);
                return;
            }

            
            await botClient.SendChatActionAsync(chatId, Telegram.Bot.Types.Enums.ChatAction.Typing, cancellationToken: cancellationToken);
            string aiResponse = await GetAiResponseAsync(messageText);
            await botClient.SendTextMessageAsync(chatId, aiResponse, cancellationToken: cancellationToken);

        }


        private static async Task<string> GetHolidaysFromOurApiAsync(string date)
        {
            using var client = new HttpClient();

            
            string fullDate = $"{date}.{DateTime.Now.Year}";
            string apiUrl = $"https://localhost:7074/api/Holiday?date={fullDate}";

            try
            {
                var response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    
                    string jsonString = await response.Content.ReadAsStringAsync();

                    
                    using var document = System.Text.Json.JsonDocument.Parse(jsonString);

                    
                    if (document.RootElement.TryGetProperty("message", out var messageElement))
                    {
                        return messageElement.GetString() ?? "Сьогодні немає свят.";
                    }

                    return "API повернуло дані, але там немає поля 'message'.";
                }
                else
                {
                    return $"⚠️ Помилка API! Статус: {(int)response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                return $"Не вдалося з'єднатися з API. Перевірте порт! Помилка: {ex.Message}";
            }
        }

        private async Task<string> GetAiResponseAsync(string messageText)
        {
           
            string systemPrompt = "Ти — привітний Telegram-бот 'Яке сьогодні свято?'. Ти повинен спілкуватися ЛИШЕ про свята. Ніколи не відповідай грубо. Якщо тебе питають про щось інше, ввічливо відмовся і переведи тему на свята. Завжди намагайся підвести користувача до того, щоб він запитав 'яке сьогодні свято',або надіслав тобі дату у форматі ДД.ММ. ПОВІДОМЛЕННЯ ВІД КОРИСТУВАЧА: ";
            
            string finalPrompt = systemPrompt + messageText;
            string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3.1-flash-lite-preview:generateContent?key={geminiApiKey}";

            using var client = new HttpClient();
            var payload = new { contents = new[] { new { parts = new[] { new { text = finalPrompt } } } } };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync(endpoint, content);
                if (response.IsSuccessStatusCode)
                {
                    var jsonString = await response.Content.ReadAsStringAsync();
                    using var document = JsonDocument.Parse(jsonString);
                    return document.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                }
                return "Ой, мої нейромережі трохи втомилися. 😅 Напиши /today.";
            }
            catch
            {
                return "Щось пішло не так зі зв'язком. Але ти завжди можеш написати /today!";
            }
        }

        static Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            Console.WriteLine(exception.ToString());
            return Task.CompletedTask;
        }
    }
}