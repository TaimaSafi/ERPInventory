namespace ERPInventory.Application.Features.Dashboard.Auth.Login
{
    public class LoginCommand
    {
        public class Request : ICommand<Response>
        {
            public string Email { get; set; }
            public string Password { get; set; }
            public SessionDto Session { get; set; }
        }

        public class Response
        {
            public string Token { get; set; }
            public string RefreshToken { get; set; }
            public DateTime ExpiresAtUtc { get; set; }
            public DateTime RefreshTokenExpiresAtUtc { get; set; }

            public bool IsEmailConfirmed { get; set; }
        }

        public class SessionDto
        {
            public string IP { get; set; }
            public string BrowserInfo { get; set; }
        }
    }
}