using System.IO;


public class App
{
    private static readonly int[] MASTER_KEY = {0x1A2B, 0x3C4D, 0x5E6F, 0x7A8B, 0x9C0D, 0xE1F2, 0xA3B4, 0xC5D6}; 
public const int ROUNDS = 5;
private static readonly int[] IV = {0xAAAA, 0xBBBB, 0xCCCC, 0xDDDD, 0xEEEE, 0xFFFF, 0x1111, 0x2222};

public static void Main(string[] args)
    {
        string path = "data.txt";
        string[] text = File.ReadAllLines(path);
        foreach(string line in text){ Console.WriteLine(line);

        }
    }

    public static void UserConsole()
    {
        bool isActive = true;
        while (isActive)
        {
            Console.WriteLine(">");

        }
    }

}