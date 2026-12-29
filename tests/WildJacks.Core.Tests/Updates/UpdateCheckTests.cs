using System.Text;
using WildJacks.Core.Updates;

namespace WildJacks.Core.Tests.Updates;

public class ReleaseVersionTests
{
    [Theory]
    [InlineData("v0.1.0-rc15", 0, 1, 0, 15)]
    [InlineData("0.1.0-rc15", 0, 1, 0, 15)]
    [InlineData("v0.1.0", 0, 1, 0, null)]
    [InlineData("v12.034.5-rc2", 12, 34, 5, 2)]
    public void Parses_versions_with_or_without_the_v(string text, int major, int minor, int patch, int? rc)
    {
        Assert.True(ReleaseVersion.TryParse(text, out var version));
        Assert.Equal(new ReleaseVersion(major, minor, patch, rc), version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("dev")]
    [InlineData("dev-46be2bf")]
    [InlineData("playtest")]
    [InlineData("v0.1")]
    [InlineData("v0.1.0-beta1")]
    [InlineData("v0.1.0-rc")]
    [InlineData("v0.1.0-rc15\n")]
    [InlineData(" v0.1.0")]
    [InlineData("V0.1.0")]
    [InlineData("v0.1.0-rc15/../../x")]
    [InlineData("v٠.١.٠")] // non-ASCII digits
    [InlineData("v9999999.0.0")] // more digits than a part may have
    [InlineData("v0.1.0-rc1-rc2")]
    public void Anything_else_does_not_parse(string? text)
    {
        Assert.False(ReleaseVersion.TryParse(text, out _));
    }

    [Fact]
    public void A_tag_needs_the_v()
    {
        Assert.True(ReleaseVersion.TryParseTag("v0.1.0-rc15", out _));
        Assert.False(ReleaseVersion.TryParseTag("0.1.0-rc15", out _));
    }

    [Fact]
    public void Release_candidates_order_by_number_then_the_final_release_then_the_next_patch()
    {
        var ordered = new[] { "v0.1.0-rc2", "v0.1.0-rc10", "v0.1.0-rc15", "v0.1.0", "v0.1.1-rc1", "v0.1.1", "v0.2.0", "v1.0.0-rc1", "v1.0.0" }
            .Select(Parse).ToList();
        for (var i = 1; i < ordered.Count; i++)
        {
            Assert.True(ordered[i - 1] < ordered[i], $"{ordered[i - 1]} < {ordered[i]}");
        }

        var shuffled = ordered.AsEnumerable().Reverse().OrderBy(v => v).ToList();
        Assert.Equal(ordered, shuffled);
    }

    [Fact]
    public void Numbers_compare_as_numbers_not_text()
    {
        Assert.True(Parse("v0.10.0") > Parse("v0.9.0"));
        Assert.True(Parse("v0.1.0-rc10") > Parse("v0.1.0-rc9"));
        Assert.Equal(0, Parse("0.1.0-rc15").CompareTo(Parse("v0.1.0-rc15")));
    }

    [Fact]
    public void The_tag_always_has_the_v()
    {
        Assert.Equal("v0.1.0-rc15", Parse("0.1.0-rc15").Tag);
        Assert.Equal("v0.1.0", Parse("0.1.0").Tag);
    }

    private static ReleaseVersion Parse(string text) => ReleaseVersion.TryParse(text, out var v) ? v : throw new ArgumentException(text);
}

public class UpdateCheckTests
{
    private const string Download = "https://github.com/Epenthetic/wild-jacks/releases/download/";

    private static string Release(string tag, bool prerelease = true, bool draft = false, string? assets = null) =>
        $$"""{"tag_name":"{{tag}}","draft":{{(draft ? "true" : "false")}},"prerelease":{{(prerelease ? "true" : "false")}},"assets":[{{assets ?? Assets(tag)}}]}""";

    private static string Assets(string tag) => string.Join(",", new[] { "android.apk", "windows.zip", "linux.zip" }
        .Select(end => $$"""{"name":"LockAndSlam-{{tag}}-{{end}}","browser_download_url":"{{Download}}{{tag}}/LockAndSlam-{{tag}}-{{end}}"}"""));

    private static byte[] Body(params string[] releases) => Encoding.UTF8.GetBytes("[" + string.Join(",", releases) + "]");

    private static UpdateResult Check(string installed, byte[] body, UpdatePlatform? platform = UpdatePlatform.Android) =>
        UpdateCheck.Evaluate(installed, body, platform);

    private static readonly byte[] Typical = Body(
        Release("playtest", assets: """{"name":"LockAndSlam-android.apk","browser_download_url":"https://github.com/Epenthetic/wild-jacks/releases/download/playtest/LockAndSlam-android.apk"}"""),
        Release("v0.1.0-rc15"),
        Release("v0.1.0-rc14"),
        Release("v0.1.0-rc9"));

    [Fact]
    public void The_newest_release_is_the_installed_one()
    {
        Assert.Equal(new UpdateResult.UpToDate("v0.1.0-rc15"), Check("v0.1.0-rc15", Typical));
        Assert.Equal(new UpdateResult.UpToDate("v0.1.0-rc15"), Check("0.1.0-rc15", Typical));
    }

    [Fact]
    public void An_installed_version_newer_than_every_release_is_up_to_date()
    {
        Assert.IsType<UpdateResult.UpToDate>(Check("v0.1.0", Typical));
    }

    [Theory]
    [InlineData(UpdatePlatform.Android, "android.apk")]
    [InlineData(UpdatePlatform.Windows, "windows.zip")]
    [InlineData(UpdatePlatform.Linux, "linux.zip")]
    public void A_newer_release_offers_its_own_file_for_this_platform(UpdatePlatform platform, string end)
    {
        var result = Check("v0.1.0-rc14", Typical, platform);
        Assert.Equal(new UpdateResult.NewerAvailable("v0.1.0-rc15", $"{Download}v0.1.0-rc15/LockAndSlam-v0.1.0-rc15-{end}"), result);
    }

    [Fact]
    public void The_newest_is_picked_by_version_not_by_order_in_the_answer()
    {
        var body = Body(Release("v0.1.0-rc9"), Release("v0.1.0-rc15"), Release("v0.1.0-rc10"));
        Assert.Equal("v0.1.0-rc15", Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc2", body)).Tag);
    }

    [Fact]
    public void A_final_release_beats_its_candidates_and_a_non_prerelease_counts()
    {
        var body = Body(Release("v0.1.0-rc15"), Release("v0.1.0", prerelease: false));
        Assert.Equal("v0.1.0", Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc15", body)).Tag);
    }

    [Theory]
    [InlineData("dev")]
    [InlineData("dev-46be2bf")]
    [InlineData("")]
    [InlineData(null)]
    public void A_dev_build_is_older_than_every_release(string? installed)
    {
        Assert.Equal("v0.1.0-rc15", Assert.IsType<UpdateResult.NewerAvailable>(UpdateCheck.Evaluate(installed, Typical, UpdatePlatform.Android)).Tag);
    }

    [Fact]
    public void Drafts_playtest_and_unparsable_tags_are_skipped()
    {
        var body = Body(
            Release("v0.2.0", draft: true),
            Release("playtest"),
            Release("dev"),
            Release("0.3.0"), // a tag needs the v
            Release("v0.4.0-beta"),
            """{"tag_name":"v0.5.0","draft":"no"}""", // a draft flag that isn't plainly false
            """{"tag_name":5}""",
            "17",
            "null",
            Release("v0.1.0-rc15"));
        Assert.Equal(new UpdateResult.UpToDate("v0.1.0-rc15"), Check("v0.1.0-rc15", body));
    }

    [Fact]
    public void A_release_without_this_platforms_file_offers_its_page()
    {
        var body = Body(Release("v0.1.0-rc16", assets: ""));
        Assert.Equal("https://github.com/Epenthetic/wild-jacks/releases/tag/v0.1.0-rc16",
            Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc15", body)).Url);
    }

    [Fact]
    public void A_platform_with_no_build_offers_the_release_page()
    {
        Assert.Equal("https://github.com/Epenthetic/wild-jacks/releases/tag/v0.1.0-rc15",
            Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc14", Typical, platform: null)).Url);
    }

    [Theory]
    [InlineData("https://evil.example/LockAndSlam-v0.1.0-rc16-android.apk")]
    [InlineData("http://github.com/Epenthetic/wild-jacks/releases/download/v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-android.apk")]
    [InlineData("https://github.com/Epenthetic/wild-jacks-fork/releases/download/v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-android.apk")]
    [InlineData("https://github.com/Epenthetic/wild-jacks/releases/download/../../../other/repo/LockAndSlam-v0.1.0-rc16-android.apk")]
    [InlineData("https://github.com/Epenthetic/wild-jacks/releases/download/v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-android.apk?x=1")]
    [InlineData("https://github.com/Epenthetic/wild-jacks/releases/download/v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-android.apk\n")]
    [InlineData("HTTPS://GITHUB.COM/Epenthetic/wild-jacks/releases/download/v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-android.apk")]
    [InlineData("javascript:alert(1)")]
    public void A_download_address_outside_this_repositorys_release_files_is_refused(string url)
    {
        var asset = $$"""{"name":"LockAndSlam-v0.1.0-rc16-android.apk","browser_download_url":{{System.Text.Json.JsonSerializer.Serialize(url)}}}""";
        var result = Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc15", Body(Release("v0.1.0-rc16", assets: asset))));
        Assert.Equal("https://github.com/Epenthetic/wild-jacks/releases/tag/v0.1.0-rc16", result.Url);
    }

    [Fact]
    public void A_trusted_address_under_another_files_name_is_not_taken()
    {
        var asset = $$"""{"name":"LockAndSlam-v0.1.0-rc16-windows.zip","browser_download_url":"{{Download}}v0.1.0-rc16/LockAndSlam-v0.1.0-rc16-windows.zip"}""";
        var result = Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc15", Body(Release("v0.1.0-rc16", assets: asset))));
        Assert.Equal("https://github.com/Epenthetic/wild-jacks/releases/tag/v0.1.0-rc16", result.Url);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"message\":\"API rate limit exceeded\"}")]
    [InlineData("[")]
    [InlineData("[]")]
    [InlineData("[{\"tag_name\":\"v0.1.0\"} garbage")]
    [InlineData("[{\"tag_name\":\"v0.1.0\"}] /* comment */")]
    [InlineData("\"v0.1.0\"")]
    public void A_bad_answer_fails_without_throwing(string body)
    {
        Assert.IsType<UpdateResult.Failed>(Check("v0.1.0-rc15", Encoding.UTF8.GetBytes(body)));
    }

    [Fact]
    public void Deep_nesting_fails_without_throwing()
    {
        var deep = new string('[', 10_000) + new string(']', 10_000);
        Assert.IsType<UpdateResult.Failed>(Check("v0.1.0-rc15", Encoding.UTF8.GetBytes(deep)));
    }

    [Fact]
    public void Invalid_utf8_fails_without_throwing()
    {
        Assert.IsType<UpdateResult.Failed>(Check("v0.1.0-rc15", new byte[] { (byte)'[', (byte)'"', 0xff, 0xfe, (byte)'"', (byte)']' }));
    }

    [Fact]
    public void An_answer_over_one_megabyte_is_refused_unread()
    {
        var padded = Encoding.UTF8.GetBytes("[" + Release("v0.1.0-rc16") + "]" + new string(' ', UpdateCheck.MaxBodyBytes));
        Assert.IsType<UpdateResult.Failed>(Check("v0.1.0-rc15", padded));
        Assert.IsType<UpdateResult.NewerAvailable>(Check("v0.1.0-rc15", padded.AsSpan(0, UpdateCheck.MaxBodyBytes).ToArray()));
    }

    [Fact]
    public void Only_the_first_releases_are_looked_at()
    {
        var many = Enumerable.Range(1, UpdateCheck.MaxReleases).Select(i => Release($"v0.0.{i}")).Append(Release("v9.0.0")).ToArray();
        Assert.Equal($"v0.0.{UpdateCheck.MaxReleases}", Assert.IsType<UpdateResult.NewerAvailable>(Check("dev", Body(many))).Tag);
    }

    [Fact]
    public void Results_are_cached_ten_minutes_and_failures_one()
    {
        var ok = new UpdateResult.UpToDate("v0.1.0-rc15");
        var failed = new UpdateResult.Failed("offline");
        Assert.True(UpdateCheck.IsFresh(ok, 0));
        Assert.True(UpdateCheck.IsFresh(ok, 599));
        Assert.False(UpdateCheck.IsFresh(ok, 600));
        Assert.True(UpdateCheck.IsFresh(failed, 59));
        Assert.False(UpdateCheck.IsFresh(failed, 60));
        Assert.False(UpdateCheck.IsFresh(ok, -1)); // a clock that went back asks again
    }

    [Fact]
    public void Settings_lines()
    {
        Assert.Equal("You're up to date (v0.1.0-rc15)", UpdateCheck.Describe(new UpdateResult.UpToDate("v0.1.0-rc15")));
        var newer = new UpdateResult.NewerAvailable("v0.1.0-rc16", "x");
        Assert.Equal("v0.1.0-rc16 is available", UpdateCheck.Describe(newer));
        Assert.Equal("Download v0.1.0-rc16", UpdateCheck.DownloadLabel(newer));
        Assert.Equal("Couldn't check for updates", UpdateCheck.Describe(new UpdateResult.Failed("x")));
    }
}
