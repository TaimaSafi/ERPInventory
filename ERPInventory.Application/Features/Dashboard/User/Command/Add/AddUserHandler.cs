using ERPInventory.Domain.Models.User;

namespace ERPInventory.Application.Features.Dashboard.User.Command.Add;

public class AddUserHandler : BaseService, ICommandHandler<AddUserCommand.Request>
{
    public AddUserHandler(IAppDbContext context, IHttpContextAccessor httpContextAccessor) : base(context, httpContextAccessor)
    {
    }

    public async Task<Result> Handle(AddUserCommand.Request request, CancellationToken cancellationToken)
    {
        var result = new Result();

        if (await context.User.AnyAsync(x => x.Email == request.Email))
            result.ThrowException(ErrorMessages.EmailAlreadyExist, ResultStatus.ValidationError);


        var User = new UserModel
        {
            Email = request.Email,
            Password = request.Password,
            LastName = request.LastName,
            FirstName = request.FirstName,

            BirthDate = request.BirthDate,
            GenderType = request.GenderType,
            PhoneNumber = request.PhoneNumber,
        };

        await context.User.AddAsync(User);
        await context.SaveChangesAsync(cancellationToken);
        return result;
    }
}
