using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace MuseumApp;

internal static class ExcelStorage
{
    public static MuseumService Load(string path)
    {
        CheckExtension(path);
        using FileStream stream = File.OpenRead(path);
        using var workbook = new HSSFWorkbook(stream);
        var museum = new MuseumService();
        ISheet exhibits = GetSheet(workbook, "Экспонаты", "ID экспоната", "Название", "Эпоха");
        ISheet visitors = GetSheet(workbook, "Посетители", "ID посетителя", "Имя", "Возраст", "Город проживания");
        ISheet tickets = GetSheet(workbook, "Билеты", "ID билета", "ID экспоната", "ID посетителя", "Дата", "Стоимость");
        IRow? row = null;
        int index = 1;

        try
        {
            for (index = 1; index <= exhibits.LastRowNum; index++)
            {
                row = exhibits.GetRow(index);
                if (!IsEmpty(row))
                {
                    museum.AddExhibit(new Exhibit(ReadInt(row!, 0), ReadText(row!, 1), ReadText(row!, 2)));
                }
            }

            for (index = 1; index <= visitors.LastRowNum; index++)
            {
                row = visitors.GetRow(index);
                if (!IsEmpty(row))
                {
                    museum.AddVisitor(new Visitor(ReadInt(row!, 0), ReadText(row!, 1),
                        ReadInt(row!, 2), ReadText(row!, 3)));
                }
            }

            for (index = 1; index <= tickets.LastRowNum; index++)
            {
                row = tickets.GetRow(index);
                if (!IsEmpty(row))
                {
                    museum.AddTicket(new Ticket(ReadInt(row!, 0), ReadInt(row!, 1),
                        ReadInt(row!, 2), ReadDate(row!, 3), ReadMoney(row!, 4)));
                }
            }
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Строка {index + 1}: {exception.Message}", exception);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException($"Строка {index + 1}: {exception.Message}", exception);
        }

        return museum;
    }

    public static void Save(string path, MuseumService museum)
    {
        CheckExtension(path);
        if (museum.Exhibits.Count > 65535 || museum.Visitors.Count > 65535 || museum.Tickets.Count > 65535)
        {
            throw new ArgumentException("Формат XLS допускает не более 65535 записей на листе.");
        }

        using var workbook = new HSSFWorkbook();
        ISheet exhibits = CreateSheet(workbook, "Экспонаты", "ID экспоната", "Название", "Эпоха");
        ISheet visitors = CreateSheet(workbook, "Посетители", "ID посетителя", "Имя", "Возраст", "Город проживания");
        ISheet tickets = CreateSheet(workbook, "Билеты", "ID билета", "ID экспоната", "ID посетителя", "Дата", "Стоимость");
        ICellStyle dateStyle = workbook.CreateCellStyle();
        IRow row = exhibits.GetRow(0);
        int index = 0;
        dateStyle.DataFormat = workbook.CreateDataFormat().GetFormat("dd.mm.yyyy");

        for (index = 0; index < museum.Exhibits.Count; index++)
        {
            row = exhibits.CreateRow(index + 1);
            row.CreateCell(0).SetCellValue(museum.Exhibits[index].Id);
            row.CreateCell(1).SetCellValue(museum.Exhibits[index].Name);
            row.CreateCell(2).SetCellValue(museum.Exhibits[index].Era);
        }

        for (index = 0; index < museum.Visitors.Count; index++)
        {
            row = visitors.CreateRow(index + 1);
            row.CreateCell(0).SetCellValue(museum.Visitors[index].Id);
            row.CreateCell(1).SetCellValue(museum.Visitors[index].Name);
            row.CreateCell(2).SetCellValue(museum.Visitors[index].Age);
            row.CreateCell(3).SetCellValue(museum.Visitors[index].City);
        }

        for (index = 0; index < museum.Tickets.Count; index++)
        {
            row = tickets.CreateRow(index + 1);
            row.CreateCell(0).SetCellValue(museum.Tickets[index].Id);
            row.CreateCell(1).SetCellValue(museum.Tickets[index].ExhibitId);
            row.CreateCell(2).SetCellValue(museum.Tickets[index].VisitorId);
            row.CreateCell(3).SetCellValue(museum.Tickets[index].Date);
            row.GetCell(3).CellStyle = dateStyle;
            row.CreateCell(4).SetCellValue((double)museum.Tickets[index].Price);
        }

        string fullPath = Path.GetFullPath(path);
        string temporaryPath = fullPath + ".tmp";
        try
        {
            using (FileStream stream = File.Create(temporaryPath))
            {
                workbook.Write(stream);
            }

            File.Move(temporaryPath, fullPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void CheckExtension(string path)
    {
        if (!Path.GetExtension(path).Equals(".xls", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Укажите файл Excel с расширением .xls.");
        }
    }

    private static ISheet GetSheet(HSSFWorkbook workbook, string name, params string[] headers)
    {
        ISheet sheet = workbook.GetSheet(name)
            ?? throw new InvalidDataException($"Не найден лист «{name}».");
        IRow row = sheet.GetRow(0)
            ?? throw new InvalidDataException($"Нет заголовков на листе «{name}».");
        int index = 0;
        for (index = 0; index < headers.Length; index++)
        {
            if (row.GetCell(index)?.ToString()?.Trim() != headers[index])
            {
                throw new InvalidDataException($"Лист «{name}»: ожидается столбец «{headers[index]}».");
            }
        }

        return sheet;
    }

    private static ISheet CreateSheet(HSSFWorkbook workbook, string name, params string[] headers)
    {
        ISheet sheet = workbook.CreateSheet(name);
        IRow row = sheet.CreateRow(0);
        int index = 0;
        for (index = 0; index < headers.Length; index++)
        {
            row.CreateCell(index).SetCellValue(headers[index]);
            sheet.SetColumnWidth(index, 24 * 256);
        }

        return sheet;
    }

    private static bool IsEmpty(IRow? row)
    {
        return row == null || row.Cells.All(cell => string.IsNullOrWhiteSpace(cell.ToString()));
    }

    private static string ReadText(IRow row, int column)
    {
        string text = row.GetCell(column)?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormatException($"Столбец {column + 1}: пустая ячейка.");
        }

        return text;
    }

    private static int ReadInt(IRow row, int column)
    {
        int value = 0;
        if (!int.TryParse(ReadText(row, column), out value))
        {
            throw new FormatException($"Столбец {column + 1}: требуется целое число.");
        }

        return value;
    }

    private static decimal ReadMoney(IRow row, int column)
    {
        ICell? cell = row.GetCell(column);
        decimal value = 0;
        if (cell != null && cell.CellType == CellType.Numeric)
        {
            if (!double.IsFinite(cell.NumericCellValue)
                || cell.NumericCellValue < 0 || cell.NumericCellValue > 1000000)
            {
                throw new FormatException("Некорректная стоимость билета.");
            }

            return (decimal)cell.NumericCellValue;
        }

        string text = ReadText(row, column).Replace(',', '.');
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
        {
            throw new FormatException("Некорректная стоимость билета.");
        }

        return value;
    }

    private static DateTime ReadDate(IRow row, int column)
    {
        ICell? cell = row.GetCell(column);
        DateTime value = DateTime.MinValue;
        if (cell != null && cell.CellType == CellType.Numeric)
        {
            if (cell.NumericCellValue < 1 || cell.NumericCellValue > 2958465)
            {
                throw new FormatException("Некорректная дата Excel.");
            }

            return DateUtil.GetJavaDate(cell.NumericCellValue).Date;
        }

        if (!DateTime.TryParseExact(ReadText(row, column), "dd.MM.yyyy",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
        {
            throw new FormatException("Некорректная дата посещения.");
        }

        return value;
    }
}
