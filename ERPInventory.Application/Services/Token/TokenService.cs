using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ERPInventory.Application.Services.Token;

public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private readonly IAppDbContext _context;

    public TokenService(IConfiguration configuration, IAppDbContext context)
    {
        _configuration = configuration;
        _context = context;
    }

    private int AccessMinutes =>
        int.TryParse(_configuration["JWT:DurationInMinute"], out var m) ? m : 60;


    public async Task<TokenDto> IssueTokensAsync(Guid userId, string? ip, string? userAgent, bool isDevice)
    {
        var (jwt, accessExpUtc) = await CreateJwtAsync(userId);


        return new TokenDto
        {
            Token = jwt,
        };
    }


    private async Task<(string jwt, DateTime expiresUtc)> CreateJwtAsync(Guid userId)
    {
        var user = await _context.User.AsNoTracking().FirstOrDefaultAsync(s => s.Id == userId)
                     ?? throw new Exception("Client not found.");


        var issuer = _configuration["JWT:Issuer"] ?? throw new InvalidOperationException("JWT:Issuer missing");
        var audience = _configuration["JWT:Audience"] ?? throw new InvalidOperationException("JWT:Audience missing");
        var keyB64 = _configuration["JWT:Key"] ?? throw new InvalidOperationException("JWT:Key missing");

        byte[] keyBytes;
        try { keyBytes = Convert.FromBase64String(keyB64); }
        catch { keyBytes = Encoding.UTF8.GetBytes(keyB64); }
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("JWT key must be >= 256 bits.");

        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(AccessMinutes);


        var claims = new[]
        {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
            };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return (jwt, expires);
    }
}

