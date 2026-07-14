namespace ERPInventory.Application.Features.Dashboard.User.Command.Add;

public class AddUserCommand
{
    public sealed class Request : ICommand
    {

        public string Email { get; set; }
        public string Password { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }

        public DateTime? BirthDate { get; set; }
        public string PhoneNumber { get; set; }
        public string Nationality { get; set; }
        public GenderType GenderType { get; set; }
    }
}

