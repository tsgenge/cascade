namespace CascadeEsdm.OtherTestDomain.Reading.Monsters;

public class MonsterListItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Scariness { get; set; }
    public string[] Tags { get; set; } = [];
}
