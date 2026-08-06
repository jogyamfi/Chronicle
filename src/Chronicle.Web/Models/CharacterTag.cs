namespace Chronicle.Web.Models;

public class CharacterTag
{
    public int CharacterId { get; set; }
    public Character Character { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
