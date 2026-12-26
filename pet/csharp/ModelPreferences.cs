using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace DesktopGremlin
{
    public static class ModelPreferences
    {
        private static readonly object Gate = new object();
        private static readonly string FilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "model-settings.json");
        private static string _model = LoadModel();

        public static string CurrentModel
        {
            get { lock (Gate) return _model; }
        }

        private static string LoadModel()
        {
            try
            {
                var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(
                    File.ReadAllText(FilePath, Encoding.UTF8));
                object value;
                if (data != null && data.TryGetValue("model", out value))
                {
                    string name = Convert.ToString(value).Trim();
                    if (name.Length > 0) return name;
                }
            }
            catch { }
            return "qwen3:8b";
        }

        public static void Save(string model)
        {
            if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("请选择模型。");
            model = model.Trim();
            lock (Gate)
            {
                string json = new JavaScriptSerializer().Serialize(
                    new Dictionary<string, object> { { "model", model } });
                string temporary = FilePath + ".tmp";
                try
                {
                    File.WriteAllText(temporary, json, new UTF8Encoding(false));
                    if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
                    else File.Move(temporary, FilePath);
                    _model = model;
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
            }
        }

        public static List<string> ListInstalledModels()
        {
            var req = (HttpWebRequest)WebRequest.Create(OllamaClient.Endpoint + "/api/tags");
            req.Proxy = null;
            req.Timeout = 10000;
            req.ReadWriteTimeout = 10000;
            using (var response = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                var serializer = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
                var data = serializer.Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                object models;
                if (data == null || !data.TryGetValue("models", out models) || !(models is IEnumerable))
                    throw new InvalidDataException("Ollama 返回的模型列表格式不正确。");
                var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in (IEnumerable)models)
                {
                    var model = item as Dictionary<string, object>;
                    object name;
                    if (model != null && model.TryGetValue("name", out name))
                    {
                        string text = Convert.ToString(name).Trim();
                        if (text.Length > 0) names.Add(text);
                    }
                }
                return new List<string>(names);
            }
        }
    }
}
