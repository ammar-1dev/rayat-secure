using System.Text.Json;
using CyberLabs.Api;
using CyberLabs.Api.Studio;
using CyberLabs.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace CyberLabs.Tests;

/// <summary>
/// Pure-logic acceptance tests for the 0.8 Content Studio. No database is required:
/// these cover image references, isolated studio state, version history, maintenance
/// defaults, signed certificate numbers and the player's image projection.
/// </summary>
public class StudioTests
{
    private static string Temp()
    {
        var p = Path.Combine(Path.GetTempPath(), "rayat-studio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(p);
        return p;
    }

    private sealed class Env(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CyberLabs.Api";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.Combine(root, "wwwroot");
        public string ContentRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Production";
    }

    // Always pin Studio:Root to the test's own temporary directory; otherwise the
    // constructor falls back to ContentRootPath/.., which is a SHARED /var/tmp and
    // would leak state between test runs (a previous "maintenance enabled" write).
    private static StudioStore Store(string root, string? studioRoot = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Studio:Root"] = studioRoot ?? root
        };
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new StudioStore(cfg, new Env(root));
    }

    // ------------------------------------------------------------ image references
    [Fact]
    public void ImageAssets_Collects_Cover_Section_Question_And_Option()
    {
        Guid cover = Guid.NewGuid(), section = Guid.NewGuid(), question = Guid.NewGuid(), option = Guid.NewGuid();
        var d = new Definition
        {
            CoverAssetId = cover,
            Modules =
            [
                new Module
                {
                    Sections =
                    [
                        new Section
                        {
                            ImageAssetId = section,
                            Questions =
                            [
                                new Question
                                {
                                    ImageAssetId = question,
                                    Options = [new Option { ImageAssetId = option, Text = "خيار" }]
                                }
                            ]
                        }
                    ]
                }
            ],
            FinalTest = new Section { Type = "SectionTest", Questions = [new Question { Text = "س" }] }
        };
        var ids = d.ImageAssets().ToList();
        Assert.Equal(4, ids.Count);
        Assert.Equal(new[] { cover, section, question, option }, ids);
    }

    [Fact]
    public void ImageAssets_Empty_For_A_Lab_Without_Images()
    {
        var d = new Definition { Modules = [new Module { Sections = [new Section()] }] };
        Assert.Empty(d.ImageAssets());
    }

    [Fact]
    public void Editable_Metadata_Roundtrips_Through_Existing_Jsonb_Definition()
    {
        var prereq = Guid.NewGuid();
        var d = new Definition
        {
            Difficulty = "Advanced", Skills = ["Linux", "Forensics"],
            Prerequisites = [prereq], Objectives = "تحليل ملف", Tools = "Wireshark",
            Notes = "ملاحظة", CoverAssetId = Guid.NewGuid()
        };
        var copy = Json.Read<Definition>(Json.Write(d));
        Assert.Equal("Advanced", copy.Difficulty);
        Assert.Equal(2, copy.Skills.Count);
        Assert.Equal(prereq, copy.Prerequisites.Single());
        Assert.Equal("تحليل ملف", copy.Objectives);
        Assert.Equal("Wireshark", copy.Tools);
        Assert.Equal("ملاحظة", copy.Notes);
        Assert.NotNull(copy.CoverAssetId);
    }

    // -------------------------------------------------------------- isolated state
    [Fact]
    public void Studio_Storage_Is_Outside_wwwroot()
    {
        var root = Temp();
        var store = Store(root);
        var web = Path.GetFullPath(Path.Combine(root, "wwwroot"));
        Assert.False(store.Root.StartsWith(web, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(".local", store.Root);
        Assert.Contains("studio", store.Root);
        Assert.True(Directory.Exists(store.Root));
    }

    [Fact]
    public void Studio_Storage_Rejects_A_Root_Inside_wwwroot()
    {
        var root = Temp();
        var web = Path.Combine(root, "wwwroot");
        Directory.CreateDirectory(web);
        var env = new Env(root) { WebRootPath = web };
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Studio:Root"] = web }).Build();
        Assert.Throws<InvalidOperationException>(() => new StudioStore(cfg, env));
    }

    [Fact]
    public async Task Studio_Settings_And_Maintenance_Roundtrip()
    {
        var store = Store(Temp());
        Assert.False((await store.Maintenance()).Enabled);
        Assert.True((await store.Settings()).NotificationsEnabled);

        await store.Write("settings", new StudioSettings
        {
            PlatformName = "منصة الاختبار", Tagline = "شعار", Accent = "#112233",
            Footer = "تذييل", NotificationsEnabled = false
        });
        var read = await store.Settings();
        Assert.Equal("منصة الاختبار", read.PlatformName);
        Assert.False(read.NotificationsEnabled);

        await store.Write("maintenance", new MaintenanceState { Enabled = true, Message = "صيانة" });
        Assert.True((await store.Maintenance()).Enabled);
        Assert.Equal("صيانة", (await store.Maintenance()).Message);
    }

    [Fact]
    public async Task Studio_Keys_Reject_Path_Traversal()
    {
        var store = Store(Temp());
        await Assert.ThrowsAsync<ArgumentException>(() => store.Read<StudioSettings>("../escape"));
        await Assert.ThrowsAsync<ArgumentException>(() => store.Write("nested/evil", new StudioSettings()));
        await Assert.ThrowsAsync<ArgumentException>(() => store.Read<StudioSettings>(""));
    }

    [Fact]
    public async Task Lab_Versions_Are_Saved_Once_Listed_Newest_First_And_Restorable()
    {
        var store = Store(Temp());
        Guid lab = Guid.NewGuid(), actor = Guid.NewGuid();
        Assert.Empty(await store.Versions(lab));
        await store.SaveVersion(lab, 0, actor, "{\"v\":0}");
        await store.SaveVersion(lab, 0, actor, "{\"v\":\"ignored\"}"); // no duplicate revision
        await store.SaveVersion(lab, 1, actor, "{\"v\":1}");
        var list = await store.Versions(lab);
        Assert.Equal(2, list.Count);
        Assert.Equal(1, list[0].Revision);
        Assert.Equal(0, list[1].Revision);
        Assert.Equal("{\"v\":0}", await store.Version(lab, 0));
        Assert.Equal("{\"v\":1}", await store.Version(lab, 1));
        Assert.Null(await store.Version(lab, 99));
    }

    // -------------------------------------------------------------- certificates
    [Fact]
    public void Certificate_Number_Is_Deterministic_Signed_And_WellFormed()
    {
        Guid user = Guid.NewGuid(), path = Guid.NewGuid();
        var a = Skills.Number(user, path, "key-one");
        var b = Skills.Number(user, path, "key-one");
        var other = Skills.Number(user, path, "key-two");
        Assert.Equal(a, b);
        Assert.NotEqual(a, other);
        Assert.Matches(Skills.NumberPattern, a);
        Assert.StartsWith("RayatSecure-", a);
        Assert.NotEqual(a, Skills.Number(Guid.NewGuid(), path, "key-one"));
    }

    [Fact]
    public void Certificate_Number_Pattern_Rejects_Tampering()
    {
        var good = Skills.Number(Guid.NewGuid(), Guid.NewGuid(), "flag-key");
        Assert.Matches(Skills.NumberPattern, good);
        Assert.DoesNotMatch(Skills.NumberPattern, good + "0");
        Assert.DoesNotMatch(Skills.NumberPattern, good[..^1]);
        Assert.DoesNotMatch(Skills.NumberPattern, "RayatSecure-not-a-number");
    }

    // ---------------------------------------------------------- player projection
    [Fact]
    public void Player_Projection_Exposes_Section_Image_And_Keeps_Answer_Keys_Hidden()
    {
        var image = Guid.NewGuid();
        var section = new Section
        {
            Title = "قسم", ImageAssetId = image, Type = "SectionTest",
            Questions = [new Question
            {
                Text = "سؤال", ImageAssetId = Guid.NewGuid(),
                Options = [new Option { Text = "صحيح", Correct = true, ImageAssetId = Guid.NewGuid() }]
            }]
        };
        var view = PlayEndpoints.PublicSection(section);
        var t = view.GetType();
        Assert.Equal(image, (Guid?)t.GetProperty("ImageAssetId")!.GetValue(view));
        Assert.Equal("/api/assets/" + image + "/content", (string?)t.GetProperty("imageUrl")!.GetValue(view));
        var json = System.Text.Json.JsonSerializer.Serialize(view);
        Assert.Contains("ImageAssetId", json); // ids only
        Assert.DoesNotContain("Correct", json); // the answer key is never sent to the player
    }

    [Fact]
    public void Every_Studio_Audit_Action_Has_A_Catalog_Entry()
    {
        var constants = typeof(CyberLabs.Api.Auditing.AuditActions)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();
        string[] expected =
        [
            "LabCoverChanged", "LabMetadataChanged", "LabQualityChecked", "LabVersionSaved",
            "LabVersionRestored", "StudioSettingsChanged", "MaintenanceToggled", "CertificateVerified",
            "SkillMatrixViewed", "ErrorReviewViewed", "PathRecommended", "AnalyticsViewed",
            "OpsViewed", "NotificationsViewed", "WorkspaceOpened", "WorkspaceNotesSaved"
        ];
        foreach (var action in expected)
        {
            Assert.Contains(action, constants);
            Assert.NotEqual(CyberLabs.Api.Auditing.AuditCategories.System,
                CyberLabs.Api.Auditing.AuditCatalog.CategoryOf(action));
            Assert.False(string.IsNullOrWhiteSpace(CyberLabs.Api.Auditing.AuditCatalog.DiagramOf(action)));
        }
    }
}
