using System;

namespace MuseumApp;

internal class Ticket
{
    public int Id { get; }
    public int ExhibitId { get; }
    public int VisitorId { get; }
    public DateTime Date { get; }
    public decimal Price { get; }

    public Ticket(int id, int exhibitId, int visitorId, DateTime date, decimal price)
    {
        Id = id;
        ExhibitId = exhibitId;
        VisitorId = visitorId;
        Date = date.Date;
        Price = price;
    }

    public override string ToString()
    {
        return $"{Id} | {ExhibitId} | {VisitorId} | {Date:dd.MM.yyyy} | {Price:F2}";
    }
}
