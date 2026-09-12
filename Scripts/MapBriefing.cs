using Godot;
namespace SignalFront;
public partial class Main
{
    private Control mapBriefing=null!;
    private Label briefingTitle=null!,briefingDescription=null!,briefingStats=null!;
    private BattlefieldPreview briefingPreview=null!;
    private void SetupMapBriefing()
    {
        ButtonAt(menuQuickPage,"Preview map",new(524,MenuPageTop+22),new(186,34),ShowMapBriefing)
            .TooltipText="Open the battlefield briefing: starting cores, ore, ridges and sea lanes.";
        mapBriefing=new ColorRect{Size=ScreenSize,Color=new Color(0,0,0,.82f),Visible=false};ui.AddChild(mapBriefing);
        var box=Panel(mapBriefing,Vector2.Zero,new(700,600),ink);
        briefingTitle=LabelAt(box,"",new(28,20),new(644,38),26);
        briefingDescription=LabelAt(box,"",new(28,65),new(644,44),13,muted);
        briefingDescription.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        briefingPreview=new BattlefieldPreview{Position=new(28,120),Size=new(644,326),MouseFilter=Control.MouseFilterEnum.Ignore};box.AddChild(briefingPreview);
        briefingStats=LabelAt(box,"",new(28,457),new(644,27),14,cyan);
        LabelAt(box,"Blue: your core   /   Red: enemy core   /   Gold: ore   /   White: relay",new(28,489),new(644,24),13,muted);
        LabelAt(box,"Slate: ridges   /   Deep blue: sea   /   Terrain overview, not live intelligence",new(28,514),new(644,24),12,muted);
        ButtonAt(box,"Back to setup [Esc]",new(28,550),new(644,30),()=>mapBriefing.Visible=false);
    }
    private void ShowMapBriefing()
    {
        if(!menu.Visible||running)return;
        var map=Maps.All[mapChoice.Selected];
        briefingTitle.Text=map.Name.ToUpperInvariant();briefingDescription.Text=map.Description;
        briefingPreview.Map=map;briefingPreview.QueueRedraw();
        float gap=map.PlayerStart!.Value.DistanceTo(map.EnemyStart!.Value);
        briefingStats.Text=$"{map.Width} x {map.Height} tiles  /  Core separation: {gap:0} tiles  /  {(map.Water?.Length>0?"Land + air + sea":"Land + air")}";
        mapBriefing.Visible=true;mapBriefing.MoveToFront();ApplyResponsiveLayout();
    }
}
