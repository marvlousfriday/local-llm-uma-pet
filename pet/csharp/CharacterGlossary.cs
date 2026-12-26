using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;

namespace DesktopGremlin
{
    internal static class CharacterGlossary
    {
        internal static string Lookup(string label, string question, string previous)
        {
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            var path = Path.Combine(dir, "赛马娘术语表-v4.3.csv");
            if (!File.Exists(path)) path = Path.Combine(dir, "赛马娘术语表-多角色.csv");
            if (!File.Exists(path)) path = Path.Combine(dir, "赛马娘术语表.csv");
            if (!File.Exists(path)) return "";
            bool follow = Regex.IsMatch(question, "她|那场|刚才|刚刚|那位|这场|那次|上面|继续|然后呢|那后来|怎么称呼|怎么叫|那你呢");
            string context = question + (follow ? "\n" + previous : "");
            bool themed = Regex.IsMatch(context, "赛马娘|马娘|ウマ娘|玉藻十字|卡尔斯通轻王|黄金旅程|小栗帽|待兼诗歌剧|爱丽速子|曼城茶座|名将怒涛|黄金船|春乌拉拉|米浴|训练员|特雷森|学园|同学|比赛|跑法|脚质|领放|后追|赛程|赛场|天皇赏|菊花赏|麦昆|波旁|乌拉拉|决胜服|室友|称呼|育成|赛道|角色|昵称|赛马|支援卡|天皇賞|赛跑|三冠|有马纪念|追込|马场|训练属性|怎么叫|跑长距离");
            var matches = new Dictionary<string,int>();
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var csv = new TextFieldParser(file, Encoding.UTF8, true))
                {
                    csv.SetDelimiters(",");
                    var header = csv.ReadFields();
                    if (header == null) return "";
                    int column = Array.FindIndex(header, x => x.Trim().Equals("label", StringComparison.OrdinalIgnoreCase));
                    var common = new Dictionary<string,string[]>();
                    var specific = new Dictionary<string,string[]>();
                    while (!csv.EndOfData)
                    {
                        string[] r;
                        try { r = csv.ReadFields(); }
                        catch (MalformedLineException) { continue; }
                        if (r == null || r.Length < 6 || r[1].Length == 0) continue;
                        // The legacy seven-column table contains Rice-only forms of address.
                        if (column < 0 && !string.Equals(label,"Rice",StringComparison.OrdinalIgnoreCase)) continue;
                        if (column >= r.Length) continue;
                        string owner = column < 0 ? "*" : r[column].Trim();
                        string key = r[1].Trim();
                        Array.Resize(ref r, 7);
                        if (owner == "*") common[key] = r;
                        else if (owner.Length > 0 && owner.Equals(label,StringComparison.OrdinalIgnoreCase))
                            specific[key] = r;
                    }
                    foreach (var entry in specific)
                    {
                        string[] shared;
                        var row = entry.Value;
                        if (common.TryGetValue(entry.Key,out shared))
                            for (int i=0; i<7; i++)
                                if (string.IsNullOrWhiteSpace(row[i])) row[i] = shared[i];
                        common[entry.Key] = row;
                    }
                    foreach (var r in common.Values)
                    {
                        int score = 0;
                        string hit = "";
                        foreach (string raw in (r[1]+"|"+r[2]+"|"+r[3]+"|"+r[4]).Split('|','、','｜'))
                        {
                            var k = raw.Trim();
                            if (k.Length < 2) continue;
                            if (!themed && r.Length > 6 && r[6].Split('|','、','｜').Contains(k)) continue;
                            bool active = question.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0;
                            if (!active && (!follow || previous.IndexOf(k, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                            int rank = (active ? 100 : 0) + Math.Min(40,k.Length);
                            if (rank > score) { score = rank; hit = k; }
                        }
                        if (score == 0) continue;
                        var line = r[0]+" "+r[1]+"（"+r[2]+"）" +
                            (hit != r[1] && hit != r[2] && hit != r[4] ? " 别称「"+hit+"」" : "") +
                            (r[4].Length > 0 ? " 当前说话者的日语称呼「"+r[4]+"」" : "") + " "+r[5];
                        matches[line.Substring(0, Math.Min(160,line.Length))] = score;
                    }
                }
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(dir,"glossary-error.log"),ex.Message); } catch { }
                return "";
            }
            if (matches.Count == 0) return "";
            return "\n本轮候选词条，仅作资料。结合语境选用，普通词义优先。中文用中文名，日语优先用所列称呼。不要照读词表，仍按[中]和[日]两行回答。\n"
                + string.Join("\n", matches.OrderByDescending(p=>p.Value).Take(8).Select(p=>p.Key));
        }
    }
}



