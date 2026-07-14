using ERPInventory.Application.Services.Helper;
using ERPInventory.Application.Services.Token;
using ERPInventory.Domain.Models.User;
using Microsoft.AspNetCore.Identity;

namespace ERPInventory.Application.Features.Dashboard.Auth.Login
{

    public class LoginHandler : BaseService, ICommandHandler<LoginCommand.Request, LoginCommand.Response>
    {
        private readonly ITokenService tokenService;

        public LoginHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor, ITokenService tokenService) : base(context, httpContextAccessor)
        {
            this.tokenService = tokenService;
        }

        public async Task<Result<LoginCommand.Response>> Handle(LoginCommand.Request request, CancellationToken cancellationToken)
        {
            var result = new Result<LoginCommand.Response>();

            var user = await context.User.FirstOrDefaultAsync(x => x.Email.Equals(request.Email), cancellationToken);
            if (user == null)
                result.ThrowException(ErrorMessages.InvalidEmailOrPassword, ResultStatus.ValidationError);

            var pwdVerify = PasswordHelper.CheckPassword(request.Password, user.Password, out string newHash);

            if (pwdVerify == PasswordVerificationResult.Failed)
                if (!user.Password.Equals(request.Password))
                    result.ThrowException(ErrorMessages.InvalidEmailOrPassword, ResultStatus.ValidationError);

            if (pwdVerify == PasswordVerificationResult.SuccessRehashNeeded && !string.IsNullOrEmpty(newHash))
            {
                user.Password = newHash;
                await context.SaveChangesAsync(cancellationToken);
            }

            if (user.IsEmailConfirmed == false)
            {
                return new Result<LoginCommand.Response>
                {
                    Data = new LoginCommand.Response
                    {
                        IsEmailConfirmed = user.IsEmailConfirmed,
                    }
                };
            }
            var ip = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? request.Session?.IP;
            var ua = _httpContextAccessor.HttpContext?.Request?.Headers?.UserAgent.ToString() ?? request.Session?.BrowserInfo;

            var token = await tokenService.IssueTokensAsync(user.Id, ip, ua, false);

            var session = await context.Session.AddAsync(new SessionModel
            {
                UserId = user.Id,
                AccessToken = token.Token,
            });
            await context.SaveChangesAsync(cancellationToken);

            result.Data = new LoginCommand.Response
            {
                Token = token.Token,
            };

            return result;
        }
    }
}
