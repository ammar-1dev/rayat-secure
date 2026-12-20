namespace CyberLabs.Domain;

/// <summary>
/// Author-controlled metadata for an external simulation in the library.
/// This is independent of per-activity timing and browser restrictions.
/// A reference link is only metadata: its asset ownership and PDF provenance
/// must also be verified against the database when it is stored or copied.
/// </summary>
public sealed class SimulationLibraryProfile {
 public string Name {get;set;} = "";
 public string Description {get;set;} = "";
 public string Usage {get;set;} = "Training";
 public LocalReferenceLink? Reference {get;set;}
}

public static class SimulationLibraryProfileRules {
 public static IReadOnlyList<string> Validate(SimulationLibraryProfile profile) {
  var errors = new List<string>();
  if (profile.Name is null || profile.Name.Trim().Length is <2 or >120 || profile.Name.Any(char.IsControl)) errors.Add("اسم المحاكي من 2 إلى 120 محرفًا دون محرف فارغ.");
  if (profile.Description is null || profile.Description.Length > 4000 || profile.Description.Contains('\0')) errors.Add("وصف المحاكي يتجاوز 4000 محرف.");
  if (profile.Usage is not ("Training" or "Assessment")) errors.Add("حدد استخدام المحاكي: تدريب أو اختبار.");
  if (profile.Reference is { } reference &&
      (reference.AssetId == Guid.Empty || reference.SourcePdfAssetId is null || reference.SourcePdfAssetId == Guid.Empty ||
       reference.Purpose != ReferenceRules.Learning || string.IsNullOrWhiteSpace(reference.Title) || reference.Title.Length > 150 || reference.Title.Any(char.IsControl) ||
       reference.SectionIds is null || reference.SectionIds.Count != 0))
   errors.Add("مرجع المحاكي يجب أن يشير إلى PDF ومرجع تعليمي معتمد بعنوان صالح ودون نطاق أقسام اللاب.");
  return errors;
 }
}
