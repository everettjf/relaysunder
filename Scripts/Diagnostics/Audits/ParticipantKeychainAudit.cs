// ParticipantKeychainAudit.cs — 验证参与者凭据在系统存储中的读写。
// 学习顺序：tests/README.md → Scripts/Diagnostics/StartupDiagnostics.cs → 当前诊断。
// 使用方式：在开发构建中通过已登记入口运行；参数见 docs/DEVELOPER_FLAGS.md，真实服务或原生窗口需求以入口为准。
// 阅读入口：Run。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SignalFront;
/// <summary>验证参与者凭据在系统存储中的读写。</summary>
public static class ParticipantKeychainAudit
{
    private const string Fixture="/private/tmp/ra7-participant-keychain-audit.json";
    /// <summary>跨进程凭据审计保存的引用与摘要，不包含密钥原文。</summary>
    private sealed record Saved(string Reference,string Digest);
    private static string Digest(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static async Task Run(SceneTree tree,string phase)
    {
        try
        {
            await Task.Run(()=>
            {
                if(phase=="write")
                {
                    if(System.IO.File.Exists(Fixture))throw new InvalidOperationException("Finish the existing audit read/cleanup phase first.");
                    string reference="audit-"+Guid.NewGuid().ToString("N");
                    string secret=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
                    try
                    {
                        if(ModelCredentialStore.Read(reference)!="")throw new Exception("Audit reference already exists.");
                        ModelCredentialStore.Write(reference,secret);
                        if(ModelCredentialStore.Read(reference)!=secret)throw new Exception("Keychain initial read mismatch.");
                        // Only a random reference and digest cross the process boundary.
                        System.IO.File.WriteAllText(Fixture,JsonSerializer.Serialize(new Saved(reference,Digest(secret))));
                    }
                    catch{ModelCredentialStore.Delete(reference);throw;}
                }
                else if(phase=="read")
                {
                    var saved=JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(Fixture))!;
                    if(saved.Reference.Length!=38||!saved.Reference.StartsWith("audit-")||!Guid.TryParseExact(saved.Reference[6..],"N",out _))throw new Exception("Invalid audit reference.");
                    try
                    {
                        if(Digest(ModelCredentialStore.Read(saved.Reference))!=saved.Digest)throw new Exception("Fresh process did not restore the credential.");
                        string replacement="更新-"+Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
                        ModelCredentialStore.Write(saved.Reference,replacement);
                        if(ModelCredentialStore.Read(saved.Reference)!=replacement)throw new Exception("Keychain update mismatch.");
                    }
                    finally{ModelCredentialStore.Delete(saved.Reference);}
                    if(ModelCredentialStore.Read(saved.Reference)!="")throw new Exception("Deleted audit key still exists.");
                    ModelCredentialStore.Delete(saved.Reference);
                    System.IO.File.Delete(Fixture);
                }
                else throw new ArgumentException("Use write then read.");
            });
            GD.Print("PARTICIPANT_KEYCHAIN_OK "+phase);tree.Quit();
        }
        catch(Exception e){GD.PrintErr("PARTICIPANT_KEYCHAIN_FAILED "+e.Message);tree.Quit(1);}
    }
}
