using System;
using System.IO;
using System.Reflection;
using System.Linq;
class Check {
    const BindingFlags Fields=BindingFlags.NonPublic|BindingFlags.Static;
    static Assembly app=Assembly.LoadFrom("DesktopGremlin.exe");
    static object Run(string type,string fn,params object[] args){
        return app.GetType("DesktopGremlin."+type).GetMethod(fn,Fields).Invoke(null,args);
    }
    static string Q(string label,string q,string prev=""){return (string)Run("CharacterGlossary","Lookup",label,q,prev);}
    static void Test(bool ok,string test){if(!ok){Console.WriteLine("FAIL "+test);Environment.Exit(1);}}
    [STAThread] static void Main(){
        string[] labels={"Rice","Agnes","Cafe","GoldShip","Doto","Haru","Mambo","Oguri","Tamamo"};
        string[] terms={"乌拉拉","咖啡同学","速子","米浴","好歌剧","米浴","双涡轮","玉藻十字","小栗帽"};
        string[] results={"ウララちゃん","カフェ","タキオンさん","ライス","オペラオーさん","ライスちゃん","ターボ","タマ","オグリ"};
        var personas=Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory,"persona_*.txt")
            .Select(file=>Path.GetFileNameWithoutExtension(file).Substring("persona_".Length));
        Test(personas.OrderBy(x=>x).SequenceEqual(labels.OrderBy(x=>x)),"unexpected persona files");
        if(Directory.Exists("SpriteSheet/Gremlins")){
            var menu=(string[])Run("CharacterMenu","Installed");
            Console.WriteLine("Menu: "+string.Join(", ",menu));
            Test(menu.OrderBy(x=>x).SequenceEqual(labels.OrderBy(x=>x)),"menu mismatch");
        }
        for(int i=0;i<labels.Length;i++){
            string l=labels[i];
            app.GetType("Settings").GetProperty("StartingChar").SetValue(null,l);
            Run("ChatWindow","LoadPersona");
            string persona=(string)app.GetType("DesktopGremlin.ChatWindow").GetField("_persona",Fields).GetValue(null);
            Test(persona.Contains((string)Run("CharacterMenu","DisplayName",l))&&persona.Contains("[日]")&&persona.Contains("[中]"),l+" persona");
            Test(Q(l,terms[i]).Contains("「"+results[i]+"」"),l+" address "+Q(l,terms[i]));
            Test(Q(l,"菊花赏").Contains("三千米"),l+" shared");
            Test(Q(l,"训练员").Contains("お兄さま")== (i==0),l+" privacy");
            Test(Q(l,"春天喝咖啡")=="",l+" ambiguity");
            Test((string)Run("CharacterMenu","ChangeLabel","START_CHAR = Rice\r\nAAA = 1",l)=="START_CHAR = "+l+"\r\nAAA = 1",l+" switch");
            Console.WriteLine("PASS "+l);
        }
        Test(!Q("GoldShip","米浴").Contains("ライスちゃん"),"label");
        Test(Q("Haru","那她呢","米浴").Contains("ライスちゃん"),"follow");
        Test(!Q("Unknown","乌拉拉").Contains("ウララちゃん"),"unknown");
        Test(Q("Haru","菊花赏麦昆波旁米浴乌拉拉阿船小特铃鹿小栗帽特雷森").Trim().Split('\n').Length==9,"limit");
        Test((string)Run("TtsLauncher","ModelName","Agnes","")=="Agnes","voice");
        Console.WriteLine("PASS isolation, follow-up, limit, voice mapping");
    }
}

