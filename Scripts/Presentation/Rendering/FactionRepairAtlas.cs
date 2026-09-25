using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
public partial class Main
{
    private sealed record RepairAtlas(Texture2D Body,int Directions,int Columns,int Frame,float LogicalSize);
    private readonly Dictionary<Faction,RepairAtlas> factionRepairAtlases=new();
    private void LoadFactionRepairAtlases()
    {
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Medic/";
            using var document=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
            var root=document.RootElement;
            int count=root.GetProperty("directions").GetInt32(),columns=root.GetProperty("columns").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
            var texture=GD.Load<Texture2D>(path+"body-atlas-v1.png");
            float size=root.GetProperty("logicalFrameSize").GetSingle();
            if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||!float.IsFinite(size)||size<=0||texture==null||
                texture.GetSize()!=new Vector2(columns*pixels,(count+columns-1)/columns*pixels))
                throw new InvalidOperationException($"Invalid repair atlas: {faction}");
            factionRepairAtlases[faction]=new(texture,count,columns,pixels,size);
        }
    }
    private bool DrawFactionRepair(Unit unit,Vector2 position,Color owner)
    {
        if(!factionRepairAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        int frame=TankDirectionIndex(unit.Facing,atlas.Directions);
        DrawTextureRectRegion(atlas.Body,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame));
        var heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float scale=atlas.LogicalSize/6.8f;
        // The camera compresses model height by cos(asin(.57)); match the atlas projection.
        Vector2 P(float x,float y,float z)=>position+TankArtPoint(heading,x*scale/Mathf.Sqrt(2),y*scale/Mathf.Sqrt(2),z*scale*Mathf.Sqrt(1-.57f*.57f));
        for(int side=-1;side<=1;side+=2)
            DrawLine(P(-.9f,side*.64f,.72f),P(-.25f,side*.64f,.72f),owner,1.7f,true);
        float age=sim.Time-unit.LastVisualRepairAt;
        if(age>=0&&age<.5f)
        {
            float fade=1-age/.5f;
            if(unit.Faction==Faction.Bastion)
            {
                var tool=P(.62f,.42f,1.32f);
                for(int ray=0;ray<3;ray++)
                {
                    var direction=Vector2.FromAngle(ray*Mathf.Tau/3+age*8);
                    DrawLine(tool+direction*1.2f,tool+direction*(2+age*7),new Color(1,.72f,.25f,fade),1,true);
                }
            }
            else if(unit.Faction==Faction.Veil)
            {
                float sweep=Mathf.Sin(age*Mathf.Tau*2)*.19f;
                DrawLine(P(.61f,-.2f,1.27f+sweep),P(.61f,.2f,1.27f+sweep),new Color(.3f,.87f,1,fade),2,true);
            }
            else
            {
                float phase=age*Mathf.Tau*2;
                for(int node=0;node<2;node++)
                {
                    float angle=phase+node*Mathf.Pi;
                    var point=P(-.55f+Mathf.Cos(angle)*.52f,Mathf.Sin(angle)*.52f,1.35f);
                    DrawCircle(point,1.5f,new Color(.8f,.6f,1,fade));
                }
            }
        }
        return true;
    }
    private bool FactionRepairHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Medic||!factionRepairAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        var local=(point-UnitScreen(unit))/camera.Zoom+Vector2.One*atlas.LogicalSize*.5f;
        if(local.X<0||local.Y<0||local.X>=atlas.LogicalSize||local.Y>=atlas.LogicalSize)return false;
        if(!buildingHitImages.TryGetValue(atlas.Body,out var mask))buildingHitImages[atlas.Body]=mask=atlas.Body.GetImage();
        int frame=TankDirectionIndex(unit.Facing,atlas.Directions);
        var pixel=local/atlas.LogicalSize*atlas.Frame+new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame;
        return mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=.15f;
    }
}
