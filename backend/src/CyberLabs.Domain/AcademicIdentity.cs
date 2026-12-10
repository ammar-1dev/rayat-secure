namespace CyberLabs.Domain;

/// <summary>Six supported study levels. Never reinterpret historical years 5–8 as diploma.</summary>
public static class AcademicIdentity
{
    public const string Bachelor = "Bachelor", Diploma = "Diploma";
    public static bool Valid(string? program, int? year) => program switch
    {
        Bachelor => year is >= 1 and <= 4,
        Diploma => year is >= 1 and <= 2,
        _ => false
    };
    public static void Validate(string? program, int? year) => Rules.Require(Valid(program, year),
        "اختر بكالوريوس من السنة الأولى إلى الرابعة، أو دبلوم السنة الأولى أو الثانية.", "ACADEMIC_LEVEL_INVALID", 400);
}
