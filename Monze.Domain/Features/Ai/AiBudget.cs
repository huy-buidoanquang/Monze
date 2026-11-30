namespace Monze.Domain;

public static class AiBudget
{
    public static bool TryConsume(int usedToday, int requested, int dailyCap, out int nextUsed)
    {
        nextUsed = usedToday;
        if (requested <= 0)
        {
            return false;
        }

        var total = (long)usedToday + requested;
        if (total > dailyCap || total > int.MaxValue || total < int.MinValue)
        {
            return false;
        }

        nextUsed = (int)total;
        return true;
    }
}
