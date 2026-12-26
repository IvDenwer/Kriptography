using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

public class App
{
    public record EcPoint(BigInteger X, BigInteger Y, bool IsInfinity = false)
    {
        public static readonly EcPoint Infinity = new(0, 0, true);
    }

    public record CurveParams(BigInteger P, BigInteger A, BigInteger B, EcPoint G, BigInteger N);

    public static void Main()
    {
        CurveParams curve = GetDefaultCurve();

        while (true)
        {
            Console.WriteLine("\n1 - ECDSA (генерация, подпись, проверка)");
            Console.WriteLine("2 - ECDH (общий секрет)");
            Console.WriteLine("3 - Задать свои параметры кривой и точку G");
            Console.WriteLine("4 - Автотест");
            Console.WriteLine("0 - Выход");
            Console.Write("> ");

            string cmd = (Console.ReadLine() ?? "").Trim();
            if (cmd == "0") break;

            switch (cmd)
            {
                case "1":
                    RunEcdsaDemo(curve);
                    break;
                case "2":
                    RunEcdhDemo(curve);
                    break;
                case "3":
                    curve = ReadCurveParams();
                    break;
                case "4":
                    RunTests(curve);
                    break;
                default:
                    Console.WriteLine("Неизвестная команда");
                    break;
            }
        }
    }

    private static CurveParams GetDefaultCurve()
    {
        BigInteger p = BigInteger.Parse("0ffffffff00000001000000000000000000000000ffffffffffffffffffffffff", System.Globalization.NumberStyles.HexNumber);
        BigInteger a = p - 3;
        BigInteger b = BigInteger.Parse("05ac635d8aa3a93e7b3ebbd55769886bc651d06b0cc53b0f63bce3c3e27d2604b", System.Globalization.NumberStyles.HexNumber);
        BigInteger gx = BigInteger.Parse("06b17d1f2e12c4247f8bce6e563a440f277037d812deb33a0f4a13945d898c296", System.Globalization.NumberStyles.HexNumber);
        BigInteger gy = BigInteger.Parse("04fe342e2fe1a7f9b8ee7eb4a7c0f9e162bce33576b315ececbb6406837bf51f5", System.Globalization.NumberStyles.HexNumber);
        BigInteger n = BigInteger.Parse("0ffffffff00000000ffffffffffffffffbce6faada7179e84f3b9cac2fc632551", System.Globalization.NumberStyles.HexNumber);
        return new CurveParams(p, a, b, new EcPoint(gx, gy), n);
    }

    private static CurveParams ReadCurveParams()
    {
        Console.Write("p: ");
        BigInteger p = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
        Console.Write("a: ");
        BigInteger a = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
        Console.Write("b: ");
        BigInteger b = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
        Console.Write("Gx: ");
        BigInteger gx = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
        Console.Write("Gy: ");
        BigInteger gy = BigInteger.Parse((Console.ReadLine() ?? "").Trim());
        Console.Write("n (порядок G): ");
        BigInteger n = BigInteger.Parse((Console.ReadLine() ?? "").Trim());

        EcPoint g = new(Mod(gx, p), Mod(gy, p));
        if (!IsOnCurve(g, p, a, b))
            Console.WriteLine("Внимание: точка G не лежит на кривой");

        return new CurveParams(p, a, b, g, n);
    }

    private static void RunEcdsaDemo(CurveParams c)
    {
        Console.Write("Сообщение: ");
        string msg = Console.ReadLine() ?? "";

        Console.Write("Приватный ключ d (Enter - случайно): ");
        string dStr = (Console.ReadLine() ?? "").Trim();
        BigInteger d = string.IsNullOrEmpty(dStr) ? RandomScalar(c.N) : Mod(BigInteger.Parse(dStr), c.N);
        if (d == 0) d = 1;

        EcPoint q = ScalarMul(d, c.G, c.P, c.A);
        Console.WriteLine($"d = {d}");
        Console.WriteLine($"Q = ({q.X}, {q.Y})");

        (BigInteger r, BigInteger s) = SignEcdsa(msg, d, c);
        Console.WriteLine($"Подпись: r = {r}, s = {s}");

        bool ok = VerifyEcdsa(msg, r, s, q, c);
        Console.WriteLine($"Проверка: {ok}");

        Console.Write("Проверить изменённое сообщение? (y/n): ");
        if ((Console.ReadLine() ?? "").Trim().ToLowerInvariant() == "y")
        {
            Console.Write("Другое сообщение: ");
            string other = Console.ReadLine() ?? "";
            Console.WriteLine($"Проверка другого сообщения: {VerifyEcdsa(other, r, s, q, c)}");
        }
    }

    private static void RunEcdhDemo(CurveParams c)
    {
        Console.Write("Приватный ключ A: ");
        string aStr = (Console.ReadLine() ?? "").Trim();
        BigInteger da = string.IsNullOrEmpty(aStr) ? RandomScalar(c.N) : Mod(BigInteger.Parse(aStr), c.N);
        if (da == 0) da = 1;

        Console.Write("Приватный ключ B (Enter - случайно): ");
        string bStr = (Console.ReadLine() ?? "").Trim();
        BigInteger db = string.IsNullOrEmpty(bStr) ? RandomScalar(c.N) : Mod(BigInteger.Parse(bStr), c.N);
        if (db == 0) db = 1;

        EcPoint pubA = ScalarMul(da, c.G, c.P, c.A);
        EcPoint pubB = ScalarMul(db, c.G, c.P, c.A);

        EcPoint secretA = ComputeEcdhSecret(da, pubB, c.P, c.A);
        EcPoint secretB = ComputeEcdhSecret(db, pubA, c.P, c.A);

        Console.WriteLine($"PubA = ({pubA.X}, {pubA.Y})");
        Console.WriteLine($"PubB = ({pubB.X}, {pubB.Y})");
        Console.WriteLine($"SecretA = ({secretA.X}, {secretA.Y})");
        Console.WriteLine($"SecretB = ({secretB.X}, {secretB.Y})");
        Console.WriteLine($"Совпали: {!secretA.IsInfinity && !secretB.IsInfinity && secretA.X == secretB.X && secretA.Y == secretB.Y}");
    }

    private static void RunTests(CurveParams c)
    {
        string msg = "test message 6";
        BigInteger d = RandomScalar(c.N);
        EcPoint q = ScalarMul(d, c.G, c.P, c.A);
        var (r, s) = SignEcdsa(msg, d, c);
        bool v1 = VerifyEcdsa(msg, r, s, q, c);
        bool v2 = VerifyEcdsa(msg + "!", r, s, q, c);

        BigInteger da = RandomScalar(c.N);
        BigInteger db = RandomScalar(c.N);
        EcPoint sA = ComputeEcdhSecret(da, ScalarMul(db, c.G, c.P, c.A), c.P, c.A);
        EcPoint sB = ComputeEcdhSecret(db, ScalarMul(da, c.G, c.P, c.A), c.P, c.A);
        bool ecdhOk = sA.X == sB.X && sA.Y == sB.Y;

        Console.WriteLine($"ECDSA valid={v1}, tampered={v2}, ECDH match={ecdhOk}");
    }

    public static (BigInteger r, BigInteger s) SignEcdsa(string message, BigInteger d, CurveParams c)
    {
        BigInteger z = HashToScalar(message, c.N);

        while (true)
        {
            BigInteger k = RandomScalar(c.N);
            EcPoint p = ScalarMul(k, c.G, c.P, c.A);
            if (p.IsInfinity) continue;

            BigInteger r = Mod(p.X, c.N);
            if (r == 0) continue;

            BigInteger kInv = ModInverse(k, c.N);
            BigInteger s = Mod(kInv * (z + r * d), c.N);
            if (s == 0) continue;

            return (r, s);
        }
    }

    public static bool VerifyEcdsa(string message, BigInteger r, BigInteger s, EcPoint q, CurveParams c)
    {
        if (r <= 0 || r >= c.N || s <= 0 || s >= c.N)
            return false;
        if (q.IsInfinity || !IsOnCurve(q, c.P, c.A, c.B))
            return false;

        BigInteger z = HashToScalar(message, c.N);
        BigInteger w = ModInverse(s, c.N);
        BigInteger u1 = Mod(z * w, c.N);
        BigInteger u2 = Mod(r * w, c.N);

        EcPoint p1 = ScalarMul(u1, c.G, c.P, c.A);
        EcPoint p2 = ScalarMul(u2, q, c.P, c.A);
        EcPoint x = AddPoints(p1, p2, c.P, c.A);

        if (x.IsInfinity)
            return false;

        return Mod(x.X, c.N) == r;
    }

    public static EcPoint ComputeEcdhSecret(BigInteger privKey, EcPoint peerPubKey, BigInteger p, BigInteger a)
    {
        if (peerPubKey.IsInfinity)
            return EcPoint.Infinity;
        return ScalarMul(privKey, peerPubKey, p, a);
    }

    public static bool IsOnCurve(EcPoint pt, BigInteger p, BigInteger a, BigInteger b)
    {
        if (pt.IsInfinity) return true;
        BigInteger lhs = Mod(pt.Y * pt.Y, p);
        BigInteger rhs = Mod(pt.X * pt.X * pt.X + a * pt.X + b, p);
        return lhs == rhs;
    }

    public static EcPoint AddPoints(EcPoint p1, EcPoint p2, BigInteger p, BigInteger a)
    {
        if (p1.IsInfinity) return p2;
        if (p2.IsInfinity) return p1;

        if (p1.X == p2.X && Mod(p1.Y + p2.Y, p) == 0)
            return EcPoint.Infinity;

        BigInteger lambda;
        if (p1.X == p2.X && p1.Y == p2.Y)
        {
            BigInteger num = Mod(3 * p1.X * p1.X + a, p);
            BigInteger den = ModInverse(Mod(2 * p1.Y, p), p);
            lambda = Mod(num * den, p);
        }
        else
        {
            BigInteger num = Mod(p2.Y - p1.Y, p);
            BigInteger den = ModInverse(Mod(p2.X - p1.X, p), p);
            lambda = Mod(num * den, p);
        }

        BigInteger x3 = Mod(lambda * lambda - p1.X - p2.X, p);
        BigInteger y3 = Mod(lambda * (p1.X - x3) - p1.Y, p);
        return new EcPoint(x3, y3);
    }

    public static EcPoint ScalarMul(BigInteger k, EcPoint pt, BigInteger p, BigInteger a)
    {
        BigInteger scalar = Mod(k, p * 2);
        if (scalar == 0 || pt.IsInfinity)
            return EcPoint.Infinity;

        EcPoint result = EcPoint.Infinity;
        EcPoint addend = pt;

        while (scalar > 0)
        {
            if ((scalar & 1) == 1)
                result = AddPoints(result, addend, p, a);

            addend = AddPoints(addend, addend, p, a);
            scalar >>= 1;
        }

        return result;
    }

    private static BigInteger HashToScalar(string message, BigInteger n)
    {
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(message));
        BigInteger z = new(digest, isUnsigned: true, isBigEndian: true);
        return Mod(z, n);
    }

    private static BigInteger RandomScalar(BigInteger n)
    {
        byte[] buf = n.ToByteArray(isUnsigned: true, isBigEndian: true);
        while (true)
        {
            RandomNumberGenerator.Fill(buf);
            BigInteger k = new(buf, isUnsigned: true, isBigEndian: true);
            if (k >= 1 && k < n)
                return k;
        }
    }

    private static BigInteger Mod(BigInteger x, BigInteger m)
    {
        BigInteger r = x % m;
        return r < 0 ? r + m : r;
    }

    private static BigInteger ModInverse(BigInteger a, BigInteger m)
    {
        BigInteger oldR = Mod(a, m), r = m;
        BigInteger oldS = 1, s = 0;

        while (r != 0)
        {
            BigInteger q = oldR / r;
            (oldR, r) = (r, oldR - q * r);
            (oldS, s) = (s, oldS - q * s);
        }

        return Mod(oldS, m);
    }
}