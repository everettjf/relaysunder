// LocalizationUI.cs — 绑定控件的翻译键或动态文本，并核对语言切换后的显示。
// 学习顺序：TranslationCatalog → Localization → 本文件 → LocaleAudit。
// 使用方式：在游戏线程绑定控件；切换语言后将需刷新的子树传给 Refresh。
// 项目导航与修改验证：docs/development/CODE_GUIDE.md、CONTRIBUTING.md。

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SignalFront;

public static partial class Loc
{
    private const string SourceMeta = "loc_source";
    // Keep the callback on its native control. Freeing the control releases its captured state.
    private const string RendererMeta = "loc_renderer";

    public static string MismatchSample { get; private set; } = "";

    public static string Source(Control control) =>
        control.HasMeta(SourceMeta) ? control.GetMeta(SourceMeta).AsString() : "";

    public static bool HasRenderer(Control control) => control.HasMeta(RendererMeta);

    public static bool IsBound(Control control) => control.HasMeta(SourceMeta) || HasRenderer(control);

    public static void Bind(Control control, string source)
    {
        if (HasRenderer(control)) control.RemoveMeta(RendererMeta);
        if (string.IsNullOrEmpty(source))
        {
            if (control.HasMeta(SourceMeta)) control.RemoveMeta(SourceMeta);
            return;
        }

        control.SetMeta(SourceMeta, source);
        SetText(control, T(source));
    }

    public static void BindRender(Control control, Func<string> render)
    {
        control.SetMeta(SourceMeta, "");
        control.SetMeta(RendererMeta, Callable.From(render));
        SetText(control, render());
    }

    private static string ExpectedText(Control control) =>
        HasRenderer(control) ? control.GetMeta(RendererMeta).AsCallable().Call().AsString() : T(Source(control));

    private static void SetText(Control control, string value)
    {
        switch (control)
        {
            case Label label: label.Text = value; break;
            case Button button: button.Text = value; break;
            case RichTextLabel rich: rich.Text = value; break;
        }
    }

    private static string VisibleText(Control control) => control switch
    {
        Label label => label.Text,
        Button button => button.Text,
        RichTextLabel rich => rich.Text,
        _ => ""
    };

    private static IEnumerable<Control> Bindings(Node root)
    {
        if (!GodotObject.IsInstanceValid(root)) yield break;
        if (root is Control control && IsBound(control)) yield return control;
        foreach (Node child in root.GetChildren())
            foreach (var bound in Bindings(child))
                yield return bound;
    }

    public static void Refresh(Node root)
    {
        foreach (var control in Bindings(root))
            SetText(control, ExpectedText(control));
    }

    public static int BoundControls(Node root) => Bindings(root).Count();

    // Callers can accumulate counts across subtrees. Keep the first mismatch in the same audit.
    public static void Verify(Node root, ref int bound, ref int mismatch)
    {
        foreach (var control in Bindings(root))
        {
            bound++;
            string expected = ExpectedText(control);
            string actual = VisibleText(control);
            if (expected == actual) continue;
            if (MismatchSample.Length == 0)
            {
                var path = control.IsInsideTree() ? control.GetPath() : root.GetPathTo(control);
                MismatchSample = $"{path} expected={expected} actual={actual}";
            }
            mismatch++;
        }
    }
}
