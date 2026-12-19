using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Linq;

namespace DesktopGremlin
{
    internal static class CharacterMenu
    {
        private static readonly Dictionary<string,string> Names =
            new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                {"Agnes","爱丽速子"}, {"Cafe","曼城茶座"}, {"Doto","名将怒涛"},
                {"GoldShip","黄金船"}, {"Haru","春乌拉拉"}, {"Mambo","待兼诗歌剧"},
                {"Tamamo","玉藻十字"},
                {"Oguri","小栗帽"}, {"Rice","米浴"}
            };

        internal static string DisplayName(string label)
        {
            string name;
            return string.IsNullOrEmpty(label) ? "马娘" :
                Names.TryGetValue(label,out name) ? name : label;
        }

        internal static string ChangeLabel(string config,string label)
        {
            var pattern = new Regex(@"(?im)^([ \t]*START_CHAR[ \t]*=[ \t]*)[^\r\n]*");
            if (!pattern.IsMatch(config)) throw new InvalidDataException("config.txt 缺少 START_CHAR");
            return pattern.Replace(config, m => m.Groups[1].Value + label);
        }

        private static readonly Dictionary<string,string> EnglishNames =
            new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                {"Agnes","Agnes Tachyon"}, {"Cafe","Manhattan Cafe"}, {"Doto","Meisho Doto"},
                {"GoldShip","Gold Ship"}, {"Haru","Haru Urara"}, {"Mambo","Matikanetannhauser"},
                {"Tamamo","Tamamo Cross"},
                {"Oguri","Oguri Cap"}, {"Rice","Rice Shower"}
            };
        internal static string Name(string label)
        {
            string english;
            return PetMenu.English && EnglishNames.TryGetValue(label ?? "",out english)
                ? english : DisplayName(label);
        }
        internal static string[] Installed()
        {
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SpriteSheet","Gremlins");
            if (!Directory.Exists(folder)) return new string[0];
            return Directory.GetDirectories(folder)
                .Where(p=>File.Exists(Path.Combine(p,"config.txt")) && File.Exists(Path.Combine(p,"Actions","idle.png")))
                .Select(p=>Path.GetFileName(p))
                .Where(id=>File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"persona_"+id+".txt")))
                .OrderByDescending(n=>n.Equals(Settings.StartingChar,StringComparison.OrdinalIgnoreCase))
                .ThenBy(n=>n).ToArray();
        }
        internal static void Switch(Window owner, string label, Action restart)
        {
            if (label.Equals(Settings.StartingChar,StringComparison.OrdinalIgnoreCase)) return;
            string name = Name(label);
            if (MessageBox.Show(owner, PetMenu.T("切换到"+name+"会重启桌宠并清空本次聊天。继续吗？",
                "Switch to "+name+"? This restarts the pet and clears the current chat."),
                PetMenu.T("切换角色","Switch character"),MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                var config = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"config.txt");
                var updated = ChangeLabel(File.ReadAllText(config),label);
                var temp = config + ".switch.tmp";
                File.WriteAllText(temp,updated,new UTF8Encoding(false));
                File.Replace(temp,config,config + ".switch.bak");
                restart();
            }
            catch (Exception ex) { MessageBox.Show(owner,ex.Message,PetMenu.T("角色切换失败","Unable to switch character")); }
        }
    }
}
