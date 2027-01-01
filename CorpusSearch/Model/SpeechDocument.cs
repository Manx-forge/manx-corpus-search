using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CorpusSearch.Services;
using CsvHelper;
using Newtonsoft.Json;

namespace CorpusSearch.Model;

/// <summary>
/// A recording of the speech corpus (Manx-forge/manx-speech-corpus): one work per recording,
/// with <c>document.csv</c> (lines, each human or AI-generated) and <c>words.csv</c> (word timings).
/// The manifest's speech fields are below; the rest are the text corpus's.
/// </summary>
public class SpeechDocument : OpenSourceDocument
{
    /// <summary>Where the recording is published: youtube, manx_radio, learn_manx, ...</summary>
    public string? Platform { get; set; }

    /// <summary>What it is about, as the inventory records it: education, podcast, interview, ...</summary>
    public string? Domain { get; set; }

    /// <summary>How it is spoken: read-speech, spoken_dictionary, monologue, dialogue, ...</summary>
    public string? Style { get; set; }

    /// <summary>"human" or "asr": who transcribed it</summary>
    public string? Origin { get; set; }

    /// <summary>A link to a moment of the recording: <c>{t}</c> is replaced by whole seconds.
    /// Null when the source cannot seek, has no public URL, or its link is broken</summary>
    [JsonProperty("deep_link")]
    public string? DeepLink { get; set; }

    /// <summary>"ok", or the link register's issue with the source URL</summary>
    [JsonProperty("link_status")]
    public string? LinkStatus { get; set; }

    /// <summary>The same recording published elsewhere</summary>
    [JsonProperty("alt_urls")]
    public List<string> AltUrls { get; set; } = [];

    /// <summary>Seconds</summary>
    public double? Duration { get; set; }

    [JsonProperty("asr_model")]
    public string? AsrModel { get; set; }

    /// <summary>What added the punctuation and capitals, if a machine did</summary>
    [JsonProperty("punctuation_model")]
    public string? PunctuationModel { get; set; }

    /// <summary>What made <see cref="DocumentLine.MachineEnglish"/>, if there is any</summary>
    [JsonProperty("translation_model")]
    public string? TranslationModel { get; set; }

    /// <summary>From the text corpus's manifest, for a recording it holds too</summary>
    public string? Author { get; set; }

    /// <summary>Who translated it (see <see cref="Author"/>)</summary>
    public string? Translated { get; set; }

    /// <summary>The ident of the same recording's transcript in the text corpus, if any</summary>
    [JsonProperty("corpus_work")]
    public string? CorpusWork { get; set; }

    internal override List<DocumentLine> LoadLocalFile()
    {
        var lines = base.LoadLocalFile();
        var starts = lines.Select(_ => new List<string>()).ToList();
        var confidences = lines.Select(_ => new List<string>()).ToList();
        using (var reader = new StreamReader(Path.Combine(LocationOnDisk ?? "", "words.csv")))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            csv.Read();
            csv.ReadHeader();
            while (csv.Read())
            {
                var line = csv.GetField<int>("line");
                var start = csv.GetField("start");
                starts[line].Add(string.IsNullOrEmpty(start) ? "-" : start);
                csv.TryGetField<string>("confidence", out var confidence);
                confidences[line].Add(string.IsNullOrEmpty(confidence) ? "-1" : confidence);
            }
        }
        for (var i = 0; i < lines.Count; i++)
        {
            lines[i].WordStarts = string.Join(' ', starts[i]);
            // an English word of a mixed line has none: -1
            lines[i].WordConfidences = confidences[i].Any(x => x != "-1") ? string.Join(' ', confidences[i]) : null;
        }
        return lines;
    }
}
