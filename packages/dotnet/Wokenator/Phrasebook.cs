using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Wokenator;

public static class Phrasebook
{
    private const string ResourceName = "wokes.en.json";

    // Lazy-load and cache the data once per process
    private static readonly Lazy<Phrase[]> _phrases = new(LoadPhrases);
    private static IReadOnlyDictionary<int, Phrase>? _byId;

    /// <summary>Returns all phrases.</summary>
    public static IReadOnlyList<Phrase> List() => _phrases.Value;

    /// <summary>Try get a phrase by id.</summary>
    public static bool TryGetById(int id, out Phrase phrase)
    {
        _byId ??= _phrases.Value.ToDictionary(p => p.Id);
        return _byId.TryGetValue(id, out phrase);
    }

    /// <summary>Get a phrase by id or throw if missing.</summary>
    public static Phrase GetById(int id) =>
        TryGetById(id, out var p)
            ? p
            : throw new KeyNotFoundException($"No phrase with id {id}.");

    /// <summary>Return a random phrase (thread-safe, uses Random.Shared).</summary>
    public static Phrase Random() =>
        _phrases.Value.Length == 0
            ? throw new InvalidOperationException("Phrase list is empty.")
            : _phrases.Value[System.Random.Shared.Next(_phrases.Value.Length)];

    /// <summary>Return only the text of a random phrase.</summary>
    public static string RandomText() => Random().Text;

    /// <summary>
    /// Deterministic selection using a provided seed (useful for tests/demos).
    /// </summary>
    public static Phrase Random(int seed)
    {
        var arr = _phrases.Value;
        if (arr.Length == 0) throw new InvalidOperationException("Phrase list is empty.");
        var idx = new Random(seed).Next(arr.Length);
        return arr[idx];
    }

    private static Phrase[] LoadPhrases()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "wokes.en.json");

        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"JSON file not found at {path}");
        }

        using var stream = File.OpenRead(path);
        using var doc = JsonDocument.Parse(stream);
        var root = doc.RootElement;

        if (!root.TryGetProperty("phrases", out var phrasesEl) || phrasesEl.ValueKind != JsonValueKind.Array)
            throw new FormatException("JSON must have a top-level 'phrases' array.");

        var list = new List<Phrase>(phrasesEl.GetArrayLength());
        foreach (var el in phrasesEl.EnumerateArray())
        {
            var id = el.GetProperty("id").GetInt32();
            var text = el.GetProperty("text").GetString() ?? string.Empty;
            list.Add(new Phrase(id, text));
        }
        return list.ToArray();
    }

}
