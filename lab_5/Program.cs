using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

public class App
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine("\n1 - RSA");
            Console.WriteLine("2 - Проверка числа тестом Миллера-Рабина");
            Console.WriteLine("3 - Взлом и расшифровка по (e, n) и ШТ");
            Console.WriteLine("4 - Пример из задания");
            Console.WriteLine("0 - Выход");
            Console.Write("> ");

            string cmd = (Console.ReadLine() ?? "").Trim();
            if (cmd == "0") break;

            switch (cmd)
            {
                case "1":
                    RunRsaInteractive();
                    break;
                case "2":
                    CheckPrimeInteractive();
                    break;
                case "3":
                    AttackInteractive();
                    break;
                case "4":
                    SolveTask52(
                        BigInteger.Parse("471090785117207"),
                        BigInteger.Parse("12377"),
                        "314999112281065205361706341517321987491098667"
                    );
                    break;
                default:
                    Console.WriteLine("Неизвестная команда");
                    break;
            }
        }
    }

    public static void RunRsaInteractive()
    {
        Console.Write("Введите p: ");
        BigInteger p = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        Console.Write("Введите q: ");
        BigInteger q = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        BigInteger n = p * q;
        BigInteger phi = (p - 1) * (q - 1);

        Console.Write("Введите e: ");
        BigInteger e = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        BigInteger d = ModInverse(e, phi);

        Console.WriteLine($"n = {n}");
        Console.WriteLine($"phi(n) = {phi}");
        Console.WriteLine($"d = {d}");

        Console.Write("Режим (1 - число m, 2 - текст): ");
        string mode = (Console.ReadLine() ?? "").Trim();

        if (mode == "1")
        {
            Console.Write("Введите число m (< n): ");
            BigInteger m = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
            BigInteger c = BigInteger.ModPow(m, e, n);
            BigInteger decrypted = BigInteger.ModPow(c, d, n);
            Console.WriteLine($"ШТ c = {c}");
            Console.WriteLine($"Расшифровано m = {decrypted}");
        }
        else
        {
            Console.Write("Введите текст: ");
            string text = Console.ReadLine() ?? "";
            byte[] raw = Encoding.UTF8.GetBytes(text);

            var cipher = new List<BigInteger>();
            foreach (byte b in raw)
                cipher.Add(BigInteger.ModPow(b, e, n));

            Console.WriteLine("ШТ: " + string.Join(" ", cipher));

            var plain = new List<byte>();
            foreach (var c in cipher)
                plain.Add((byte)BigInteger.ModPow(c, d, n));

            Console.WriteLine("Расшифровано: " + Encoding.UTF8.GetString(plain.ToArray()));
        }
    }

    public static void CheckPrimeInteractive()
    {
        Console.Write("Введите число: ");
        BigInteger n = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        Console.Write("Число раундов (по умолчанию 12): ");
        string roundsInput = (Console.ReadLine() ?? "").Trim();
        int rounds = int.TryParse(roundsInput, out int r) && r > 0 ? r : 12;

        Console.WriteLine(IsProbablePrimeMillerRabin(n, rounds) ? "Вероятно простое" : "Составное");
    }

    public static void AttackInteractive()
    {
        Console.Write("Введите n: ");
        BigInteger n = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        Console.Write("Введите e: ");
        BigInteger e = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        Console.Write("Введите ШТ: ");
        string ct = (Console.ReadLine() ?? "").Trim();

        SolveTask52(n, e, ct);
    }

    public static bool IsProbablePrimeMillerRabin(BigInteger n, int rounds = 12)
    {
        if (n < 2) return false;
        if (n == 2 || n == 3) return true;
        if (n % 2 == 0) return false;

        int[] smallPrimes = { 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37 };
        foreach (int sp in smallPrimes)
        {
            if (n == sp) return true;
            if (n % sp == 0) return false;
        }

        BigInteger d = n - 1;
        int r = 0;
        while (d % 2 == 0)
        {
            d /= 2;
            r++;
        }

        for (int i = 0; i < rounds; i++)
        {
            BigInteger a = 2 + (BigInteger.Abs(new BigInteger(Guid.NewGuid().ToByteArray())) % (n - 3));
            BigInteger x = BigInteger.ModPow(a, d, n);

            if (x == 1 || x == n - 1)
                continue;

            bool composite = true;
            for (int j = 1; j < r; j++)
            {
                x = BigInteger.ModPow(x, 2, n);
                if (x == n - 1)
                {
                    composite = false;
                    break;
                }
            }

            if (composite)
                return false;
        }

        return true;
    }

    public static (BigInteger gcd, BigInteger x, BigInteger y) ExtendedGcd(BigInteger a, BigInteger b)
    {
        if (b == 0)
            return (a, 1, 0);

        var (g, x1, y1) = ExtendedGcd(b, a % b);
        BigInteger x = y1;
        BigInteger y = x1 - (a / b) * y1;
        return (g, x, y);
    }

    public static BigInteger ModInverse(BigInteger a, BigInteger m)
    {
        var (g, x, _) = ExtendedGcd(a, m);
        if (g != 1)
            throw new ArithmeticException("Обратного элемента не существует");

        BigInteger res = x % m;
        if (res < 0) res += m;
        return res;
    }

    public static BigInteger FactorizePollardRho(BigInteger n)
    {
        if (n % 2 == 0) return 2;
        if (IsProbablePrimeMillerRabin(n)) return n;

        for (BigInteger c = 1; c < 20; c++)
        {
            BigInteger x = 2;
            BigInteger y = 2;
            BigInteger d = 1;

            while (d == 1)
            {
                x = (BigInteger.ModPow(x, 2, n) + c) % n;
                y = (BigInteger.ModPow(y, 2, n) + c) % n;
                y = (BigInteger.ModPow(y, 2, n) + c) % n;

                BigInteger diff = x >= y ? x - y : y - x;
                d = BigInteger.GreatestCommonDivisor(diff, n);
            }

            if (d > 1 && d < n)
                return d;
        }

        for (BigInteger i = 3; i * i <= n; i += 2)
        {
            if (n % i == 0)
                return i;
        }

        return n;
    }

    public static List<BigInteger> SplitCiphertextToBlocks(string ctDigits, BigInteger n)
    {
        string s = ctDigits.Trim();
        var blocks = new List<BigInteger>();
        int i = 0;

        while (i < s.Length)
        {
            int j = s.Length;
            bool parsed = false;

            while (j > i)
            {
                string part = s.Substring(i, j - i);
                if (!(part.Length > 1 && part[0] == '0') && BigInteger.TryParse(part, out BigInteger val) && val < n)
                {
                    blocks.Add(val);
                    i = j;
                    parsed = true;
                    break;
                }
                j--;
            }

            if (!parsed)
                throw new FormatException($"Не удалось разбить шифртекст с позиции {i}");
        }

        return blocks;
    }

    public static void SolveTask52(BigInteger n, BigInteger e, string ct)
    {
        BigInteger p = FactorizePollardRho(n);
        BigInteger q = n / p;
        if (p > q) (p, q) = (q, p);

        BigInteger phi = (p - 1) * (q - 1);
        BigInteger d = ModInverse(e, phi);

        Console.WriteLine($"p = {p}, q = {q}");
        Console.WriteLine($"phi(n) = {phi}");
        Console.WriteLine($"d = {d}");

        var blocks = SplitCiphertextToBlocks(ct, n);
        Console.WriteLine("Блоки: " + string.Join(", ", blocks));

        var plainNums = new List<BigInteger>();
        var bytes = new List<byte>();
        foreach (var c in blocks)
        {
            BigInteger m = BigInteger.ModPow(c, d, n);
            plainNums.Add(m);
            byte[] b = m.ToByteArray(isUnsigned: true, isBigEndian: true);
            bytes.AddRange(b.Length == 0 ? new byte[] { 0 } : b);
        }

        Console.WriteLine("m_i: " + string.Join(", ", plainNums));
        Console.WriteLine("HEX: " + Convert.ToHexString(bytes.ToArray()));
        Console.WriteLine("ASCII: " + Encoding.ASCII.GetString(bytes.ToArray()));
    }
}