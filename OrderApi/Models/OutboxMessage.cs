using OrderApi.Enums;

namespace OrderApi.Models;

public class OutboxMessage
{
    public long Id {get; set;}

    public EventType EventType {get; set;}

    public string Payload {get; set;} = null!;

    public DateTime CreatedOn {get; set;}

    public bool Processed {get; set;}
}