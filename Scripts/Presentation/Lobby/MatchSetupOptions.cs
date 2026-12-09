// MatchSetupOptions.cs — 维护开局资金等对局配置选项。
// 学习顺序：Scripts/Main.cs → Scripts/Presentation/Runtime/MainRuntime.cs → 当前文件。
// 使用方式：Main 的分文件共享同一场景实例；独立绘制或控件类型由其调用点组装，注意坐标与资源生命周期。
// 阅读入口：StartingFundsChoice、SetStartingFunds。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
// 本分文件负责：维护开局资金等对局配置选项；与同名 partial 类型共享状态。
public partial class Main
{
    private static readonly int[] StartingFundsOptions={1200,Simulation.DefaultSkirmishCredits,10000};
    private int startingFunds=Simulation.DefaultSkirmishCredits;
    private readonly List<OptionButton> fundsChoices=new();
    private OptionButton StartingFundsChoice()
    {
        var choice=new OptionButton{CustomMinimumSize=new(150,30)};
        foreach(int amount in StartingFundsOptions)choice.AddItem(amount.ToString("N0"));
        choice.Select(Array.IndexOf(StartingFundsOptions,startingFunds));fundsChoices.Add(choice);
        choice.ItemSelected+=index=>SetStartingFunds(StartingFundsOptions[(int)index]);
        return choice;
    }
    private void SetStartingFunds(int amount)
    {
        startingFunds=Array.IndexOf(StartingFundsOptions,amount)>=0?amount:Simulation.DefaultSkirmishCredits;
        foreach(var choice in fundsChoices)choice.Select(Array.IndexOf(StartingFundsOptions,startingFunds));
    }
}
