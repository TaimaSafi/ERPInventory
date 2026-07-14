namespace ERPInventory.Application.Features.Dashboard.User.Query.GetDetails;

public class GetDetailsUserQuery
{
    public class Request : IQuery<Response>
    {
        public Guid Id { get; set; }
    }

    public class Response
    {
        public Guid Id { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }

        public DateTime? BirthDate { get; set; }
        public string PhoneNumber { get; set; }
        public string Nationality { get; set; }
        public GenderType GenderType { get; set; }
        public Guid? CreatedById { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

    }
}

