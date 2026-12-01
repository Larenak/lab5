using System;
using System.Collections.Generic;
using System.IO;

namespace MuseumApp;

internal class MuseumApplication
{
    private MuseumService _museum = new MuseumService();
    private bool _hasChanges = false;

    public void Run()
    {
        int command = 0;
        bool running = true;
        Console.WriteLine("База данных «Музей». Лабораторная работа №5, вариант 3.");
        TryLoad(Path.Combine(AppContext.BaseDirectory, "data", "LR5-var3.xls"));
        try
        {
            while (running)
            {
                PrintMenu();
                command = Input.ReadInt("Выберите действие: ", 0, 6);
                try
                {
                    switch (command)
                    {
                        case 1:
                            Load();
                            break;
                        case 2:
                            ShowTable();
                            break;
                        case 3:
                            Delete();
                            break;
                        case 4:
                            Add();
                            break;
                        case 5:
                            RunQuery();
                            break;
                        case 6:
                            Save();
                            break;
                        case 0:
                            running = !ConfirmDiscard();
                            break;
                    }
                }
                catch (Exception exception) when (exception is IOException || exception is InvalidDataException
                    || exception is UnauthorizedAccessException || exception is ArgumentException
                    || exception is InvalidOperationException || exception is NotSupportedException)
                {
                    Console.WriteLine($"Ошибка: {exception.Message}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("\nВвод завершён. Программа закрыта.");
            if (_hasChanges)
            {
                Console.WriteLine("Изменения не сохранены.");
            }
        }
    }

    private void TryLoad(string path)
    {
        try
        {
            _museum = ExcelStorage.Load(path);
            _hasChanges = false;
            Console.WriteLine($"База загружена. Экспонаты: {_museum.Exhibits.Count}; "
                + $"посетители: {_museum.Visitors.Count}; билеты: {_museum.Tickets.Count}.");
        }
        catch (Exception exception) when (exception is IOException || exception is InvalidDataException
            || exception is UnauthorizedAccessException || exception is ArgumentException
            || exception is InvalidOperationException || exception is NotSupportedException)
        {
            Console.WriteLine($"Ошибка чтения: {exception.Message}");
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("1. Прочитать базу из Excel");
        Console.WriteLine("2. Просмотреть таблицу");
        Console.WriteLine("3. Удалить запись по ID");
        Console.WriteLine("4. Добавить запись");
        Console.WriteLine("5. Выполнить LINQ-запрос");
        Console.WriteLine("6. Сохранить базу в Excel");
        Console.WriteLine("0. Выход");
    }

    private bool ConfirmDiscard()
    {
        if (!_hasChanges)
        {
            return true;
        }

        return Input.ReadInt("Есть несохранённые изменения. Продолжить без сохранения? 1 — да, 0 — нет: ", 0, 1) == 1;
    }

    private void Load()
    {
        if (ConfirmDiscard())
        {
            TryLoad(Input.ReadText("Путь к файлу .xls: ").Trim('"'));
        }
    }

    private void Save()
    {
        string path = Input.ReadText("Путь для сохранения .xls: ").Trim('"');
        if (File.Exists(path) && Input.ReadInt("Файл существует. Перезаписать? 1 — да, 0 — нет: ", 0, 1) == 0)
        {
            return;
        }

        ExcelStorage.Save(path, _museum);
        _hasChanges = false;
        Console.WriteLine("База сохранена.");
    }

    private static int ChooseTable()
    {
        Console.WriteLine("1. Экспонаты  2. Посетители  3. Билеты");
        return Input.ReadInt("Выберите таблицу: ", 1, 3);
    }

    private void ShowTable()
    {
        int table = ChooseTable();
        if (table == 1)
        {
            Console.WriteLine("ID | Название | Эпоха");
        }
        else if (table == 2)
        {
            Console.WriteLine("ID | Имя | Возраст | Город проживания");
        }
        else
        {
            Console.WriteLine("ID | ID экспоната | ID посетителя | Дата | Стоимость");
        }

        ShowRows(_museum.GetRows(table));
    }

    private static void ShowRows(List<string> rows)
    {
        int index = 0;
        if (rows.Count == 0)
        {
            Console.WriteLine("Записи не найдены.");
            return;
        }

        Console.WriteLine($"Найдено записей: {rows.Count}");
        for (index = 0; index < rows.Count; index++)
        {
            Console.WriteLine(rows[index]);
            if ((index + 1) % 15 == 0 && index + 1 < rows.Count)
            {
                if (Input.ReadInt("Следующая страница? 1 — да, 0 — в меню: ", 0, 1) == 0)
                {
                    return;
                }
            }
        }
    }

    private void Delete()
    {
        int table = ChooseTable();
        int id = Input.ReadInt("ID удаляемой записи: ", 1, int.MaxValue);
        _museum.Delete(table, id);
        _hasChanges = true;
        Console.WriteLine("Запись удалена.");
    }

    private void Add()
    {
        int table = ChooseTable();
        int id = Input.ReadInt("ID новой записи: ", 1, int.MaxValue);
        if (table == 1)
        {
            string name = Input.ReadText("Название: ");
            string era = Input.ReadText("Эпоха: ");
            _museum.AddExhibit(new Exhibit(id, name, era));
        }
        else if (table == 2)
        {
            string name = Input.ReadText("Имя: ");
            int age = Input.ReadInt("Возраст: ", 0, 120);
            string city = Input.ReadText("Город проживания: ");
            _museum.AddVisitor(new Visitor(id, name, age, city));
        }
        else
        {
            int exhibitId = Input.ReadInt("ID экспоната: ", 1, int.MaxValue);
            int visitorId = Input.ReadInt("ID посетителя: ", 1, int.MaxValue);
            DateTime date = Input.ReadDate("Дата посещения (дд.мм.гггг): ");
            decimal price = Input.ReadMoney("Стоимость: ");
            _museum.AddTicket(new Ticket(id, exhibitId, visitorId, date, price));
        }

        _hasChanges = true;
        Console.WriteLine("Запись добавлена.");
    }

    private void RunQuery()
    {
        Console.WriteLine("1. Экспонаты выбранной эпохи (одна таблица, перечень)");
        Console.WriteLine("2. Выручка за период по эпохе (две таблицы, одно значение)");
        Console.WriteLine("3. Посещения за период по эпохе (три таблицы, перечень)");
        Console.WriteLine("4. Число билетов по эпохе, возрасту и периоду (три таблицы, одно значение)");
        int query = Input.ReadInt("Номер запроса: ", 1, 4);
        string era = Input.ReadText("Эпоха: ");
        DateTime start = DateTime.MinValue;
        DateTime end = DateTime.MinValue;
        int minimumAge = 0;
        if (query == 1)
        {
            ShowRows(_museum.GetExhibitsByEra(era));
            return;
        }

        start = Input.ReadDate("Начало периода (дд.мм.гггг): ");
        end = Input.ReadDate("Конец периода (дд.мм.гггг): ");
        while (end < start)
        {
            Console.WriteLine("Ошибка: конец периода не может быть раньше начала.");
            end = Input.ReadDate("Конец периода (дд.мм.гггг): ");
        }

        switch (query)
        {
            case 2:
                Console.WriteLine($"Суммарная выручка: {_museum.GetRevenueByEra(era, start, end):F2} руб.");
                break;
            case 3:
                Console.WriteLine("ID билета | Посетитель | Экспонат | Дата | Стоимость");
                ShowRows(_museum.GetVisits(era, start, end));
                break;
            case 4:
                minimumAge = Input.ReadInt("Минимальный возраст: ", 0, 120);
                Console.WriteLine($"Количество билетов: {_museum.GetTicketCount(era, minimumAge, start, end)}");
                break;
        }
    }
}
