using System;
using System.Xml;
using FortRise;
using HarmonyLib;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantStorm
{
  /// <summary>
  /// L'orage : noir complet, et toutes les quelques secondes un eclair qui montre toute
  /// la tour un dixieme de seconde. Entre deux, on joue de memoire et a l'oreille.
  ///
  /// Comme pour Night, tout passe par l'eclairage du jeu : un calque de lumiere dont
  /// l'opacite (<c>LightingLayer.Alpha</c>) dit a quel point l'avant-plan est noyee
  /// dans le noir. Le jeu la fait glisser vers <c>TargetAlpha</c> a 0,02 par image ; on
  /// la laisse faire, puis on la multiplie par <c>1 - Light</c> de <see cref="StormSky"/>.
  /// La valeur du jeu est gardee de cote et rendue avant sa mise a jour suivante, sinon
  /// il repartirait de notre eclair et mettrait cinquante images a retrouver le noir.
  /// </summary>
  public class StormRules : IHookable
  {
    private const float ArrowGlow = 18f;

    private static bool rainStarted;

    // Alpha a un setter prive : on ecrit directement son champ.
    private static readonly AccessTools.FieldRef<LightingLayer, float> AlphaRef =
        AccessTools.FieldRefAccess<LightingLayer, float>("<Alpha>k__BackingField");

    public static void Load(IHarmony harmony)
    {
      harmony.Patch(
          AccessTools.DeclaredConstructor(typeof(Level), [typeof(Session), typeof(XmlElement)]),
          postfix: new HarmonyMethod(Level_ctor_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Level), nameof(Level.Begin)),
          postfix: new HarmonyMethod(Level_Begin_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Level), nameof(Level.End)),
          postfix: new HarmonyMethod(Level_End_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Player), nameof(Player.Added)),
          postfix: new HarmonyMethod(Player_Added_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(Arrow), nameof(Arrow.Update)),
          postfix: new HarmonyMethod(Arrow_Update_patch)
      );
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(LightingLayer), nameof(LightingLayer.Update)),
          prefix: new HarmonyMethod(LightingLayer_Update_prefix),
          postfix: new HarmonyMethod(LightingLayer_Update_postfix)
      );
    }

    /// <summary>
    /// L'orage ne gronde que sur une manche de versus : Quest, Dark World et Trials ont
    /// leur propre obscurite, ecrite pour eux.
    /// </summary>
    internal static bool Storm(Level level)
    {
      try
      {
        MatchSettings settings = level?.Session?.MatchSettings;
        return settings != null
            && settings.Mode != Modes.Quest
            && settings.Mode != Modes.DarkWorld
            && settings.Mode != Modes.Trials
            && TFModFortRiseVariantStormModule.Activated(settings);
      }
      catch (Exception)
      {
        return false;
      }
    }

    public static void Level_ctor_patch(Level __instance)
    {
      if (Storm(__instance))
      {
        // Lue au premier Begin du calque : la manche s'ouvre deja dans le noir.
        __instance.LightingLayer.TargetAlpha = 1f;
      }
    }

    public static void Level_Begin_patch(Level __instance)
    {
      if (!Storm(__instance))
      {
        return;
      }

      try
      {
        var sky = new StormSky();
        __instance.Add(sky);
        __instance.Add(new StormBolt(sky));
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] orage : " + e.Message);
      }

      TFModFortRiseVariantStormSettings s = TFModFortRiseVariantStormModule.Settings;

      // Le jeu a deja sa pluie sonore, pour les tours ou il pleut : on ne la double pas.
      try
      {
        bool towerRains = __instance.Session.MatchSettings.LevelSystem.Theme.Raining;
        if (s.rain && !towerRains)
        {
          Sounds.env_rain.Play(160f, 0.7f);
          rainStarted = true;
        }
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] pluie : " + e.Message);
      }

      if (!s.torches)
      {
        PutOutTorches(__instance);
      }
    }

    /// <summary>
    /// Fin de manche : la pluie et le grondement qu'on a lances s'arretent avec elle.
    /// La manche suivante les relance a son Begin, qui vient APRES ce End.
    /// </summary>
    public static void Level_End_patch(Level __instance)
    {
      if (StormSky.Current != null && StormSky.Current.Owns(__instance))
      {
        StormSky.Current.StopRumble();
      }

      if (!rainStarted)
      {
        return;
      }

      rainStarted = false;
      try
      {
        Sounds.env_rain.Stop(true);
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] fin de la pluie : " + e.Message);
      }
    }

    /// <summary>
    /// Les lanternes et torches soufflees. Seul le halo disparait, l'objet reste - une
    /// lanterne qu'on brise tombe toujours.
    /// </summary>
    private static void PutOutTorches(Level level)
    {
      try
      {
        foreach (Entity e in level[GameTags.LightSource])
        {
          if (e is Player || e is Arrow || !(e is LevelEntity le))
          {
            continue;
          }

          string name = e.GetType().Name;
          if (name.Contains("Torch") || name.Contains("Lantern") || name.Contains("Crystal")
              || name.Contains("Mushroom") || name.Contains("Candle"))
          {
            le.LightVisible = false;
          }
        }
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] torches : " + e.Message);
      }
    }

    /// <summary>
    /// La lumiere de l'archer. A zero, le halo du jeu est dessine a une echelle nulle :
    /// il n'en reste rien, sans toucher a LightVisible que le jeu gere lui-meme.
    /// </summary>
    public static void Player_Added_patch(Player __instance)
    {
      if (Storm(__instance.Level))
      {
        __instance.LightRadius = TFModFortRiseVariantStormModule.Settings.archerLight;
      }
    }

    public static void Arrow_Update_patch(Arrow __instance)
    {
      Level level = __instance.Level;
      if (level == null || !TFModFortRiseVariantStormModule.Settings.glowingArrows || !Storm(level))
      {
        return;
      }

      bool flying = __instance.State == Arrow.ArrowStates.Shooting
          || __instance.State == Arrow.ArrowStates.Drilling
          || __instance.State == Arrow.ArrowStates.Gravity;

      // Seuls les tirs se voient : une fleche posee retourne au noir.
      __instance.LightVisible = flying;
      if (flying)
      {
        __instance.LightRadius = ArrowGlow;
      }
    }

    /// <summary>Rend au jeu SA valeur avant qu'il la fasse avancer.</summary>
    public static void LightingLayer_Update_prefix(LightingLayer __instance)
    {
      StormSky sky = StormSky.Current;
      if (sky != null && sky.Owns(__instance.Scene) && sky.GameAlpha >= 0f)
      {
        AlphaRef(__instance) = sky.GameAlpha;
      }
    }

    /// <summary>Garde la valeur du jeu, puis l'eclaire de ce que l'orage demande.</summary>
    public static void LightingLayer_Update_postfix(LightingLayer __instance)
    {
      StormSky sky = StormSky.Current;
      if (sky == null || !sky.Owns(__instance.Scene))
      {
        return;
      }

      sky.GameAlpha = __instance.Alpha;
      AlphaRef(__instance) = sky.GameAlpha * (1f - sky.Light);
    }
  }
}
