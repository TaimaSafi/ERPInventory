namespace ERPInventory.Application.Features.Dashboard.User.Command.Delete;

public class DeleteUserHandler : BaseService, ICommandHandler<DeleteUserCommand.Request>
{
    public DeleteUserHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
    {
    }

    public async Task<Result> Handle(DeleteUserCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var user = await context.User.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (user == null)
            result.ThrowException(ErrorMessages.UserNotFound, ResultStatus.NotFound);

        user.IsValid = false;

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }
}

