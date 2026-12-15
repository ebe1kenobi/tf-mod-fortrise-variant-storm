using System;
using FortRise;
using HarmonyLib;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantStorm
{
  /// <summary>
  /// Le fond de la tour dans le noir, lui aussi.
  ///
  /// Le jeu n'assombrit que ce qu'il peint dans son avant-plan - murs, objets, archers -
  /// en le passant dans son effet d'eclairage. Le fond (ciel, decor lointain) est dessine
  /// APRES, directement sur la page, et ne passe jamais par cet effet : la nuit laissait
  /// donc toute la tour eclairee dans chaque trou du decor. Vu en jeu par Eric le
  /// 2026-10-02, obscurite a 100 % et pourtant "plein de lumiere".
  ///
  /// Plutot que d'imiter l'effet du jeu, on lui confie le fond : il est peint en premier
  /// dans l'avant-plan, sous les murs, et son dessin habituel sur la page est saute. Les
  /// halos des archers, des fleches et des torches l'eclairent alors exactement comme ils
  /// eclairent les murs, et l'orbe noire l'eteint avec le reste.
  /// </summary>
  public class StormBackground : IHookable
  {
    private static readonly AccessTools.FieldRef<Level, Layer> BgGameLayerRef =
        AccessTools.FieldRefAccess<Level, Layer>("bgGameLayer");

    /// <summary>Vrai le temps du dessin du fond dans l'avant-plan.</summary>
    private static bool inside;

    public static void Load(IHarmony harmony)
    {
      // Layer.Render est appelee par un callvirt : elle ne peut pas etre inlinee, le patch tient.
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Layer), nameof(Layer.Render)),
          prefix: new HarmonyMethod(Layer_Render_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Background), nameof(Background.Render)),
          prefix: new HarmonyMethod(Background_Render_patch)
      );
    }

    private static bool Darkened(Level level)
    {
      return level != null && level.Background != null
          && TFModFortRiseVariantStormModule.Settings.darkBackground
          && StormRules.Storm(level);
    }

    /// <summary>Juste avant le premier calque de l'avant-plan : on y peint le fond.</summary>
    public static void Layer_Render_patch(Layer __instance)
    {
      if (!(__instance.Scene is Level level) || !ReferenceEquals(__instance, BgGameLayerRef(level))
          || !Darkened(level))
      {
        return;
      }

      inside = true;
      try
      {
        level.Background.Render();
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] fond dans le noir : " + e.Message);
      }
      finally
      {
        inside = false;
      }
    }

    /// <summary>Le dessin habituel du fond sur la page : saute, il a deja eu lieu.</summary>
    public static bool Background_Render_patch(Background __instance)
    {
      if (inside || !(Engine.Instance?.Scene is Level level) || !ReferenceEquals(__instance, level.Background))
      {
        return true;
      }

      return !Darkened(level);
    }
  }
}
