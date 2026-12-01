namespace Monze.Domain;

public enum OutboxAction
{
    Send,
    HoldForAdmin,
    AlreadyDelivered
}
