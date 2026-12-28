using Dalamud.Interface.Textures.TextureWraps;

namespace FoxyJumpscare.Systems;

internal sealed class JumpscareFrames : IDisposable
{
    private const string _resourcePrefix = "Frames.";

    private readonly CancellationTokenSource _cancellation = new();
    private readonly Task _loading;
    private List<IDalamudTextureWrap> _textures = [];

    public JumpscareFrames()
    {
        _loading = Task.Run(LoadAsync);
    }

    public int Count => _textures.Count;

    public IDalamudTextureWrap this[int index] => _textures[index];

    public void Dispose()
    {
        _cancellation.Cancel();
        _loading.ContinueWith(_ => DisposeTextures(), TaskScheduler.Default);
    }

    private async Task LoadAsync()
    {
        var textures = new List<IDalamudTextureWrap>();
        try
        {
            var assembly = typeof(JumpscareFrames).Assembly;
            var names = assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith(_resourcePrefix, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal);
            foreach (var name in names)
            {
                await using var stream = assembly.GetManifestResourceStream(name)!;
                textures.Add(await Services.TextureProvider.CreateFromImageAsync(stream, cancellationToken: _cancellation.Token));
            }
        }
        catch (Exception ex) when (!_cancellation.IsCancellationRequested)
        {
            Diagnostics.Error(ex, "loading the jumpscare frames");
        }
        finally
        {
            _textures = textures;
        }
    }

    private void DisposeTextures()
    {
        foreach (var texture in _textures)
            texture.Dispose();
        _cancellation.Dispose();
    }
}
