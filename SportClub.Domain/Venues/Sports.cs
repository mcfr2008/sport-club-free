using SportClub.Domain.Entities;

namespace SportClub.Domain.Venues;

public static class Sports
{
    public static Sport Of(FieldType type) => Sport.Football;

    public static IReadOnlyList<FieldType> FieldTypes(Sport sport) =>
        Enum.GetValues<FieldType>();

    public static IReadOnlyList<Surface> Surfaces(Sport sport) =>
        [Surface.ArtificialTurf, Surface.NaturalGrass, Surface.FutsalCourt];

    public static bool Fits(FieldType type, Surface surface) => Surfaces(Sport.Football).Contains(surface);
}
