namespace Markwardt.CultManager;

/// <summary>
/// The things the cult can pay for to do the town, and itself, some good.
/// </summary>
internal enum PublicWork
{
    /// <summary>A kitchen in the park that feeds whoever comes.</summary>
    SoupKitchen,

    /// <summary>A new wing on the clinic.</summary>
    ClinicWing,

    /// <summary>A fund for retired police officers.</summary>
    PensionFund,

    /// <summary>A playground built in the park.</summary>
    Playground,

    /// <summary>A reading room opened in the library.</summary>
    ReadingRoom,

    CommunityGarden,
}

/// <summary>
/// What each public work stands in the world as, and where.
/// </summary>
internal static class PublicWorkExtensions
{
    extension(PublicWork work)
    {
        /// <summary>Gets the kind of place it improves, beside which it is built.</summary>
        public SiteKind Site => work switch
        {
            PublicWork.SoupKitchen or PublicWork.Playground => SiteKind.Park,
            PublicWork.ClinicWing => SiteKind.Clinic,
            PublicWork.PensionFund => SiteKind.PoliceStation,
            PublicWork.CommunityGarden => SiteKind.Church,
            _ => SiteKind.Library,
        };

        /// <summary>Gets the structure that goes up for it.</summary>
        public PropKind Structure => work switch
        {
            PublicWork.SoupKitchen => PropKind.SoupStall,
            PublicWork.ClinicWing => PropKind.FieldClinic,
            PublicWork.PensionFund => PropKind.PoliceMemorial,
            PublicWork.Playground => PropKind.Playground,
            PublicWork.CommunityGarden => PropKind.CommunityGarden,
            _ => PropKind.ReadingKiosk,
        };
    }
}
