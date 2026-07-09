namespace WebApi.Dtos
{
    /// <summary>
    /// A single clothing suggestion with a link to shop for the item online.
    /// </summary>
    public class ClothingTipDto
    {
        public string Tip { get; set; } = null!;
        public string ShopUrl { get; set; } = null!;
    }
}
