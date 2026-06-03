using System;
using NWaves.Transforms;
class Program
{
    static void Main()
    {
        Console.WriteLine("NWaves transform types:");
        var t = new Fft(8);
        Console.WriteLine(t.GetType());
    }
}
