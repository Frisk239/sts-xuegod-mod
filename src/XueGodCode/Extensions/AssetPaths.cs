using Godot;

namespace XueGod.Extensions;

public static class AssetPaths
{
    public static string ImagePath(this string relative) => $"{MainFile.ResPath}/images/{relative}";
    public static string ScenePath(this string relative) => $"{MainFile.ResPath}/scenes/{relative}";
    public static string CharacterUiPath(this string fileName) => $"{MainFile.ResPath}/images/charui/{fileName}";

    public static string CardImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/card_portraits/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/card_portraits/card.png";
    }

    public static string BigCardImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/card_portraits/big/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/card_portraits/big/card.png";
    }

    public static string PowerImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/powers/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/powers/power.png";
    }

    public static string BigPowerImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/powers/big/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/powers/big/power.png";
    }

    public static string RelicImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/relics/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/relics/relic.png";
    }

    public static string BigRelicImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/relics/big/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/relics/big/relic.png";
    }

    public static string PotionImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/potions/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/potions/potion.png";
    }

    public static string PotionOutlineImagePath(this string fileName)
    {
        var path = $"{MainFile.ResPath}/images/potions/outline/{fileName}";
        return ResourceLoader.Exists(path) ? path : $"{MainFile.ResPath}/images/potions/outline/potion.png";
    }
}
