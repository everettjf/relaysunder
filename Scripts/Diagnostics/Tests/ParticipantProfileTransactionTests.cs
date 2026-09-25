// ParticipantProfileTransactionTests.cs — 回归验证：协调凭据与配置文件提交，失败时恢复先前凭据。
// 学习顺序：tests/README.md → Scripts/Diagnostics/Tests/Tests.cs → 当前套件。
// 使用方式：从自检入口运行；先读场景构造，再读动作和断言；失败时保留具体场景与规则版本。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>回归验证：协调凭据与配置文件提交，失败时恢复先前凭据。</summary>
public static class ParticipantProfileTransactionTests
{
    /// <summary>回归验证：协调凭据与配置文件提交，失败时恢复先前凭据；通过套件传入的检查回调报告断言，不依赖人工观察结果。</summary>
    public static async Task Run(Action<bool,string> check)
    {
        foreach(string operation in new[]{"replace","forget","delete","create"})
        foreach(bool failMetadata in new[]{false,true})
        {
            var vault=new Dictionary<string,string>();
            string oldReference=operation=="create"?"":"old";
            string newReference=operation is "replace" or "create"?"new":"";
            if(oldReference!="")vault[oldReference]="prior-test-key";
            bool committed=false,failed=false;
            try
            {
                await ParticipantProfileTransaction.Commit(oldReference,newReference,"next-test-key",
                    id=>Task.FromResult(vault.GetValueOrDefault(id,"")),
                    (id,key)=>{vault[id]=key;return Task.CompletedTask;},
                    id=>{vault.Remove(id);return Task.CompletedTask;},
                    ()=>{if(failMetadata)throw new IOException("Injected metadata failure");committed=true;});
            }
            catch(IOException){failed=true;}
            bool correct=failMetadata?
                failed&&!committed&&!vault.ContainsKey("new")&&(oldReference==""||vault.GetValueOrDefault("old")=="prior-test-key"):
                committed&&!failed&&!vault.ContainsKey("old")&&(newReference==""||vault.GetValueOrDefault("new")=="next-test-key");
            check(correct,$"profile {operation}: metadata failure={failMetadata} preserves the correct credentials and commit state");
        }
        foreach(bool failWrite in new[]{false,true})
        {
            var vault=new Dictionary<string,string>{{"old","prior-test-key"}};bool committed=false,failed=false;
            try
            {
                await ParticipantProfileTransaction.Commit("old","new","next-test-key",
                    id=>Task.FromResult(vault.GetValueOrDefault(id,"")),
                    (id,key)=>{vault[id]=key;if(failWrite&&id=="new")throw new IOException("Injected write failure");return Task.CompletedTask;},
                    id=>{vault.Remove(id);if(!failWrite&&id=="old")throw new IOException("Injected delete failure");return Task.CompletedTask;},
                    ()=>committed=true);
            }
            catch(IOException){failed=true;}
            check(failed&&!committed&&vault.Count==1&&vault.GetValueOrDefault("old")=="prior-test-key",
                "profile credential failure restores prior key without publishing metadata, write failure="+failWrite);
        }
    }
}
