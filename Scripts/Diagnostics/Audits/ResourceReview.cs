// ResourceReview.cs — 审阅资源设置与矿藏表现。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：ReviewResources。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;
// 本分文件负责：审阅资源设置与矿藏表现；与同名 partial 类型共享状态。
public partial class Main
{
    private async Task ReviewResources()
    {
        try
        {
            await WaitForWindowMode(Window.ModeEnum.Windowed);GetWindow().Size=new(1600,1000);pauseWhenUnfocused=false;
            if(models.ItemCount==0){AddModelChoice(RulesOnlyModel);models.Select(0);}
            if(startingFunds!=5000)throw new Exception("New-match funding default is not 5000");
            using(var menuShot=await TerrainShot())SaveTerrainShot(menuShot,"resource-menu");
            SetStartingFunds(10000);ShowJev();
            using(var setupShot=await TerrainShot())SaveTerrainShot(setupShot,"resource-jev-setup");jevDialog.Hide();
            if(fundsChoices.Any(c=>StartingFundsOptions[c.Selected]!=10000)||JevIntervals[jevCadence.Selected]!=.2)throw new Exception("Setup options did not synchronize");
            foreach(var style in new[]{TerrainStyle.Basin,TerrainStyle.Snow,TerrainStyle.Ashen})
            {
                int index=Array.FindIndex(Maps.All,m=>m.Style==style);if(index<0)continue;
                mapChoice.Select(index);StartMatch();paused=false;sim.ComputerEnabled=false;
                if(sim.Teams.Any(t=>t.Credits!=10000))throw new Exception("New match ignored the selected starting credits");
                for(int x=0;x<sim.Width;x++)for(int y=0;y<sim.Height;y++)sim.Explored[0,x,y]=true;
                camera.Zoom=1;camera.Offset=Vector2.Zero;
                var target=Project(sim.Ores[0].Position);camera.Zoom=1.6f;camera.Offset=battleCenter-target*camera.Zoom;
                ulong hash=sim.WorldHash();using var frame=await TerrainShot();SaveTerrainShot(frame,"ore-field-"+style);
                if(hash!=sim.WorldHash())throw new Exception("Ore rendering modified simulation");
            }
            GD.Print("RESOURCE_REVIEW_OK funds=5000/10000 cadence=200ms fields=grass/snow/ashen");QuitWithAudio();
        }
        catch(Exception e){GD.PrintErr("RESOURCE_REVIEW_FAILED "+e);QuitWithAudio(1);}
    }
}
