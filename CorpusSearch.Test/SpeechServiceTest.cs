using System.IO;
using System.Linq;
using CorpusSearch.Dependencies.csly;
using CorpusSearch.Infrastructure;
using CorpusSearch.Model;
using CorpusSearch.Service;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace CorpusSearch.Test;

/// <summary>
/// The speech corpus (Manx-forge/manx-speech-corpus): its own index, line-level hits linked at
/// the matched word less a second (D25), and the filters of the speech search page.
/// </summary>
[TestFixture]
public class SpeechServiceTest
{
    // written once to a temporary directory: a YouTube recording with a human transcript and
    // English, and a podcast with an AI transcript whose source can seek (an mp3) and one which can't
    private static string root = null!;
    private static SpeechService speech = null!;

    [OneTimeSetUp]
    public static void LoadFixture()
    {
        root = Path.Combine(Path.GetTempPath(), "speech-fixture-" + Path.GetRandomFileName());
        Write("youtube/demo/0001", """
            {"ident": "speech-0001", "name": "Moddey Dhoo", "source": "https://www.youtube.com/watch?v=abcdefghijk",
             "platform": "youtube", "origin": "human", "deep_link": "https://www.youtube.com/watch?v=abcdefghijk&t={t}s",
             "alt_urls": ["https://archive.org/details/moddey"], "link_status": "ok", "duration": 30.0,
             "createdCircaStart": "1948-01-01", "createdCircaEnd": "1948-12-31"}
            """, """
            Speaker,Manx,English,SubStart,SubEnd,Origin,Confidence
            HB,Va moddey mooar echey,There was a big dog at him,10.00,14.00,human,
            TB,"Oh, moddey doo",A black dog,15.00,17.00,human,
            """, """
            line,idx,word,start,end,status
            0,0,Va,10.00,10.40,aligned
            0,1,moddey,12.60,13.00,aligned
            0,2,mooar,13.00,13.40,aligned
            0,3,echey,13.40,14.00,aligned
            1,0,"Oh,",15.00,15.30,aligned
            1,1,moddey,,,unaligned
            1,2,doo,16.50,17.00,aligned
            """);
        Write("manx_radio/podcast/0002", """
            {"ident": "speech-0002", "name": "Abbyr Shen Reesht", "source": "https://example.org/episode",
             "platform": "manx_radio", "origin": "asr", "deep_link": "https://example.org/episode.mp3#t={t}",
             "alt_urls": [], "link_status": "ok", "duration": 60.0, "asr_model": "whisper", "punctuation_model": "manx-punctuation"}
            """, """
            Speaker,Manx,SubStart,SubEnd,Origin,Confidence
            ,ta'n moddey goll,0.50,2.00,asr,95
            ,moddey elley,40.00,41.00,asr,40
            """, """
            line,idx,word,start,end,status,confidence
            0,0,ta'n,0.50,0.80,aligned,97
            0,1,moddey,0.80,1.40,aligned,98
            0,2,goll,1.40,2.00,aligned,90
            1,0,moddey,40.00,40.50,aligned,55
            1,1,elley,40.50,41.00,aligned,25
            """);
        Write("clilstore/misc/0003", """
            {"ident": "speech-0003", "name": "Clilstore reading", "source": "https://clilstore.eu/page",
             "platform": "clilstore", "origin": "human", "deep_link": null, "alt_urls": [], "link_status": "ok"}
            """, """
            Speaker,Manx,SubStart,SubEnd,Origin,Confidence
            ,yn moddey beg,5.00,7.00,human,
            """, """
            line,idx,word,start,end,status
            0,0,yn,5.00,5.20,aligned
            0,1,moddey,5.20,5.80,aligned
            0,2,beg,5.80,7.00,aligned
            """);
        // a line a person has checked (corrections.py), one the AI is sure of, and a recording with every line hidden
        Write("manx_radio/checked/0004", """
            {"ident": "speech-0004", "name": "Checked", "source": null, "platform": "manx_radio",
             "origin": "asr", "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Segment,Speaker,Manx,SubStart,SubEnd,Origin,Confidence,CutStart,CutEnd,Status
            0004-001,,Yn Thunnag vane,1.00,3.00,asr,,0.90,3.10,checked
            0004-002,,laa braew,5.00,6.00,asr,20,4.90,6.10,unchecked
            """, """
            line,idx,word,start,end,status
            0,0,Yn,,,unaligned
            0,1,Thunnag,1.50,2.00,aligned
            0,2,vane,2.00,3.00,aligned
            1,0,laa,5.00,5.50,aligned
            1,1,braew,5.50,6.00,aligned
            """);
        Write("manx_radio/unchecked/0005", """
            {"ident": "speech-0005", "name": "Unchecked", "source": null, "platform": "manx_radio",
             "origin": "asr", "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Speaker,Manx,SubStart,SubEnd,Origin,Confidence
            ,thunnag as thunnag,1.00,3.00,asr,99
            """, """
            line,idx,word,start,end,status
            0,0,thunnag,1.00,1.50,aligned
            0,1,as,1.50,2.00,aligned
            0,2,thunnag,2.00,3.00,aligned
            """);
        Write("manx_radio/hidden/0006", """
            {"ident": "speech-0006", "name": "Hidden", "source": null, "platform": "manx_radio",
             "origin": "asr", "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, "Segment,Speaker,Manx,SubStart,SubEnd,Origin,Confidence,CutStart,CutEnd,Status\n",
            "line,idx,word,start,end,status\n");
        Write("learn_manx/lesson/0007", """
            {"ident": "speech-0007", "name": "Lesson", "source": null, "platform": "learn_manx",
             "origin": "asr", "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Segment,Speaker,Manx,ManxColumnLanguage,SubStart,SubEnd,Origin,Confidence,CutStart,CutEnd
            0007-s001,Speaker 1,"Well, good evening.",en,1.00,2.00,asr,,1.00,2.00
            0007-s002,Speaker 2,Ta fastyr nice.,mixed,3.00,4.00,asr,85,3.00,4.00
            0007-s003,Speaker 2,Fastyr mie.,,5.00,6.00,asr,90,5.00,6.00
            """, """
            line,idx,word,start,end,status,confidence
            0,0,"Well,",1.00,1.20,aligned,
            0,1,good,1.20,1.50,aligned,
            0,2,evening.,1.50,2.00,aligned,
            1,0,Ta,3.00,3.20,aligned,90
            1,1,fastyr,3.20,3.60,aligned,80
            1,2,nice.,3.60,4.00,aligned,
            2,0,Fastyr,5.00,5.50,aligned,90
            2,1,mie.,5.50,6.00,aligned,90
            """);
        // machine English: a sure line, a doubtful one and a mixed one, beside a human translation
        Write("manx_radio/translated/0008", """
            {"ident": "speech-0008", "name": "Translated", "source": null, "platform": "manx_radio", "origin": "asr",
             "deep_link": null, "alt_urls": [], "link_status": "no URL recorded", "translation_model": "gv-mt R7"}
            """, """
            Segment,Speaker,Manx,MachineEnglish,ManxColumnLanguage,SubStart,SubEnd,Origin,Confidence,CutStart,CutEnd
            0008-s001,,Ta'n ushtey feayr.,The water is cold.,,1.00,2.00,asr,99,1.00,2.00
            0008-s002,,Ushtey.,"Water, water.",,3.00,4.00,asr,40,3.00,4.00
            0008-s003,,Ta water aym.,I have water.,mixed,5.00,6.00,asr,90,5.00,6.00
            """, """
            line,idx,word,start,end,status,confidence
            0,0,Ta'n,1.00,1.20,aligned,99
            0,1,ushtey,1.20,1.50,aligned,99
            0,2,feayr.,1.50,2.00,aligned,99
            1,0,Ushtey.,3.00,4.00,aligned,40
            2,0,Ta,5.00,5.20,aligned,90
            2,1,water,5.20,5.60,aligned,
            2,2,aym.,5.60,6.00,aligned,90
            """);
        Write("clilstore/human/0009", """
            {"ident": "speech-0009", "name": "Zz", "source": null, "platform": "clilstore", "origin": "human",
             "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Speaker,Manx,English,SubStart,SubEnd,Origin,Confidence
            ,Lhiam ushtey cold.,cold stuff,1.00,2.00,human,
            """, """
            line,idx,word,start,end,status
            0,0,Lhiam,1.00,1.30,aligned
            0,1,ushtey,1.30,1.60,aligned
            0,2,cold.,1.60,2.00,aligned
            """);
        // three surer machine matches before one in the line's own English, and a recording with only the latter
        Write("manx_radio/both/0010", """
            {"ident": "speech-0010", "name": "Both", "source": null, "platform": "manx_radio", "origin": "asr",
             "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Speaker,Manx,MachineEnglish,ManxColumnLanguage,SubStart,SubEnd,Origin,Confidence
            ,shen,a fridge,,1.00,2.00,asr,99
            ,shen,a fridge,,2.00,3.00,asr,99
            ,shen,a fridge,,3.00,4.00,asr,99
            ,fridge aym,my own,mixed,4.00,5.00,asr,61
            """, """
            line,idx,word,start,end,status,confidence
            0,0,shen,1.00,2.00,aligned,99
            1,0,shen,2.00,3.00,aligned,99
            2,0,shen,3.00,4.00,aligned,99
            3,0,fridge,4.00,4.50,aligned,
            3,1,aym,4.50,5.00,aligned,61
            """);
        Write("manx_radio/own/0011", """
            {"ident": "speech-0011", "name": "Own", "source": null, "platform": "manx_radio", "origin": "asr",
             "deep_link": null, "alt_urls": [], "link_status": "no URL recorded"}
            """, """
            Speaker,Manx,ManxColumnLanguage,SubStart,SubEnd,Origin,Confidence
            ,as fridge,mixed,1.00,2.00,asr,62
            """, """
            line,idx,word,start,end,status,confidence
            0,0,as,1.00,1.50,aligned,62
            0,1,fridge,1.50,2.00,aligned,
            """);
        for (var i = 0; i < 10; i++)  // a collection of short utterances, as Common Voice's
        {
            Write($"common_voice/cv/cv-{i}", $$"""
                {"ident": "speech-cv-{{i}}", "name": "Ta mee braew", "source": null, "platform": "common_voice",
                 "origin": "human", "deep_link": null, "alt_urls": [], "link_status": "no URL recorded", "duration": 4.0}
                """, """
                Speaker,Manx,SubStart,SubEnd,Origin,Confidence
                ,Ta mee braew,0.50,3.00,human,
                """, """
                line,idx,word,start,end,status
                0,0,Ta,0.50,1.00,aligned
                0,1,mee,1.00,1.50,aligned
                0,2,braew,1.50,3.00,aligned
                """);
        }
        speech = new SpeechService(SearchParser.GetParser(), NullLogger<SpeechService>.Instance);
        File.WriteAllLines(Path.Combine(root, "newdocs.txt"), [
            "2027-01-01 21:39:00 OpenData/manx_radio/podcast/0002/document.csv",
            "2026-10-05 04:50:38 OpenData/taken/away/0099/document.csv",
            "2026-10-05 04:50:38 OpenData/youtube/demo/0001/document.csv",
            .. Directory.GetDirectories(Path.Combine(root, "common_voice/cv")).Order().Select((x, i) =>
                $"2026-10-0{(i < 3 ? 4 : 3)} 04:50:38 OpenData/common_voice/cv/{Path.GetFileName(x)}/document.csv")]);
        speech.Load(root);
    }

    [OneTimeTearDown]
    public static void RemoveFixture() => Directory.Delete(root, recursive: true);

    private static void Write(string folder, string manifest, string document, string words)
    {
        var path = Directory.CreateDirectory(Path.Combine(root, folder)).FullName;
        File.WriteAllText(Path.Combine(path, "manifest.json.txt"), manifest);
        File.WriteAllText(Path.Combine(path, "document.csv"), document);
        File.WriteAllText(Path.Combine(path, "words.csv"), words);
    }

    [Test]
    public void TheNewestRecordingsAreThoseListedThatAreStillHere()
    {
        Assert.That(speech.Latest.Select(x => (x.Ident, x.Name, x.Uploaded.ToString("yyyy-MM-dd"))), Is.EqualTo(new[]
        {
            ("speech-0002", "Abbyr Shen Reesht", "2027-01-01"),
            ("speech-0001", "Moddey Dhoo", "2026-10-05"),
            (speech.Latest[2].Ident, "Cv", "2026-10-04"),
        }));
        // recordings added together are one row, which leads to their collection
        Assert.That(speech.Latest.Select(x => (x.Collection, x.Count)), Is.EqualTo(new[]
        {
            ((string?)null, 1), (null, 1), ("common_voice/cv", 3),
        }));
    }

    [Test]
    public void EveryRecordingIsCountedUnderItsSource()
    {
        var sources = speech.Sources();
        Assert.That(sources.Sum(x => x.DocumentCount), Is.EqualTo(speech.Works.Count));
        Assert.That(sources[0].DocumentCount, Is.EqualTo(sources.Max(x => x.DocumentCount)));
        Assert.That(sources.Select(x => x.Name), Does.Contain("Manx Radio").And.Contain("Clilstore"));
        Assert.That(sources.Select(x => x.Name), Does.Not.Contain("Youtube"), "a YouTube recording is its channel's");
    }

    private static SpeechService.SearchResult Search(string query, SpeechService.Filter? filter = null,
        bool english = false) =>
        speech.Search(query, SearchOptions.Default with { SearchType = english ? SearchType.English : SearchType.Manx },
            filter ?? new SpeechService.Filter());

    private static SpeechService.Hit HitIn(SpeechService.SearchResult result, string ident, int index = 0) =>
        result.Recordings.Single(x => x.Ident == ident).Hits[index];

    [Test]
    public void FindsEveryMatchedLine()
    {
        var result = Search("moddey");
        Assert.That(result.NumberOfRecordings, Is.EqualTo(3));
        Assert.That(result.NumberOfLines, Is.EqualTo(5));
        // most matches first
        Assert.That(result.Recordings.Select(x => x.Count).First(), Is.EqualTo(2));
    }

    [Test]
    public void LinksToTheMatchedWordLessASecond()
    {
        // 'moddey' starts at 12.6s, not at the line's 10s: 11.6 floored
        var hit = HitIn(Search("moddey"), "speech-0001");
        Assert.That(hit.Time, Is.EqualTo(11));
        Assert.That(hit.Link, Is.EqualTo("https://www.youtube.com/watch?v=abcdefghijk&t=11s"));
        Assert.That(hit.ManxHighlights, Is.Not.Null);
    }

    [Test]
    public void AnUnalignedWordLinksToTheAlignedWordBeforeIt()
    {
        // the second line's 'moddey' has no time: 'Oh,' at 15s stands in
        Assert.That(HitIn(Search("moddey"), "speech-0001", 1).Time, Is.EqualTo(14));
    }

    [Test]
    public void TheLinkNeverPrecedesTheRecording()
    {
        Assert.That(HitIn(Search("goll"), "speech-0002").Time, Is.EqualTo(0));
    }

    [Test]
    public void ASourceWhichCannotSeekLinksToTheRecordingAndShowsTheTime()
    {
        var recording = Search("beg").Recordings.Single();
        Assert.That(recording.Seekable, Is.False);
        Assert.That(recording.Hits[0].Link, Is.EqualTo("https://clilstore.eu/page"));
        Assert.That(recording.Hits[0].Time, Is.EqualTo(4));
    }

    [Test]
    public void EnglishMatchesLinkToTheLine()
    {
        var hit = HitIn(Search("dog", english: true), "speech-0001");
        Assert.That(hit.Time, Is.EqualTo(9));
        Assert.That(hit.EnglishHighlights, Is.Not.Null);
    }

    [Test]
    public void FiltersByOrigin()
    {
        var result = Search("moddey", new SpeechService.Filter(Origin: "asr"));
        Assert.That(result.Recordings.Select(x => x.Ident), Is.EqualTo(new[] { "speech-0002" }));
    }

    [Test]
    public void AConfidenceFloorHidesUncertainAiLinesButNoHumanOnes()
    {
        var result = Search("moddey", new SpeechService.Filter(MinConfidence: 60));
        Assert.That(result.NumberOfLines, Is.EqualTo(4));
        Assert.That(result.Recordings.Single(x => x.Ident == "speech-0002").Hits.Select(x => x.Confidence),
            Is.EqualTo(new int?[] { 95 }));
    }

    [Test]
    public void ACheckedAiLineRanksAsAHumanOneAndIsStillAi()
    {
        // above a surer AI line with more matches
        var result = Search("thunnag");
        Assert.That(result.Recordings.Select(x => x.Ident), Is.EqualTo(new[] { "speech-0004", "speech-0005" }));
        Assert.That(result.Recordings.Select(x => x.Hits[0].Status), Is.EqualTo(new[] { "checked", null }));
        Assert.That(result.Recordings[0].Hits[0].Origin, Is.EqualTo("asr"));
        Assert.That(Search("thunnag", new SpeechService.Filter(MinConfidence: 100)).Recordings.Select(x => x.Ident),
            Is.EqualTo(new[] { "speech-0004" }));
        Assert.That(Search("thunnag", new SpeechService.Filter(Origin: "asr")).NumberOfRecordings, Is.EqualTo(2));
        Assert.That(Search("thunnag", new SpeechService.Filter(Origin: "human")).NumberOfRecordings, Is.EqualTo(0));
    }

    [Test]
    public void AWorkSaysWhichLinesAreChecked()
    {
        Assert.That(speech.GetWork("speech-0004")!.Lines.Select(x => x.Status), Is.EqualTo(new[] { "checked", "unchecked" }));
        Assert.That(speech.GetWork("speech-0006")!.Lines, Is.Empty);
    }

    [Test]
    public void AnAiLineHasTheConfidenceOfEachWord()
    {
        Assert.That(Search("goll").Recordings.Single().Hits.Single().WordConfidences, Is.EqualTo(new int?[] { 97, 98, 90 }));
        Assert.That(speech.GetWork("speech-0002")!.Lines[1].WordConfidences, Is.EqualTo(new int?[] { 55, 25 }));
        Assert.That(speech.GetWork("speech-0001")!.Lines[0].WordConfidences, Is.Null, "a human line has none");
    }

    [Test]
    public void SpokenEnglishIsFoundInEnglishAndHasNoConfidence()
    {
        var hit = Search("good evening", english: true).Recordings.Single().Hits.Single();
        Assert.That((hit.Manx, hit.Language, hit.Confidence), Is.EqualTo(("Well, good evening.", "en", (int?)null)));
        Assert.That(hit.WordConfidences, Is.Null);
        Assert.That(hit.ManxHighlights!.Single(), Is.EqualTo(new HighlightRange(6, 18)));
        Assert.That(hit.EnglishHighlights, Is.Null);
        Assert.That(Search("nice", english: true).Recordings.Single().Hits.Single().WordConfidences, Is.EqualTo(new[] { 90, 80, -1 }));
        Assert.That(Search("mie", english: true).NumberOfLines, Is.EqualTo(0), "Manx is not English");
        Assert.That(Search("evening").NumberOfLines, Is.EqualTo(1));
        Assert.That(Search("evening", new SpeechService.Filter(MinConfidence: 1)).NumberOfLines, Is.EqualTo(0));
    }

    [Test]
    public void MachineEnglishIsFoundAfterHumanEnglishAndCanBeLeftOut()
    {
        Assert.That(Search("cold", english: true).Recordings.Select(x => x.Ident), Is.EqualTo(new[] { "speech-0009", "speech-0008" }));
        Assert.That(Search("cold", new SpeechService.Filter(MachineEnglish: false), english: true).Recordings.Select(x => x.Ident),
            Is.EqualTo(new[] { "speech-0009" }));
        var hit = HitIn(Search("cold", english: true), "speech-0008");
        Assert.That((hit.MachineEnglish, hit.MachineEnglishHighlights!.Single()), Is.EqualTo(("The water is cold.", new HighlightRange(13, 17))));
        Assert.That(hit.ManxHighlights, Is.Null);
        Assert.That(hit.EnglishHighlights, Is.Null);
    }

    [Test]
    public void ALineMatchedInItsOwnEnglishIsNotFoundAgainInItsTranslation()
    {
        var result = Search("water", english: true);
        // two in the doubtful line, one in each of the others
        Assert.That((result.NumberOfMatches, result.NumberOfLines, result.NumberOfRecordings), Is.EqualTo((4L, 3, 1)));
        Assert.That(result.Recordings.Single().Count, Is.EqualTo(4));
        Assert.That(result.Recordings.Single().Hits.Select(x => x.ManxHighlights != null), Is.EqualTo(new[] { true, false, false }));
        Assert.That(Search("water", new SpeechService.Filter(MinConfidence: 60), english: true).NumberOfLines, Is.EqualTo(2));
    }

    [Test]
    public void RealEnglishDecidesARecordingsRankAndIsShownBeforeMachineEnglish()
    {
        var result = Search("fridge", english: true);
        Assert.That(result.Recordings.Select(x => x.Ident), Is.EqualTo(new[] { "speech-0011", "speech-0010" }));
        Assert.That(result.Recordings[1].Hits.Select(x => x.LineNumber), Is.EqualTo(new[] { 5, 2, 3 }));
        Assert.That(result.Recordings[1].Count, Is.EqualTo(4));
    }

    [Test]
    public void ACaseSensitiveSearchStillFindsMachineEnglish()
    {
        var result = speech.Search("Cold", SearchOptions.Default with { SearchType = SearchType.English, CaseSensitive = true },
            new SpeechService.Filter());
        Assert.That(result.Recordings.Select(x => x.Ident), Is.EqualTo(new[] { "speech-0008" }));
    }

    [Test]
    public void AWorkNamesItsTranslationModelAndHasItsMachineEnglish()
    {
        var work = speech.GetWork("speech-0008")!;
        Assert.That(work.TranslationModel, Is.EqualTo("gv-mt R7"));
        Assert.That(work.Lines[0].MachineEnglish, Is.EqualTo("The water is cold."));
        Assert.That(speech.GetWork("speech-0001")!.Lines[0].MachineEnglish, Is.Null);
    }

    [Test]
    public void FiltersByPlatformAndDate()
    {
        Assert.That(Search("moddey", new SpeechService.Filter(Platform: "clilstore")).NumberOfRecordings,
            Is.EqualTo(1));
        // undated recordings pass a date range
        Assert.That(Search("moddey", new SpeechService.Filter(MinYear: 1950)).NumberOfRecordings, Is.EqualTo(2));
    }

    [Test]
    public void AWorkIsItsWholeTranscriptInOrder()
    {
        var work = speech.GetWork("speech-0001")!;
        Assert.That(work.Lines.Select(x => x.Speaker), Is.EqualTo(new[] { "HB", "TB" }));
        Assert.That(work.Lines[1].English, Is.EqualTo("A black dog"));
        Assert.That(work.Lines[0].Link, Is.EqualTo("https://www.youtube.com/watch?v=abcdefghijk&t=9s"));
        Assert.That(work.GitHubLink,
            Is.EqualTo("https://github.com/Manx-forge/manx-speech-corpus/tree/main/OpenData/youtube/demo/0001"));
        Assert.That(work.PunctuationModel, Is.Null);
        Assert.That(speech.GetWork("speech-0002")!.PunctuationModel, Is.EqualTo("manx-punctuation"));
        Assert.That(speech.GetWork("speech-9999"), Is.Null);
    }

    [Test]
    public void RecordingsGroupIntoTheirCollectionsAndLoneVideosIntoYouTubeOther()
    {
        var collection = speech.Collections().Single();  // the other folders hold one recording each
        Assert.That(collection.Key, Is.EqualTo("common_voice/cv"));
        Assert.That(collection.Count, Is.EqualTo(10));
        Assert.That(collection.Platform, Is.EqualTo("common_voice"));
        // a YouTube folder of one video
        Assert.That(speech.CollectionOf(speech.Works.Single(x => x.Ident == "speech-0001")), Is.EqualTo("youtube/other"));
        Assert.That(collection.Hours, Is.EqualTo(40.0 / 3600).Within(1e-9));
    }

    [TestCase("https://youtu.be/abcdefghijk")]
    [TestCase("https://www.youtube.com/watch?v=abcdefghijk&t=60s")]
    [TestCase("http://archive.org/details/moddey/")]
    [TestCase("moddey dhoo")]
    public void LooksUpARecordingByUrlOrTitle(string query)
    {
        Assert.That(speech.Lookup(query).Select(x => x.Ident), Is.EqualTo(new[] { "speech-0001" }));
    }

    [Test]
    public void AnUnknownUrlIsNotFound()
    {
        Assert.That(speech.Lookup("https://www.youtube.com/watch?v=zzzzzzzzzzz"), Is.Empty);
    }

    [Test]
    public void SpeechPagesFallThroughToTheShell()
    {
        var works = new WorkService();
        Assert.That(SpaRouteGuard.IsSpaPage("/speech", works, speech), Is.True);
        Assert.That(SpaRouteGuard.IsSpaPage("/Speech/", works, speech), Is.True);
        Assert.That(SpaRouteGuard.IsSpaPage("/contribute", works, speech), Is.True);
        Assert.That(SpaRouteGuard.IsSpaPage("/speech/speech-0001", works, speech), Is.True);
        Assert.That(SpaRouteGuard.IsSpaPage("/speech/speech-9999", works, speech), Is.False);
        Assert.That(SpaRouteGuard.IsSpaPage("/speech/speech-0001/extra", works, speech), Is.False);
    }
}
