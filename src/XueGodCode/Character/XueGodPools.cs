using BaseLib.Abstracts;
using Godot;
using XueGod.Extensions;

namespace XueGod.Character;

public sealed class XueGodCardPool : CustomCardPoolModel
{
    public override string Title => XueGodCharacter.CharacterId;
    public override string BigEnergyIconPath => "big_energy.png".CharacterUiPath();
    public override string TextEnergyIconPath => "text_energy.png".CharacterUiPath();

    // Warm crimson-gold high-school banner palette
    public override float H => 0.98f;
    public override float S => 0.72f;
    public override float V => 0.85f;

    public override Color DeckEntryCardColor => new(0.88f, 0.28f, 0.30f);
    public override bool IsColorless => false;
}

public sealed class XueGodRelicPool : CustomRelicPoolModel
{
    public override string EnergyColorName => "xuegod";
    public override Color LabOutlineColor => new(0.88f, 0.28f, 0.30f);
}

public sealed class XueGodPotionPool : CustomPotionPoolModel
{
    public override string EnergyColorName => "xuegod";
    public override Color LabOutlineColor => new(0.88f, 0.28f, 0.30f);
}
