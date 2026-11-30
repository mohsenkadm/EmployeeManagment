using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.Common.Permissions;
using EmployeeManagment.Application.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace EmployeeManagment.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, DateTime ExpiresAt) CreateToken(AdminInfoDto admin)
    {
        var key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = _configuration["Jwt:Issuer"] ?? "EmployeeManagment";
        var audience = _configuration["Jwt:Audience"] ?? "EmployeeManagment";
        var hours = int.TryParse(_configuration["Jwt:ExpireHours"], out var h) ? h : 12;

        var expires = DateTime.UtcNow.AddHours(hours);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, admin.AdminId.ToString()),
            new("adminId", admin.AdminId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, admin.Username),
            new(ClaimTypes.Name, admin.Username),
            new("fullName", admin.FullName ?? string.Empty)
        };

        foreach (var permission in admin.Permissions.Distinct())
            claims.Add(new Claim(AppPermissions.ClaimType, permission));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
