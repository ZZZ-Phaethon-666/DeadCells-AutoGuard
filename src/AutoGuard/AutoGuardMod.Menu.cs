using dc.ui;
using HaxeProxy.Runtime;
using ModCore.Menu;
using ModCore.Utilities;

namespace AutoGuard
{
    /// <summary>Options → Core Modding → AutoGuard.</summary>
    public partial class AutoGuardMod : IModMenu
    {
        private static bool IsChinese =>
            dc.Lang.Class.LANG?.ToString()?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true;

        private static string T(string en, string zh) => IsChinese ? zh : en;

        string IModMenu.GetName() => T("AutoGuard", "自动招架与闪避");

        string? IModMenu.GetSubText() => T("Automatic parry and dodge", "AutoGuard 设置");

        void IModMenu.BuildMenu(Options options)
        {
            var config = AutoGuardConfig.Instance;

            options.title.set_text(T("AUTOGUARD", "自动招架与闪避").AsHaxeString());
            options.createScroller(1);

            AddToggle(options, T("Auto parry", "自动招架"),
                T("Perfect-parry every blockable attack. Needs an equipped shield.",
                  "完美招架所有可格挡的攻击，需要装备盾牌。"),
                config.Value.AutoParry, () => config.Value.AutoParry = !config.Value.AutoParry);

            AddToggle(options, T("Auto dodge", "自动闪避"),
                T("Attacks that are not parried miss.", "没有被招架的攻击一律落空。"),
                config.Value.AutoDodge, () => config.Value.AutoDodge = !config.Value.AutoDodge);

            AddToggle(options, T("Roll when dodging", "闪避时翻滚"),
                T("Turn off to dodge without interrupting your own attacks.",
                  "关闭后仍会闪避，但不会翻滚，也不会打断自己的攻击。"),
                config.Value.RollOnDodge, () => config.Value.RollOnDodge = !config.Value.RollOnDodge);
        }

        private static void AddToggle(Options options, string title, string description,
            bool value, Func<bool> toggle)
        {
            options.addToggleWidget(title.AsHaxeString(), description.AsHaxeString(), () =>
            {
                var newValue = toggle();
                AutoGuardConfig.Instance.Save();
                return newValue;
            }, Ref<bool>.In(value), options.scrollerFlow);
        }
    }
}
