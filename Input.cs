using System;
using System.Globalization;

namespace MuseumApp;

internal static class Input
{
    public static string ReadText(string message)
    {
        string text = string.Empty;
        while (true)
        {
            Console.Write(message);
            text = Console.ReadLine() ?? throw new OperationCanceledException();
            text = text.Trim();
            if (text.Length > 0)
            {
                return text;
            }

            Console.WriteLine("Ошибка: значение не должно быть пустым.");
        }
    }

    public static int ReadInt(string message, int minimum, int maximum)
    {
        string text = string.Empty;
        int value = 0;
        while (true)
        {
            text = ReadText(message);
            if (int.TryParse(text, out value) && value >= minimum && value <= maximum)
            {
                return value;
            }

            Console.WriteLine($"Ошибка: введите целое число от {minimum} до {maximum}.");
        }
    }

    public static decimal ReadMoney(string message)
    {
        string text = string.Empty;
        decimal value = 0;
        while (true)
        {
            text = ReadText(message).Replace(',', '.');
            if (decimal.TryParse(text, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out value) && value >= 0 && value <= 1000000
                && decimal.Round(value, 2) == value)
            {
                return value;
            }

            Console.WriteLine("Ошибка: введите цену от 0 до 1000000, не более двух знаков после запятой.");
        }
    }

    public static DateTime ReadDate(string message)
    {
        string text = string.Empty;
        DateTime value = DateTime.MinValue;
        while (true)
        {
            text = ReadText(message);
            if (DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out value) && value.Year >= 1900)
            {
                return value;
            }

            Console.WriteLine("Ошибка: введите существующую дату в формате дд.мм.гггг, начиная с 1900 года.");
        }
    }
}
