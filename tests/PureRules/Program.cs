// Program.cs — 运行翻译与凭据事务的引擎无关回归测试。
// 学习顺序：tests/README.md → tests/PureRules/PureRules.csproj → 当前入口。
// 使用方式：以 dotnet run 启动纯规则测试；只链接项目文件明确列出的引擎无关源文件。
// 阅读入口：文件中的顶层执行流程。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using SignalFront;

int checks=0;
void Check(bool condition,string name)
{
    if(!condition)throw new Exception(name);
    checks++;
}
await ParticipantProfileTransactionTests.Run(Check);
var first=new TranslationCatalog { Language=GameLanguage.SimplifiedChinese };
var second=new TranslationCatalog { Language=GameLanguage.English };
first.Add(new Dictionary<string,string> { ["Ready"]="就绪",["Ignored"]="" });
Check(first.Translate("Ready")=="就绪","catalog translates known entries");
Check(!first.Has("Ignored"),"catalog rejects empty translations");
Check(first.Translate("Unknown")=="Unknown"&&first.Missing.Count==1,"missing keys fall back and are recorded");
Check(second.Translate("Ready")=="Ready"&&second.Missing.Count==0,"catalog instances own independent state");
first.Language=GameLanguage.English;
Check(first.Translate("Ready")=="Ready","language changes apply without UI resources");
Console.WriteLine($"PURE_RULES_OK {checks}: no Godot engine, network or platform credential store");
