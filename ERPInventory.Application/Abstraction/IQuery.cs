namespace ERPInventory.Application.Abstraction;

public interface IQuery<TResponse> : IRequest<Result<TResponse>> where TResponse : class
{

}


