using FortRise;

namespace TFModFortRiseVariantStorm
{
  public class TFModFortRiseVariantStormSettings : ModuleSettings
  {
    public override void Create(ISettingsCreate settings)
    {
      settings.CreateOnOff("Variant activated even \n\nwhen variant is not selected", activated, (x) => activated = x);
      settings.CreateNumber("Seconds between lightnings", interval, (x) => interval = x, 1, 10);
      settings.CreateNumber("Flash length (frames)", flash, (x) => flash = x, 2, 20);
      settings.CreateNumber("Afterglow (frames)", afterglow, (x) => afterglow = x, 0, 60);
      settings.CreateNumber("Archer light (pixels)", archerLight, (x) => archerLight = x, 0, 40);
      settings.CreateOnOff("Glowing arrows", glowingArrows, (x) => glowingArrows = x);
      settings.CreateOnOff("Thunder warning", warning, (x) => warning = x);
      settings.CreateOnOff("Rain", rain, (x) => rain = x);
      settings.CreateOnOff("Torches and lanterns", torches, (x) => torches = x);
      settings.CreateOnOff("Dark background", darkBackground, (x) => darkBackground = x);
    }

    public bool activated { get; set; } = false;

    // Temps MOYEN entre deux eclairs : le vrai tire au hasard entre la moitie et une
    // fois et demie, pour qu'on ne puisse pas compter.
    public int interval { get; set; } = 3;

    // Six images : la duree d'un eclair de fond du jeu (LightningFlashLayer).
    public int flash { get; set; } = 6;

    // Retour au noir apres le dernier eclair. A zero, la nuit retombe d'un coup.
    public int afterglow { get; set; } = 20;

    // Zero : on ne se voit meme pas soi-meme. C'est le principe.
    public int archerLight { get; set; } = 0;

    public bool glowingArrows { get; set; } = false;

    // Un grondement sourd juste avant l'eclair : le temps de lever les yeux.
    public bool warning { get; set; } = true;

    public bool rain { get; set; } = true;

    // Un soir d'orage, les torches sont soufflees.
    public bool torches { get; set; } = false;

    public bool darkBackground { get; set; } = true;
  }
}
