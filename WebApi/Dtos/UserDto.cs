namespace WebApi.Dtos
{
    /// <summary>
    /// User returned to the client (name and email only).
    /// </summary>
    public class UserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
    }
}
