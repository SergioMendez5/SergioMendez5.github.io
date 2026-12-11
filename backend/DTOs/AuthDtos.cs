namespace PortfolioApi.DTOs;

public record RegisterDto(string Email, string Wachtwoord);

public record LoginDto(string Email, string Wachtwoord);

public record AuthResponseDto(string Bericht, bool Geslaagd);

public record CurrentUserDto(string Email, string[] Roles);
