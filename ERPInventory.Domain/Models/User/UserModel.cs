namespace ERPInventory.Domain.Models.User;

public class UserModel : BaseModel
{
    public string Photo { get; set; }
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Address { get; set; }

    public string EmailCode { get; set; }
    public bool IsEmailConfirmed { get; set; }

    public DateTime? BirthDate { get; set; }
    public string PhoneNumber { get; set; }
    public GenderType GenderType { get; set; }


    public ICollection<SessionModel> Sessions { get; set; }
}
