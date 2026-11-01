using System;
using System.Numerics;
using ScottPlot;


class Program {
    static void Main()
    {
        BigInteger p = 1000000007;
        BigInteger q = 2000000011;
        BigInteger x0 = 987654321;
        if (p % 4 == 3 && q % 4 == 3)
        {
           BigInteger[] result = Generator(p,q,x0,1000);
           Draw(ref result);
        }else Console.WriteLine("Числа p и q не соответсвуют требованиям");
        BigInteger[] data = Generator(p,q,x0,100000000);
        int period = FindPeriod(ref data);
        if(period == 0)Console.WriteLine("Период неизвестен!");
        else Console.WriteLine($"Период равен: {period}");
    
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

    public static void Draw(ref BigInteger[] data)
    {
        double[] doubleData = new double[data.Length];
        for (int i = 0; i < data.Length; i++) doubleData[i] = (double)data[i];
        double[] x = new double[doubleData.Length];
        for(int i =0; i < x.Length; i++) x[i] = i;
        
        Plot myplot = new();
        myplot.Title("Случайность генератора");
        myplot.XLabel("Индекс элемента");
        myplot.YLabel("Случайное число");
        var scatter = myplot.Add.Scatter(x, doubleData);
        scatter.LineWidth = 0;
        scatter.Color = Colors.Blue.WithAlpha(0.6);
        string filePath = "/home/ivden/projects/bbs/plot.png";
        scatter.MarkerStyle.Size = 5;
        scatter.MarkerStyle.Shape = ScottPlot.MarkerShape.FilledCircle;

        myplot.SavePng(filePath,800,500);
        Console.WriteLine("Готово");

    }

    public static int FindPeriod(ref BigInteger[] data)
    {
        Dictionary<BigInteger, int> points = new Dictionary<BigInteger, int>();
        for(int i = 0; i < data.Length; i++)
        {
            BigInteger currentPoint = data[i];
            if (points.ContainsKey(currentPoint))
            {
                int firstPoint = points[currentPoint];
                int period = i - firstPoint;
                return period;
            }
            else
            {
                points.Add(currentPoint,i);

            }
        }
        return 0;
    }

    public static void RecursionController(int n)
    {

        BigInteger p = 1000000007;
        BigInteger q = 2000000011;
        BigInteger x0 = 987654321;
        BigInteger[] data = Generator(p,q,x0,n);
        int period = FindPeriod(ref data);
        if (period == 0)
        {
            n += 10000;
            RecursionController(n);
        }
        else Console.WriteLine($"Период алгоритма равен: {period}");
    }

}