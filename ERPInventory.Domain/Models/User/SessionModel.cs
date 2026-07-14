namespace ERPInventory.Domain.Models.User;

public class SessionModel : BaseModel
{
    //    public string Language { get; set; }
    //public string RefreshToken { get; set; }
    public string AccessToken { get; set; }

    public Guid UserId { get; set; }
    public UserModel User { get; set; }
}
