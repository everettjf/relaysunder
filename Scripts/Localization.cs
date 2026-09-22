using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
namespace SignalFront;
public enum GameLanguage { English, SimplifiedChinese }
// Bilingual support. The English source string is the key, so a call site reads as the sentence it shows and
// a missing translation falls back to English instead of to a key: `Loc.T("START SKIRMISH")`. Translations
// live in `res://localization/zh_Hans.json` (a flat English-to-Chinese object), the Chinese text is drawn with
// a bundled Open Font Licence face because Godot's fallback font has no CJK glyphs, and every lookup that had
// to fall back is recorded so `--locale-audit` can report the gap instead of hiding it.
public static class Loc
{
    private const string ChinesePath="res://localization/zh_Hans.json";
    private const string BoundKey="loc_source";
    private static readonly Dictionary<string,string> Table=new();
    private static readonly HashSet<string> MissingKeys=new(StringComparer.Ordinal);
    private static Theme? theme;
    public static GameLanguage Language{get;private set;}=GameLanguage.English;
    public static int Translated=>Table.Count;
    public static IReadOnlyCollection<string> MissingKeysSeen=>MissingKeys;
    public static bool IsChinese=>Language==GameLanguage.SimplifiedChinese;
    public static string Name(GameLanguage language)=>language==GameLanguage.SimplifiedChinese?"简体中文":"English";
    // The drawing font: the bundled CJK face when it loaded, otherwise Godot's fallback.
    public static Font File=>theme?.DefaultFont??ThemeDB.FallbackFont;
    public static Theme? Theme=>theme;
    public static void Load(GameLanguage language)
    {
        Language=language;
        if(Table.Count==0)LoadTable();
        ApplyFont();
    }
    // Switching language is live: every bound Control carries its English source in metadata, so the caller
    // hands us the UI root and each label, button, check box and option list is re-read from the table.
    public static void SetLanguage(GameLanguage language,Node? uiRoot=null)
    {
        Load(language);
        if(uiRoot!=null)Refresh(uiRoot);
    }
    public static void Bind(Control control,string english)
    {
        // A label created empty is filled by game code, so it must stay unmanaged: a refresh would blank it.
        if(string.IsNullOrEmpty(english)){control.RemoveMeta(BoundKey);Renderers.Remove(control.GetInstanceId());return;}
        control.SetMeta(BoundKey,english);
        Renderers.Remove(control.GetInstanceId());
        SetText(control,T(english));
    }
    // Text that mixes translated parts with live numbers is bound as a renderer, so switching language
    // re-runs the sentence instead of replacing it with a stale string.
    public static void BindRender(Control control,Func<string> render)
    {
        control.SetMeta(BoundKey,"");
        Renderers[control.GetInstanceId()]=render;
        SetText(control,render());
    }
    // Control itself carries no Text, so the bound kinds are handled explicitly.
    private static void SetText(Control control,string text)
    {
        switch(control)
        {
            case Label label:label.Text=text;break;
            case Button button:button.Text=text;break;
            case RichTextLabel rich:rich.Text=text;break;
        }
    }
    private static string GetText(Control control)=>control switch
    {
        Label label=>label.Text,
        Button button=>button.Text,
        RichTextLabel rich=>rich.Text,
        _=>"",
    };
    // Used by the locale audit: counts bound controls and how many disagree with what the table says they
    // should read, which is how a live language switch is proven rather than assumed.
    public static string MismatchSample{get;private set;}= "";
    public static void Verify(Node root,ref int bound,ref int mismatch)
    {
        if(root is Control control&&control.HasMeta(BoundKey))
        {
            bound++;
            string expected=Renderers.TryGetValue(control.GetInstanceId(),out var render)?render():T(control.GetMeta(BoundKey).AsString());
            if(GetText(control)!=expected)
            {
                mismatch++;
                if(MismatchSample.Length==0)MismatchSample=$"{control.GetPath()} expected={expected} actual={GetText(control)}";
            }
        }
        foreach(var child in root.GetChildren())Verify(child,ref bound,ref mismatch);
    }
    public static bool IsBound(Control control)=>control.HasMeta(BoundKey);
    public static string Source(Control control)=>control.GetMeta(BoundKey).AsString();
    public static bool HasRenderer(Control control)=>Renderers.ContainsKey(control.GetInstanceId());
    public static int BoundControls(Node root)
    {
        int count=root is Control control&&control.HasMeta(BoundKey)?1:0;
        foreach(var child in root.GetChildren())count+=BoundControls(child);
        return count;
    }
    public static void Refresh(Node root)
    {
        PruneRenderers();
        if(root is Control control&&control.HasMeta(BoundKey))
            SetText(control,Renderers.TryGetValue(control.GetInstanceId(),out var render)?render():T(control.GetMeta(BoundKey).AsString()));
        foreach(var child in root.GetChildren())Refresh(child);
        // Theme/font changes can leave retained child draw commands clipped to stale
        // control bounds. Repaint the whole control tree after the language refresh.
        if(root is CanvasItem canvas)canvas.QueueRedraw();
    }
    private static readonly Dictionary<ulong,Func<string>> Renderers=new();
    private static int pruneCountdown;
    // Freed controls would otherwise keep a delegate alive for the session; a stale entry is harmless but
    // the sweep keeps the table proportional to the live interface.
    private static void PruneRenderers()
    {
        if(Renderers.Count==0||pruneCountdown-->0)return;
        pruneCountdown=64;
        foreach(ulong id in new List<ulong>(Renderers.Keys))
            if(GodotObject.InstanceFromId(id) is not Control)Renderers.Remove(id);
    }
    private static void LoadTable()
    {
        try
        {
            using var file=Godot.FileAccess.Open(ChinesePath,Godot.FileAccess.ModeFlags.Read);
            if(file==null){GD.PrintErr($"LOCALE_MISSING {ChinesePath}");return;}
            var parsed=JsonSerializer.Deserialize<Dictionary<string,string>>(file.GetAsText());
            if(parsed==null)return;
            foreach(var pair in parsed)
                if(!string.IsNullOrWhiteSpace(pair.Key)&&!string.IsNullOrEmpty(pair.Value))Table[pair.Key]=pair.Value;
            GD.Print($"LOCALE_LOADED keys={Table.Count} source={ChinesePath}");
        }
        catch(Exception error){GD.PrintErr(error);}
    }
    // The bundled face is applied as the default theme font so every Control and every DrawString call can
    // render Chinese; without it Godot's fallback font draws empty boxes.
    private static void ApplyFont()
    {
        if(theme==null)
        {
            var font=ResourceLoader.Load<FontFile>("res://Assets/Fonts/NotoSansCJKsc-Regular.otf");
            if(font==null){GD.PrintErr("LOCALE_FONT_MISSING the bundled CJK face did not load");return;}
            // The interface is authored in a 1536x960 design space and stretched to the window, up to 2.5x at 4K,
            // so small labels are rasterised under a fractional canvas scale. Light hinting with subpixel
            // positioning and a mipmapped face keeps 9-11 px text crisp there; without it the strokes soften and
            // small text is what looks "rough" first.
            font.Antialiasing=TextServer.FontAntialiasing.Gray;
            font.Hinting=TextServer.Hinting.Light;
            font.SubpixelPositioning=TextServer.SubpixelPositioning.Auto;
            font.ForceAutohinter=true;
            font.GenerateMipmaps=true;
            theme=new Theme{DefaultFont=font};
            GD.Print("LOCALE_FONT_OK bundled CJK face is the default font");
        }
    }
    public static string T(string english)
    {
        if(Language==GameLanguage.English||string.IsNullOrEmpty(english))return english;
        if(Table.TryGetValue(english,out var translated)&&translated.Length>0)return translated;
        if(MissingKeys.Count<4000)MissingKeys.Add(english);
        return english;
    }
    public static string F(string english,params object[] arguments)
        =>string.Format(T(english),arguments);
    public static bool Has(string english)=>Table.ContainsKey(english);
    // Free text (a model's own wording, or a status the game stores as data) is translated only when the
    // table knows the exact phrase: an unknown value is shown as written instead of being recorded as a miss.
    public static string Maybe(string english)=>IsChinese&&Table.TryGetValue(english,out var translated)?translated:english;
    public static GameLanguage Parse(string value)=>value.Trim().ToLowerInvariant() switch
    {
        "zh" or "zh_cn" or "zh-hans" or "zh_hans" or "simplifiedchinese" or "chinese" or "简体中文"=>GameLanguage.SimplifiedChinese,
        _=>GameLanguage.English,
    };
    public static string Store(GameLanguage language)=>language==GameLanguage.SimplifiedChinese?"zh_Hans":"en";
    // `--locale-audit` prints the gap: how much of the shipped table is filled and every string that fell back
    // to English, so a missing translation is a reported number rather than a silently English screen.
    public static void Report()
    {
        var missing=new List<string>(MissingKeys);missing.Sort(StringComparer.Ordinal);
        foreach(var key in missing)GD.Print($"LOCALE_MISSING_KEY {key.Replace("\\","\\\\").Replace("\n","\\n").Replace("\r","\\r")}");
        GD.Print($"LOCALE_AUDIT language={Store(Language)} translated={Table.Count} missing={MissingKeys.Count}");
    }
}
