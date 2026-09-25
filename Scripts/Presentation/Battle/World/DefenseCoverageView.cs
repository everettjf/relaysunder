using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
namespace SignalFront;
public partial class Main
{
    private Simulation? coverageSimulation;
    private Vector2 coverageOrigin;
    private Kind coverageKind;
    private float coverageAt=-1;
    private (Vector2I Cell,bool Clear)[] coverageCells=Array.Empty<(Vector2I,bool)>();
    private Vector2[] coverageVertices=Array.Empty<Vector2>();
    private Color[] coverageColors=Array.Empty<Color>();
    private int[] coverageIndices=Array.Empty<int>();
    private bool showDefenseCoverage,defenseCoverageActive;
    private void DrawDefenseCoverage()
    {
        showDefenseCoverage=false;
        var building=SelectedBuilding();Kind kind;Vector2 origin;bool active;
        if(placing is Kind.Turret or Kind.PhotonArray)
        {
            if(!LabelArea.HasPoint(mouse)||MinimapPanel.HasPoint(mouse)||TopHudContains(mouse)||supportButton?.Visible==true&&supportButton.GetGlobalRect().HasPoint(mouse))return;
            kind=placing.Value;origin=Simulation.Cell(Unproject(mouse));active=true;
        }
        else if(placing==null&&building!=null&&building.Kind is Kind.Turret or Kind.PhotonArray)
        {
            kind=building.Kind;origin=building.Position;
            active=building.Ready&&building.DisabledUntil<=sim.Time&&(kind!=Kind.PhotonArray||sim.Efficiency(LocalOwner)>=1);
        }
        else return;
        if(coverageSimulation!=sim||coverageKind!=kind||coverageOrigin!=origin||sim.Time<coverageAt||sim.Time>=coverageAt+.25f)
        {
            coverageSimulation=sim;coverageKind=kind;coverageOrigin=origin;coverageAt=sim.Time;
            coverageCells=sim.DefenseCoverage(LocalOwner,kind,origin);
            coverageVertices=new Vector2[coverageCells.Length*4];coverageColors=new Color[coverageVertices.Length];
            coverageIndices=Enumerable.Range(0,coverageCells.Length).SelectMany(i=>new[]{4*i,4*i+1,4*i+2,4*i,4*i+2,4*i+3}).ToArray();
        }
        for(int i=0;i<coverageCells.Length;i++)
        {
            var p=Project(coverageCells[i].Cell);int index=i*4;
            coverageVertices[index]=p+new Vector2(0,-11);coverageVertices[index+1]=p+new Vector2(19,0);
            coverageVertices[index+2]=p+new Vector2(0,11);coverageVertices[index+3]=p+new Vector2(-19,0);
            var tint=coverageCells[i].Clear?new Color(active?cyan:muted,.13f):new Color(new Color("e7b967"),.19f);
            for(int c=0;c<4;c++)coverageColors[index+c]=tint;
        }
        if(coverageIndices.Length>0)RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),coverageIndices,coverageVertices,coverageColors);
        showDefenseCoverage=coverageCells.Length>0;defenseCoverageActive=active;
    }
    private void DrawDefenseCoverageLegend()
    {
        if(!showDefenseCoverage)return;
        var box=new Rect2(new Vector2(14,100),new Vector2(248,44));
        DrawRect(box,new Color(.04f,.055f,.08f,.94f));
        DrawString(font,box.Position+new Vector2(8,16),defenseCoverageActive?"GROUND COVERAGE / estimate":"INACTIVE / coverage estimate",HorizontalAlignment.Left,-1,11,muted);
        DrawString(font,box.Position+new Vector2(8,33),defenseCoverageActive?"Blue: clear / Amber: terrain blocked":"Gray: clear / Amber: terrain blocked",HorizontalAlignment.Left,-1,11,muted);
    }
}
