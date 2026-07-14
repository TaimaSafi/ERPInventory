using MediatR;

namespace ERPInventory.Application.Abstraction;

public interface ICommand : IRequest<Result>
{

}

public interface ICommand<TResponse> : IRequest<Result<TResponse>> where TResponse : class
{

}
