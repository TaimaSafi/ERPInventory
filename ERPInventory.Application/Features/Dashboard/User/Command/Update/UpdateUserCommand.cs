namespace ERPInventory.Application.Features.Dashboard.User.Command.Update;

public class UpdateUserCommand
{
    public class Request : ICommand
    {
        public Guid Id { get; set; }

        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string Password { get; set; }

        public string LastName { get; set; }
        public string FirstName { get; set; }

        public DateTime? BirthDate { get; set; }
        public string PhoneNumber { get; set; }
        public string Nationality { get; set; }
        public GenderType GenderType { get; set; }
    }
}

