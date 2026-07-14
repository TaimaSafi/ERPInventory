namespace ERPInventory.Domain.Models.Base;

public class BaseModel
{
    public Guid Id { get; set; }
    public Guid? CreatedById { get; set; }
    public UserModel? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsValid { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
