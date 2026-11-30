using EmployeeManagment.Application.Common.Interfaces;
using EmployeeManagment.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagment.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IAuthService authService, IJwtTokenService jwtTokenService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "يرجى إدخال اسم المستخدم وكلمة المرور." });

        var admin = await _authService.LoginAsync(request.Username.Trim(), request.Password, cancellationToken);
        if (admin is null)
            return Unauthorized(new { message = "اسم المستخدم أو كلمة المرور غير صحيحة." });

        var (token, expiresAt) = _jwtTokenService.CreateToken(admin);
        return Ok(new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            Admin = admin
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AdminInfoDto>> Me(CancellationToken cancellationToken)
    {
        var admin = await _currentUser.GetAdminAsync(cancellationToken);
        if (admin is null)
            return Unauthorized();

        return Ok(new AdminInfoDto
        {
            AdminId = admin.AdminId,
            Username = admin.Username,
            FullName = admin.FullName,
            Permissions = Application.Common.Permissions.AdminPermissionMapper.GetGranted(admin)
        });
    }
}
