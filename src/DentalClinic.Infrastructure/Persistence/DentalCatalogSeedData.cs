using DentalClinic.Domain.Entities;
using DentalClinic.Domain.Enums;

namespace DentalClinic.Infrastructure.Persistence;

public static class DentalCatalogSeedData
{
    public static IReadOnlyList<SurfaceCatalog> GetSurfaces() =>
    [
        new SurfaceCatalog { SurfaceCode = "M", SurfaceName = "Mesial" },
        new SurfaceCatalog { SurfaceCode = "D", SurfaceName = "Distal" },
        new SurfaceCatalog { SurfaceCode = "O", SurfaceName = "Occlusal" },
        new SurfaceCatalog { SurfaceCode = "I", SurfaceName = "Incisal" },
        new SurfaceCatalog { SurfaceCode = "B", SurfaceName = "Buccal" },
        new SurfaceCatalog { SurfaceCode = "L", SurfaceName = "Lingual" },
        new SurfaceCatalog { SurfaceCode = "P", SurfaceName = "Palatal" },
        new SurfaceCatalog { SurfaceCode = "F", SurfaceName = "Facial" }
    ];

    public static IReadOnlyList<ToothCatalog> GetFdiTeeth()
    {
        var teeth = new List<ToothCatalog>(52);

        string[] permanentNames =
        [
            "Central Incisor", "Lateral Incisor", "Canine",
            "First Premolar", "Second Premolar",
            "First Molar", "Second Molar", "Third Molar"
        ];

        string[] primaryNames =
        [
            "Central Incisor", "Lateral Incisor", "Canine",
            "First Molar", "Second Molar"
        ];

        static (string QuadrantLabel, DentalArch Arch) QuadrantInfo(byte q) => q switch
        {
            1 or 5 => ("Upper Right", DentalArch.Maxillary),
            2 or 6 => ("Upper Left", DentalArch.Maxillary),
            3 or 7 => ("Lower Left", DentalArch.Mandibular),
            _ => ("Lower Right", DentalArch.Mandibular)
        };

        for (byte q = 1; q <= 4; q++)
        {
            var (label, arch) = QuadrantInfo(q);
            for (var pos = 1; pos <= 8; pos++)
            {
                teeth.Add(new ToothCatalog
                {
                    FdiCode = q * 10 + pos,
                    DentitionType = DentitionType.Permanent,
                    Quadrant = q,
                    Arch = arch,
                    ToothName = $"Permanent {label} {permanentNames[pos - 1]}",
                    IsAnterior = pos <= 3
                });
            }
        }

        for (byte q = 5; q <= 8; q++)
        {
            var (label, arch) = QuadrantInfo(q);
            for (var pos = 1; pos <= 5; pos++)
            {
                teeth.Add(new ToothCatalog
                {
                    FdiCode = q * 10 + pos,
                    DentitionType = DentitionType.Primary,
                    Quadrant = q,
                    Arch = arch,
                    ToothName = $"Primary {label} {primaryNames[pos - 1]}",
                    IsAnterior = pos <= 3
                });
            }
        }

        return teeth;
    }

    public static IReadOnlyList<Procedure> GetDefaultProcedures() =>
    [
        new Procedure { Code = "EXAM-01", Name = "Comprehensive Oral Examination", Category = "Diagnostic", DefaultPrice = 300m, EstimatedMinutes = 30, RequiresTooth = false },
        new Procedure { Code = "XRAY-01", Name = "Periapical Digital X-Ray", Category = "Diagnostic", DefaultPrice = 200m, EstimatedMinutes = 15, RequiresTooth = true },
        new Procedure { Code = "SCAL-01", Name = "Scaling and Polishing", Category = "Preventive", DefaultPrice = 600m, EstimatedMinutes = 45, RequiresTooth = false },
        new Procedure { Code = "FILL-01", Name = "Composite Restoration (1-2 Surfaces)", Category = "Restorative", DefaultPrice = 850m, EstimatedMinutes = 45, RequiresTooth = true },
        new Procedure { Code = "ENDO-01", Name = "Root Canal Treatment (Single Canal)", Category = "Endodontics", DefaultPrice = 1800m, EstimatedMinutes = 60, RequiresTooth = true },
        new Procedure { Code = "ENDO-02", Name = "Root Canal Treatment (Multi Canal)", Category = "Endodontics", DefaultPrice = 2800m, EstimatedMinutes = 90, RequiresTooth = true },
        new Procedure { Code = "CRWN-01", Name = "Zirconia Crown", Category = "Prosthodontics", DefaultPrice = 4500m, EstimatedMinutes = 60, RequiresTooth = true },
        new Procedure { Code = "EXTR-01", Name = "Simple Tooth Extraction", Category = "Oral Surgery", DefaultPrice = 700m, EstimatedMinutes = 30, RequiresTooth = true },
        new Procedure { Code = "EXTR-02", Name = "Surgical / Impacted Tooth Extraction", Category = "Oral Surgery", DefaultPrice = 2000m, EstimatedMinutes = 60, RequiresTooth = true }
    ];
}
