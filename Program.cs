
using System;
using System.Globalization;
using System.Text;

namespace MuseumApp;

internal static class Program
{
    private static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
        var application = new MuseumApplication();
        application.Run();
    }
}
