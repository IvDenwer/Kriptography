using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public class App
{
    private const string Alphabet = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";

    private static readonly Dictionary<char, double> RuFreq = new()
    {
        ['о'] = 0.1097, ['е'] = 0.0845, ['а'] = 0.0801, ['и'] = 0.0735, ['н'] = 0.0670,
        ['т'] = 0.0626, ['с'] = 0.0547, ['р'] = 0.0473, ['в'] = 0.0454, ['л'] = 0.0440,
        ['к'] = 0.0349, ['м'] = 0.0321, ['д'] = 0.0298, ['п'] = 0.0281, ['у'] = 0.0262,
        ['я'] = 0.0201, ['ы'] = 0.0190, ['ь'] = 0.0174, ['г'] = 0.0170, ['з'] = 0.0165,
        ['б'] = 0.0159, ['ч'] = 0.0144, ['й'] = 0.0121, ['х'] = 0.0097, ['ж'] = 0.0094,
        ['ш'] = 0.0073, ['ю'] = 0.0064, ['ц'] = 0.0048, ['щ'] = 0.0036, ['э'] = 0.0032,
        ['ф'] = 0.0026, ['ъ'] = 0.0004, ['ё'] = 0.0004
    };

    private static readonly HashSet<char> Vowels = new() { 'а', 'е', 'ё', 'и', 'о', 'у', 'ы', 'э', 'ю', 'я' };

    private static readonly HashSet<string> CommonBigrams = new()
    {
        "ст", "но", "то", "на", "ен", "ов", "ни", "ра", "во", "ко", "ер", "ро", "ор", "по", "ос",
        "ли", "ре", "та", "ет", "не", "от", "пр", "ес", "ал", "он", "ан", "ол", "те", "ел", "ва",
        "ин", "ие", "ис", "ит", "ла", "ле", "ло", "ми", "на", "не", "ов", "од", "ог", "ок", "ом",
        "оп", "от", "па", "пе", "по", "ра", "ри", "ру", "са", "се", "си", "со", "сп", "та", "ти",
        "тр", "ту", "ty", "чи", "ше", "ши", "ще", "яв", "яс"
    };

    private static readonly HashSet<string> CommonWords = new()
    {
        "и", "в", "не", "на", "с", "что", "а", "по", "это", "как", "к", "но", "из", "у", "за",
        "от", "о", "же", "то", "все", "или", "для", "при", "его", "их", "они", "мы", "вы", "он",
        "она", "бы", "был", "была", "было", "были", "быть", "может", "если", "так", "только",
        "уже", "еще", "ещё", "даже", "очень", "когда", "где", "чем", "через", "после", "перед",
        "между", "под", "над", "без", "про", "при", "до", "ли", "чтобы", "потому", "поэтому",
        "однако", "который", "которая", "которое", "которые", "этот", "эта", "эти", "этого",
        "этой", "этих", "свои", "свой", "своя", "своего", "всего", "всех", "более", "менее",
        "нужно", "можно", "должен", "должна", "должно", "должны", "часто", "редко", "много",
        "мало", "просто", "сразу", "здесь", "там", "потом", "теперь", "сейчас", "будет", "будут",
        "стать", "иметь", "делать", "знать", "дать", "могут", "нужно", "является", "именно",
        "также", "чтоб", "время", "год", "года", "день", "раз", "дело", "работа", "код", "кода"
    };

    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        string path = "shifr.txt";
        string cipherText = File.ReadAllText(path, Encoding.UTF8);
        string dictPath = "russian.txt";
        HashSet<string>? dictionary = File.Exists(dictPath) ? LoadDictionary(dictPath) : null;

        while (true)
        {
            Console.WriteLine("\n1 - Статистика частот букв и биграмм");
            Console.WriteLine("2 - Начальная таблица подстановки по частотам");
            Console.WriteLine("3 - Автоматический подбор ключа (hill-climbing + словарь)");
            Console.WriteLine("4 - Ручная замена пары букв в текущей таблице");
            Console.WriteLine("5 - Сохранить результат и таблицу в файл");
            Console.WriteLine("0 - Выход");
            Console.Write("> ");

            string cmd = (Console.ReadLine() ?? "").Trim();
            if (cmd == "0") break;

            switch (cmd)
            {
                case "1":
                    PrintStats(cipherText);
                    break;
                case "2":
                    var mapFreq = BuildInitialFrequencyMap(cipherText);
                    PrintMapping(mapFreq);
                    Console.WriteLine("\n" + ApplyMap(cipherText, mapFreq));
                    break;
                case "3":
                    var bestMap = SolveSubstitution(cipherText, dictionary);
                    PrintMapping(bestMap);
                    string decoded = ApplyMap(cipherText, bestMap);
                    Console.WriteLine("\n" + decoded);
                    Console.WriteLine($"\nОценка: {ScoreText(decoded, dictionary):F2}");
                    File.WriteAllText("decrypted.txt", decoded, Encoding.UTF8);
                    SaveMapping("key_table.txt", bestMap);
                    break;
                case "4":
                    InteractiveSwap(cipherText, dictionary);
                    break;
                case "5":
                    if (File.Exists("key_table.txt"))
                    {
                        var loaded = LoadMapping("key_table.txt");
                        string res = ApplyMap(cipherText, loaded);
                        File.WriteAllText("decrypted.txt", res, Encoding.UTF8);
                        Console.WriteLine("Сохранено в decrypted.txt");
                    }
                    else
                    {
                        Console.WriteLine("Сначала выполните пункт 3.");
                    }
                    break;
                default:
                    Console.WriteLine("Неизвестная команда");
                    break;
            }
        }
    }

    private static HashSet<string> LoadDictionary(string path)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in File.ReadLines(path, Encoding.UTF8))
        {
            string w = line.Trim().ToLowerInvariant();
            if (w.Length >= 1)
                set.Add(w);
        }
        return set;
    }

    private static Dictionary<char, int> CountLetters(string text)
    {
        var counts = new Dictionary<char, int>();
        foreach (char ch in text.ToLowerInvariant())
        {
            if (Alphabet.Contains(ch))
                counts[ch] = counts.TryGetValue(ch, out int c) ? c + 1 : 1;
        }
        return counts;
    }

    private static Dictionary<string, int> CountBigrams(string text)
    {
        var counts = new Dictionary<string, int>();
        string lower = text.ToLowerInvariant();
        for (int i = 0; i < lower.Length - 1; i++)
        {
            char a = lower[i];
            char b = lower[i + 1];
            if (Alphabet.Contains(a) && Alphabet.Contains(b))
            {
                string bg = $"{a}{b}";
                counts[bg] = counts.TryGetValue(bg, out int c) ? c + 1 : 1;
            }
        }
        return counts;
    }

    private static void PrintStats(string text)
    {
        var letters = CountLetters(text);
        int total = letters.Values.Sum();
        Console.WriteLine("\nТоп букв:");
        foreach (var kv in letters.OrderByDescending(x => x.Value).Take(15))
            Console.WriteLine($"{kv.Key}: {kv.Value} ({100.0 * kv.Value / total:F2}%)");

        var bigrams = CountBigrams(text);
        Console.WriteLine("\nТоп биграмм:");
        foreach (var kv in bigrams.OrderByDescending(x => x.Value).Take(15))
            Console.WriteLine($"{kv.Key}: {kv.Value}");
    }

    private static Dictionary<char, char> BuildInitialFrequencyMap(string cipherText)
    {
        var cipherOrder = CountLetters(cipherText)
            .OrderByDescending(x => x.Value)
            .Select(x => x.Key)
            .ToList();

        foreach (char c in Alphabet)
        {
            if (!cipherOrder.Contains(c))
                cipherOrder.Add(c);
        }

        var ruOrder = RuFreq
            .OrderByDescending(x => x.Value)
            .Select(x => x.Key)
            .ToList();

        var map = new Dictionary<char, char>();
        for (int i = 0; i < cipherOrder.Count; i++)
            map[cipherOrder[i]] = ruOrder[i];

        return map;
    }

    private static string ApplyMap(string text, Dictionary<char, char> map)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            char low = char.ToLowerInvariant(ch);
            if (map.TryGetValue(low, out char mapped))
                sb.Append(char.IsUpper(ch) ? char.ToUpperInvariant(mapped) : mapped);
            else
                sb.Append(ch);
        }
        return sb.ToString();
    }

    private static Dictionary<char, char> SolveSubstitution(string cipherText, HashSet<string>? dictionary)
    {
        var bestGlobalMap = BuildInitialFrequencyMap(cipherText);
        double bestGlobalScore = ScoreText(ApplyMap(cipherText, bestGlobalMap), dictionary);
        var rng = new Random(42);
        var letters = Alphabet.ToCharArray();

        for (int restart = 0; restart < 12; restart++)
        {
            var currentMap = new Dictionary<char, char>(bestGlobalMap);
            if (restart > 0)
            {
                for (int k = 0; k < 6; k++)
                {
                    char a = letters[rng.Next(letters.Length)];
                    char b = letters[rng.Next(letters.Length)];
                    (currentMap[a], currentMap[b]) = (currentMap[b], currentMap[a]);
                }
            }

            double currentScore = ScoreText(ApplyMap(cipherText, currentMap), dictionary);
            bool improved = true;

            while (improved)
            {
                improved = false;
                for (int i = 0; i < letters.Length; i++)
                {
                    for (int j = i + 1; j < letters.Length; j++)
                    {
                        char a = letters[i];
                        char b = letters[j];
                        (currentMap[a], currentMap[b]) = (currentMap[b], currentMap[a]);

                        double candidateScore = ScoreText(ApplyMap(cipherText, currentMap), dictionary);
                        if (candidateScore > currentScore + 1e-6)
                        {
                            currentScore = candidateScore;
                            improved = true;
                        }
                        else
                        {
                            (currentMap[a], currentMap[b]) = (currentMap[b], currentMap[a]);
                        }
                    }
                }
            }

            if (currentScore > bestGlobalScore)
            {
                bestGlobalScore = currentScore;
                bestGlobalMap = new Dictionary<char, char>(currentMap);
            }
        }

        return bestGlobalMap;
    }

    private static double ScoreText(string text, HashSet<string>? dictionary)
    {
        double score = 0;
        var counts = CountLetters(text);
        int total = Math.Max(1, counts.Values.Sum());

        foreach (char c in Alphabet)
        {
            double observed = counts.TryGetValue(c, out int v) ? (double)v / total : 0.0;
            double expected = RuFreq[c];
            score -= Math.Abs(observed - expected) * 120.0;
        }

        string lower = text.ToLowerInvariant();
        int vowelStreak = 0;
        int consonantStreak = 0;
        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i];
            if (Alphabet.Contains(c))
            {
                if (Vowels.Contains(c))
                {
                    vowelStreak++;
                    consonantStreak = 0;
                    if (vowelStreak >= 4) score -= 4.0;
                }
                else
                {
                    consonantStreak++;
                    vowelStreak = 0;
                    if (consonantStreak >= 5) score -= 4.0;
                }

                if (i < lower.Length - 1 && Alphabet.Contains(lower[i + 1]))
                {
                    string bg = $"{c}{lower[i + 1]}";
                    if (CommonBigrams.Contains(bg))
                        score += 1.5;
                }
            }
            else
            {
                vowelStreak = 0;
                consonantStreak = 0;
            }
        }

        var word = new StringBuilder();
        for (int i = 0; i <= lower.Length; i++)
        {
            char c = i < lower.Length ? lower[i] : ' ';
            if (Alphabet.Contains(c))
            {
                word.Append(c);
            }
            else if (word.Length > 0)
            {
                string w = word.ToString();
                if (CommonWords.Contains(w))
                    score += w.Length == 1 ? 3.0 : 8.0;
                else if (dictionary != null && dictionary.Contains(w))
                    score += Math.Min(15.0, w.Length * 2.5);
                word.Clear();
            }
        }

        return score;
    }

    private static void InteractiveSwap(string cipherText, HashSet<string>? dictionary)
    {
        var map = File.Exists("key_table.txt") ? LoadMapping("key_table.txt") : BuildInitialFrequencyMap(cipherText);
        while (true)
        {
            Console.WriteLine("\nВведите две буквы шифртекста для обмена расшифровки (или пусто для выхода):");
            Console.Write("> ");
            string line = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(line)) break;
            if (line.Length != 2) continue;

            char a = line[0];
            char b = line[1];
            if (!map.ContainsKey(a) || !map.ContainsKey(b)) continue;

            (map[a], map[b]) = (map[b], map[a]);
            SaveMapping("key_table.txt", map);
            string decoded = ApplyMap(cipherText, map);
            Console.WriteLine($"Оценка: {ScoreText(decoded, dictionary):F2}");
            Console.WriteLine(decoded.Substring(0, Math.Min(400, decoded.Length)));
        }
    }

    private static void PrintMapping(Dictionary<char, char> map)
    {
        Console.WriteLine("\nТаблица подстановки (шифр -> открытый текст):");
        foreach (var kv in map.OrderBy(x => x.Key))
            Console.Write($"{kv.Key}->{kv.Value}  ");
        Console.WriteLine();
    }

    private static void SaveMapping(string path, Dictionary<char, char> map)
    {
        File.WriteAllLines(path, map.OrderBy(x => x.Key).Select(kv => $"{kv.Key}={kv.Value}"), Encoding.UTF8);
    }

    private static Dictionary<char, char> LoadMapping(string path)
    {
        var map = new Dictionary<char, char>();
        foreach (string line in File.ReadLines(path, Encoding.UTF8))
        {
            var parts = line.Split('=');
            if (parts.Length == 2 && parts[0].Length == 1 && parts[1].Length == 1)
                map[parts[0][0]] = parts[1][0];
        }
        return map;
    }
}