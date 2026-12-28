using FoxyJumpscare.Core;

namespace FoxyJumpscare.Systems;

public sealed class JumpscareTimer : IDisposable
{
    private static readonly TimeSpan _rollInterval = TimeSpan.FromSeconds(1);

    private readonly PeriodicTimer _timer = new(_rollInterval);
    private readonly Configuration _configuration;
    private readonly Action _onJumpscare;

    public JumpscareTimer(Configuration configuration, Action onJumpscare)
    {
        _configuration = configuration;
        _onJumpscare = onJumpscare;
        _ = Task.Run(RollEverySecondAsync);
    }

    private async Task RollEverySecondAsync()
    {
        while (await _timer.WaitForNextTickAsync())
        {
            if (_configuration.Enabled && Random.Shared.Next(_configuration.JumpscareOdds) == 0)
                await Services.Framework.RunOnFrameworkThread(_onJumpscare);
        }
    }

    public void Dispose() => _timer.Dispose();
}
