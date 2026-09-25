// AudioVisibilityAudit.cs — 检查炮击预警音是否遵守观看者可见性。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：AuditShellWarningVisibility。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Linq;
namespace SignalFront;
// 本分文件负责：检查炮击预警音是否遵守观看者可见性；与同名 partial 类型共享状态。
public partial class Main
{
    private void AuditShellWarningVisibility()
    {
        var previous=sim;var previousWorld=audioWorld;
        bool oldPaused=paused,oldMuted=mutedAudio,oldResult=heardResult;
        string oldNotice=heardNotice;
        var shots=heardShots.ToArray();var shells=heardShells.ToArray();var destructions=heardDestructions.ToArray();
        try
        {
            sim=new Simulation{ComputerEnabled=false};paused=false;mutedAudio=true;
            var shell=new Shell(1,new(20,10),new(12,10),0,3,true);sim.Shells.Add(shell);
            sim.Visible[0,12,10]=false;UpdateAudio();
            if(heardShells.Contains(shell))throw new Exception("Hidden missile consumed its warning before discovery");
            sim.Visible[0,12,10]=true;UpdateAudio();
            if(!heardShells.Contains(shell))throw new Exception("Newly visible missile did not trigger warning bookkeeping");
            UpdateAudio();if(heardShells.Count!=1)throw new Exception("Visible missile warning was not deduplicated");
            sim.Shells.Clear();UpdateAudio();
            if(heardShells.Count!=0)throw new Exception("Resolved missile retained warning bookkeeping");
            GD.Print("AUDIO_VISIBILITY_OK: hidden shell waits, discovery records one warning, resolved shell clears");
        }
        finally
        {
            sim=previous;audioWorld=previousWorld;paused=oldPaused;mutedAudio=oldMuted;heardResult=oldResult;heardNotice=oldNotice;
            heardShots.Clear();heardShots.UnionWith(shots);heardShells.Clear();heardShells.UnionWith(shells);
            heardDestructions.Clear();heardDestructions.UnionWith(destructions);
        }
    }
}
