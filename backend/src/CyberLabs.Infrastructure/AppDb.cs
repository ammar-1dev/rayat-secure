using CyberLabs.Domain;
using Microsoft.EntityFrameworkCore;
namespace CyberLabs.Infrastructure;
public class AppDb(DbContextOptions<AppDb> options):DbContext(options) {
 public DbSet<EnvironmentExercise> EnvironmentExercises=>Set<EnvironmentExercise>();
 public DbSet<ManagedTargetTemplate> ManagedTemplates=>Set<ManagedTargetTemplate>();
 public DbSet<ManagedLabSession> ManagedSessions=>Set<ManagedLabSession>();
 public DbSet<SimulationPackage> SimulationPackages=>Set<SimulationPackage>();
 public DbSet<SimulationSession> SimulationSessions=>Set<SimulationSession>();
 public DbSet<SimulationEvent> SimulationEvents=>Set<SimulationEvent>();
 public DbSet<AuthAssistance> AuthAssistances=>Set<AuthAssistance>();
 public DbSet<GroupCreationPermission> GroupCreationPermissions=>Set<GroupCreationPermission>();
 public DbSet<TargetAudience> TargetAudiences=>Set<TargetAudience>(); public DbSet<TargetAudienceMember> TargetAudienceMembers=>Set<TargetAudienceMember>(); public DbSet<TargetAudienceGroup> TargetAudienceGroups=>Set<TargetAudienceGroup>();
 public DbSet<NotificationCategory> NotificationCategories=>Set<NotificationCategory>(); public DbSet<ManualNotification> ManualNotifications=>Set<ManualNotification>(); public DbSet<ManualNotificationRecipient> ManualNotificationRecipients=>Set<ManualNotificationRecipient>();
 public DbSet<StudentGroup> StudentGroups=>Set<StudentGroup>(); public DbSet<StudentGroupMember> StudentGroupMembers=>Set<StudentGroupMember>(); public DbSet<RoomGroupSelection> RoomGroupSelections=>Set<RoomGroupSelection>(); public DbSet<StudentGuideState> StudentGuideStates=>Set<StudentGuideState>();
 public DbSet<User> Users=>Set<User>(); public DbSet<Session> Sessions=>Set<Session>(); public DbSet<Audit> Audits=>Set<Audit>(); public DbSet<Lab> Labs=>Set<Lab>(); public DbSet<Collection> Collections=>Set<Collection>(); public DbSet<CollectionLab> CollectionLabs=>Set<CollectionLab>(); public DbSet<Room> Rooms=>Set<Room>(); public DbSet<RoomLab> RoomLabs=>Set<RoomLab>(); public DbSet<Member> Members=>Set<Member>(); public DbSet<Run> Runs=>Set<Run>(); public DbSet<Attempt> Attempts=>Set<Attempt>(); public DbSet<Achievement> Achievements=>Set<Achievement>(); public DbSet<Award> Awards=>Set<Award>(); public DbSet<IdentityRequest> IdentityRequests=>Set<IdentityRequest>();
 public DbSet<AssessmentReviewPolicy> AssessmentReviewPolicies=>Set<AssessmentReviewPolicy>();
 public DbSet<ReportBranding> ReportBranding=>Set<ReportBranding>();
 public DbSet<SectionActivity> SectionActivities=>Set<SectionActivity>();
 public DbSet<MediaAsset> Assets=>Set<MediaAsset>(); public DbSet<ProfileBackground> Backgrounds=>Set<ProfileBackground>(); public DbSet<RunItem> RunItems=>Set<RunItem>(); public DbSet<VideoProgress> Videos=>Set<VideoProgress>(); public DbSet<PracticeResponse> PracticeResponses=>Set<PracticeResponse>(); public DbSet<TaskAssignment> TaskAssignments=>Set<TaskAssignment>(); public DbSet<AssessmentAnswer> AssessmentAnswers=>Set<AssessmentAnswer>(); public DbSet<LearningEvent> LearningEvents=>Set<LearningEvent>(); public DbSet<AchievementJob> AchievementJobs=>Set<AchievementJob>();
 public DbSet<Enrollment> Enrollments=>Set<Enrollment>();
 public DbSet<LibraryPermission> LibraryPermissions=>Set<LibraryPermission>(); public DbSet<LibraryUpload> LibraryUploads=>Set<LibraryUpload>(); public DbSet<LibraryCategory> LibraryCategories=>Set<LibraryCategory>(); public DbSet<LibraryCategoryProposal> LibraryCategoryProposals=>Set<LibraryCategoryProposal>(); public DbSet<LibraryItem> LibraryItems=>Set<LibraryItem>(); public DbSet<LibraryRevision> LibraryRevisions=>Set<LibraryRevision>();
 public DbSet<CourseworkSettings> CourseworkSettings=>Set<CourseworkSettings>(); public DbSet<Coursework> Courseworks=>Set<Coursework>(); public DbSet<CourseworkAccess> CourseworkAccesses=>Set<CourseworkAccess>(); public DbSet<CourseworkUpload> CourseworkUploads=>Set<CourseworkUpload>(); public DbSet<CourseworkSubmission> CourseworkSubmissions=>Set<CourseworkSubmission>(); public DbSet<CourseworkExport> CourseworkExports=>Set<CourseworkExport>();
 public DbSet<CaptchaSettings> CaptchaSettings=>Set<CaptchaSettings>(); public DbSet<CaptchaImage> CaptchaImages=>Set<CaptchaImage>(); public DbSet<CaptchaChallenge> CaptchaChallenges=>Set<CaptchaChallenge>(); public DbSet<AuthBudget> AuthBudgets=>Set<AuthBudget>();
 public DbSet<BrowserDevice> BrowserDevices=>Set<BrowserDevice>();public DbSet<AccountPresence> AccountPresences=>Set<AccountPresence>();public DbSet<BrowserApproval> BrowserApprovals=>Set<BrowserApproval>();public DbSet<AssessmentReservation> AssessmentReservations=>Set<AssessmentReservation>();public DbSet<AssessmentWarning> AssessmentWarnings=>Set<AssessmentWarning>();public DbSet<LabTransferJob> LabTransferJobs=>Set<LabTransferJob>();public DbSet<LabTransferUpload> LabTransferUploads=>Set<LabTransferUpload>();
 protected override void OnModelCreating(ModelBuilder b){
 b.Entity<AssessmentReviewPolicy>().HasKey(x=>new{x.LabId,x.SectionId});b.Entity<AssessmentReviewPolicy>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<ReportBranding>().Property(x=>x.Id).ValueGeneratedNever();
 b.Entity<EnvironmentExercise>().HasIndex(x=>new{x.FamilyId,x.Version}).IsUnique();
 b.Entity<EnvironmentExercise>().Property(x=>x.FlagsJson).HasColumnType("jsonb");
 b.Entity<EnvironmentExercise>().HasOne<ManagedTargetTemplate>().WithMany().HasForeignKey(x=>x.TemplateId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<EnvironmentExercise>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<ManagedLabSession>().Property(x=>x.ExerciseSnapshot).HasColumnType("jsonb").HasDefaultValue("{}");
 b.Entity<ManagedLabSession>().HasOne<EnvironmentExercise>().WithMany().HasForeignKey(x=>x.CatalogExerciseId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<ManagedTargetTemplate>().HasIndex(t=>new{t.Worker,t.RemoteId,t.Fingerprint}).IsUnique();
 b.Entity<ManagedLabSession>().HasIndex(t=>new{t.RunId,t.SectionId}).IsUnique();
 b.Entity<ManagedLabSession>().Property(t=>t.Revision).IsConcurrencyToken();
 b.Entity<ManagedLabSession>().HasIndex(t=>new{t.State,t.CreatedAt});
 b.Entity<ManagedLabSession>().HasOne<Run>().WithMany().HasForeignKey(t=>t.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<ManagedLabSession>().HasOne<User>().WithMany().HasForeignKey(t=>t.StudentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<ManagedLabSession>().HasOne<ManagedTargetTemplate>().WithMany().HasForeignKey(t=>t.TemplateId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<SimulationPackage>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<SimulationPackage>().Property(x=>x.LibraryProfile).HasColumnType("jsonb");
 b.Entity<MediaAsset>().HasOne<SimulationPackage>().WithMany().HasForeignKey(x=>x.SimulationPackageId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<SimulationPackage>().Property(x=>x.Document).HasColumnType("jsonb");b.Entity<SimulationPackage>().Property(x=>x.Revision).IsConcurrencyToken();b.Entity<SimulationPackage>().HasIndex(x=>x.OwnerId);
 b.Entity<SimulationSession>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<SimulationSession>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<SimulationSession>().HasOne<Attempt>().WithMany().HasForeignKey(x=>x.AttemptId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<SimulationSession>().Property(x=>x.Specification).HasColumnType("jsonb");b.Entity<SimulationSession>().Property(x=>x.State).HasColumnType("jsonb");b.Entity<SimulationSession>().Property(x=>x.Revision).IsConcurrencyToken();
 b.Entity<SimulationSession>().HasIndex(x=>new{x.RunId,x.ActivityId,x.Number}).IsUnique().HasFilter("\"RunId\" IS NOT NULL");b.Entity<SimulationSession>().HasIndex(x=>x.AttemptId).IsUnique().HasFilter("\"AttemptId\" IS NOT NULL");b.Entity<SimulationSession>().HasIndex(x=>x.NextCheckAt);b.Entity<SimulationSession>().HasIndex(x=>x.OwnerId);
 b.Entity<SimulationEvent>().HasOne<SimulationSession>().WithMany().HasForeignKey(x=>x.SessionId).OnDelete(DeleteBehavior.Cascade);b.Entity<SimulationEvent>().HasIndex(x=>new{x.SessionId,x.Sequence}).IsUnique();

 b.Entity<GroupCreationPermission>().HasKey(x=>x.UserId); b.Entity<GroupCreationPermission>().Property(x=>x.Revision).IsConcurrencyToken(); b.Entity<GroupCreationPermission>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict); b.Entity<GroupCreationPermission>().HasOne<User>().WithMany().HasForeignKey(x=>x.ChangedById).OnDelete(DeleteBehavior.Restrict);
 b.Entity<TargetAudience>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict); b.Entity<TargetAudience>().Property(x=>x.Context).HasMaxLength(64);
 b.Entity<TargetAudienceMember>().HasKey(x=>new{x.AudienceId,x.StudentId}); b.Entity<TargetAudienceMember>().HasOne<TargetAudience>().WithMany().HasForeignKey(x=>x.AudienceId).OnDelete(DeleteBehavior.Restrict); b.Entity<TargetAudienceMember>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<TargetAudienceGroup>().HasKey(x=>new{x.AudienceId,x.GroupId}); b.Entity<TargetAudienceGroup>().Property(x=>x.Name).HasMaxLength(100); b.Entity<TargetAudienceGroup>().HasOne<TargetAudience>().WithMany().HasForeignKey(x=>x.AudienceId).OnDelete(DeleteBehavior.Restrict); b.Entity<TargetAudienceGroup>().HasOne<StudentGroup>().WithMany().HasForeignKey(x=>x.GroupId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Coursework>().HasOne<TargetAudience>().WithMany().HasForeignKey(x=>x.AudienceId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<NotificationCategory>().Property(x=>x.Name).HasMaxLength(60); b.Entity<NotificationCategory>().Property(x=>x.NormalizedName).HasMaxLength(60); b.Entity<NotificationCategory>().Property(x=>x.Icon).HasMaxLength(20); b.Entity<NotificationCategory>().Property(x=>x.Revision).IsConcurrencyToken(); b.Entity<NotificationCategory>().HasIndex(x=>x.NormalizedName).IsUnique().HasFilter("\"Active\" = TRUE"); b.Entity<NotificationCategory>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<NotificationCategory>().HasData(
  new NotificationCategory{Id=Guid.Parse("9dc787ca-8724-43ec-b22e-e9eb9265092b"),Name="ملاحظة",NormalizedName="ملاحظة",Icon="note",CreatedAt=new DateTime(2026,11,19,0,0,0,DateTimeKind.Utc)},
  new NotificationCategory{Id=Guid.Parse("847adcd5-5292-4df9-acd9-ae1bbbd72f06"),Name="مهمة",NormalizedName="مهمة",Icon="task",CreatedAt=new DateTime(2026,11,19,0,0,0,DateTimeKind.Utc)},
  new NotificationCategory{Id=Guid.Parse("7c8e5dde-8c66-45fc-808e-5c9dc8bb493a"),Name="مهم",NormalizedName="مهم",Icon="important",CreatedAt=new DateTime(2026,11,19,0,0,0,DateTimeKind.Utc)});
 b.Entity<ManualNotification>().HasOne<User>().WithMany().HasForeignKey(x=>x.SenderId).OnDelete(DeleteBehavior.Restrict); b.Entity<ManualNotification>().HasOne<NotificationCategory>().WithMany().HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict); b.Entity<ManualNotification>().HasOne<TargetAudience>().WithMany().HasForeignKey(x=>x.AudienceId).OnDelete(DeleteBehavior.Restrict); b.Entity<ManualNotification>().HasIndex(x=>new{x.SenderId,x.RequestId}).IsUnique(); b.Entity<ManualNotification>().HasIndex(x=>x.CreatedAt); b.Entity<ManualNotification>().Property(x=>x.Title).HasMaxLength(160); b.Entity<ManualNotification>().Property(x=>x.Body).HasMaxLength(12000); b.Entity<ManualNotification>().Property(x=>x.CategoryName).HasMaxLength(60); b.Entity<ManualNotification>().Property(x=>x.Icon).HasMaxLength(20); b.Entity<ManualNotification>().Property(x=>x.ReplyKind).HasMaxLength(30); b.Entity<ManualNotification>().Property(x=>x.RequestFingerprint).HasMaxLength(64); b.Entity<ManualNotification>().Property(x=>x.Options).HasColumnType("jsonb");
 b.Entity<ManualNotificationRecipient>().HasKey(x=>new{x.NotificationId,x.StudentId}); b.Entity<ManualNotificationRecipient>().HasOne<ManualNotification>().WithMany().HasForeignKey(x=>x.NotificationId).OnDelete(DeleteBehavior.Restrict); b.Entity<ManualNotificationRecipient>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict); b.Entity<ManualNotificationRecipient>().HasIndex(x=>new{x.StudentId,x.ReadAt}); b.Entity<ManualNotificationRecipient>().Property(x=>x.SelectedOptions).HasColumnType("jsonb"); b.Entity<ManualNotificationRecipient>().Property(x=>x.ReplyText).HasMaxLength(5000);

 b.Entity<StudentGroup>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<StudentGroup>().Property(x=>x.Name).HasMaxLength(100); b.Entity<StudentGroup>().Property(x=>x.NormalizedName).HasMaxLength(100);
 b.Entity<StudentGroup>().Property(x=>x.Revision).IsConcurrencyToken(); b.Entity<StudentGroup>().HasIndex(x=>new{x.OwnerId,x.NormalizedName}).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
 b.Entity<StudentGroupMember>().HasKey(x=>new{x.GroupId,x.StudentId}); b.Entity<StudentGroupMember>().HasOne<StudentGroup>().WithMany().HasForeignKey(x=>x.GroupId).OnDelete(DeleteBehavior.Restrict); b.Entity<StudentGroupMember>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<RoomGroupSelection>().HasKey(x=>new{x.RoomId,x.GroupId}); b.Entity<RoomGroupSelection>().Property(x=>x.GroupName).HasMaxLength(100); b.Entity<RoomGroupSelection>().HasOne<Room>().WithMany().HasForeignKey(x=>x.RoomId).OnDelete(DeleteBehavior.Restrict); b.Entity<RoomGroupSelection>().HasOne<StudentGroup>().WithMany().HasForeignKey(x=>x.GroupId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Member>().Property(x=>x.SelectedDirectly).HasDefaultValue(true).ValueGeneratedNever();
 b.Entity<StudentGuideState>().HasKey(x=>x.UserId); b.Entity<StudentGuideState>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);

 b.Entity<AuthAssistance>().Property(x=>x.TokenHash).HasMaxLength(64);b.Entity<AuthAssistance>().HasIndex(x=>x.TokenHash).IsUnique();b.Entity<AuthAssistance>().HasIndex(x=>x.ExpiresAt);b.Entity<AuthAssistance>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);b.Entity<AuthAssistance>().HasOne<User>().WithMany().HasForeignKey(x=>x.IssuedBy).OnDelete(DeleteBehavior.Restrict);
 b.Entity<User>().Property(x=>x.Email).HasMaxLength(254);b.Entity<User>().HasIndex(x=>x.Email).IsUnique();
 b.Entity<Attempt>().Property(x=>x.ReviewQuestionIds).HasColumnType("jsonb").HasDefaultValue("[]");
 b.Entity<User>().Property(x=>x.StudyProgram).HasMaxLength(16).HasDefaultValue("Bachelor");
 b.Entity<IdentityRequest>().Property(x=>x.StudyProgram).HasMaxLength(16).HasDefaultValue("Bachelor");
 b.Entity<Attempt>().HasIndex(x=>new{x.Restricted,x.TrackingLost,x.TrackingAt});
 b.Entity<BrowserDevice>().HasIndex(x=>x.TokenHash).IsUnique();b.Entity<BrowserDevice>().Property(x=>x.TokenHash).HasMaxLength(64);b.Entity<BrowserDevice>().Property(x=>x.Agent).HasMaxLength(300);
 b.Entity<AccountPresence>().HasKey(x=>x.UserId);b.Entity<AccountPresence>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<BrowserApproval>().HasIndex(x=>new{x.StudentId,x.BrowserId,x.ScopeId}).IsUnique();b.Entity<BrowserApproval>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<BrowserApproval>().HasOne<BrowserDevice>().WithMany().HasForeignKey(x=>x.BrowserId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<AssessmentReservation>().HasKey(x=>new{x.BrowserId,x.ScopeId});
 b.Entity<AssessmentWarning>().HasIndex(x=>new{x.AttemptId,x.EventId}).IsUnique();b.Entity<AssessmentWarning>().HasOne<Attempt>().WithMany().HasForeignKey(x=>x.AttemptId).OnDelete(DeleteBehavior.Restrict);b.Entity<AssessmentWarning>().HasIndex(x=>x.CreatedAt);
 b.Entity<LabTransferJob>().HasIndex(x=>new{x.Status,x.CreatedAt});b.Entity<LabTransferJob>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);b.Entity<LabTransferUpload>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<CaptchaSettings>().HasData(new CaptchaSettings{Id=1,Enabled=false,Version=0});
 b.Entity<CaptchaImage>().Property(x=>x.Title).HasMaxLength(120);b.Entity<CaptchaImage>().Property(x=>x.Answers).HasColumnType("jsonb");
 b.Entity<CaptchaChallenge>().HasOne<CaptchaImage>().WithMany().HasForeignKey(x=>x.ImageId).OnDelete(DeleteBehavior.Restrict);b.Entity<CaptchaChallenge>().Property(x=>x.BindingHash).HasMaxLength(64);b.Entity<CaptchaChallenge>().Property(x=>x.Purpose).HasMaxLength(16);b.Entity<CaptchaChallenge>().HasIndex(x=>new{x.BindingHash,x.Purpose,x.ExpiresAt});b.Entity<CaptchaChallenge>().HasIndex(x=>x.ExpiresAt);
 b.Entity<AuthBudget>().HasKey(x=>x.Key);b.Entity<AuthBudget>().Property(x=>x.Key).HasMaxLength(64);b.Entity<AuthBudget>().HasIndex(x=>x.WindowAt);
 b.Entity<Session>().HasIndex(x=>new{x.Family,x.CreatedAt});
 b.Entity<CourseworkSettings>().HasData(new CourseworkSettings{Id=1,Enabled=false,Version=0});
 b.Entity<Coursework>().HasOne<User>().WithMany().HasForeignKey(x=>x.DoctorId).OnDelete(DeleteBehavior.Restrict);b.Entity<Coursework>().HasIndex(x=>x.CodeHash).IsUnique();b.Entity<Coursework>().HasIndex(x=>new{x.DoctorId,x.CreatedAt});
 b.Entity<CourseworkAccess>().HasKey(x=>new{x.AssignmentId,x.StudentId});b.Entity<CourseworkAccess>().HasOne<Coursework>().WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkAccess>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<CourseworkUpload>().HasOne<Coursework>().WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkUpload>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkUpload>().HasIndex(x=>new{x.AssignmentId,x.StudentId}).IsUnique().HasFilter("\"State\" = 'Uploading'");b.Entity<CourseworkUpload>().HasIndex(x=>x.State);
 b.Entity<CourseworkSubmission>().HasOne<Coursework>().WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkSubmission>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkSubmission>().HasOne<CourseworkUpload>().WithMany().HasForeignKey(x=>x.UploadId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkSubmission>().HasIndex(x=>x.UploadId).IsUnique();b.Entity<CourseworkSubmission>().HasIndex(x=>new{x.AssignmentId,x.StudentId}).IsUnique();
 b.Entity<CourseworkExport>().HasOne<Coursework>().WithMany().HasForeignKey(x=>x.AssignmentId).OnDelete(DeleteBehavior.Restrict);b.Entity<CourseworkExport>().HasIndex(x=>x.AssignmentId).IsUnique();b.Entity<CourseworkExport>().HasIndex(x=>new{x.Status,x.UpdatedAt});

 b.Entity<LibraryPermission>().HasKey(x=>x.UserId);b.Entity<LibraryPermission>().Property(x=>x.Revision).IsConcurrencyToken();b.Entity<LibraryPermission>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryPermission>().HasOne<User>().WithMany().HasForeignKey(x=>x.ChangedById).OnDelete(DeleteBehavior.Restrict);
 b.Entity<LibraryUpload>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryUpload>().HasIndex(x=>new{x.OwnerId,x.State});
 b.Entity<LibraryCategory>().HasOne<LibraryCategory>().WithMany().HasForeignKey(x=>x.ParentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<LibraryCategoryProposal>().HasOne<User>().WithMany().HasForeignKey(x=>x.AuthorId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryCategoryProposal>().HasIndex(x=>x.Status);
 b.Entity<LibraryItem>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryItem>().HasOne<LibraryRevision>().WithMany().HasForeignKey(x=>x.CurrentRevisionId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<LibraryRevision>().HasOne<LibraryItem>().WithMany().HasForeignKey(x=>x.ItemId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryRevision>().HasOne<LibraryUpload>().WithMany().HasForeignKey(x=>x.UploadId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryRevision>().HasOne<LibraryCategory>().WithMany().HasForeignKey(x=>x.CategoryId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryRevision>().HasOne<User>().WithMany().HasForeignKey(x=>x.AuthorId).OnDelete(DeleteBehavior.Restrict);b.Entity<LibraryRevision>().HasIndex(x=>new{x.Status,x.CreatedAt});
 b.Entity<Enrollment>().HasKey(x=>new{x.StudentId,x.LabId});b.Entity<Enrollment>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<Enrollment>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<MediaAsset>().HasOne<User>().WithMany().HasForeignKey(x=>x.OwnerId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<MediaAsset>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<MediaAsset>().HasIndex(x=>new{x.LabId,x.Purpose});b.Entity<MediaAsset>().HasIndex(x=>x.OwnerId);
 b.Entity<ProfileBackground>().HasOne<MediaAsset>().WithMany().HasForeignKey(x=>x.AssetId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<User>().HasOne<MediaAsset>().WithMany().HasForeignKey(x=>x.AvatarAssetId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<User>().HasOne<ProfileBackground>().WithMany().HasForeignKey(x=>x.BackgroundId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Achievement>().HasOne<MediaAsset>().WithMany().HasForeignKey(x=>x.BadgeAssetId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Attempt>().Property(x=>x.SavedAnswers).HasColumnType("jsonb");
 b.Entity<Attempt>().Property(x=>x.ArchiveEvidence).HasColumnType("jsonb").HasDefaultValue("{}");
 b.Entity<SectionActivity>().HasKey(x=>new{x.RunId,x.SectionId});b.Entity<SectionActivity>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<RunItem>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<RunItem>().HasIndex(x=>new{x.RunId,x.ItemId}).IsUnique();
 b.Entity<VideoProgress>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<VideoProgress>().HasIndex(x=>new{x.RunId,x.BlockId}).IsUnique();
 b.Entity<PracticeResponse>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<PracticeResponse>().HasIndex(x=>new{x.RunId,x.ItemId}).IsUnique();
 b.Entity<TaskAssignment>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<TaskAssignment>().HasIndex(x=>new{x.RunId,x.SectionId}).IsUnique();b.Entity<TaskAssignment>().HasOne<MediaAsset>().WithMany().HasForeignKey(x=>x.TemplateAssetId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<AssessmentAnswer>().HasOne<Attempt>().WithMany().HasForeignKey(x=>x.AttemptId).OnDelete(DeleteBehavior.Restrict);b.Entity<AssessmentAnswer>().HasIndex(x=>new{x.AttemptId,x.QuestionId}).IsUnique();b.Entity<AssessmentAnswer>().Property(x=>x.Selected).HasColumnType("jsonb");
 b.Entity<LearningEvent>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<LearningEvent>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<LearningEvent>().HasIndex(x=>x.Key).IsUnique();b.Entity<LearningEvent>().Property(x=>x.Evidence).HasColumnType("jsonb");
 b.Entity<AchievementJob>().HasIndex(x=>x.Status);

 b.Entity<User>().HasIndex(x=>x.Username).IsUnique();b.Entity<User>().HasIndex(x=>x.UniversityId).IsUnique();b.Entity<User>().Property(x=>x.Username).HasMaxLength(32);b.Entity<User>().Property(x=>x.UniversityId).HasMaxLength(64);
 b.Entity<Session>().HasIndex(x=>x.Hash).IsUnique();b.Entity<Session>().HasIndex(x=>x.Family); b.Entity<Session>().HasOne<User>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Lab>().Property(x=>x.Definition).HasColumnType("jsonb");b.Entity<Lab>().Property(x=>x.Revision).IsConcurrencyToken(); b.Entity<Lab>().HasOne<User>().WithMany().HasForeignKey(x=>x.CreatorId).OnDelete(DeleteBehavior.Restrict);b.Entity<Lab>().HasIndex(x=>new{x.Published,x.Archived,x.RoomId});
 b.Entity<CollectionLab>().HasKey(x=>new{x.CollectionId,x.LabId});b.Entity<CollectionLab>().HasOne<Collection>().WithMany().HasForeignKey(x=>x.CollectionId);b.Entity<CollectionLab>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Room>().HasOne<User>().WithMany().HasForeignKey(x=>x.DoctorId).OnDelete(DeleteBehavior.Restrict);b.Entity<Room>().HasIndex(x=>x.CodeHash).IsUnique();
 b.Entity<Member>().HasKey(x=>new{x.RoomId,x.StudentId});b.Entity<Member>().HasOne<Room>().WithMany().HasForeignKey(x=>x.RoomId);b.Entity<Member>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<RoomLab>().HasKey(x=>new{x.RoomId,x.LabId});b.Entity<RoomLab>().HasOne<Room>().WithMany().HasForeignKey(x=>x.RoomId);b.Entity<RoomLab>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Run>().HasIndex(x=>new{x.StudentId,x.LabId}).IsUnique().HasFilter("\"RoomId\" IS NULL");b.Entity<Run>().HasIndex(x=>new{x.StudentId,x.LabId,x.RoomId}).IsUnique().HasFilter("\"RoomId\" IS NOT NULL");b.Entity<Run>().Property(x=>x.Progress).HasColumnType("jsonb");b.Entity<Run>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<Run>().HasOne<Lab>().WithMany().HasForeignKey(x=>x.LabId).OnDelete(DeleteBehavior.Restrict);b.Entity<Run>().HasOne<Room>().WithMany().HasForeignKey(x=>x.RoomId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<Attempt>().HasOne<Run>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);b.Entity<Attempt>().HasIndex(x=>new{x.RunId,x.SectionId,x.Number}).IsUnique();b.Entity<Attempt>().Property(x=>x.Questions).HasColumnType("jsonb");b.Entity<Attempt>().Property(x=>x.Answers).HasColumnType("jsonb");
 b.Entity<Award>().HasIndex(x=>new{x.StudentId,x.AchievementId}).IsUnique();b.Entity<Award>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<Award>().HasOne<Achievement>().WithMany().HasForeignKey(x=>x.AchievementId).OnDelete(DeleteBehavior.Restrict);
 b.Entity<IdentityRequest>().HasOne<User>().WithMany().HasForeignKey(x=>x.StudentId).OnDelete(DeleteBehavior.Restrict);b.Entity<IdentityRequest>().HasIndex(x=>x.StudentId).IsUnique().HasFilter("\"Status\" = 'Pending'");
 foreach(var e in b.Model.GetEntityTypes())foreach(var p in e.GetProperties().Where(p=>p.ClrType==typeof(decimal))){p.SetPrecision(12);p.SetScale(2);}
 }
 public void Log(Guid? actor,string action,object target,string detail="")=>Audits.Add(new(){ActorId=actor,Action=action,Target=target.ToString()??"",Detail=detail});
 // Called inside a transaction. Serializes all mutations by a single student/room/session family.
 public async Task Lock(Guid id)=>await Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({BitConverter.ToInt64(id.ToByteArray(),0)})");
}
