namespace GuitarStore.Model;

/// <summary>A guitar on the wall. Nothing here is about a person, so it carries no Custodian attributes and Custodian leaves the table alone.</summary>
public sealed class Guitar
{
    public int Id { get; set; }

    public string Make { get; set; } = "";

    public string Model { get; set; } = "";

    public int Year { get; set; }

    public decimal Price { get; set; }

    public int InStock { get; set; }
}
