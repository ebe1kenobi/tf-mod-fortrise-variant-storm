using FortRise;

namespace TFModFortRiseVariantStorm
{
  public class Variants : IRegisterable
  {
    public static IVariantEntry Storm = null!;

    /// <summary>Le libelle de la case, seul repere fiable pour la reconnaitre.</summary>
    public const string TITLE = "Storm";

    public static void Register(IModContent content, IModRegistry registry)
    {
      Storm = registry.Variants.RegisterVariant(TITLE, new()
      {
        Header = "EBE1 MODS",
        Title = TITLE,
        Flags = CustomVariantFlags.None,
        Icon = TextureRegistry.Icon
      });
    }
  }
}
