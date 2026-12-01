namespace MuseumApp;

internal class Exhibit
{
    public int Id { get; }
    public string Name { get; }
    public string Era { get; }

    public Exhibit(int id, string name, string era)
    {
        Id = id;
        Name = name;
        Era = era;
    }

    public override string ToString()
    {
        return $"{Id} | {Name} | {Era}";
    }
}
