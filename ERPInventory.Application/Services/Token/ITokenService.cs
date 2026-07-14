namespace ERPInventory.Application.Services.Token;


public interface ITokenService
{
    Task<TokenDto> IssueTokensAsync(Guid userId, string? ip, string? userAgent, bool isDevice);
}
