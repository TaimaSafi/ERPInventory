namespace ERPInventory.Application.Features.Dashboard.User.Command.Update;

public class UpdateUserHandler : BaseService, ICommandHandler<UpdateUserCommand.Request>
{
    public UpdateUserHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
    {
    }

    public async Task<Result> Handle(UpdateUserCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        var user = await context.User.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (user == null)
            result.ThrowException(ErrorMessages.UserNotFound, ResultStatus.NotFound);

        if (user.Email != request.Email)
            if (await context.User.AnyAsync(x => x.Email == request.Email && x.Id != request.Id, cancellationToken))
                result.ThrowException(ErrorMessages.EmailAlreadyExist, ResultStatus.Failed);

        user.Email = request.Email;
        user.Address = request.Address;
        user.Password = request.Password;

        user.LastName = request.LastName;
        user.FirstName = request.FirstName;

        user.BirthDate = request.BirthDate;
        user.GenderType = request.GenderType;
        user.PhoneNumber = request.PhoneNumber;

        await context.SaveChangesAsync(cancellationToken);
        return result;
    }

}

