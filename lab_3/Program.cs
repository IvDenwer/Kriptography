using System.Collections;
using System.IO;
using System.Linq.Expressions;
using System.Text;


public class App
{
    private static readonly int[] MASTER_KEY = {0x1A2B, 0x3C4D, 0x5E6F, 0x7A8B, 0x9C0D, 0xE1F2, 0xA3B4, 0xC5D6}; 
public const int ROUNDS = 5;
private static readonly int[] IV = {0xAAAA, 0xBBBB, 0xCCCC, 0xDDDD, 0xEEEE, 0xFFFF, 0x1111, 0x2222};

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
            string command = Console.ReadLine() ?? "";
            switch (command)
            {
                case "CBC" :
                CBC();
                isActive = false;
                break;

                case"hash":
                Console.WriteLine("Введи текст для хэширования:");
                Console.Write("> ");
                string text = Console.ReadLine() ?? "";
                byte[] allBytes = Encoding.UTF8.GetBytes(text);
                int[] hash128 = ComputeHash128(allBytes);
                uint hash32 = ComputeHash32(allBytes);
                Console.WriteLine("\nХэш 128бит: " + string.Join("", hash128.Select(x => x.ToString("X4"))));
                Console.WriteLine("Хэш 32бита: " + $"{hash32:X8}");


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
    public static uint ComputeHash32(byte[] allBytes)
{
    int[] h128 = ComputeHash128(allBytes);
    return ((uint)(h128[0] & 0xFFFF) << 16) | (uint)(h128[1] & 0xFFFF);
}
    public static int[] ComputeHash128(byte[] data)
    {
        int[] key = new int[8];
        Array.Copy(IV, key, 8);
        int byteLength = data.Length;
        int paddindLength = (16 - (byteLength % 16)) % 16;
        byte[] paddedBytes = new byte[byteLength + paddindLength];
        Array.Copy(data, paddedBytes, byteLength);
        for(int i = 0; i < paddedBytes.Length; i += 16)
        {
            byte[] block128 = new byte[16];
            Array.Copy(paddedBytes, i, block128, 0, 16);
            int[] subBlocks16 = new int[8];

            for(int j = 0; j < 16; j += 2)
            {
                int byte1 = block128[j] & 0xFF;
                int byte2 = block128[j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }
            int[] temp1 = XorBlocks(key, subBlocks16);
            int[] ecrypted = runFeistel(temp1, key);
            int[] temp2 = XorBlocks( ecrypted, key);
            key = XorBlocks(temp2, subBlocks16);
        }
        return key;

    }


public static void printHelp()
    {
        Console.WriteLine("\nВведите название команды:");
        Console.WriteLine("-СВС");
        Console.WriteLine("-hash");
        Console.WriteLine("-help");
        Console.WriteLine("-exit");
    }



    public static void CBC()
    {
        string path = "data.txt";
        string[] text = File.ReadAllLines(path);
        processForFeistel(text);


    }

    public static void processForFeistel(String[] text)
    {
        List<int> encryptedData = new();
        int[] prevCipherBlock = new int[8];
        Array.Copy(IV,prevCipherBlock,8);
        String fullText = String.Join("\n", text);
        byte[] allBytes = Encoding.UTF8.GetBytes(fullText);
        int byteLength = allBytes.Length;
        int paddindLength = (16 - (byteLength % 16)) % 16;
        byte[] paddedBytes = new byte[byteLength + paddindLength];
        Array.Copy(allBytes, paddedBytes, byteLength);
        Console.WriteLine("Общий размер данных после выравнивания: " + paddedBytes.Length + " байт");

        for(int i = 0; i < paddedBytes.Length; i += 16)
        {
            byte[] block128 = new byte[16];
            Array.Copy(paddedBytes, i, block128, 0, 16);
            int[] subBlocks16 = new int[8];

            for(int j = 0; j < 16; j += 2)
            {
                int byte1 = block128[j] & 0xFF;
                int byte2 = block128[j + 1] & 0xFF;
                subBlocks16[j / 2] = (byte1 << 8) | byte2;
            }

            int[] encryptedBlock = new int[8];
            int[] xorInput = new int[8];
            for(int b =0; b < 8; b++)
            {
                xorInput[b] = subBlocks16[b] ^ prevCipherBlock[b];
            }
            encryptedBlock = runFeistel(xorInput, MASTER_KEY);
            Array.Copy(encryptedBlock, prevCipherBlock,8);


        foreach(var subBlock in encryptedBlock)
            {
                encryptedData.Add(subBlock);
            }
        }

        saveEncryptedData(encryptedData);
    }

    public static int[] runFeistel(int[] subBlocks16, int[] key)
    {
        int[] currentBlock = new int[8];
        Array.Copy(subBlocks16, currentBlock,8);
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
        return ((val << count ) | (val >>> (16 - count))) & 0xFFFF;
    }

    public static int shiftRight16(int val, int count)
    {
        val &= 0xFFFF;
        count %= 16;
        return((val >>> count) | (val << (16 - count))) & 0xFFFF;
    }

    private static int F1(int x1, int x2, int x3) {
        int notX1 = (~x1) & 0xFFFF;
        int shiftedX2 = shiftRight16(x2, 5);
        int sum = (notX1 + shiftedX2) & 0xFFFF;
        return (sum * x3) & 0xFFFF;
    }

     private static int F2(int x1, int x2, int x3) {
        int part1 = shiftLeft16(x1, 2);
        int part2 = (shiftRight16(x2, 8) + x3) & 0xFFFF;
        return (part1 ^ part2) & 0xFFFF;
    }

    private static int getRoundKey(int[] masterKey, int i) {
        int K_part1 = masterKey[i % 8];
        int K_part2 = masterKey[(i + 1) % 8];
        
        int right = shiftRight16(K_part1, i * 3);
        int left = shiftLeft16(K_part2, i + 11);
        return (right ^ left) & 0xFFFF;
    }   

    public static int[] XorBlocks(int[] a, int[] b)
    {
        int[] result = new int[8];
        for(int i = 0; i < a.Length; i++)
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