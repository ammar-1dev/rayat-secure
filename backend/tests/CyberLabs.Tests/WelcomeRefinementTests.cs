using CyberLabs.Api;
using CyberLabs.Api.Auditing;
using CyberLabs.Api.Studio;
using CyberLabs.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace CyberLabs.Tests;

public sealed class WelcomeRefinementTests
{
    [Theory]
    [InlineData("orbit", "orbit")]
    [InlineData(" KINETIC ", "kinetic")]
    [InlineData("35E778A4-3499-4F83-BB12-2F0186EA28E5", "35e778a4-3499-4f83-bb12-2f0186ea28e5")]
    public void Selection_only_accepts_known_builtins_or_asset_identifiers(string value, string expected) => Assert.Equal(expected, WelcomeVideos.NormalizeKey(value));

    [Theory]
    [InlineData("")]
    [InlineData("https://example.invalid/video.mp4")]
    [InlineData("//example.invalid/video.mp4")]
    [InlineData("../../private/file")]
    [InlineData("/brand/arbitrary.mp4")]
    [InlineData("javascript:alert(1)")]
    public void A_selection_cannot_be_an_arbitrary_url_or_storage_path(string value) => Assert.Throws<DomainError>(() => WelcomeVideos.NormalizeKey(value));

    [Theory]
    [InlineData(".mp4")]
    [InlineData(".webm")]
    public void Welcome_containers_use_video_validation_and_the_video_size_limit(string extension)
    {
        MediaContent.CheckExtension(WelcomeVideos.Purpose, extension);
        Assert.Equal(MediaContent.VideoLimit, MediaContent.Limit(WelcomeVideos.Purpose));
    }
    [Theory]
    [InlineData(".mov")]
    [InlineData(".html")]
    [InlineData(".svg")]
    [InlineData(".exe")]
    public void Unsupported_welcome_formats_are_rejected(string extension) => Assert.Throws<DomainError>(() => MediaContent.CheckExtension(WelcomeVideos.Purpose, extension));

    [Theory]
    [InlineData("Student")]
    [InlineData("Doctor")]
    [InlineData("Admin")]
    public async Task Only_the_owner_can_upload_a_welcome(string role)
    {
        var ex = await Assert.ThrowsAsync<DomainError>(() => FileVault.AuthorizeWrite(new User { Role = role }, null, WelcomeVideos.Purpose, null!));
        Assert.Equal(403, ex.Status);
    }
    [Fact]
    public void A_training_image_video_deleted_file_or_fake_mime_cannot_become_a_welcome()
    {
        var a = new MediaAsset { Purpose = WelcomeVideos.Purpose, Mime = "video/mp4" };
        Assert.True(WelcomeVideos.IsWelcomeAsset(a));
        a.LabId = Guid.NewGuid(); Assert.False(WelcomeVideos.IsWelcomeAsset(a));
        a.LabId = null; a.Purpose = "Video"; Assert.False(WelcomeVideos.IsWelcomeAsset(a));
        a.Purpose = WelcomeVideos.Purpose; a.Deleted = true; Assert.False(WelcomeVideos.IsWelcomeAsset(a));
        a.Deleted = false; a.Mime = "text/html"; Assert.False(WelcomeVideos.IsWelcomeAsset(a));
    }
    [Fact]
    public void Only_the_selected_uploaded_identifier_is_public()
    {
        var id = Guid.NewGuid();
        var settings = new WelcomeVideoSettings();
        Assert.False(WelcomeVideos.IsActive(id, settings));
        settings.ActiveKey = id.ToString();
        Assert.True(WelcomeVideos.IsActive(id, settings));
        Assert.False(WelcomeVideos.IsActive(Guid.NewGuid(), settings));
    }
    [Fact]
    public async Task Owner_selection_persists_across_store_instances_without_a_database_migration()
    {
        var dir = Path.Combine(Path.GetTempPath(), "welcome-test-" + Guid.NewGuid());
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Studio:Root"] = dir }).Build();
        var env = new TestEnvironment { ContentRootPath = Path.Combine(dir, "runtime"), WebRootPath = Path.Combine(dir, "runtime", "wwwroot") };
        try
        {
            var first = new StudioStore(cfg, env);
            Assert.Equal("orbit", (await WelcomeVideos.Load(first)).ActiveKey);
            await first.Write("welcome", new WelcomeVideoSettings { ActiveKey = "kinetic", Revision = 7 });
            var restored = await WelcomeVideos.Load(new StudioStore(cfg, env));
            Assert.Equal("kinetic", restored.ActiveKey); Assert.Equal(7, restored.Revision);
            Assert.False(first.Root.StartsWith(env.WebRootPath));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("{\"published\":true,\"version\":\"x\",\"terms\":null}")]
    public void Invalid_policy_documents_fail_closed_to_an_unpublished_draft(string json)
    {
        var p = PolicyEndpoints.ParseDocument(json);
        Assert.Same(PolicyEndpoints.Draft, p); Assert.False(p.Published);
    }
    [Fact]
    public void A_structured_audit_event_is_not_a_policy_document()
    {
        var envelope = Json.Write(new AuditEnvelope { path = "/api/policy", method = "PUT", status = 200, data = "{}" });
        Assert.Contains(AuditEnvelope.Marker, envelope);
        Assert.Same(PolicyEndpoints.Draft, PolicyEndpoints.ParseDocument(envelope));
    }
    [Fact]
    public void A_real_published_policy_keeps_its_text_version_and_explicit_consent_requirement()
    {
        var source = PolicyEndpoints.Draft with { Operator = "Test institution", Country = "Test", Contact = "test@example.invalid", Published = true, Version = "known-policy-version" };
        Assert.Equal(source, PolicyEndpoints.ParseDocument(Json.Write(source)));
    }
    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
