using Godot;
using System.Collections.Generic;
namespace SignalFront;

public partial class Main
{
    // Presentation is addressed through roster ArtId, independent of owner colour/controller.
    private readonly Dictionary<string,Texture2D> factionBuildingArt=new();
    private void LoadFactionArt()
    {
        foreach(var faction in Factions.Playable)
        foreach(var asset in new[]{(Kind.Base,"command-core-v1"),(Kind.Factory,"vehicle-factory-v1")})
            factionBuildingArt[FactionRoster.Get(faction,asset.Item1).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{faction}/{asset.Item2}.png");
        // Structure bodies rendered by the offline pipeline. They are addressed the same way as the
        // painted headquarters, so switching a kind from procedural to rendered changes only this list.
        foreach(var faction in Factions.Playable)
        foreach(var asset in new[]{(Kind.Aegis,"Aegis","aegis-v1"),(Kind.Sentinel,"Sentinel","sentinel-v1"),
            (Kind.PhotonArray,"PhotonArray","photonarray-v1"),(Kind.Shipyard,"Shipyard","shipyard-v1")})
            factionBuildingArt[FactionRoster.Get(faction,asset.Item1).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{faction}/{asset.Item2}/{asset.Item3}.png");
        // Faction-exclusive technology is loaded only for its owner, matching the painted superweapons:
        // Content gates each of these behind Owner, so the other factions never draw them.
        foreach(var asset in new[]{(Faction.Bastion,Kind.StormConduit,"storm-conduit-v1"),
            (Faction.Veil,Kind.MissileSilo,"missile-silo-v1"),(Faction.Resonance,Kind.SignalSpire,"signal-spire-v1")})
            factionBuildingArt[FactionRoster.Get(asset.Item1,asset.Item2).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{asset.Item1}/{asset.Item3}.png");
        foreach(var asset in new[]{(Faction.Veil,Kind.ChronoChamber,"ChronoChamber","chronochamber-v1"),
            (Faction.Bastion,Kind.FieldEmitter,"FieldEmitter","fieldemitter-v1")})
            factionBuildingArt[FactionRoster.Get(asset.Item1,asset.Item2).ArtId]=
                GD.Load<Texture2D>($"res://Assets/Factions/{asset.Item1}/{asset.Item3}/{asset.Item4}.png");
    }
    private Texture2D? FactionBuildingTexture(Kind kind,Faction faction)=>
        factionBuildingArt.GetValueOrDefault(FactionRoster.Get(faction,kind).ArtId);
    private void DrawSuperweaponCharge(Vector2 origin,float charge,Color owner,Color energy)
    {
        DrawLine(origin+new Vector2(-17,17),origin+new Vector2(17,17),owner,3,true);
        DrawRect(new Rect2(origin+new Vector2(-17,22),new(34,2)),new Color("23303b"));
        DrawRect(new Rect2(origin+new Vector2(-17,22),new(34*Mathf.Clamp(charge,0,1),2)),energy);
    }
}
