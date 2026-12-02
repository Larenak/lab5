using System;
using System.Collections.Generic;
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
        ReadRows(exhibits).Select(row => new Exhibit(int.Parse(ReadText(row, 0)),
            ReadText(row, 1), ReadText(row, 2))).ToList().ForEach(museum.AddExhibit);
        ReadRows(visitors).Select(row => new Visitor(int.Parse(ReadText(row, 0)),
            ReadText(row, 1), int.Parse(ReadText(row, 2)), ReadText(row, 3)))
            .ToList().ForEach(museum.AddVisitor);
        ReadRows(tickets).Select(row => new Ticket(int.Parse(ReadText(row, 0)),
            int.Parse(ReadText(row, 1)), int.Parse(ReadText(row, 2)), ReadDate(row, 3),
            decimal.Parse(ReadText(row, 4).Replace(',', '.'), CultureInfo.InvariantCulture)))
            .ToList().ForEach(museum.AddTicket);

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
        ISheet exhibits = workbook.CreateSheet("Экспонаты");
        ISheet visitors = workbook.CreateSheet("Посетители");
        ISheet tickets = workbook.CreateSheet("Билеты");
        ICellStyle dateStyle = workbook.CreateCellStyle();
        int index = 0;
        dateStyle.DataFormat = workbook.CreateDataFormat().GetFormat("dd.mm.yyyy");
        tickets.SetDefaultColumnStyle(3, dateStyle);
        WriteRow(exhibits, 0, "ID экспоната", "Название", "Эпоха");
        WriteRow(visitors, 0, "ID посетителя", "Имя", "Возраст", "Город проживания");
        WriteRow(tickets, 0, "ID билета", "ID экспоната", "ID посетителя", "Дата", "Стоимость");

        for (index = 0; index < museum.Exhibits.Count; index++)
        {
            WriteRow(exhibits, index + 1, museum.Exhibits[index].Id,
                museum.Exhibits[index].Name, museum.Exhibits[index].Era);
        }

        for (index = 0; index < museum.Visitors.Count; index++)
        {
            WriteRow(visitors, index + 1, museum.Visitors[index].Id, museum.Visitors[index].Name,
                museum.Visitors[index].Age, museum.Visitors[index].City);
        }

        for (index = 0; index < museum.Tickets.Count; index++)
        {
            WriteRow(tickets, index + 1, museum.Tickets[index].Id, museum.Tickets[index].ExhibitId,
                museum.Tickets[index].VisitorId, museum.Tickets[index].Date, museum.Tickets[index].Price);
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
        int index = 0;
        for (index = 0; index < headers.Length; index++)
        {
            if (sheet.GetRow(0)?.GetCell(index)?.ToString()?.Trim() != headers[index])
            {
                throw new InvalidDataException($"Лист «{name}»: ожидается столбец «{headers[index]}».");
            }
        }

        return sheet;
    }

    private static void WriteRow(ISheet sheet, int number, params object[] values)
    {
        IRow row = sheet.CreateRow(number);
        ICell? cell = null;
        int index = 0;
        for (index = 0; index < values.Length; index++)
        {
            cell = row.CreateCell(index);
            if (values[index] is DateTime)
            {
                cell.SetCellValue((DateTime)values[index]);
            }
            else if (values[index] is string)
            {
                cell.SetCellValue((string)values[index]);
            }
            else
            {
                cell.SetCellValue(Convert.ToDouble(values[index]));
            }

            if (number == 0)
            {
                sheet.SetColumnWidth(index, 24 * 256);
            }
        }
    }

    private static IEnumerable<IRow> ReadRows(ISheet sheet)
    {
        return Enumerable.Range(1, sheet.LastRowNum).Select(sheet.GetRow)
            .Where(row => row != null && row.Cells.Any(cell => !string.IsNullOrWhiteSpace(cell.ToString())));
    }

    private static string ReadText(IRow row, int column)
    {
        ICell? cell = row.GetCell(column);
        string text = cell?.CellType == CellType.Numeric
            ? cell.NumericCellValue.ToString(CultureInfo.InvariantCulture)
            : cell?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormatException($"Столбец {column + 1}: пустая ячейка.");
        }

        return text;
    }

    private static DateTime ReadDate(IRow row, int column)
    {
        ICell? cell = row.GetCell(column);
        if (cell?.CellType == CellType.Numeric)
        {
            if (!double.IsFinite(cell.NumericCellValue) || cell.NumericCellValue < 1 || cell.NumericCellValue > 2958465)
            {
                throw new FormatException("Некорректная дата Excel.");
            }

            return DateUtil.GetJavaDate(cell.NumericCellValue).Date;
        }

        return DateTime.ParseExact(ReadText(row, column), "dd.MM.yyyy", CultureInfo.InvariantCulture);
    }
}
