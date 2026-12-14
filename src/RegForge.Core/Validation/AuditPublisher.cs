namespace RegForge.Core.Validation;

/// <summary>One transaction across the audited outputs, evidence and optional new ABI lock.</summary>
internal static class AuditPublisher
{
    private sealed record Entry(string Target, string Stage, string Backup, bool Replace);

    internal static void Publish(string root, IEnumerable<GeneratedFile> files, Dictionary<string, string>? dirs,
        string? freeze, string? lockData, string? locked)
    {
        if (files is not AuditedBatch batch || !batch.Report.Passed || !batch.SequenceEqual(batch.Snapshot))
            throw new InvalidDataException("Expected the unchanged output batch of a successful deep audit.");
        var outputs = batch.Snapshot.Select(f => (Target: RegForgePipeline.OutputPath(root, f, dirs), f.Content, Replace: true)).ToList();
        outputs.Add((Path.Combine(root, "audit", batch.Report.Name + ".audit.json"), batch.Report.ToJson(), true));
        if (freeze != null)
        {
            if (!Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(freeze)))) throw new DirectoryNotFoundException(freeze);
            outputs.Add((freeze, lockData ?? throw new ArgumentNullException(nameof(lockData)), false));
        }
        Commit(outputs, locked);
    }

    // Stage on each destination volume. A failed move restores prior files in reverse order.
    // A crash across directories is not atomic. Never delete an unrecovered backup.
    internal static void Commit(List<(string Target, string Content, bool Replace)> outputs, string? locked)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (locked != null) names.Add(Path.GetFullPath(locked));
        var staged = new List<Entry>();
        var done = new Stack<Entry>();
        try
        {
            foreach (var (path, content, replace) in outputs)
            {
                string target = Path.GetFullPath(path);
                if (!names.Add(target)) throw new IOException($"Conflicting output {target}.");
                if (Directory.Exists(target) || (!replace && File.Exists(target))) throw new IOException($"Destination exists: {target}.");
                // Compare bytes after audit so unchanged generated modules keep their timestamps.
                if (replace && File.Exists(target) &&
                    File.ReadAllBytes(target).AsSpan().SequenceEqual(System.Text.Encoding.UTF8.GetBytes(content))) continue;
                string directory = Path.GetDirectoryName(target)!;
                Directory.CreateDirectory(directory);
                string temp = Path.Combine(directory, Path.GetRandomFileName());
                using var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                staged.Add(new(target, temp, temp + ".bak", replace));
                using var writer = new StreamWriter(stream);
                writer.Write(content);
            }
            foreach (var entry in staged)
            {
                if (entry.Replace && File.Exists(entry.Target)) File.Move(entry.Target, entry.Backup);
                try { File.Move(entry.Stage, entry.Target); }
                catch
                {
                    if (File.Exists(entry.Backup)) File.Move(entry.Backup, entry.Target);
                    throw;
                }
                done.Push(entry);
            }
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            foreach (var entry in done)
            {
                try
                {
                    if (File.Exists(entry.Backup)) File.Move(entry.Backup, entry.Target, true);
                    else File.Delete(entry.Target);
                }
                catch (Exception ex) { errors.Add(new IOException($"Check recovery file {entry.Backup}.", ex)); }
            }
            if (errors.Count > 1) throw new AggregateException(errors);
            throw;
        }
        finally
        {
            foreach (var entry in staged) Cleanup(entry.Stage);
        }
        foreach (var entry in done) Cleanup(entry.Backup);
    }

    private static void Cleanup(string path)
    {
        try { File.Delete(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Diagnostics.RegForgeLog.Error("audit", $"Could not remove temporary file {path}: {e.Message}");
        }
    }
}
