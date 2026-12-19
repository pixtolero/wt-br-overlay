namespace WTBrOverlay.App.ViewModels;

public sealed record PlayerRow(string Br, string Actor, string Team, string Unit)
{
    public string TeamLabel => Team switch
    {
        "ally" => "allié",
        "enemy" => "ennemi",
        _ => "inconnu",
    };
}
