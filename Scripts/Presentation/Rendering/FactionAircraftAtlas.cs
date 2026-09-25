using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;

public partial class Main
{
    private sealed record AircraftAtlas(Texture2D Body,int Directions,int Columns,int Frame,float LogicalSize);
    private readonly Dictionary<Faction,AircraftAtlas> factionAircraftAtlases=new();
    // Units whose art is a single rendered body are keyed by kind as well as faction, unlike the
    // Hornet's layered set: strike aircraft, the transport and scout drones in the air, the missile
    // carrier on the ground and the frigate at sea. The art stays optional here, so a pair with no
    // atlas keeps its procedural drawing, which is also what --legacy-aircraft-art selects.
    private static readonly Kind[] RenderedBodies={Kind.Skyhammer,Kind.Marauder,Kind.Lifter,Kind.Wisp,Kind.Kestrel,Kind.Atlas,Kind.Tidebreaker,Kind.Infantry,Kind.Rocket,Kind.PrismTank};
    private readonly Dictionary<(Faction Faction,Kind Kind),AircraftAtlas> factionRenderedBodies=new();
    private bool factionAircraftAtlasEnabled=!OS.GetCmdlineUserArgs().Contains("--legacy-aircraft-art");
    private long aircraftArtDrawCount;
    private Texture2D? aircraftLightTexture;
    private Texture2D AircraftLightTexture()
    {
        if(aircraftLightTexture!=null)return aircraftLightTexture;
        using var pixels=Image.CreateEmpty(32,32,false,Image.Format.Rgba8);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
        {
            float radius=new Vector2(x-15.5f,y-15.5f).Length()/15;
            float alpha=1-Mathf.SmoothStep(.55f,1,radius);
            pixels.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        pixels.GenerateMipmaps();return aircraftLightTexture=ImageTexture.CreateFromImage(pixels);
    }
    private readonly Vector2[] aircraftStripeLines=new Vector2[4],aircraftRotorLines=new Vector2[8],aircraftPlumeLines=new Vector2[4];
    private void LoadFactionAircraftAtlases()
    {
        if(!factionAircraftAtlasEnabled&&!OS.GetCmdlineUserArgs().Contains("--faction-aircraft-audit"))return;
        foreach(var faction in Factions.Playable)
        {
            string path=$"res://Assets/Factions/{faction}/Hornet/";
            using var document=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
            var root=document.RootElement;int count=root.GetProperty("directions").GetInt32();
            int columns=root.GetProperty("columns").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
            var texture=GD.Load<Texture2D>(path+"body-atlas-v1.png");
            if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||texture==null||
                texture.GetSize()!=new Vector2(columns*pixels,(count+columns-1)/columns*pixels))
                throw new InvalidOperationException($"Invalid aircraft atlas: {faction}");
            factionAircraftAtlases[faction]=new(texture,count,columns,pixels,root.GetProperty("logicalFrameSize").GetSingle());
        }
        // Rendered strike and transport bodies are loaded after the Hornet set that every audit measures.
        foreach(var faction in Factions.Playable)
        foreach(var kind in RenderedBodies)
            if(FactionRoster.Get(faction,kind).Available&&LoadBodyAtlas(faction,kind) is {} strike)factionRenderedBodies[(faction,kind)]=strike;
    }
    // Returns null when this faction and kind has no rendered body yet, so a partially rendered set
    // degrades to the procedural drawing instead of refusing to start. A present but malformed atlas
    // still throws: a half-written file must not pass silently as "no art".
    private AircraftAtlas? LoadBodyAtlas(Faction faction,Kind kind)
    {
        string path=$"res://Assets/Factions/{faction}/{kind}/";
        if(!FileAccess.FileExists(path+"atlas-v1.json"))return null;
        using var document=JsonDocument.Parse(FileAccess.GetFileAsString(path+"atlas-v1.json"));
        var root=document.RootElement;int count=root.GetProperty("directions").GetInt32();
        int columns=root.GetProperty("columns").GetInt32(),pixels=root.GetProperty("framePixels").GetInt32();
        var texture=GD.Load<Texture2D>(path+"body-atlas-v1.png");
        if(root.GetProperty("version").GetInt32()!=1||count<4||columns<=0||pixels<=0||texture==null||
            texture.GetSize()!=new Vector2(columns*pixels,(count+columns-1)/columns*pixels))
            throw new InvalidOperationException($"Invalid {kind} atlas: {faction}");
        return new(texture,count,columns,pixels,root.GetProperty("logicalFrameSize").GetSingle());
    }
    // Rendered body plus the same owner stripe the Hornet carries. The rotating overlays stay
    // Hornet-specific: these atlases bake their own rotor discs and wing geometry, so drawing a second
    // set of blades on top would double the moving parts instead of animating them. Used for air,
    // ground and naval bodies alike, which is why it takes the screen position rather than deriving it.
    private bool DrawRenderedBody(Unit unit,Vector2 position,Color owner)
    {
        if(!factionAircraftAtlasEnabled||!factionRenderedBodies.TryGetValue((unit.Faction,unit.Kind),out var atlas))return false;
        aircraftArtDrawCount++;
        bool infantry=unit.Kind is Kind.Infantry or Kind.Rocket;
        if(infantry&&unit.Path.Count>0)position.Y-=MathF.Abs(MathF.Sin(sim.Time*10+unit.Id))*1.1f;
        var heading=unit.Facing.Normalized();if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        int frame=TankDirectionIndex(heading,atlas.Directions);
        DrawTextureRectRegion(atlas.Body,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame));
        if(infantry){DrawLine(position+new Vector2(-3,-15),position+new Vector2(3,-15),owner,1.4f,true);return true;}
        heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float artScale=atlas.LogicalSize/80;
        Vector2 P(float x,float y,float z=0)=>position+TankArtPoint(heading,x,y,z)*artScale;
        for(int side=0;side<2;side++)
        {
            aircraftStripeLines[side*2]=P(-3,(side*2-1)*4,4);
            aircraftStripeLines[side*2+1]=P(2,(side*2-1)*4,4);
        }
        DrawMultiline(aircraftStripeLines,owner,1.7f,false);
        return true;
    }
    private Vector2 AircraftMuzzleOffset(Vector2 heading,Faction faction)
    {
        var atlas=factionAircraftAtlases[faction];
        var facing=Vector2.FromAngle(TankDirectionIndex(heading,atlas.Directions)*Mathf.Tau/atlas.Directions);
        return TankArtPoint(facing,16,0)*(atlas.LogicalSize/80);
    }
    private bool DrawFactionAircraft(Unit unit,Vector2 position,Color owner)
    {
        if(!factionAircraftAtlasEnabled||!factionAircraftAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        aircraftArtDrawCount++;
        var heading=unit.Facing.Normalized();if(heading.LengthSquared()<.001f)heading=Vector2.Right;
        int frame=TankDirectionIndex(heading,atlas.Directions);
        DrawTextureRectRegion(atlas.Body,new Rect2(position-Vector2.One*atlas.LogicalSize*.5f,Vector2.One*atlas.LogicalSize),
            new Rect2(new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame,Vector2.One*atlas.Frame));
        // Dynamic attachments must use the same quantized pose and scale as the rendered body.
        heading=Vector2.FromAngle(frame*Mathf.Tau/atlas.Directions);
        float artScale=atlas.LogicalSize/80;
        Vector2 P(float x,float y,float z=0)=>position+TankArtPoint(heading,x,y,z)*artScale;
        for(int side=0;side<2;side++)
        {
            aircraftStripeLines[side*2]=P(-3,(side*2-1)*4,4);
            aircraftStripeLines[side*2+1]=P(2,(side*2-1)*4,4);
        }
        DrawMultiline(aircraftStripeLines,owner,1.7f,false);
        if(unit.Faction==Faction.Bastion)
        {
            float spin=sim.Time*25+unit.Id;
            for(int side=-1;side<=1;side+=2)
            for(int blade=0;blade<2;blade++)
            {
                var d=Vector2.FromAngle(spin+blade*Mathf.Pi/2)*4.3f;
                int segment=(side+1)*2+blade*2;
                aircraftRotorLines[segment]=P(-d.X,side*9.82f-d.Y,3);
                aircraftRotorLines[segment+1]=P(d.X,side*9.82f+d.Y,3);
            }
            DrawMultiline(aircraftRotorLines,new Color(.67f,.76f,.79f,.6f),1,false);
        }
        else if(unit.Faction==Faction.Veil)
        {
            float plume=unit.Path.Count>0?5:2;
            for(int side=0;side<2;side++)
            {
                aircraftPlumeLines[side*2]=P(-14,(side*2-1)*3.91f,1);
                aircraftPlumeLines[side*2+1]=P(-14-plume,(side*2-1)*3.91f,1);
            }
            DrawMultiline(aircraftPlumeLines,new Color(.35f,.8f,1,.45f+.2f*Mathf.Sin(sim.Time*19+unit.Id)),2,false);
        }
        else
        {
            float phase=sim.Time*2+unit.Id;
            var d=Vector2.FromAngle(phase)*8.24f;
            var glow=AircraftLightTexture();
            DrawTextureRect(glow,new Rect2(P(-1.25f+d.X,d.Y,2)-Vector2.One*1.8f,Vector2.One*3.6f),false,new Color(.45f,.85f,1,.8f));
            DrawTextureRect(glow,new Rect2(P(-1.25f-d.X,-d.Y,2)-Vector2.One*1.8f,Vector2.One*3.6f),false,new Color(.45f,.85f,1,.5f));
        }
        return true;
    }
    private bool FactionAircraftHit(Unit unit,Vector2 point)
    {
        if(unit.Kind!=Kind.Hornet||!factionAircraftAtlasEnabled||!factionAircraftAtlases.TryGetValue(unit.Faction,out var atlas))return false;
        var local=(point-UnitScreen(unit))/camera.Zoom+Vector2.One*atlas.LogicalSize*.5f;
        if(local.X<0||local.Y<0||local.X>=atlas.LogicalSize||local.Y>=atlas.LogicalSize)return false;
        if(!buildingHitImages.TryGetValue(atlas.Body,out var mask))buildingHitImages[atlas.Body]=mask=atlas.Body.GetImage();
        int frame=TankDirectionIndex(unit.Facing,atlas.Directions);
        var pixel=local/atlas.LogicalSize*atlas.Frame+new Vector2(frame%atlas.Columns,frame/atlas.Columns)*atlas.Frame;
        return mask.GetPixel((int)pixel.X,(int)pixel.Y).A>=.15f;
    }
}
