using System;
using System.Collections.Generic;
using System.Linq;

namespace MuseumApp;

internal class MuseumService
{
    public List<Exhibit> Exhibits { get; } = new List<Exhibit>();
    public List<Visitor> Visitors { get; } = new List<Visitor>();
    public List<Ticket> Tickets { get; } = new List<Ticket>();

    public void AddExhibit(Exhibit exhibit)
    {
        if (exhibit.Id <= 0 || string.IsNullOrWhiteSpace(exhibit.Name)
            || string.IsNullOrWhiteSpace(exhibit.Era))
        {
            throw new ArgumentException("Некорректные данные экспоната.");
        }

        if (Exhibits.Any(item => item.Id == exhibit.Id))
        {
            throw new ArgumentException("Экспонат с таким ID уже существует.");
        }

        Exhibits.Add(exhibit);
    }

    public void AddVisitor(Visitor visitor)
    {
        if (visitor.Id <= 0 || string.IsNullOrWhiteSpace(visitor.Name)
            || visitor.Age < 0 || visitor.Age > 120 || string.IsNullOrWhiteSpace(visitor.City))
        {
            throw new ArgumentException("Некорректные данные посетителя.");
        }

        if (Visitors.Any(item => item.Id == visitor.Id))
        {
            throw new ArgumentException("Посетитель с таким ID уже существует.");
        }

        Visitors.Add(visitor);
    }

    public void AddTicket(Ticket ticket)
    {
        if (ticket.Id <= 0 || ticket.Date.Year < 1900 || ticket.Price < 0
            || ticket.Price > 1000000 || decimal.Round(ticket.Price, 2) != ticket.Price)
        {
            throw new ArgumentException("Некорректные данные билета.");
        }

        if (Tickets.Any(item => item.Id == ticket.Id))
        {
            throw new ArgumentException("Билет с таким ID уже существует.");
        }

        if (!Exhibits.Any(item => item.Id == ticket.ExhibitId)
            || !Visitors.Any(item => item.Id == ticket.VisitorId))
        {
            throw new ArgumentException("Экспонат или посетитель с указанным ID не найден.");
        }

        Tickets.Add(ticket);
    }

    public void Delete(int table, int id)
    {
        if (table == 1)
        {
            Exhibit? exhibit = Exhibits.FirstOrDefault(item => item.Id == id);
            if (exhibit == null)
            {
                throw new ArgumentException("Экспонат не найден.");
            }

            if (Tickets.Any(item => item.ExhibitId == id))
            {
                throw new ArgumentException("Удаление невозможно: на экспонат ссылаются билеты.");
            }

            Exhibits.Remove(exhibit);
        }
        else if (table == 2)
        {
            Visitor? visitor = Visitors.FirstOrDefault(item => item.Id == id);
            if (visitor == null)
            {
                throw new ArgumentException("Посетитель не найден.");
            }

            if (Tickets.Any(item => item.VisitorId == id))
            {
                throw new ArgumentException("Удаление невозможно: на посетителя ссылаются билеты.");
            }

            Visitors.Remove(visitor);
        }
        else
        {
            Ticket? ticket = Tickets.FirstOrDefault(item => item.Id == id);
            if (ticket == null)
            {
                throw new ArgumentException("Билет не найден.");
            }

            Tickets.Remove(ticket);
        }
    }

    public List<string> GetRows(int table)
    {
        if (table == 1)
        {
            return Exhibits.OrderBy(item => item.Id).Select(item => item.ToString()).ToList();
        }

        if (table == 2)
        {
            return Visitors.OrderBy(item => item.Id).Select(item => item.ToString()).ToList();
        }

        return Tickets.OrderBy(item => item.Id).Select(item => item.ToString()).ToList();
    }

    public List<string> GetExhibitsByEra(string era)
    {
        return Exhibits
            .Where(item => item.Era.Equals(era, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Id)
            .Select(item => item.ToString())
            .ToList();
    }

    public decimal GetRevenueByEra(string era, DateTime start, DateTime end)
    {
        return (from ticket in Tickets
                join exhibit in Exhibits on ticket.ExhibitId equals exhibit.Id
                where exhibit.Era.Equals(era, StringComparison.OrdinalIgnoreCase)
                    && ticket.Date >= start && ticket.Date <= end
                select ticket.Price).Sum();
    }

    public List<string> GetVisits(string era, DateTime start, DateTime end)
    {
        return (from ticket in Tickets
                join exhibit in Exhibits on ticket.ExhibitId equals exhibit.Id
                join visitor in Visitors on ticket.VisitorId equals visitor.Id
                where exhibit.Era.Equals(era, StringComparison.OrdinalIgnoreCase)
                    && ticket.Date >= start && ticket.Date <= end
                orderby ticket.Date, ticket.Id
                select $"{ticket.Id} | {visitor.Name} | {exhibit.Name} | "
                    + $"{ticket.Date:dd.MM.yyyy} | {ticket.Price:F2}").ToList();
    }

    public int GetTicketCount(string era, int minimumAge, DateTime start, DateTime end)
    {
        return (from ticket in Tickets
                join exhibit in Exhibits on ticket.ExhibitId equals exhibit.Id
                join visitor in Visitors on ticket.VisitorId equals visitor.Id
                where exhibit.Era.Equals(era, StringComparison.OrdinalIgnoreCase)
                    && visitor.Age >= minimumAge
                    && ticket.Date >= start && ticket.Date <= end
                select ticket.Id).Count();
    }
}
