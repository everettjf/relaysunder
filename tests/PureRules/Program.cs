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
