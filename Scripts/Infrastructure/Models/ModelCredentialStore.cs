// ModelCredentialStore.cs — 通过系统凭据存储读写模型密钥，避免写入配置或命令参数。
// 学习顺序：对应的 Core 数据契约 → 当前文件 → Application 或 Presentation 的组合调用点。
// 使用方式：在边界处理输入、异常和资源释放；调用前确认文件路径、服务地址与取消令牌的来源。
// 阅读入口：Query、Read、Write、Delete。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace SignalFront;
// macOS Keychain generic passwords. Call from a worker thread: Security APIs may
// wait for the user's OS permission dialog. No secret is placed in argv or files.
public static class ModelCredentialStore
{
    private const string Security="/System/Library/Frameworks/Security.framework/Security";
    private const string Core="/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private static readonly Lazy<IntPtr> sec=new(()=>NativeLibrary.Load(Security));
    private static readonly Lazy<IntPtr> cf=new(()=>NativeLibrary.Load(Core));
    [DllImport(Core)] private static extern IntPtr CFStringCreateWithCString(IntPtr allocator,[MarshalAs(UnmanagedType.LPUTF8Str)]string text,uint encoding);
    [DllImport(Core)] private static extern IntPtr CFDataCreate(IntPtr allocator,byte[] bytes,nint length);
    [DllImport(Core)] private static extern nint CFDataGetLength(IntPtr data);
    [DllImport(Core)] private static extern IntPtr CFDataGetBytePtr(IntPtr data);
    [DllImport(Core)] private static extern IntPtr CFDictionaryCreate(IntPtr allocator,IntPtr[] keys,IntPtr[] values,nint count,IntPtr keyCallbacks,IntPtr valueCallbacks);
    [DllImport(Core)] private static extern void CFRelease(IntPtr value);
    [DllImport(Security)] private static extern int SecItemCopyMatching(IntPtr query,out IntPtr result);
    [DllImport(Security)] private static extern int SecItemAdd(IntPtr attributes,IntPtr result);
    [DllImport(Security)] private static extern int SecItemUpdate(IntPtr query,IntPtr attributes);
    [DllImport(Security)] private static extern int SecItemDelete(IntPtr query);
    private static IntPtr Symbol(string name)=>Marshal.ReadIntPtr(NativeLibrary.GetExport(sec.Value,name));
    private static IntPtr Dictionary((IntPtr Key,IntPtr Value)[] entries)=>CFDictionaryCreate(IntPtr.Zero,entries.Select(e=>e.Key).ToArray(),entries.Select(e=>e.Value).ToArray(),entries.Length,
        NativeLibrary.GetExport(cf.Value,"kCFTypeDictionaryKeyCallBacks"),NativeLibrary.GetExport(cf.Value,"kCFTypeDictionaryValueCallBacks"));
    private static T Query<T>(string reference,Func<(IntPtr Key,IntPtr Value)[],T> action)
    {
        if(!OperatingSystem.IsMacOS())throw new PlatformNotSupportedException();
        if(string.IsNullOrWhiteSpace(reference)||reference.Length>100)throw new ArgumentException("Invalid credential reference.");
        var service=CFStringCreateWithCString(IntPtr.Zero,"SignalFront.ParticipantModels",0x08000100);
        var account=CFStringCreateWithCString(IntPtr.Zero,reference,0x08000100);
        try{return action(new[]{(Symbol("kSecClass"),Symbol("kSecClassGenericPassword")),(Symbol("kSecAttrService"),service),(Symbol("kSecAttrAccount"),account)});}
        finally{CFRelease(service);CFRelease(account);}
    }
    public static string Read(string reference)=>Query(reference,entries=>
    {
        var yes=Marshal.ReadIntPtr(NativeLibrary.GetExport(cf.Value,"kCFBooleanTrue"));
        var query=Dictionary(entries.Concat(new[]{(Symbol("kSecReturnData"),yes),(Symbol("kSecMatchLimit"),Symbol("kSecMatchLimitOne"))}).ToArray());
        try
        {
            int status=SecItemCopyMatching(query,out var result);
            if(status==-25300)return "";
            if(status!=0)throw new InvalidOperationException("Keychain access failed.");
            try
            {
                int length=checked((int)CFDataGetLength(result));if(length>16384)throw new InvalidOperationException("Invalid credential length.");
                var bytes=new byte[length];Marshal.Copy(CFDataGetBytePtr(result),bytes,0,length);
                try{return Encoding.UTF8.GetString(bytes);}finally{Array.Clear(bytes);}
            }
            finally{CFRelease(result);}
        }
        finally{CFRelease(query);}
    });
    public static void Write(string reference,string secret)=>Query(reference,entries=>
    {
        if(secret.Length>8192||secret.Contains('\r')||secret.Contains('\n'))throw new ArgumentException("Invalid credential.");
        var bytes=Encoding.UTF8.GetBytes(secret);var data=CFDataCreate(IntPtr.Zero,bytes,bytes.Length);Array.Clear(bytes);
        var query=Dictionary(entries);var update=Dictionary(new[]{(Symbol("kSecValueData"),data)});
        try
        {
            int status=SecItemUpdate(query,update);
            if(status==-25300)
            {
                var add=Dictionary(entries.Append((Symbol("kSecValueData"),data)).ToArray());
                try{status=SecItemAdd(add,IntPtr.Zero);}finally{CFRelease(add);}
            }
            if(status!=0)throw new InvalidOperationException("Keychain write failed.");return true;
        }
        finally{CFRelease(query);CFRelease(update);CFRelease(data);}
    });
    public static void Delete(string reference)=>Query(reference,entries=>
    {
        var query=Dictionary(entries);try{int status=SecItemDelete(query);if(status!=0&&status!=-25300)throw new InvalidOperationException("Keychain delete failed.");return true;}finally{CFRelease(query);}
    });
}
