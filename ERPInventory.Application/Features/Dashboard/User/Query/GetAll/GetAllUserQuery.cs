namespace ERPInventory.Application.Features.Dashboard.User.Query.GetAll;

public class GetAllUserQuery
{
    public class Request : SearchRequest, IQuery<GetAllDataResponse<Response>>
    {

    }

    public class Response
    {
        public Guid Id { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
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

