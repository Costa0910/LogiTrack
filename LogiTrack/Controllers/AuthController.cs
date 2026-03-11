using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LogiTrack.DTOs.Auth;
using LogiTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration) : ControllerBase
{
    private static readonly HashSet<string> SelfRegisterRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "User"
    };

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existingUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return BadRequest("A user with this email already exists.");
        }

        var role = string.IsNullOrWhiteSpace(request.Role) ? "User" : request.Role.Trim();
        if (!SelfRegisterRoles.Contains(role))
        {
            return BadRequest("Self-registration only supports the User role.");
        }

        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        await userManager.AddToRoleAsync(user, role);

        return Ok("User registered successfully.");
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            return Unauthorized("Invalid credentials.");
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!signInResult.Succeeded)
        {
            return Unauthorized("Invalid credentials.");
        }

        var authResponse = await GenerateTokenAsync(user);
        return Ok(authResponse);
    }

    private async Task<AuthResponse> GenerateTokenAsync(ApplicationUser user)
    {
        var jwtSettings = configuration.GetSection("Jwt");
        var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("Missing Jwt:Issuer configuration.");
        var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("Missing Jwt:Audience configuration.");
        var key = jwtSettings["Key"] ?? throw new InvalidOperationException("Missing Jwt:Key configuration.");
        var expiryMinutes = int.TryParse(jwtSettings["ExpiryMinutes"], out var parsedMinutes) ? parsedMinutes : 60;

        var userRoles = await userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty)
        };

        claims.AddRange(userRoles.Select(role => new Claim(ClaimTypes.Role, role)));

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return new AuthResponse
        {
            Token = tokenHandler.WriteToken(token),
            ExpiresAtUtc = tokenDescriptor.Expires ?? DateTime.UtcNow
        };
    }
}

