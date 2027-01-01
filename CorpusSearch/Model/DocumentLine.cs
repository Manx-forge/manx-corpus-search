using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CorpusSearch.Model;

public class DocumentLine
{
    public string? English { get; set; }
    public string? Manx { get; set; }

    /// <summary>Speech corpus only: a machine translation of <see cref="Manx"/>, where there is no human <see cref="English"/></summary>
    public string? MachineEnglish { get; set; }

    public int? Page { get; set; }
    public string? Notes { get; set; }

    /// <summary>Ranges of <see cref="Manx"/> which matched the query. Null unless Manx was searched.</summary>
    public IReadOnlyList<HighlightRange>? ManxHighlights { get; set; }

    /// <summary>Ranges of <see cref="English"/> which matched the query. Null unless English was searched.</summary>
    public IReadOnlyList<HighlightRange>? EnglishHighlights { get; set; }

    /// <summary>Ranges of <see cref="MachineEnglish"/> which matched the query. Null unless it was searched.</summary>
    public IReadOnlyList<HighlightRange>? MachineEnglishHighlights { get; set; }

    public string? ManxOriginal { get; set; }
    public string? EnglishOriginal { get; set; }

    public double? SubStart { get; set; }
    public double? SubEnd { get; set; }

    /// <summary>The name of the speaker in a transcription. Nullable</summary>
    public string? Speaker { get; set; }

    /// <summary>Speech corpus only: "human" or "asr" (AI-generated). Null elsewhere</summary>
    public string? Origin { get; set; }

    /// <summary>Speech corpus only: an ASR line's confidence, 0-100. Null for human and checked lines</summary>
    public int? Confidence { get; set; }

    /// <summary>Speech corpus only: "checked" once a person has compared the line with its audio. Null in a
    /// recording without corrections</summary>
    public string? Status { get; set; }

    /// <summary>Speech corpus only: the start time of each whitespace-separated word of
    /// <see cref="Manx"/>, space-separated, "-" where the word is unaligned (words.csv).
    /// Lets a hit link to its matched word rather than its line</summary>
    [JsonIgnore]
    public string? WordStarts { get; set; }

    /// <summary>Speech corpus only: the confidence (0-100) of each word of an AI line's <see cref="Manx"/>,
    /// space-separated as <see cref="WordStarts"/>, -1 for an English word. Null for a human, checked or English line</summary>
    [JsonIgnore]
    public string? WordConfidences { get; set; }

    /// <summary>The line's verse/chapter reference ("MS 1 Thessalonians 2.16",
    /// "CAB. II."): metadata like <see cref="Speaker"/>, kept out of the Manx
    /// token stream but searchable through its own index field</summary>
    public string? Reference { get; set; }

    /// <summary>Canonical "book.chapter[.verse]" key derived from
    /// <see cref="Reference"/> ("1-thessalonians.2.16"; "psalms.23" for a chapter
    /// heading row): the cross-version identity of the verse, shared by every
    /// translation of it. Null when the reference doesn't resolve to the canon.
    /// See <see cref="ReferenceResolver"/>.</summary>
    public string? CanonicalReference { get; set; }

    /// <summary><see cref="Manx"/> with mid-text scripture citations removed
    /// ("(Rom. ii. 4)", "Rom. v. 10."): what the Manx-language statistics count,
    /// so citation abbreviations (rom, eph, ii) never pollute the frequency lists.
    /// Null when the line has none; display and search text are untouched.
    /// See <see cref="VerseCitations.Strip"/>.</summary>
    [JsonIgnore]
    public string? StatsManx { get; set; }

    /// <summary><see cref="NormalizedManx"/> over <see cref="StatsManx"/>: the
    /// Manx-statistics field text</summary>
    [JsonIgnore]
    public string NormalizedStatsManx =>
        StatsManx == null ? NormalizedManx : " " + NormalizeManx(StatsManx) + " ";

    public long? MatchesInLine { get; set; }

    /// <summary>The language of the Manx column: "gv" unless the row is untranslated
    /// English/Latin/mixed matter. Read from the sparse `ManxColumnLanguage` CSV column;
    /// at load time the collection default (the manifest field of the same name, else
    /// "gv") replaces an absent value.</summary>
    public string? Language { get; set; }

    /// <summary>The row's `Date` cell as written: "21/09/1901" (day first), or a
    /// bare "1869" where only the year is known (a book fragment). The
    /// authoritative line date of a fragments collection;
    /// <see cref="NotesCitationDates"/> reads it into <see cref="Date"/> at load
    /// time.</summary>
    [JsonIgnore]
    public string? DateCell { get; set; }

    /// <summary>The publication or work the row's fragment came from ("Mona's
    /// Herald"), acronyms expanded: the `Source` cell of a fragments collection.
    /// Serialized, so a client can show per-line provenance. Nullable.</summary>
    public string? Source { get; set; }

    /// <summary>The line's own date, where it has one apart from its document's: in
    /// a fragments collection (<see cref="NotesCitationDates"/>) each line dates
    /// from its Date cell, or - in data predating the column - from its note's
    /// citation. Indexed per line (a Brooillagh line attests its word in 1858, not
    /// when the collection was typed up); not serialized - the note itself shows
    /// the reader the citation.</summary>
    [JsonIgnore]
    public DateTime? Date { get; set; }

    /// <summary>Value of <see cref="Language"/> meaning the Manx column is really Manx</summary>
    public const string ManxLanguageCode = "gv";

    /// <summary>Whether the Manx column is Manx, so its tokens belong in Manx-language statistics</summary>
    [JsonIgnore]
    public bool IsManxLanguage => Language is null or ManxLanguageCode;

    /// <summary>What an English search reads: the translation or, in an AI line of the speech corpus, the English spoken</summary>
    private string EnglishText => string.IsNullOrEmpty(English) && Origin == "asr" && !IsManxLanguage ? Manx ?? "" : English ?? "";

    [JsonIgnore]
    // TODO: NBSP?
    public string NormalizedEnglish
    {
        get
        {
            string handled = NormalizeEnglish(EnglishText);
            return " " + handled + " ";
        }
    }

    [JsonIgnore]
    public string NormalizedManx
    {
        get
        {
            string handled = NormalizeManx(Manx ?? "");
            return " " + handled + " ";
        }
    }

    /// <summary>Case-preserving <see cref="NormalizedEnglish"/>: the case-sensitive indexed field text</summary>
    [JsonIgnore]
    public string NormalizedEnglishCased => " " + NormalizeEnglish(EnglishText, preserveCase: true) + " ";

    /// <summary>Case-preserving <see cref="NormalizedManx"/>: the case-sensitive indexed field text</summary>
    [JsonIgnore]
    public string NormalizedManxCased => " " + NormalizeManx(Manx ?? "", preserveCase: true) + " ";

    /// <summary>The Line Number in the CSV</summary>
    public int CsvLineNumber { get; set; }

    // Trim: punctuation is replaced with spaces, so "jee." would otherwise become "jee " and never
    // match an indexed term (#237)
    public static string NormalizeEnglish(string english, bool allowQuestionMark = false, bool preserveCase = false)
    {
        return NormalizationMapper.NormalizeEnglishMapped(english, allowQuestionMark, preserveCase).Text;
    }

    public static string NormalizeManx(string manx, bool allowQuestionMark = true, bool preserveCase = false)
    {
        return NormalizationMapper.NormalizeManxMapped(manx, allowQuestionMark, preserveCase).Text;
    }

}