namespace ERPInventory.Domain.Base.Dto;

public class SearchRequest : PaginationRequest
{
    public string Query { get; set; } = "";
}

