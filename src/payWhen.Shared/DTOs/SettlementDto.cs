namespace payWhen.Shared.DTOs;

// What the API returns when you ask "how do we settle up?"
public class SettlementDto
{
    public Guid FromUserId { get; set; }
    public string FromUserName { get; set; } = "";   // person who pays
    public Guid ToUserId { get; set; }
    public string ToUserName { get; set; } = "";     // person who receives
    public decimal Amount { get; set; }
}