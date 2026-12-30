using KeyBridge.Core.Engine;
using KeyBridge.Core.Layouts;

namespace KeyBridge.Tests;

public sealed class KeyboardConversionEngineTests
{
    private readonly KeyboardConversionEngine _engine = new();
    private readonly LayoutProfile _enUs = BuiltInLayouts.EnglishUs;
    private readonly LayoutProfile _ar101 = BuiltInLayouts.Arabic101;
    private readonly LayoutProfile _ar102 = BuiltInLayouts.Arabic102;

    [Fact]
    public void Convert_ArabicToEnglish_PromptExample_Hello()
    {
        string result = _engine.Convert("اثممخ", _ar101, _enUs);
        Assert.Equal("hello", result);
    }

    [Fact]
    public void Convert_EnglishToArabic_PromptExample_Ezayak()
    {
        string result = _engine.Convert("h.d;", _enUs, _ar101);
        Assert.Equal("ازيك", result);
    }

    [Fact]
    public void Convert_RoundTrip_AsciiLettersAndPunctuation()
    {
        const string english = "Hello World! [test] {123}?;";
        string arabic = _engine.Convert(english, _enUs, _ar101);
        string roundTrip = _engine.Convert(arabic, _ar101, _enUs);

        Assert.Equal(english, roundTrip);
    }

    [Fact]
    public void Convert_ArabicLigatureKeys_Bidirectional()
    {
        // b -> لا, B -> لآ, G -> لأ, T -> لإ
        Assert.Equal("لا", _engine.Convert("b", _enUs, _ar101));
        Assert.Equal("لآ", _engine.Convert("B", _enUs, _ar101));
        Assert.Equal("لأ", _engine.Convert("G", _enUs, _ar101));
        Assert.Equal("لإ", _engine.Convert("T", _enUs, _ar101));

        Assert.Equal("b", _engine.Convert("لا", _ar101, _enUs));
        Assert.Equal("B", _engine.Convert("لآ", _ar101, _enUs));
        Assert.Equal("G", _engine.Convert("لأ", _ar101, _enUs));
        Assert.Equal("T", _engine.Convert("لإ", _ar101, _enUs));
    }

    [Fact]
    public void Convert_PreservesSpacesTabsAndLineBreaks()
    {
        const string input = "اثممخ\tصخقمي\r\nاثممخ\n";
        string result = _engine.Convert(input, _ar101, _enUs);
        Assert.Equal("hello\tworld\r\nhello\n", result);
    }

    [Fact]
    public void Convert_PreservesUnsupportedCharactersSafely()
    {
        const string input = "اثممخ 🚀 €";
        string result = _engine.Convert(input, _ar101, _enUs);
        Assert.Equal("hello 🚀 €", result);
    }

    [Fact]
    public void ConvertAuto_MixedArabicAndEnglish_DoesNotCorruptUnaffectedScript()
    {
        // Dominant Arabic: "اثممخ اثممخ" becomes "hello hello", existing "world" stays "world"
        var result = _engine.ConvertAuto("اثممخ اثممخ world", _enUs, _ar101);
        Assert.True(result.HasChanges);
        Assert.Equal(_ar101.Id, result.SourceLayout.Id);
        Assert.Equal(_enUs.Id, result.TargetLayout.Id);
        Assert.Equal("hello hello world", result.ConvertedText);

        // Explicit ar->en on equal-length mixed text also preserves English "world"
        Assert.Equal("hello world", _engine.Convert("اثممخ world", _ar101, _enUs));
    }

    [Fact]
    public void ConvertAuto_DetectsEnglishToArabic()
    {
        var result = _engine.ConvertAuto("sghl ugd;l", _enUs, _ar101);
        Assert.True(result.HasChanges);
        Assert.Equal(_enUs.Id, result.SourceLayout.Id);
        Assert.Equal(_ar101.Id, result.TargetLayout.Id);
        Assert.Equal("سلام عليكم", result.ConvertedText);
    }

    [Fact]
    public void Convert_Arabic102_Uses102SpecificKeys()
    {
        // In Arabic 102, backslash key (0xDC) is ذ, and backtick key (0xC0) is >
        Assert.Equal("ذ", _engine.Convert("\\", _enUs, _ar102));
        Assert.Equal(">", _engine.Convert("`", _enUs, _ar102));
        Assert.Equal("\\", _engine.Convert("ذ", _ar102, _enUs));
    }

    [Fact]
    public void Convert_PreserveStandalonePunctuation_KeepsSentenceDots()
    {
        var options = new ConversionOptions { PreserveStandalonePunctuation = true };
        string result = _engine.Convert("اثممخ. ", _ar101, _enUs, options);
        // '.' is adjacent to Arabic 'خ' (exclusive to ar-101), wait: in "اثممخ. ", '.' is adjacent to 'خ' so it converts;
        // in "اثممخ . ", '.' is surrounded by spaces so it stays '.'
        string standalone = _engine.Convert("اثممخ . ", _ar101, _enUs, options);
        Assert.Equal("hello . ", standalone);
    }
}
