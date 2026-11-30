namespace EmployeeManagment.Application.DTOs;

public class LoginRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AdminInfoDto
{
    public int AdminId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
}

public class LoginResponseDto
{
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public AdminInfoDto Admin { get; set; } = new();
}
