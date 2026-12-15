using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseVariantStorm
{
  /// <summary>
  /// L'orage d'une manche : il decide quand la foudre tombe, combien de temps la tour
  /// reste eclairee, et fait tomber la pluie.
  ///
  /// La lumiere passe par l'eclairage du jeu. Chaque image, <see cref="StormRules"/>
  /// multiplie l'opacite du calque de lumiere par <c>1 - Light</c> : a 1, plus aucune
  /// obscurite, toute la tour se voit ; a 0, le noir que le jeu avait calcule. Tout ce
  /// que le jeu peint dans son avant-plan - murs, archers, fleches, et ici la pluie et
  /// l'eclair - s'allume donc et s'eteint ensemble, sans rien dessiner par-dessus.
  ///
  /// Un registre par manche, pas un registre statique qu'on viderait : Monocle
  /// n'appelle pas Removed en fin de manche. <see cref="Current"/> n'est cru que si sa
  /// scene est bien celle qui demande.
  /// </summary>
  internal class StormSky : LevelEntity
  {
    internal static StormSky Current;

    /// <summary>Clarte voulue cette image : 0 = nuit noire, 1 = plein jour.</summary>
    internal float Light { get; private set; }

    /// <summary>Le voile blanc de l'impact, pose par-dessus tout le niveau.</summary>
    private float overlay;

    /// <summary>L'opacite que le jeu a calculee, avant qu'on la module.</summary>
    internal float GameAlpha = -1f;

    /// <summary>Le trait de foudre visible, ou null. Lu par <see cref="StormBolt"/>.</summary>
    internal List<Vector2[]> Bolt;

    private struct Frame
    {
      public float Light;
      public float Overlay;
      public bool Bolt;
    }

    private readonly Queue<Frame> timeline = new Queue<Frame>();
    private float untilStrike;
    private float warningLeft;
    private bool rumbling;
    private float dawn;

    private readonly List<Vector3> drops = new List<Vector3>();
    private float wind;

    private const int WarningFrames = 45;
    private const int RainDrops = 140;

    public StormSky() : base(Vector2.Zero)
    {
      // Devant tout le monde : la pluie tombe devant les archers.
      Depth = -500000;
      ScreenWrap = false;
      // Le premier eclair tombe vite : on decouvre la tour, puis on la perd.
      untilStrike = 40f;
    }

    public override void Added()
    {
      base.Added();
      Current = this;

      wind = Calc.Random.Range(-1.2f, 2.4f);
      for (int i = 0; i < RainDrops; i++)
      {
        drops.Add(NewDrop(Calc.Random.Range(-20f, 280f)));
      }
    }

    internal bool Owns(Scene scene)
    {
      return ReferenceEquals(Current, this) && ReferenceEquals(Scene, scene);
    }

    public override void Update()
    {
      base.Update();
      TFModFortRiseVariantStormSettings s = TFModFortRiseVariantStormModule.Settings;
      float dt = Engine.TimeMult;

      UpdateRain(dt);

      // Manche finie : le jour se leve, qu'on voie le vainqueur.
      if (Level.Ending)
      {
        StopRumble();
        timeline.Clear();
        Bolt = null;
        overlay = 0f;
        dawn = Calc.Approach(dawn, 1f, 0.025f * dt);
        Light = Math.Max(Light * 0.9f, dawn);
        return;
      }

      if (timeline.Count > 0)
      {
        Frame f = timeline.Dequeue();
        Light = f.Light;
        overlay = f.Overlay;
        if (!f.Bolt)
        {
          Bolt = null;
        }
        return;
      }

      Light = 0f;
      overlay = 0f;
      Bolt = null;

      untilStrike -= dt;

      if (s.warning && !rumbling && untilStrike <= WarningFrames)
      {
        StartRumble();
      }

      if (rumbling)
      {
        warningLeft = Math.Max(0f, untilStrike);
        float t = 1f - warningLeft / WarningFrames;
        SetRumble(0.15f + 0.55f * t * t);
      }

      if (untilStrike <= 0f)
      {
        Strike(s);
        float mean = s.interval * 60f;
        untilStrike = Calc.Random.Range(mean * 0.5f, mean);
      }
    }

    /// <summary>
    /// Un coup de foudre : un a trois eclairs serres, comme les vrais - et comme le
    /// fond du jeu, qui fait deja eclair, noir, eclair - puis la nuit qui retombe.
    /// Un sur cinq est un gros : plus long, plus fort, et l'ecran tremble.
    /// </summary>
    private void Strike(TFModFortRiseVariantStormSettings s)
    {
      StopRumble();

      bool big = Calc.Random.Next(5) == 0;
      int flash = big ? (int)(s.flash * 1.5f) : s.flash;
      int pulses = big ? 3 : 1 + Calc.Random.Next(2);

      Pulse(flash, 1f, true);
      if (pulses >= 2)
      {
        Gap(3 + Calc.Random.Next(4), 0.12f);
        Pulse(Math.Max(2, flash / 2), 0.85f, true);
      }
      if (pulses >= 3)
      {
        Gap(4 + Calc.Random.Next(5), 0.06f);
        Pulse(Math.Max(2, flash / 3), 0.7f, false);
      }

      for (int i = 1; i <= s.afterglow; i++)
      {
        float t = 1f - i / (float)s.afterglow;
        timeline.Enqueue(new Frame { Light = 0.6f * t * t });
      }

      float x = Calc.Random.Range(20f, 280f);
      Bolt = MakeBolt(x);

      try
      {
        if (big)
        {
          Sounds.sfx_cataclysmLightning.Play(x, 1f);
          Level.ScreenShake(10);
        }
        else
        {
          Sounds.env_lightning.Play(x, 1f);
        }
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] tonnerre : " + e.Message);
      }
    }

    private void Pulse(int frames, float light, bool bolt)
    {
      for (int i = 0; i < frames; i++)
      {
        // Le voile blanc ne dure que les trois premieres images : un claquement.
        float white = i < 3 ? 0.35f * light * (1f - i / 3f) : 0f;
        timeline.Enqueue(new Frame { Light = light, Overlay = white, Bolt = bolt });
      }
    }

    private void Gap(int frames, float light)
    {
      for (int i = 0; i < frames; i++)
      {
        timeline.Enqueue(new Frame { Light = light, Bolt = true });
      }
    }

    /// <summary>
    /// Une ligne brisee qui descend du haut de l'ecran, avec une ou deux branches.
    /// Dessinee derriere les murs (<see cref="StormBolt"/>) : elle tombe dans le ciel.
    /// </summary>
    private static List<Vector2[]> MakeBolt(float x)
    {
      var strokes = new List<Vector2[]>();
      var main = new List<Vector2> { new Vector2(x, -4f) };
      float floor = Calc.Random.Range(110f, 90f);
      var p = main[0];
      while (p.Y < floor)
      {
        p += new Vector2(Calc.Random.Range(-7f, 14f), Calc.Random.Range(7f, 7f));
        main.Add(p);
      }
      strokes.Add(main.ToArray());

      int branches = 1 + Calc.Random.Next(2);
      for (int b = 0; b < branches; b++)
      {
        int from = 2 + Calc.Random.Next(Math.Max(1, main.Count - 5));
        if (from >= main.Count)
        {
          continue;
        }
        float side = Calc.Random.Choose(-1f, 1f);
        var branch = new List<Vector2> { main[from] };
        var q = main[from];
        int len = 3 + Calc.Random.Next(3);
        for (int i = 0; i < len; i++)
        {
          q += new Vector2(side * Calc.Random.Range(4f, 6f), Calc.Random.Range(5f, 5f));
          branch.Add(q);
        }
        strokes.Add(branch.ToArray());
      }
      return strokes;
    }

    // Monocle : Range(min, amplitude), pas (min, max).
    private Vector3 NewDrop(float y)
    {
      // x, y, vitesse. La largeur couvre un niveau Wider (420) et le vent qui pousse.
      return new Vector3(Calc.Random.Range(-80f, 520f), y, Calc.Random.Range(5f, 3f));
    }

    private void UpdateRain(float dt)
    {
      if (!TFModFortRiseVariantStormModule.Settings.rain)
      {
        return;
      }

      for (int i = 0; i < drops.Count; i++)
      {
        Vector3 d = drops[i];
        d.X += wind * dt;
        d.Y += d.Z * dt;
        if (d.Y > 250f)
        {
          d = NewDrop(Calc.Random.Range(-30f, 25f));
        }
        drops[i] = d;
      }
    }

    public override void Render()
    {
      Vector2 cam = Level.Camera.Position;

      if (TFModFortRiseVariantStormModule.Settings.rain)
      {
        Color c = new Color(150, 170, 225) * 0.55f;
        foreach (Vector3 d in drops)
        {
          Vector2 top = new Vector2(d.X, d.Y) + cam;
          Vector2 tail = top - new Vector2(wind, d.Z) * 0.9f;
          Draw.Line(tail, top, c);
        }
      }

      if (overlay > 0f)
      {
        Draw.Rect(cam.X - 60f, cam.Y - 20f, 440f, 280f, Color.White * overlay);
      }
    }

    // ---- Le grondement qui annonce la foudre ----------------------------------

    private void StartRumble()
    {
      try
      {
        Sounds.en_finalbossRumble.Play(160f, 0.15f);
        rumbling = true;
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] grondement : " + e.Message);
      }
    }

    private void SetRumble(float volume)
    {
      try
      {
        Sounds.en_finalbossRumble.SetVolume(volume);
      }
      catch (Exception)
      {
        // Pas de grondement : l'eclair tombe quand meme.
      }
    }

    internal void StopRumble()
    {
      if (!rumbling)
      {
        return;
      }

      rumbling = false;
      try
      {
        Sounds.en_finalbossRumble.Stop(true);
      }
      catch (Exception e)
      {
        Logger.Info("[Storm] fin du grondement : " + e.Message);
      }
    }
  }

  /// <summary>
  /// Le trait de foudre. Sur la couche du decor de fond (-3), tout au fond : les murs
  /// du fond passent devant, il tombe dans le ciel, derriere la tour.
  /// </summary>
  internal class StormBolt : LevelEntity
  {
    private readonly StormSky sky;

    public StormBolt(StormSky sky) : base(Vector2.Zero)
    {
      this.sky = sky;
      LayerIndex = -3;
      Depth = 1000000;
      ScreenWrap = false;
    }

    public override void Render()
    {
      List<Vector2[]> bolt = sky.Bolt;
      if (bolt == null)
      {
        return;
      }

      Vector2 cam = Level.Camera.Position;
      Color glow = new Color(120, 150, 255) * 0.6f;
      for (int s = 0; s < bolt.Count; s++)
      {
        Vector2[] pts = bolt[s];
        Color core = s == 0 ? Color.White : new Color(220, 230, 255);
        for (int i = 1; i < pts.Length; i++)
        {
          Vector2 a = pts[i - 1] + cam;
          Vector2 b = pts[i] + cam;
          if (s == 0)
          {
            Draw.Line(a + Vector2.UnitX, b + Vector2.UnitX, glow);
            Draw.Line(a - Vector2.UnitX, b - Vector2.UnitX, glow);
          }
          Draw.Line(a, b, core);
        }
      }
    }
  }
}
