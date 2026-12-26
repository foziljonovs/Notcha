using Notcha.Core;
using Notcha.Services;

namespace Notcha.Tests;

public class CoreTests
{
    static readonly DateTime Now = new(2026, 12, 26, 10, 30, 0); // shanba

    [Theory]
    [InlineData("Ertaga 15:00 hisobot", "hisobot", "2026-12-27 15:00")]
    [InlineData("30 daqiqadan keyin choy", "choy", "2026-12-26 11:00")]
    [InlineData("2 soatdan so‘ng qo‘ng‘iroq", "qo‘ng‘iroq", "2026-12-26 12:30")]
    [InlineData("juma 9:00 yig‘ilish", "yig‘ilish", "2027-01-01 09:00")]
    [InlineData("shanba bozor", "bozor", "2027-01-02 09:00")]
    [InlineData("non olish 18:30", "non olish", "2026-12-26 18:30")]
    [InlineData("8:00 yugurish", "yugurish", "2026-12-27 08:00")]
    [InlineData("5.01 imtihon", "imtihon", "2027-01-05 09:00")]
    [InlineData("bugun to‘lov", "to‘lov", "2026-12-26 11:00")]
    public void Due(string input, string text, string due)
    {
        var r = DueParser.Parse(input, Now);
        Assert.Equal(text, r.Text); Assert.Equal(DateTime.Parse(due), r.Due);
    }

    [Theory]
    [InlineData("Kitob o‘qish")] [InlineData("Juman bilan uchrashuv")] [InlineData("3 ta non")] [InlineData("99.99 so‘m")]
    public void NoDue(string s) { var r = DueParser.Parse(s, Now); Assert.Null(r.Due); Assert.Equal(s, r.Text); }

    [Theory]
    [InlineData("125*12", 1500)] [InlineData("2+3*4", 14)] [InlineData("(2+3)*4", 20)] [InlineData("2^3^2", 512)] [InlineData("-5+2", -3)] [InlineData("200*15%", 30)] [InlineData("1 000 / 4", 250)] [InlineData("1,5*2", 3)] [InlineData("2*-3", -6)]
    public void Calculates(string s, double v) => Assert.Equal(v, Calc.Eval(s)!.Value, 9);

    [Theory]
    [InlineData("salom")] [InlineData("125")] [InlineData("1/0")] [InlineData("2+")] [InlineData("(2+3")] [InlineData("1.2.3+1")] [InlineData("+-*")]
    public void NotMath(string s) => Assert.Null(Calc.Eval(s));

    [Fact]
    public void PrayerOrder()
    {
        for (var d = new DateTime(2026, 1, 1); d.Year == 2026; d = d.AddDays(7))
        {
            var t = PrayerTimes.For(d).Select(p => p.Time).ToList();
            Assert.Equal(t.Order(), t); Assert.All(t, x => Assert.Equal(d, x.Date));
        }
    }

    [Fact]
    public void Formats() { Assert.Equal("12 186,46", Fmt.Num(12186.46)); Assert.Equal("0°", Fmt.Deg(-.3)); Assert.Equal("1:01:05", Fmt.Span(3665)); }
}
