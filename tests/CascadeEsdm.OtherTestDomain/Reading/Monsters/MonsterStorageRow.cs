namespace CascadeEsdm.OtherTestDomain.Reading.Monsters;

public class MonsterStorageRow
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Scariness { get; set; }
    public string[] Tags { get; set; } = [];
}
