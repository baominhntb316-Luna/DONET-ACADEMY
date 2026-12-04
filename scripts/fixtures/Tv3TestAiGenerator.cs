using DONET_Academy.Core.Interfaces;

namespace DONET_Academy.Backend.Services;

// Copy into the disposable integration build only, in place of the external AI provider.
public sealed class Tv3TestAiGenerator : IAiTextGenerator
{
    private readonly TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool IsConfigured => true;

    public async Task<string?> GenerateAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
    {
        if (userMessage == "TV3 hold fallback")
        {
            await release.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
            return null;
        }
        if (userMessage == "TV3 release fallback")
        {
            release.TrySetResult();
            return null;
        }
        return userMessage == "TV3 fixture fallback" ? null : "TV3 fixture answer";
    }
}
