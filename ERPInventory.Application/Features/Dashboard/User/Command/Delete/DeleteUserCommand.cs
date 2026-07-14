namespace ERPInventory.Application.Features.Dashboard.User.Command.Delete;

public class DeleteUserCommand
{
    public class Request : ICommand
    {
        public Guid Id { get; set; }
    }
}

