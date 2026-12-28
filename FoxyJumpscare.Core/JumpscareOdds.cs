namespace FoxyJumpscare.Core;

public static class JumpscareOdds
{
    public static string DescribeAverageWait(int oneInSeconds)
    {
        var wait = TimeSpan.FromSeconds(oneInSeconds);
        var hours = (int)wait.TotalHours;
        return hours > 0 ? $"{hours} h {wait.Minutes} min" : $"{wait.Minutes} min";
    }
}
