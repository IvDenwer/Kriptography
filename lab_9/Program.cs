using System.Security.Cryptography;
using System.Text;

namespace CryptoLab09;

internal static class Program
{
    private const string VariantMessage = "opportunity";
    private const string ExpectedHashHex = "8aaab33740413527c3d6f2be39c6ed2c";
    private const int Pbkdf2Iterations = 4096;
    private const int KeySizeBytes = 32; // 256 бит

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // (1) Определение алгоритма хеширования
        string actualMd5 = ComputeMd5Hex(VariantMessage);
        bool matches = string.Equals(actualMd5, ExpectedHashHex, StringComparison.OrdinalIgnoreCase);
        Console.WriteLine($"[1] Алгоритм H: MD5 | Совпадение: {matches} ({actualMd5})");

        // (2) PKCS5_PBKDF2 с текущей датой в качестве соли
        string saltDate = DateTime.Now.ToString("yyyy-MM-dd");
        byte[] derivedKey = DeriveKeyPbkdf2Md5(VariantMessage, saltDate, Pbkdf2Iterations, KeySizeBytes);
        Console.WriteLine($"[2] Соль: {saltDate} | PBKDF2-HMAC-MD5 (256-bit): {Convert.ToHexString(derivedKey).ToLowerInvariant()}");

        // Демонстрация (3) и (4) на временных файлах
        string workDir = Path.Combine(AppContext.BaseDirectory, "lab09_demo");
        Directory.CreateDirectory(workDir);

        string plainFile = Path.Combine(workDir, "sample.txt");
        File.WriteAllText(plainFile, "Тестовое сообщение для ЛР №9 (вариант 18).");

        // (3) Симметричное шифрование (AES-CBC и AES-ECB)
        string aesCbcEnc = Path.Combine(workDir, "sample.cbc.bin");
        string aesCbcDec = Path.Combine(workDir, "sample.cbc.dec.txt");
        SymmetricFileCipher.EncryptFile(plainFile, aesCbcEnc, derivedKey, CipherMode.CBC, PaddingMode.PKCS7);
        SymmetricFileCipher.DecryptFile(aesCbcEnc, aesCbcDec, derivedKey, CipherMode.CBC, PaddingMode.PKCS7);
        Console.WriteLine($"[3] AES-CBC ок: {File.ReadAllText(aesCbcDec) == File.ReadAllText(plainFile)}");

        string aesEcbEnc = Path.Combine(workDir, "sample.ecb.bin");
        string aesEcbDec = Path.Combine(workDir, "sample.ecb.dec.txt");
        SymmetricFileCipher.EncryptFile(plainFile, aesEcbEnc, derivedKey, CipherMode.ECB, PaddingMode.PKCS7);
        SymmetricFileCipher.DecryptFile(aesEcbEnc, aesEcbDec, derivedKey, CipherMode.ECB, PaddingMode.PKCS7);
        Console.WriteLine($"[3] AES-ECB ок: {File.ReadAllText(aesEcbDec) == File.ReadAllText(plainFile)}");

        // (4) Асимметричное шифрование (RSA-OAEP-SHA256)
        using var rsa = RSA.Create(2048);
        string rsaEnc = Path.Combine(workDir, "sample.rsa.bin");
        string rsaDec = Path.Combine(workDir, "sample.rsa.dec.txt");
        AsymmetricFileCipher.EncryptFile(plainFile, rsaEnc, rsa.ExportRSAPublicKey());
        AsymmetricFileCipher.DecryptFile(rsaEnc, rsaDec, rsa.ExportRSAPrivateKey());
        Console.WriteLine($"[4] RSA-OAEP ок: {File.ReadAllText(rsaDec) == File.ReadAllText(plainFile)}");
    }

    private static string ComputeMd5Hex(string input)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static byte[] DeriveKeyPbkdf2Md5(string password, string salt, int iterations, int outputBytes)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            password: Encoding.UTF8.GetBytes(password),
            salt: Encoding.UTF8.GetBytes(salt),
            iterations: iterations,
            hashAlgorithm: HashAlgorithmName.MD5,
            outputLength: outputBytes);
    }
}

internal static class SymmetricFileCipher
{
    public static void EncryptFile(
        string inputPath,
        string outputPath,
        byte[] key256,
        CipherMode mode,
        PaddingMode padding)
    {
        using var aes = Aes.Create();
        aes.Key = key256;
        aes.Mode = mode;
        aes.Padding = padding;

        if (mode != CipherMode.ECB)
        {
            aes.GenerateIV();
        }

        byte[] plainBytes = File.ReadAllBytes(inputPath);
        using var encryptor = aes.CreateEncryptor();
        byte[] cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        using var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
        if (mode != CipherMode.ECB)
        {
            fs.Write(aes.IV, 0, aes.IV.Length);
        }
        fs.Write(cipherBytes, 0, cipherBytes.Length);
    }

    public static void DecryptFile(
        string inputPath,
        string outputPath,
        byte[] key256,
        CipherMode mode,
        PaddingMode padding)
    {
        byte[] fileBytes = File.ReadAllBytes(inputPath);

        using var aes = Aes.Create();
        aes.Key = key256;
        aes.Mode = mode;
        aes.Padding = padding;

        int offset = 0;
        if (mode != CipherMode.ECB)
        {
            int ivLen = aes.BlockSize / 8;
            byte[] iv = new byte[ivLen];
            Buffer.BlockCopy(fileBytes, 0, iv, 0, ivLen);
            aes.IV = iv;
            offset = ivLen;
        }

        using var decryptor = aes.CreateDecryptor();
        byte[] plainBytes = decryptor.TransformFinalBlock(fileBytes, offset, fileBytes.Length - offset);
        File.WriteAllBytes(outputPath, plainBytes);
    }
}

internal static class AsymmetricFileCipher
{
    public static void EncryptFile(string inputPath, string outputPath, byte[] publicKeyDer)
    {
        using var rsa = RSA.Create();
        rsa.ImportRSAPublicKey(publicKeyDer, out _);

        byte[] plainBytes = File.ReadAllBytes(inputPath);
        byte[] cipherBytes = rsa.Encrypt(plainBytes, RSAEncryptionPadding.OaepSHA256);
        File.WriteAllBytes(outputPath, cipherBytes);
    }

    public static void DecryptFile(string inputPath, string outputPath, byte[] privateKeyDer)
    {
        using var rsa = RSA.Create();
        rsa.ImportRSAPrivateKey(privateKeyDer, out _);

        byte[] cipherBytes = File.ReadAllBytes(inputPath);
        byte[] plainBytes = rsa.Decrypt(cipherBytes, RSAEncryptionPadding.OaepSHA256);
        File.WriteAllBytes(outputPath, plainBytes);
    }
}