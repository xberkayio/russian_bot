using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace RussianTranslationRaceBot
{
    // Data models
    public class Sentence
    {
        public string russian { get; set; }
        public string english { get; set; }
    }

    public class LessonExample
    {
        public string russian { get; set; }
        public string english { get; set; }
        public string turkish { get; set; }
        public string persian { get; set; }
        public string note { get; set; }
    }

    public class Lesson
    {
        public int case_number { get; set; }
        public string name_russian { get; set; }
        public string name_english { get; set; }
        public string name_turkish { get; set; }
        public string name_persian { get; set; }
        public string questions { get; set; }
        public string usage { get; set; }
        public string explanation { get; set; }
        public List<string> endings { get; set; }
        public List<LessonExample> examples { get; set; }
        public List<string> tips { get; set; }
        public string lesson_label { get; set; }
        public string questions_label { get; set; }
        public string usage_label { get; set; }
        public string explanation_label { get; set; }
        public string endings_label { get; set; }
        public string examples_label { get; set; }
        public string tips_label { get; set; }
        public string practice_text { get; set; }
    }

    public class BotDataStore
    {
        public List<long> admins { get; set; } = new List<long>();
        public Dictionary<string, int> scores { get; set; } = new Dictionary<string, int>();
    }

    public class BotData
    {
        private const string SENTENCES_FILE = "sentences.json";
        private const string LESSONS_FILE = "lessons.json";
        private const string LESSONS_TR_FILE = "lessons_tr.json";
        private const string LESSONS_FA_FILE = "lessons_fa.json";
        private const string DATA_FILE = "bot_data.json";

        public HashSet<long> Admins { get; set; } = new HashSet<long>();
        public Dictionary<string, int> Scores { get; set; } = new Dictionary<string, int>();
        public List<Sentence> Sentences { get; set; } = new List<Sentence>();
        public Dictionary<int, Lesson> Lessons { get; set; } = new Dictionary<int, Lesson>();
        public Dictionary<int, Lesson> LessonsTr { get; set; } = new Dictionary<int, Lesson>();
        public Dictionary<int, Lesson> LessonsFa { get; set; } = new Dictionary<int, Lesson>();
        public Sentence CurrentSentence { get; set; }
        public bool WaitingForAnswer { get; set; }

        public BotData()
        {
            LoadSentences();
            LoadLessons();
            LoadLessonsTr();
            LoadLessonsFa();
            LoadData();
        }

        private void LoadSentences()
        {
            if (System.IO.File.Exists(SENTENCES_FILE))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(SENTENCES_FILE);
                    Sentences = JsonSerializer.Deserialize<List<Sentence>>(json);
                    Console.WriteLine($"✅ Loaded {Sentences.Count} sentences");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not read sentences file: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("❌ sentences.json file not found!");
            }
        }

        private void LoadLessons()
        {
            if (System.IO.File.Exists(LESSONS_FILE))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(LESSONS_FILE);
                    var lessonsList = JsonSerializer.Deserialize<List<Lesson>>(json);
                    Lessons = lessonsList.ToDictionary(l => l.case_number);
                    Console.WriteLine($"✅ Loaded {Lessons.Count} lessons");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not read lessons file: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("❌ lessons.json file not found!");
            }
        }

        private void LoadLessonsTr()
        {
            if (System.IO.File.Exists(LESSONS_TR_FILE))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(LESSONS_TR_FILE);
                    var lessonsList = JsonSerializer.Deserialize<List<Lesson>>(json);
                    LessonsTr = lessonsList.ToDictionary(l => l.case_number);
                    Console.WriteLine($"✅ Loaded {LessonsTr.Count} Turkish lessons");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not read Turkish lessons file: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("❌ lessons_tr.json file not found!");
            }
        }

        private void LoadLessonsFa()
        {
            if (System.IO.File.Exists(LESSONS_FA_FILE))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(LESSONS_FA_FILE);
                    var lessonsList = JsonSerializer.Deserialize<List<Lesson>>(json);
                    LessonsFa = lessonsList.ToDictionary(l => l.case_number);
                    Console.WriteLine($"✅ Loaded {LessonsFa.Count} Persian lessons");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not read Persian lessons file: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("❌ lessons_fa.json file not found!");
            }
        }

        private void LoadData()
        {
            if (System.IO.File.Exists(DATA_FILE))
            {
                try
                {
                    var json = System.IO.File.ReadAllText(DATA_FILE);
                    var data = JsonSerializer.Deserialize<BotDataStore>(json);
                    Admins = new HashSet<long>(data.admins);
                    Scores = data.scores;
                    Console.WriteLine($"✅ Loaded bot data: {Admins.Count} admins, {Scores.Count} users");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Could not read bot data: {ex.Message}");
                }
            }
        }

        public void SaveData()
        {
            try
            {
                var data = new BotDataStore
                {
                    admins = Admins.ToList(),
                    scores = Scores
                };
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(data, options);
                System.IO.File.WriteAllText(DATA_FILE, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Could not save bot data: {ex.Message}");
            }
        }
    }

    class Program
    {
        private static BotData botData;
        private static ITelegramBotClient botClient;

        static async Task Main(string[] args)
        {
            // PUT YOUR BOT TOKEN HERE
            string TOKEN = Environment.GetEnvironmentVariable("TOKEN");

            botData = new BotData();
            botClient = new TelegramBotClient(TOKEN);

            using var cts = new CancellationTokenSource();

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = Array.Empty<UpdateType>()
            };

            botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: cts.Token
            );

            var me = await botClient.GetMeAsync();
            Console.WriteLine($"🤖 Bot @{me.Username} is running...");
            Console.WriteLine("Press any key to exit");
            Console.ReadKey();

            cts.Cancel();
        }

        static async Task HandleUpdateAsync(ITelegramBotClient client, Update update, CancellationToken ct)
        {
            if (update.Message is not { } message)
                return;

            if (message.Text is not { } messageText)
                return;

            var chatId = message.Chat.Id;

            Console.WriteLine($"Received '{messageText}' from {message.From.FirstName}");

            // Command handling
            if (messageText.StartsWith("/"))
            {
                var parts = messageText.Split(' ');
                var command = parts[0].ToLower();
                var args = parts.Skip(1).ToArray();

                switch (command)
                {
                    case "/start":
                        await StartCommand(message);
                        break;
                    case "/help":
                        await HelpCommand(message);
                        break;
                    case "/race":
                        await StartRace(message);
                        break;
                    case "/scores":
                        await ShowScores(message);
                        break;
                    case "/learn":
                        await LearnCommand(message, args);
                        break;
                    case "/addadmin":
                        await AddAdmin(message);
                        break;
                    case "/admins":
                        await ListAdmins(message);
                        break;
                    case "/purge":
                        await PurgeMessages(message, args);
                        break;
                }
            }
            else
            {
                await HandleMessage(message);
            }
        }

        static Task HandlePollingErrorAsync(ITelegramBotClient client, Exception exception, CancellationToken ct)
        {
            var errorMessage = exception switch
            {
                ApiRequestException apiRequestException
                    => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            Console.WriteLine(errorMessage);
            return Task.CompletedTask;
        }

        static string NormalizeAnswer(string text)
        {
            text = text.ToLower().Trim();
            text = Regex.Replace(text, @"[^\w\s]", "");
            text = Regex.Replace(text, @"\s+", " ");
            return text;
        }

        static async Task StartCommand(Message message)
        {
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "🏁 Welcome to Russian Translation Race Bot!\n\n" +
                      "📝 Commands:\n" +
                      "/race - Start new race\n" +
                      "/scores - Show leaderboard\n" +
                      "/learn - Learn Russian cases (падежи)\n" +
                      "/addadmin - Add admin (Admin only)\n" +
                      "/admins - List admins\n" +
                      "/help - Help menu\n\n" +
                      "🎯 How to Play:\n" +
                      "Anyone can start a race with /race! " +
                      "The first person to correctly translate to English wins 10 points!"
            );
        }

        static async Task HelpCommand(Message message)
        {
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "ℹ️ How to Use:\n\n" +
                      "🏁 RACE MODE:\n" +
                      "1️⃣ Anyone can use /race command\n" +
                      "2️⃣ Bot sends a Russian sentence\n" +
                      "3️⃣ Reply to bot's message with English translation\n" +
                      "4️⃣ First correct answer wins 10 points\n\n" +
                      "📚 LEARN MODE:\n" +
                      "Use /learn to study Russian cases (падежи)\n" +
                      "Choose which case you want to learn (1-6)\n\n" +
                      "💡 Tip: Answers are not case-sensitive!"
            );
        }

        static async Task LearnCommand(Message message, string[] args)
        {
            string language = "EN";
            var argsList = args.ToList();

            // Check for language flag
            if (argsList.Count > 0)
            {
                var lastArg = argsList.Last().ToUpper();
                if (lastArg == "TR" || lastArg == "FA")
                {
                    language = lastArg;
                    argsList.RemoveAt(argsList.Count - 1);
                }
            }

            // Select appropriate lessons
            Dictionary<int, Lesson> lessons;
            string langFile;

            if (language == "TR")
            {
                lessons = botData.LessonsTr;
                langFile = "lessons_tr.json";
            }
            else if (language == "FA")
            {
                lessons = botData.LessonsFa;
                langFile = "lessons_fa.json";
            }
            else
            {
                lessons = botData.Lessons;
                langFile = "lessons.json";
            }

            if (lessons.Count == 0)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, $"❌ Lessons file not found! Check {langFile}");
                return;
            }

            string keyboardText = language switch
            {
                "TR" => "📚 RUSÇA HAL EKLERİ (ПАДЕЖИ)\n\n" +
                        "Hangi hal ekini öğrenmek istersiniz?\n\n" +
                        "1️⃣ Yalın Hal (Именительный) - Kim? Ne?\n" +
                        "2️⃣ -in/-ın Hali (Родительный) - Kimin? Neyin?\n" +
                        "3️⃣ -e/-a Hali (Дательный) - Kime? Neye?\n" +
                        "4️⃣ -i/-ı Hali (Винительный) - Kimi? Neyi?\n" +
                        "5️⃣ -le/-la Hali (Творительный) - Kiminle? Neyle?\n" +
                        "6️⃣ -de/-da Hali (Предложный) - Kimde? Nerede?\n\n" +
                        "💡 Kullanım: /learn 1 tr (veya 1-6 arası herhangi bir sayı)",
                "FA" => "📚 حالت‌های دستوری روسی (ПАДЕЖИ)\n\n" +
                        "کدام حالت را می‌خواهید یاد بگیرید؟\n\n" +
                        "1️⃣ حالت فاعلی (Именительный) - کی؟ چی؟\n" +
                        "2️⃣ حالت اضافی (Родительный) - کی؟ چی؟\n" +
                        "3️⃣ حالت مفعولی غیرمستقیم (Дательный) - به کی؟ به چی؟\n" +
                        "4️⃣ حالت مفعولی مستقیم (Винительный) - کی را؟ چی را؟\n" +
                        "5️⃣ حالت ابزاری (Творительный) - با کی؟ با چی؟\n" +
                        "6️⃣ حالت قیدی (Предложный) - در مورد کی؟ در کجا؟\n\n" +
                        "💡 استفاده: /learn 1 fa (یا هر عدد بین ۱ تا ۶)",
                _ => "📚 RUSSIAN CASES (ПАДЕЖИ)\n\n" +
                     "Choose which case you want to learn:\n\n" +
                     "1️⃣ Nominative (Именительный) - Кто? Что?\n" +
                     "2️⃣ Genitive (Родительный) - Кого? Чего?\n" +
                     "3️⃣ Dative (Дательный) - Кому? Чему?\n" +
                     "4️⃣ Accusative (Винительный) - Кого? Что?\n" +
                     "5️⃣ Instrumental (Творительный) - Кем? Чем?\n" +
                     "6️⃣ Prepositional (Предложный) - О ком? О чём?\n\n" +
                     "💡 Type: /learn 1 (or any number 1-6)\n" +
                     "💡 For Turkish: /learn 1 tr\n" +
                     "💡 For Persian: /learn 1 fa"
            };

            if (argsList.Count > 0 && int.TryParse(argsList[0], out int caseNum))
            {
                if (lessons.ContainsKey(caseNum))
                {
                    await ShowLesson(message, caseNum, language);
                }
                else
                {
                    await botClient.SendTextMessageAsync(message.Chat.Id, $"❌ Case {caseNum} not found!\n\n{keyboardText}");
                }
            }
            else
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, keyboardText);
            }
        }

        static async Task ShowLesson(Message message, int caseNumber, string language)
        {
            Dictionary<int, Lesson> lessons;
            string nameKey, translationKey;

            if (language == "TR")
            {
                lessons = botData.LessonsTr;
                nameKey = "name_turkish";
                translationKey = "turkish";
            }
            else if (language == "FA")
            {
                lessons = botData.LessonsFa;
                nameKey = "name_persian";
                translationKey = "persian";
            }
            else
            {
                lessons = botData.Lessons;
                nameKey = "name_english";
                translationKey = "english";
            }

            var lesson = lessons[caseNumber];
            var text = new System.Text.StringBuilder();


            text.AppendLine($"📖 {lesson.lesson_label ?? "LESSON"}: {GetPropertyValue(lesson, nameKey)} ({lesson.name_russian})");
            text.AppendLine(new string('=', 40));
            text.AppendLine();

            text.AppendLine($"❓ {lesson.questions_label ?? "Questions"}: {lesson.questions}");
            text.AppendLine();

            text.AppendLine($"📌 {lesson.usage_label ?? "WHEN TO USE"}:");
            text.AppendLine(lesson.usage);
            text.AppendLine();

            text.AppendLine($"💡 {lesson.explanation_label ?? "EXPLANATION"}:");
            text.AppendLine(lesson.explanation);
            text.AppendLine();

            text.AppendLine($"📝 {lesson.endings_label ?? "ENDINGS"}:");
            foreach (var ending in lesson.endings)
            {
                text.AppendLine($"  • {ending}");
            }
            text.AppendLine();

            text.AppendLine($"✏️ {lesson.examples_label ?? "EXAMPLES"}:");
            for (int i = 0; i < lesson.examples.Count; i++)
            {
                var example = lesson.examples[i];
                text.AppendLine($"{i + 1}. {example.russian}");
                text.AppendLine($"   → {GetPropertyValue(example, translationKey)}");
                if (!string.IsNullOrEmpty(example.note))
                {
                    text.AppendLine($"   💭 {example.note}");
                }
                text.AppendLine();
            }

            if (lesson.tips != null && lesson.tips.Count > 0)
            {
                text.AppendLine($"💡 {lesson.tips_label ?? "TIPS"}:");
                foreach (var tip in lesson.tips)
                {
                    text.AppendLine($"  • {tip}");
                }
                text.AppendLine();
            }

            text.AppendLine(lesson.practice_text ?? "🎯 Ready to practice? Use /race to test your skills!");

            await botClient.SendTextMessageAsync(message.Chat.Id, text.ToString());
        }

        static string GetPropertyValue(object obj, string propertyName)
        {
            var prop = obj.GetType().GetProperty(propertyName);
            return prop?.GetValue(obj)?.ToString() ?? "";
        }

        static async Task AddAdmin(Message message)
        {
            long userId = message.From.Id;

            if (botData.Admins.Count == 0 || botData.Admins.Contains(userId))
            {
                if (message.ReplyToMessage != null)
                {
                    long newAdminId = message.ReplyToMessage.From.Id;
                    string newAdminName = message.ReplyToMessage.From.FirstName;
                    botData.Admins.Add(newAdminId);
                    botData.SaveData();
                    await botClient.SendTextMessageAsync(message.Chat.Id, $"✅ {newAdminName} has been added as admin!");
                }
                else
                {
                    await botClient.SendTextMessageAsync(message.Chat.Id, "⚠️ Reply to the message of the person you want to make admin.");
                }
            }
            else
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "❌ You don't have permission to use this command!");
            }
        }

        static async Task ListAdmins(Message message)
        {
            if (botData.Admins.Count == 0)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "📋 No admins yet.");
            }
            else
            {
                var adminList = string.Join("\n", botData.Admins.Select(id => $"• ID: {id}"));
                await botClient.SendTextMessageAsync(message.Chat.Id, $"👥 Admin List:\n\n{adminList}");
            }
        }

        static async Task StartRace(Message message)
        {
            if (botData.WaitingForAnswer)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "⚠️ There's already an active race!");
                return;
            }

            if (botData.Sentences.Count == 0)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "❌ Could not load sentences file! Check sentences.json");
                return;
            }

            var random = new Random();
            botData.CurrentSentence = botData.Sentences[random.Next(botData.Sentences.Count)];
            botData.WaitingForAnswer = true;

            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: $"🏁 NEW RACE STARTED!\n\n" +
                      $"🇷🇺 Russian: {botData.CurrentSentence.russian}\n\n" +
                      $"❓ Translate this sentence to English!\n" +
                      $"💰 First correct answer wins 10 points!\n\n" +
                      $"⚠️ IMPORTANT: Reply to THIS message with your answer!"
            );
        }

        static async Task ShowScores(Message message)
        {
            if (botData.Scores.Count == 0)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "📊 No scores yet!");
                return;
            }

            var sortedScores = botData.Scores.OrderByDescending(x => x.Value).ToList();
            var scoreText = new System.Text.StringBuilder("🏆 LEADERBOARD 🏆\n\n");

            for (int i = 0; i < sortedScores.Count; i++)
            {
                string medal = i == 0 ? "🥇" : i == 1 ? "🥈" : i == 2 ? "🥉" : "  ";
                scoreText.AppendLine($"{medal} {i + 1}. {sortedScores[i].Key}: {sortedScores[i].Value} points");
            }

            await botClient.SendTextMessageAsync(message.Chat.Id, scoreText.ToString());
        }

        static async Task HandleMessage(Message message)
        {
            if (message.ReplyToMessage == null)
                return;

            if (message.ReplyToMessage.From.Id != botClient.BotId)
                return;

            if (!botData.WaitingForAnswer)
                return;

            if (!message.ReplyToMessage.Text.Contains("NEW RACE STARTED"))
                return;

            string userAnswer = NormalizeAnswer(message.Text);
            string correctAnswer = NormalizeAnswer(botData.CurrentSentence.english);

            if (userAnswer == correctAnswer)
            {
                string userName = message.From.FirstName;

                if (!botData.Scores.ContainsKey(userName))
                {
                    botData.Scores[userName] = 0;
                }
                botData.Scores[userName] += 10;

                botData.WaitingForAnswer = false;
                botData.SaveData();

                await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: $"🎉 CORRECT ANSWER!\n\n" +
                          $"🏆 Winner: {userName}\n" +
                          $"✅ Answer: {botData.CurrentSentence.english}\n" +
                          $"💰 +10 points!\n\n" +
                          $"📊 Total Score: {botData.Scores[userName]} points"
                );
            }
            else
            {
                await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: "❌ Wrong answer! Try again!\n" +
                          "💡 Tip: Reply to the race message with your translation"
                );
            }
        }

        static async Task PurgeMessages(Message message, string[] args)
        {
            long userId = message.From.Id;

            if (!botData.Admins.Contains(userId))
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "❌ Bu komutu kullanma izniniz yok!");
                return;
            }

            if (message.Chat.Type == ChatType.Private)
            {
                await botClient.SendTextMessageAsync(message.Chat.Id, "❌ Bu komut sadece gruplarda çalışır.");
                return;
            }

            int numToDelete = 100;
            if (args.Length > 0 && int.TryParse(args[0], out int num))
            {
                if (num >= 1 && num <= 100)
                {
                    numToDelete = num;
                }
                else
                {
                    await botClient.SendTextMessageAsync(message.Chat.Id, "ℹ️ Lütfen 1 ile 100 arasında bir sayı girin.");
                    return;
                }
            }

            var statusMsg = await botClient.SendTextMessageAsync(message.Chat.Id, $"🗑️ Son {numToDelete} mesaj siliniyor...");

            int deletedCount = 0;
            int currentMessageId = message.MessageId;

            try
            {
                await botClient.DeleteMessageAsync(message.Chat.Id, message.MessageId);
                deletedCount++;
            }
            catch { }

            for (int i = 0; i < numToDelete; i++)
            {
                currentMessageId--;
                if (currentMessageId < 1) break;

                try
                {
                    await botClient.DeleteMessageAsync(message.Chat.Id, currentMessageId);
                    deletedCount++;
                }
                catch (ApiRequestException ex) when (ex.Message.Contains("message to delete not found"))
                {
                    continue;
                }
                catch
                {
                    break;
                }

                await Task.Delay(50);
            }

            try
            {
                await botClient.EditMessageTextAsync(
                    chatId: message.Chat.Id,
                    messageId: statusMsg.MessageId,
                    text: $"✅ İşlem tamamlandı. {deletedCount} adet mesaj silindi.\n\n" +
                          $"ℹ️ Not: {numToDelete} mesaj istenmişti.\n" +
                          "📝 Telegram botları 48 saatten eski mesajları silemez."
                );
            }
            catch { }

            await Task.Delay(10000);
            try
            {
                await botClient.DeleteMessageAsync(message.Chat.Id, statusMsg.MessageId);
            }
            catch { }
        }
    }
}