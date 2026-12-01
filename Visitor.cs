namespace MuseumApp;

internal class Visitor
{
    public int Id { get; }
    public string Name { get; }
    public int Age { get; }
    public string City { get; }

    public Visitor(int id, string name, int age, string city)
    {
        Id = id;
        Name = name;
        Age = age;
        City = city;
    }

    public override string ToString()
    {
        return $"{Id} | {Name} | {Age} | {City}";
    }
}
