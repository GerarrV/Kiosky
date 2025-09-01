namespace KioscoApp.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty; // Para demo/seed
    public string Role { get; set; } = "Cajero"; // Admin, Cajero
    public bool IsActive { get; set; } = true;
}
