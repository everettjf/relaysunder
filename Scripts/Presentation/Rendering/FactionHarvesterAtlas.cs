using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
public partial class Main
{
    private sealed record HarvesterAtlas(Texture2D Body,int Directions,int Columns,int Frame,float LogicalSize);
    private readonly Dictionary<Faction,HarvesterAtlas> factionHarvesterAtlases=new();
    private void LoadFactionHarvesterAtlases()
    {
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Harvester/";
            using var document=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
            var root=document.RootElement;
            int count=root.GetProperty("directions").GetInt32(),columns=root.GetProperty("columns").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
            var texture=GD.Load<Texture2D>(path+"body-atlas-v1.png");
            float size=root.GetProperty("logicalFrameSize").GetSingle();
            if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||!float.IsFinite(size)||size<=0||texture==null||
                texture.GetSize()!=new Vector2(columns*pixels,(count+columns-1)/columns*pixels))
                throw new InvalidOperationException($"Invalid harvester atlas: {faction}");
            factionHarvesterAtlases[faction]=new(texture,count,columns,pixels,size);
        }
    }
    private bool DrawFactionHarvester(Unit unit,Vector2 position,Color owner)
    {
        if(!factionHarvesterAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        int frame=TankDirectionIndex(unit.Facing,atlas.Directions);
        DrawTextureRectRegion(atlas.Body,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame));
        var heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float scale=atlas.LogicalSize/6.8f;
        // The camera compresses model height by cos(asin(.57)); match the atlas projection.
        Vector2 P(float x,float y,float z)=>position+TankArtPoint(heading,x*scale/Mathf.Sqrt(2),y*scale/Mathf.Sqrt(2),z*scale*Mathf.Sqrt(1-.57f*.57f));
        for(int side=-1;side<=1;side+=2)
            DrawLine(P(-1.3f,side*.75f,1.23f),P(-.95f,side*.75f,1.23f),owner,1.7f,true);
        int pieces=Mathf.CeilToInt(8*Mathf.Clamp(unit.Cargo/160f,0,1));
        for(int i=0;i<pieces;i++)
        {
            float x=-1.22f+(i%4)*.34f,y=-.25f+(i/4)*.5f;
            var center=P(x,y,1.48f);
            var a=center+new Vector2(-1.5f,0);var b=center+new Vector2(0,-2);
            var c=center+new Vector2(1.5f,0);var d=center+new Vector2(0,1);
            DrawColoredPolygon(new[]{a,b,c,d},new Color("d8b766"));
            DrawLine(b,d,new Color("8a682d"),.7f,true);
        }
        float age=sim.Time-unit.LastVisualHarvestAt;
        if(age>=0&&age<.8f&&unit.Action=="harvest"&&unit.Path.Count==0)
        {
            float fade=1-age/.8f,phase=age*Mathf.Tau*3;
            if(unit.Faction==Faction.Bastion)
            {
                for(int side=-1;side<=1;side+=2)for(int tooth=0;tooth<3;tooth++)
                {
                    float angle=phase+tooth*Mathf.Tau/3;
                    DrawLine(P(1.88f,side*.57f,.52f),P(1.88f,side*.57f+Mathf.Cos(angle)*.27f,.52f+Mathf.Sin(angle)*.27f),new Color(1,.7f,.23f,fade),1,true);
                }
            }
            else if(unit.Faction==Faction.Veil)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float travel=(age*3)%1;
                    var point=P(2.04f-travel*.38f,side*.44f,.65f);
                    DrawLine(point,point+new Vector2(0,-2),new Color(.6f,.9f,1,fade),1.5f,true);
                }
            }
            else
            {
                for(int node=0;node<3;node++)
                {
                    float angle=phase+node*Mathf.Tau/3;
                    DrawCachedDot(P(1.61f,Mathf.Cos(angle)*.36f,.72f+Mathf.Sin(angle)*.36f),1.3f,new Color(.75f,.6f,1,fade));
                }
            }
        }
        float deliveryAge=sim.Time-unit.LastVisualDeliveryAt;
        if(deliveryAge>=0&&deliveryAge<.7f)
        {
            float fade=1-deliveryAge/.7f;
            var start=P(-1.62f,0,1.15f);var end=start+new Vector2(0,-5-deliveryAge*8);
            DrawLine(start,end,new Color(.95f,.8f,.36f,fade),1.5f,true);
            DrawLine(end,end+new Vector2(-2,3),new Color(.95f,.8f,.36f,fade),1,true);
            DrawLine(end,end+new Vector2(2,3),new Color(.95f,.8f,.36f,fade),1,true);
        }
        return true;
    }
    private bool FactionHarvesterHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Harvester||!factionHarvesterAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        var local=(point-UnitScreen(unit))/camera.Zoom+Vector2.One*atlas.LogicalSize*.5f;
        if(local.X<0||local.Y<0||local.X>=atlas.LogicalSize||local.Y>=atlas.LogicalSize)return false;
        if(!buildingHitImages.TryGetValue(atlas.Body,out var mask))buildingHitImages[atlas.Body]=mask=atlas.Body.GetImage();
        int frame=TankDirectionIndex(unit.Facing,atlas.Directions);
        var pixel=local/atlas.LogicalSize*atlas.Frame+new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame;
        return mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=.15f;
    }
}
