using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class App
{
    private static readonly int[] MASTER_KEY = { 0x1A2B, 0x3C4D, 0x5E6F, 0x7A8B, 0x9C0D, 0xE1F2, 0xA3B4, 0xC5D6 };
    public const int ROUNDS = 5;
    private static readonly int[] IV = { 0xAAAA, 0xBBBB, 0xCCCC, 0xDDDD, 0xEEEE, 0xFFFF, 0x1111, 0x2222 };

    public static void Main(string[] args)
    {
        UserConsole();
    }

    public static void UserConsole()
    {
        printHelp();
        bool isActive = true;
        while (isActive)
        {
            Console.Write("\n> ");
            string command = (Console.ReadLine() ?? "").Trim();
            switch (command)
            {
                case "CBC":
                    CBC();
                    isActive = false;
                    break;

                case "hash":
                    Console.WriteLine("Введи текст для хэширования:");
                    Console.Write("> ");
                    string text = Console.ReadLine() ?? "";
                    byte[] allBytes = Encoding.UTF8.GetBytes(text);
                    int[] hash128 = ComputeHash128(allBytes);
                    uint hash32 = ComputeHash32(allBytes);
                    Console.WriteLine("\nХэш 128бит: " + string.Join("", hash128.Select(x => x.ToString("X4"))));
                    Console.WriteLine("Хэш 32бита: " + $"{hash32:X8}");
                    continue;

                case "col1":
                    FindColission128();
                    continue;

                case "col2":
                    FindCollision32Fast("for_collision.txt");
                    continue;

                case "help":
                    printHelp();
                    continue;

                case "exit":
                    isActive = false;
                    break;

                default:
                    Console.WriteLine("\nНеизвестная команда!");
                    break;
            }
        }
    }

   
    public static void FindCollision32Fast(string path)
{
    byte[] original = File.ReadAllBytes(path);
    uint originalHash = ComputeHash32(original);

    var spacePositions = new List<int>();
    for (int i = 0; i < original.Length; i++)
    {
        if (original[i] == (byte)' ')
            spacePositions.Add(i);
    }

    if (spacePositions.Count < 8)
    {
        Console.WriteLine("Слишком мало пробелов");
        return;
    }

    Console.WriteLine($"\nBirthday-поиск коллизии 32 бита для {path}");
    Console.WriteLine($"Исходный H32: {originalHash:X8}");

    var seen = new ConcurrentDictionary<uint, (long Seed, byte Mode)>();

    const long maxAttempts = 200_000L;
    long foundPairHash = -1;
    (long Seed, byte Mode) firstVariant = default;
    (long Seed, byte Mode) secondVariant = default;

    Stopwatch sw = Stopwatch.StartNew();

    Parallel.For(0, maxAttempts, (attempt, state) =>
    {
        if (Volatile.Read(ref foundPairHash) != -1)
        {
            state.Stop();
            return;
        }

        byte mode = (byte)(attempt & 1);
        byte[] candidate = BuildCandidate(original, spacePositions, attempt, mode);
        uint h = ComputeHash32(candidate);

        if (seen.TryGetValue(h, out var existing))
        {
            if (existing.Mode != mode || existing.Seed != attempt)
            {
                byte[] existingBytes = BuildCandidate(original, spacePositions, existing.Seed, existing.Mode);
                if (!existingBytes.AsSpan().SequenceEqual(candidate) &&
                    Interlocked.CompareExchange(ref foundPairHash, h, -1) == -1)
                {
                    firstVariant = existing;
                    secondVariant = (attempt, mode);
                    state.Stop();
                }
            }
        }
        else
        {
            seen.TryAdd(h, (attempt, mode));
        }
    });

    sw.Stop();

    if (foundPairHash != -1)
    {
        byte[] m1 = BuildCandidate(original, spacePositions, firstVariant.Seed, firstVariant.Mode);
        byte[] m2 = BuildCandidate(original, spacePositions, secondVariant.Seed, secondVariant.Mode);

        File.WriteAllBytes("collision_m1.txt", m1);
        File.WriteAllBytes("collision_m2.txt", m2);

        Console.WriteLine($"Коллизия найдена за {sw.Elapsed.TotalSeconds:F2} сек (проверено ~{seen.Count} уникальных хэшей)!");
        Console.WriteLine($"H32(m1) = {ComputeHash32(m1):X8}, H32(m2) = {ComputeHash32(m2):X8}");
        Console.WriteLine("Сохранено в collision_m1.txt и collision_m2.txt");
    }
    else
    {
        Console.WriteLine($"За {sw.Elapsed.TotalSeconds:F2} сек коллизия не найдена (увеличь maxAttempts или добавь больше вариантов мутаций).");
    }
}

private static byte[] BuildCandidate(byte[] original, List<int> spacePositions, long seed, byte mode)
{
    ulong x = (ulong)(seed + 1) * 2685821657736338717UL;

    if (mode == 0)
    {
        int suffixLen = 1 + (int)(x % 16);
        byte[] result = new byte[original.Length + suffixLen];
        Buffer.BlockCopy(original, 0, result, 0, original.Length);
        for (int i = 0; i < suffixLen; i++)
        {
            result[original.Length + i] = ((x >> (i % 64)) & 1UL) == 0 ? (byte)' ' : (byte)'\t';
        }
        return result;
    }
    else
    {
        byte[] result = (byte[])original.Clone();
        int mutations = 1 + (int)((x >> 16) % 8);
        for (int m = 0; m < mutations; m++)
        {
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            int idx = spacePositions[(int)((x * 2685821657736338717UL) % (ulong)spacePositions.Count)];
            result[idx] = (byte)'\t';
        }
        return result;
    }
}

    public static void FindColission128()
    {
        byte[] m1 = Encoding.UTF8.GetBytes("Hello");
        byte[] m2 = Encoding.UTF8.GetBytes("Hello\0");

        int[] h1 = ComputeHash128(m1);
        int[] h2 = ComputeHash128(m2);

        string hex1 = string.Join("", h1.Select(x => (x & 0xFFFF).ToString("X4")));
        string hex2 = string.Join("", h2.Select(x => (x & 0xFFFF).ToString("X4")));

        Console.WriteLine("\n--- Поиск коллизии 128 бит (Пункт 1) ---");
        Console.WriteLine($"m1: \"Hello\" (длина {m1.Length} байт)");
        Console.WriteLine($"m2: \"Hello\\0\" (длина {m2.Length} байт)");
        Console.WriteLine($"m1 и m2 различны: {!m1.SequenceEqual(m2)}");
        Console.WriteLine($"H(m1) = {hex1}");
        Console.WriteLine($"H(m2) = {hex2}");
        Console.WriteLine($"Коллизия найдена (H(m1) == H(m2)): {h1.SequenceEqual(h2)}");
    }

    public static uint ComputeHash32(byte[] allBytes)
    {
        int[] h128 = ComputeHash128(allBytes);
        return ((uint)(h128[0] & 0xFFFF) << 16) | (uint)(h128[1] & 0xFFFF);
    }

    public static int[] ComputeHash128(byte[] data)
    {
        return ComputeHash128FromState(data, data.Length, IV);
    }

    public static uint ComputeHash32FromState(byte[] data, int byteLength, int[] startState)
    {
        int[] h128 = ComputeHash128FromState(data, byteLength, startState);
        return ((uint)(h128[0] & 0xFFFF) << 16) | (uint)(h128[1] & 0xFFFF);
    }

    public static int[] ComputeHash128FromState(byte[] data, int byteLength, int[] startState)
    {
        int[] key = new int[8];
        Array.Copy(startState, key, 8);

        int paddindLength = (16 - (byteLength % 16)) % 16;
        if (byteLength == 0) paddindLength = 16;

        int totalLen = byteLength + paddindLength;
        Span<byte> paddedBytes = stackalloc byte[totalLen];
        paddedBytes.Clear();
        data.AsSpan(0, byteLength).CopyTo(paddedBytes);

        int[] subBlocks16 = new int[8];
        for (int i = 0; i < totalLen; i += 16)
        {
            for (int j = 0; j < 16; j += 2)
            {
                int byte1 = paddedBytes[i + j] & 0xFF;
                int byte2 = paddedBytes[i + j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }

            int[] temp1 = XorBlocks(key, subBlocks16);
            int[] ecrypted = runFeistel(temp1, key);
            int[] temp2 = XorBlocks(ecrypted, key);
            key = XorBlocks(temp2, subBlocks16);
        }
        return key;
    }

    public static void printHelp()
    {
        Console.WriteLine("\nВведите название команды:");
        Console.WriteLine("-CBC");
        Console.WriteLine("-hash");
        Console.WriteLine("-col1");
        Console.WriteLine("-col2");
        Console.WriteLine("-help");
        Console.WriteLine("-exit");
    }

    public static void CBC()
    {
        string path = "data.txt";
        string[] text = File.ReadAllLines(path);
        processForFeistel(text);
    }

    public static void processForFeistel(string[] text)
    {
        List<int> encryptedData = new();
        int[] prevCipherBlock = new int[8];
        Array.Copy(IV, prevCipherBlock, 8);
        string fullText = string.Join("\n", text);
        byte[] allBytes = Encoding.UTF8.GetBytes(fullText);
        int byteLength = allBytes.Length;
        int paddindLength = (16 - (byteLength % 16)) % 16;
        byte[] paddedBytes = new byte[byteLength + paddindLength];
        Array.Copy(allBytes, paddedBytes, byteLength);
        Console.WriteLine("Общий размер данных после выравнивания: " + paddedBytes.Length + " байт");

        for (int i = 0; i < paddedBytes.Length; i += 16)
        {
            byte[] block128 = new byte[16];
            Array.Copy(paddedBytes, i, block128, 0, 16);
            int[] subBlocks16 = new int[8];

            for (int j = 0; j < 16; j += 2)
            {
                int byte1 = block128[j] & 0xFF;
                int byte2 = block128[j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }

            int[] xorInput = new int[8];
            for (int b = 0; b < 8; b++)
            {
                xorInput[b] = subBlocks16[b] ^ prevCipherBlock[b];
            }
            int[] encryptedBlock = runFeistel(xorInput, MASTER_KEY);
            Array.Copy(encryptedBlock, prevCipherBlock, 8);

            foreach (var subBlock in encryptedBlock)
            {
                encryptedData.Add(subBlock);
            }
        }

        saveEncryptedData(encryptedData);
    }

    public static int[] runFeistel(int[] subBlocks16, int[] key)
    {
        int[] currentBlock = new int[8];
        Array.Copy(subBlocks16, currentBlock, 8);
        for (int r = 0; r < ROUNDS; r++)
        {
            int roundKey = getRoundKey(key, r);
            currentBlock = roundFeistel(currentBlock, roundKey);
        }
        return currentBlock;
    }

    public static int[] roundFeistel(int[] m, int roundKey)
    {
        int x1_f1 = m[3];
        int x2_f1 = m[0];
        int x3_f1 = m[5];

        int out4 = m[1] ^ F1(x1_f1, x2_f1, x3_f1);
        int out3 = shiftLeft16(m[0], 7);
        int out1 = shiftRight16(m[2], 6);

        int not_m3 = (~m[3]) & 0xFFFF;
        int out5 = not_m3;

        int shifted_m4 = shiftRight16(m[4], 6);
        int out6 = shifted_m4;
        int out2 = m[5] ^ shifted_m4;

        int xored_m6 = m[6] ^ roundKey;
        int out7 = xored_m6;

        int x1_f2 = xored_m6;
        int x2_f2 = not_m3;
        int x3_f2 = shifted_m4;
        int out0 = m[7] ^ F2(x1_f2, x2_f2, x3_f2);

        int[] nextM = new int[8];
        nextM[4] = out0;
        nextM[5] = out1;
        nextM[6] = out2;
        nextM[7] = out3;
        nextM[0] = out4;
        nextM[1] = out5;
        nextM[2] = out6;
        nextM[3] = out7;

        return nextM;
    }

    public static int shiftLeft16(int val, int count)
    {
        val &= 0xFFFF;
        count %= 16;
        return ((val << count) | (val >>> (16 - count))) & 0xFFFF;
    }

    public static int shiftRight16(int val, int count)
    {
        val &= 0xFFFF;
        count %= 16;
        return ((val >>> count) | (val << (16 - count))) & 0xFFFF;
    }

    private static int F1(int x1, int x2, int x3)
    {
        int notX1 = (~x1) & 0xFFFF;
        int shiftedX2 = shiftRight16(x2, 5);
        int sum = (notX1 + shiftedX2) & 0xFFFF;
        return (sum * x3) & 0xFFFF;
    }

    private static int F2(int x1, int x2, int x3)
    {
        int part1 = shiftLeft16(x1, 2);
        int part2 = (shiftRight16(x2, 8) + x3) & 0xFFFF;
        return (part1 ^ part2) & 0xFFFF;
    }

    private static int getRoundKey(int[] masterKey, int i)
    {
        int K_part1 = masterKey[i % 8];
        int K_part2 = masterKey[(i + 1) % 8];

        int right = shiftRight16(K_part1, i * 3);
        int left = shiftLeft16(K_part2, i + 11);
        return (right ^ left) & 0xFFFF;
    }

    public static int[] XorBlocks(int[] a, int[] b)
    {
        int[] result = new int[8];
        for (int i = 0; i < a.Length; i++)
        {
            result[i] = (a[i] ^ b[i]) & 0xFFFF;
        }
        return result;
    }

    public static void saveEncryptedData(List<int> data)
    {
        File.AppendAllLines("encryptedData.txt", data.Select(n => n.ToString()));
    }
}