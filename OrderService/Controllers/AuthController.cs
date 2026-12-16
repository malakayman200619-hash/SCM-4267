using Microsoft.AspNetCore.Mvc;
using OrderService.Security;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _tokenService;

    public AuthController(JwtTokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest("Username and password are required.");
        }

        string role;

        if (request.Username == "admin" &&
            request.Password == "Admin123")
        {
            role = "Admin";
        }
        else if (request.Username == "user" &&
                 request.Password == "User123")
        {
            role = "User";
        }
        else
        {
            return Unauthorized("Invalid username or password.");
        }

        var token = _tokenService.CreateToken(
            request.Username,
            role
        );

        return Ok(new
        {
            message = "Login successful.",
            username = request.Username,
            role = role,
            token = token
        });
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}