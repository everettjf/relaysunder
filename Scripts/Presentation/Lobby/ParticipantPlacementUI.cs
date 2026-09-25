// ParticipantPlacementUI.cs — 编辑出生位置并同步席位颜色。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：SetupParticipantPlacement、SwapPlacementSelection、RefreshParticipantPlacementColors、ShowParticipantPlacement。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System.Linq;

namespace SignalFront;
// 本分文件负责：编辑出生位置并同步席位颜色；与同名 partial 类型共享状态。
public partial class Main
{
    private AcceptDialog participantPlacementDialog=null!;
    private readonly int[] participantColors=Enumerable.Range(0,6).ToArray();
    private readonly int[] participantSpawns=Enumerable.Range(0,6).ToArray();
    private readonly OptionButton[] participantColorFields=new OptionButton[6],participantSpawnFields=new OptionButton[6];
    private readonly HBoxContainer[] participantPlacementRows=new HBoxContainer[6];
    private void SetupParticipantPlacement()
    {
        participantPlacementDialog=new AcceptDialog{Title=Loc.T("Colors and starting positions"),Size=new(650,440),Exclusive=true,Theme=CreateDialogTheme()};
        participantLobby.AddChild(participantPlacementDialog);AlignDialogActions(participantPlacementDialog);var form=new VBoxContainer();participantPlacementDialog.AddChild(form);
        var header=new HBoxContainer();form.AddChild(header);
        foreach(var title in new[]{"Seat","Color","Starting position"})header.AddChild(new Label{Text=title,CustomMinimumSize=new(180,28),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill});
        for(int id=0;id<6;id++)
        {
            int owner=id;var row=new HBoxContainer();participantPlacementRows[id]=row;form.AddChild(row);
            row.AddChild(new Label{Text=(id+1).ToString(),CustomMinimumSize=new(180,34),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill});
            var color=LobbyChoice(new[]{"Cyan","Coral","Green","Violet","Gold","Blue"},180);
            var spawn=LobbyChoice(new[]{"1","2","3","4","5","6"},180);
            participantColorFields[id]=color;participantSpawnFields[id]=spawn;row.AddChild(color);row.AddChild(spawn);
            color.ItemSelected+=_=>SwapPlacementSelection(participantColorFields,owner);
            spawn.ItemSelected+=_=>SwapPlacementSelection(participantSpawnFields,owner);
        }
        form.AddChild(new Label{Text="Occupied choices swap seats. Starting slots are numbered around the map. Reducing the player count may reset starting positions.",AutowrapMode=TextServer.AutowrapMode.WordSmart,CustomMinimumSize=new(580,64)});
        participantPlacementDialog.Confirmed+=()=>
        {
            for(int i=0;i<participantCount.Selected+2;i++){participantColors[i]=participantColorFields[i].Selected;participantSpawns[i]=participantSpawnFields[i].Selected;}
            RefreshParticipantPlacementColors();RefreshParticipantSpawnPreview();
        };
        BindParticipantForm(participantPlacementDialog);
    }
    private void SwapPlacementSelection(OptionButton[] fields,int owner)
    {
        int count=participantCount.Selected+2,chosen=fields[owner].Selected;
        int other=Enumerable.Range(0,count).FirstOrDefault(i=>i!=owner&&fields[i].Selected==chosen,-1);
        int previous=fields[owner].GetMeta("previous").AsInt32();fields[owner].SetMeta("previous",chosen);
        if(other<0)return;
        fields[other].Select(previous);fields[other].SetMeta("previous",previous);
    }
    private void RefreshParticipantPlacementColors()
    {
        for(int i=0;i<6;i++)
            ((Label)participantRows[i].Box.GetChild(0)).Modulate=new Color(ParticipantColors[participantColors[i]]);
    }
    private void ShowParticipantPlacement()
    {
        int count=participantCount.Selected+2;
        for(int i=0;i<6;i++)
        {
            participantPlacementRows[i].Visible=i<count;
            participantColorFields[i].Select(participantColors[i]);participantSpawnFields[i].Select(participantSpawns[i]);
            participantColorFields[i].SetMeta("previous",participantColors[i]);participantSpawnFields[i].SetMeta("previous",participantSpawns[i]);
            for(int slot=0;slot<6;slot++)participantSpawnFields[i].SetItemDisabled(slot,slot>=count);
        }
        participantPlacementDialog.Title=Loc.T("Colors and starting positions");
        participantPlacementDialog.GetOkButton().Text=Loc.T("Apply positions");participantPlacementDialog.PopupCentered();
    }
}
