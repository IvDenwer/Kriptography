using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public class App
{
    public const int ROUNDS = 5;
    private static readonly int[] IV = { 0xAAAA, 0xBBBB, 0xCCCC, 0xDDDD, 0xEEEE, 0xFFFF, 0x1111, 0x2222 };

    public static void Main(string[] args)
    {
        UserConsole();
    }

    public static void UserConsole()
    {
        PrintHelp();
        bool isActive = true;

        while (isActive)
        {
            Console.Write("\n> ");
            string command = (Console.ReadLine() ?? "").Trim();

            switch (command)
            {
                case "kdf":
                    RunKdfDemo();
                    break;

                case "bench":
                    RunKdfBenchmarkAndEntropy();
                    break;

                case "help":
                    PrintHelp();
                    break;

                case "exit":
                    isActive = false;
                    break;

                default:
                    Console.WriteLine("Неизвестная команда!");
                    break;
            }
        }
    }

    public static void PrintHelp()
    {
        Console.WriteLine("\nКоманды:");
        Console.WriteLine("- kdf   (сгенерировать ключ из пароля по схеме PBKDF2)");
        Console.WriteLine("- bench (оценка среднего времени и энтропии для n ключей)");
        Console.WriteLine("- help  (список команд)");
        Console.WriteLine("- exit  (выход)");
    }



    public static int[] ComputeHash128(byte[] data)
    {
        int[] key = new int[8];
        Array.Copy(IV, key, 8);

        int byteLength = data.Length;
        int paddingLength = (16 - (byteLength % 16)) % 16;
        if (byteLength == 0) paddingLength = 16;

        byte[] paddedBytes = new byte[byteLength + paddingLength];
        Array.Copy(data, paddedBytes, byteLength);

        for (int i = 0; i < paddedBytes.Length; i += 16)
        {
            int[] subBlocks16 = new int[8];
            for (int j = 0; j < 16; j += 2)
            {
                int byte1 = paddedBytes[i + j] & 0xFF;
                int byte2 = paddedBytes[i + j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }

            int[] temp1 = XorBlocks(key, subBlocks16);
            int[] encrypted = RunFeistel(temp1, key);
            int[] temp2 = XorBlocks(encrypted, key);
            key = XorBlocks(temp2, subBlocks16);
        }

        return key;
    }

    public static int[] RunFeistel(int[] subBlocks16, int[] key)
    {
        int[] currentBlock = new int[8];
        Array.Copy(subBlocks16, currentBlock, 8);

        for (int r = 0; r < ROUNDS; r++)
        {
            int roundKey = GetRoundKey(key, r);
            currentBlock = RoundFeistel(currentBlock, roundKey);
        }

        return currentBlock;
    }

    public static int[] RoundFeistel(int[] m, int roundKey)
    {
        int x1_f1 = m[3];
        int x2_f1 = m[0];
        int x3_f1 = m[5];

        int out4 = m[1] ^ F1(x1_f1, x2_f1, x3_f1);
        int out3 = ShiftLeft16(m[0], 7);
        int out1 = ShiftRight16(m[2], 6);

        int not_m3 = (~m[3]) & 0xFFFF;
        int out5 = not_m3;

        int shifted_m4 = ShiftRight16(m[4], 6);
        int out6 = shifted_m4;
        int out2 = m[5] ^ shifted_m4;

        int xored_m6 = m[6] ^ roundKey;
        int out7 = xored_m6;

        int x1_f2 = xored_m6;
        int x2_f2 = not_m3;
        int x3_f2 = shifted_m4;
        int out0 = m[7] ^ F2(x1_f2, x2_f2, x3_f2);

        return new int[] { out4, out5, out6, out7, out0, out1, out2, out3 };
    }

    public static int ShiftLeft16(int val, int count)
    {
        val &= 0xFFFF;
        count %= 16;
        return ((val << count) | (val >>> (16 - count))) & 0xFFFF;
    }

    public static int ShiftRight16(int val, int count)
    {
        val &= 0xFFFF;
        count %= 16;
        return ((val >>> count) | (val << (16 - count))) & 0xFFFF;
    }

    private static int F1(int x1, int x2, int x3)
    {
        int notX1 = (~x1) & 0xFFFF;
        int shiftedX2 = ShiftRight16(x2, 5);
        int sum = (notX1 + shiftedX2) & 0xFFFF;
        return (sum * x3) & 0xFFFF;
    }

    private static int F2(int x1, int x2, int x3)
    {
        int part1 = ShiftLeft16(x1, 2);
        int part2 = (ShiftRight16(x2, 8) + x3) & 0xFFFF;
        return (part1 ^ part2) & 0xFFFF;
    }

    private static int GetRoundKey(int[] masterKey, int i)
    {
        int kPart1 = masterKey[i % 8];
        int kPart2 = masterKey[(i + 1) % 8];

        int right = ShiftRight16(kPart1, i * 3);
        int left = ShiftLeft16(kPart2, i + 11);
        return (right ^ left) & 0xFFFF;
    }

    public static int[] XorBlocks(int[] a, int[] b)
    {
        int[] result = new int[8];
        for (int i = 0; i < 8; i++)
        {
            result[i] = (a[i] ^ b[i]) & 0xFFFF;
        }
        return result;
    }

    private static byte[] Hash128ToBytes(int[] h)
    {
        byte[] res = new byte[16];
        for (int i = 0; i < 8; i++)
        {
            res[i * 2] = (byte)((h[i] >> 8) & 0xFF);
            res[i * 2 + 1] = (byte)(h[i] & 0xFF);
        }
        return res;
    }



    public static byte[] GenerateSalt(int length = 16)
    {
        byte[] salt = new byte[length];
        RandomNumberGenerator.Fill(salt);
        return salt;
    }

    public static byte[] ComputeHmac128(byte[] key, byte[] message)
    {
        const int blockSize = 16;
        byte[] kPrime = new byte[blockSize];

        if (key.Length > blockSize)
        {
            byte[] hashedKey = Hash128ToBytes(ComputeHash128(key));
            Array.Copy(hashedKey, kPrime, blockSize);
        }
        else
        {
            Array.Copy(key, kPrime, key.Length);
        }

        byte[] innerInput = new byte[blockSize + message.Length];
        for (int i = 0; i < blockSize; i++)
            innerInput[i] = (byte)(kPrime[i] ^ 0x36);
        Array.Copy(message, 0, innerInput, blockSize, message.Length);

        byte[] innerHash = Hash128ToBytes(ComputeHash128(innerInput));

        byte[] outerInput = new byte[blockSize + 16];
        for (int i = 0; i < blockSize; i++)
            outerInput[i] = (byte)(kPrime[i] ^ 0x5C);
        Array.Copy(innerHash, 0, outerInput, blockSize, 16);

        return Hash128ToBytes(ComputeHash128(outerInput));
    }

    public static byte[] DeriveKeyPBKDF2(string password, byte[] salt, int iterations, int dkLen)
    {
        byte[] passBytes = Encoding.UTF8.GetBytes(password);
        const int hLen = 16;
        int blockCount = (dkLen + hLen - 1) / hLen;
        byte[] derivedKey = new byte[dkLen];

        for (int blockIndex = 1; blockIndex <= blockCount; blockIndex++)
        {
            byte[] saltWithIndex = new byte[salt.Length + 4];
            Array.Copy(salt, 0, saltWithIndex, 0, salt.Length);
            saltWithIndex[salt.Length] = (byte)((blockIndex >> 24) & 0xFF);
            saltWithIndex[salt.Length + 1] = (byte)((blockIndex >> 16) & 0xFF);
            saltWithIndex[salt.Length + 2] = (byte)((blockIndex >> 8) & 0xFF);
            saltWithIndex[salt.Length + 3] = (byte)(blockIndex & 0xFF);

            byte[] u = ComputeHmac128(passBytes, saltWithIndex);
            byte[] t = new byte[hLen];
            Array.Copy(u, t, hLen);

            for (int c = 2; c <= iterations; c++)
            {
                u = ComputeHmac128(passBytes, u);
                for (int b = 0; b < hLen; b++)
                    t[b] ^= u[b];
            }

            int offset = (blockIndex - 1) * hLen;
            int bytesToCopy = Math.Min(hLen, dkLen - offset);
            Array.Copy(t, 0, derivedKey, offset, bytesToCopy);
        }

        return derivedKey;
    }

    public static void RunKdfDemo()
    {
        Console.Write("Пароль: ");
        string password = Console.ReadLine() ?? "";

        Console.Write("Число итераций: ");
        int iterations = int.TryParse(Console.ReadLine(), out int it) && it > 0 ? it : 1000;

        Console.Write("Длина ключа (байт): ");
        int dkLen = int.TryParse(Console.ReadLine(), out int len) && len > 0 ? len : 32;

        byte[] salt = GenerateSalt(16);

        Stopwatch sw = Stopwatch.StartNew();
        byte[] key = DeriveKeyPBKDF2(password, salt, iterations, dkLen);
        sw.Stop();

        Console.WriteLine($"\nСоль (16 байт): {Convert.ToHexString(salt)}");
        Console.WriteLine($"Ключ ({dkLen} байт): {Convert.ToHexString(key)}");
        Console.WriteLine($"Время:           {sw.Elapsed.TotalMilliseconds:F2} мс");
    }

    public static void RunKdfBenchmarkAndEntropy()
    {
        Console.Write("Число реализаций n: ");
        int n = int.TryParse(Console.ReadLine(), out int count) && count > 0 ? count : 100;

        Console.Write("Число итераций c: ");
        int iterations = int.TryParse(Console.ReadLine(), out int it) && it > 0 ? it : 1000;

        Console.Write("Длина ключа (байт): ");
        int dkLen = int.TryParse(Console.ReadLine(), out int len) && len > 0 ? len : 32;

        int[] byteFreq = new int[256];
        long totalBytes = 0;

        Stopwatch sw = Stopwatch.StartNew();
        for (int i = 0; i < n; i++)
        {
            byte[] salt = GenerateSalt(16);
            byte[] key = DeriveKeyPBKDF2($"password_{i}", salt, iterations, dkLen);

            foreach (byte b in key)
            {
                byteFreq[b]++;
                totalBytes++;
            }
        }
        sw.Stop();

        double byteEntropy = 0.0;
        for (int i = 0; i < 256; i++)
        {
            if (byteFreq[i] > 0)
            {
                double p = (double)byteFreq[i] / totalBytes;
                byteEntropy -= p * Math.Log2(p);
            }
        }

        long ones = 0;
        for (int i = 0; i < 256; i++)
        {
            ones += (long)byteFreq[i] * int.PopCount(i);
        }
        long totalBits = totalBytes * 8;
        double p1 = (double)ones / totalBits;
        double p0 = 1.0 - p1;
        double bitEntropy = -(p1 > 0 ? p1 * Math.Log2(p1) : 0) - (p0 > 0 ? p0 * Math.Log2(p0) : 0);

        Console.WriteLine($"\n--- Результаты (n = {n}, c = {iterations}, длина ключа = {dkLen} байт) ---");
        Console.WriteLine($"Общее время:         {sw.Elapsed.TotalMilliseconds:F2} мс");
        Console.WriteLine($"Среднее на 1 ключ:   {sw.Elapsed.TotalMilliseconds / n:F2} мс");
        Console.WriteLine($"Энтропия по битам:   {bitEntropy:F6} (идеал: 1.000000)");
        Console.WriteLine($"Энтропия по байтам:  {byteEntropy:F4} (идеал: 8.0000)");
    }
}