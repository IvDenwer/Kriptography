using System;
using System.Dynamic;
using System.Numerics;
using ScottPlot;


class Program {
    static void Main()
    {
        BigInteger[] p = {227, 787, 3203, 13267, 49999, 199999, 899983, 14999987, 239999987, 3297812131};
        BigInteger[] q = {251, 991, 3911, 15443, 60047, 239987, 999979, 15999971, 259999979, 4289455783};
        BigInteger[] x0 = {12345, 54321, 1234567, 9876543, 123456789, 9876543210, 12345678901, 98765432109, 1234567890123, 10273012559610335246};
        for(int i =0; i < p.Length; i++)
        {
            PrintResults(p[i], q[i], x0[i], i);
        }
    }

    public static BigInteger[] Generator(BigInteger p, BigInteger q, BigInteger x0, int iteration)
    {
        BigInteger[] result = new BigInteger[iteration];
        result[0] = x0;
        BigInteger M = p * q;
        for (int i = 1; i < iteration; i++)
        {
            result[i] = BigInteger.Pow(result[i-1], 2) % M;
        }
        return result;
    }

    public static void Draw(ref BigInteger[] data, BigInteger p, BigInteger q, BigInteger x0, int count)
    {
        double[] doubleData = new double[data.Length];
        for (int i = 0; i < data.Length; i++) doubleData[i] = (double)data[i];
        double[] x = new double[doubleData.Length];
        for(int i =0; i < x.Length; i++) x[i] = i;
        
        Plot myplot = new();
        myplot.Title($"Случайность генератора с данными p = {p}, q = {q}, x0 ={x0}");
        myplot.XLabel("Индекс элемента");
        myplot.YLabel("Случайное число");
        var scatter = myplot.Add.Scatter(x, doubleData);
        scatter.LineWidth = 0;
        scatter.Color = Colors.Blue.WithAlpha(0.6);
        string filePath = $"/home/ivden/projects/bbs/plot{count+1}.png";
        scatter.MarkerStyle.Size = 5;
        scatter.MarkerStyle.Shape = ScottPlot.MarkerShape.FilledCircle;

        myplot.SavePng(filePath,800,500);

    }

    public static int FindPeriod(ref BigInteger[] data)
    {
        Dictionary<BigInteger, int> points = new Dictionary<BigInteger, int>();
        int period = 0;
        for(int i = 0; i < data.Length; i++)
        {
            BigInteger currentPoint = data[i];
            if (points.ContainsKey(currentPoint))
            {
                 period = i - points[currentPoint];
                 return period;
            }
            else
            {
                points.Add(currentPoint,i);
            }
        }
        return 0;
    }

    public static void RecursionController(BigInteger p, BigInteger q, BigInteger x0,int n)
    {
        if(n > 10000)
        {
           Console.WriteLine($"\nПериод алгоритма слишком велик!");
           return;  
        }
        BigInteger[] data = Generator(p,q,x0,n);
        int period = FindPeriod(ref data);
        if (period == 0)    
        {
            n += 1000;
            RecursionController(p,q,x0, n);
        }
        else Console.WriteLine($"\nПериод алгоритма равен: {period}");
    }

    public static void FrequencyTest(ref BigInteger[] data)
    {
        int one = 0;
        int zero = 0;

        for(int i = 0; i < data.Length; i++)
        {
            int bit = (int)(data[i]%2);
            if(bit==1) one++;
            else zero++;
        }
        double p1 = (double)one / data.Length;
        double p0 = (double)zero / data.Length;



        Console.WriteLine($"Частотный тест: \nВероятность встречи 1 - {p1} \nВероятность встречи 0 - {p0}");


    }

    public static void PrintResults(BigInteger p, BigInteger q, BigInteger x0, int count)
    {
         if (p % 4 == 3 && q % 4 == 3)
        {
        Console.WriteLine($"\nНабор данных {count + 1}, p = {p}, q = {q}, x0 = {x0}");
           BigInteger[] result = Generator(p,q,x0,10000);
           Draw(ref result,p,q,x0, count);
           RecursionController(p,q,x0, 1000);
           FrequencyTest(ref result);
        }else Console.WriteLine("Числа p и q не соответсвуют требованиям");
    
    }

}