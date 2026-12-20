using DS.Domain.Models;

namespace DS.Domain.DTOs;

public class CreateMaterialDto
{
    public decimal Price { get; set; }
    public string Name { get; set; }
    public string Url { get; set; }

    public Material ToModel()
    {
        return new Material
        {
            Price = Price,
            Name = Name,
            Url = Url
        };
    }
}

public class MaterialDto
{
    public MaterialDto() { }
    public MaterialDto(Material material)
    {
        Id = material.Id;
        Price = material.Price;
        Name = material.Name;
        Url = material.Url;
    }

    public int Id { get; set; }
    public decimal Price { get; set; }
    public string Name { get; set; }
    public string Url { get; set; }
}
