using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Data;
using PortfolioApi.DTOs;
using PortfolioApi.Entities;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly PortfolioDbContext _db;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        PortfolioDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet("csrf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery)
    {
        return Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
    {
        var gebruiker = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email
        };

        await using var transactie = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync()
            : null;
        var resultaat = await _userManager.CreateAsync(gebruiker, dto.Wachtwoord);

        if (!resultaat.Succeeded)
        {
            return BadRequest(new AuthResponseDto(
                string.Join("; ", resultaat.Errors.Select(e => e.Description)),
                false));
        }

        // Nieuwe gebruikers krijgen altijd de rol Gast
        var rolResultaat = await _userManager.AddToRoleAsync(gebruiker, "Gast");
        if (!rolResultaat.Succeeded)
        {
            if (transactie is null)
                await _userManager.DeleteAsync(gebruiker);

            return Problem("De standaardrol kon niet worden toegekend.");
        }

        if (transactie is not null)
            await transactie.CommitAsync();

        return Ok(new AuthResponseDto("Registratie geslaagd. Je hebt de rol Gast.", true));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var gebruiker = await _userManager.FindByEmailAsync(dto.Email);
        if (gebruiker is null)
        {
            return Unauthorized(new AuthResponseDto("Onbekende combinatie van e-mail en wachtwoord.", false));
        }

        var resultaat = await _signInManager.CheckPasswordSignInAsync(gebruiker, dto.Wachtwoord, false);

        if (!resultaat.Succeeded)
        {
            return Unauthorized(new AuthResponseDto("Onbekende combinatie van e-mail en wachtwoord.", false));
        }

        // Authenticatiecookie zetten
        await _signInManager.SignInAsync(gebruiker, isPersistent: false);

        return Ok(new AuthResponseDto("Login geslaagd.", true));
    }

    [Authorize]
    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<CurrentUserDto> Me()
    {
        if (User.Identity is not ClaimsIdentity identity || identity.Name is not string email)
            return Unauthorized();

        var roles = User.FindAll(identity.RoleClaimType).Select(claim => claim.Value).ToArray();
        return Ok(new CurrentUserDto(email, roles));
    }

    [HttpPost("logout")]
    public async Task<ActionResult<AuthResponseDto>> Logout()
    {
        await _signInManager.SignOutAsync();
        return Ok(new AuthResponseDto("Uitgelogd.", true));
    }
}
