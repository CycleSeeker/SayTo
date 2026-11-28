using SayTo.Services;

// Use only synthetic marker files beside this test executable; never touch real models.
var models = Path.Combine(AppContext.BaseDirectory, "models");
if (Directory.Exists(models)) throw new InvalidOperationException("Test models directory already exists.");
Directory.CreateDirectory(models);

try
{
    foreach (var (compact, full) in new[] { (ModelCatalog.Fa, ModelCatalog.FaFull), (ModelCatalog.En, ModelCatalog.EnFull) })
    {
        await Check(compact, full);
        await Check(full, compact);
    }
}
finally { Directory.Delete(models); }
Console.WriteLine("Model download identity regression checks passed.");

static async Task Check(SpeechModel installed, SpeechModel missing)
{
    var folder = ModelCatalog.PathOf(installed.Id);
    Directory.CreateDirectory(folder);
    var marker = Path.Combine(folder, "final.mdl");
    File.WriteAllText(marker, "synthetic marker");
    try
    {
        if (!ModelCatalog.IsIdInstalled(installed.Id) || ModelCatalog.IsIdInstalled(missing.Id))
            throw new InvalidOperationException("Unexpected fixture state.");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await ModelManager.Instance.EnsureDownloadedAsync(installed, new Progress<DownloadProgress>(), cancelled.Token);
        try
        {
            await ModelManager.Instance.EnsureDownloadedAsync(missing, new Progress<DownloadProgress>(), cancelled.Token);
            throw new InvalidOperationException($"Missing model {missing.Id} was treated as installed.");
        }
        catch (OperationCanceledException) when (cancelled.IsCancellationRequested) { }
        if (ModelCatalog.IsIdInstalled(missing.Id)) throw new InvalidOperationException("Missing model was unexpectedly created.");
    }
    finally
    {
        File.Delete(marker);
        Directory.Delete(folder);
    }
}
