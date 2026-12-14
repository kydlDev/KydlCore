// TranslationFileTests.cs - the translation file tests

using System;
using System.Collections.Generic;
using System.IO;

namespace KydlCore.Tests.Unit;

/// 1.2.4: the flat JSON translation files (TranslationFile, reached in the built DLL).
public class TranslationFileTests
{
    private const string FileType = "KydlCore.Common.TranslationFile";

    private static Dictionary<string, string> Parse(string json, out string problem)
    {
        object[] args = { json, null };
        var table = (Dictionary<string, string>)ModAssembly.Call(FileType, "Parse", args);
        problem = (string)args[1];
        return table;
    }

    private static string Write(Dictionary<string, string> t)
    {
        return (string)ModAssembly.Call(FileType, "Write", t);
    }

    [Test]
    public void RoundTrip_KeepsEverything_EvenQuotesNewlinesAndUmlauts()
    {
        var t = new Dictionary<string, string>
        {
            ["a_key"] = "Plain",
            ["b_key"] = "He said \"hi\"\nSecond line\ttab \\ slash",
            ["c_key"] = "Größe – 日本語",
            ["d_key"] = ""
        };
        Dictionary<string, string> back = Parse(Write(t), out string problem);
        Assert.That(problem, Is.Null);
        Assert.That(back, Is.EqualTo(t));
    }

    [Test]
    public void Write_EmptyTable_IsAnEmptyObject()
    {
        Assert.That(Parse(Write(new Dictionary<string, string>()), out _), Is.Empty);
    }

    [TestCase("{\"a\": \"x\", \"b\": \"y\"}", 2)]
    [TestCase("\uFEFF{ \"a\" : \"x\" }", 1)] // BOM
    [TestCase("{\"a\": \"x\", \"n\": 5, \"o\": {\"z\": [1,2]}}", 1)] // non-text values are skipped
    [TestCase("{\"a\": \"\\u00e4\\/\"}", 1)]
    [TestCase("{}", 0)]
    public void Parse_Valid(string json, int count)
    {
        Dictionary<string, string> t = Parse(json, out string problem);
        Assert.That(problem, Is.Null);
        Assert.That(t.Count, Is.EqualTo(count));
    }

    [Test]
    public void Parse_Unicode_Escapes()
    {
        Assert.That(Parse("{\"a\": \"\\u00e4\\/\"}", out _)["a"], Is.EqualTo("ä/"));
    }

    [TestCase("")]
    [TestCase("[]")]
    [TestCase("{\"a\" \"x\"}")]
    [TestCase("{\"a\": \"x\"")]
    [TestCase("{\"a\": \"x")]
    [TestCase("{a: \"x\"}")]
    [TestCase("{\"a\": \"x\" \"b\": \"y\"}")]
    public void Parse_Broken_IsEmptyWithAProblem(string json)
    {
        Assert.That(Parse(json, out string problem), Is.Empty);
        Assert.That(problem, Is.Not.Empty);
    }

    [Test]
    public void MoveOld_PutsTheOldTranslationFolderInsideTheModFolder_AndKeepsTheFiles()
    {
        string config = Path.Combine(Path.GetTempPath(), "kydl-tr-" + Guid.NewGuid().ToString("N"));
        string old = Path.Combine(config, "MyMod-translation");
        Directory.CreateDirectory(old);
        File.WriteAllText(Path.Combine(old, "German.json"), "{\"a\": \"x\"}");
        try
        {
            string folder = (string)ModAssembly.Call(FileType, "MoveOld", config, "MyMod");
            Assert.That(folder, Is.EqualTo(Path.Combine(Path.Combine(config, "MyMod"), "translation")));
            Assert.That(File.Exists(Path.Combine(folder, "German.json")), Is.True,
                "the players file moved with the folder");
            Assert.That(Directory.Exists(old), Is.False, "the old folder is gone");
        }
        finally
        {
            Directory.Delete(config, true);
        }
    }
}
