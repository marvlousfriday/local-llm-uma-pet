using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace DesktopGremlin
{
    /// <summary>
    /// 与本地 Ollama 通信的最小客户端。刻意不引第三方 JSON 库。
    /// </summary>
    public static class OllamaClient
    {
        public const string Endpoint = "http://127.0.0.1:11434";
        public static string Model { get { return ModelPreferences.CurrentModel; } }
        public const bool Think = false;
        public const int NumPredict = 1536;
        public const int HistoryRounds = 8;

        public static void ChatStream(
            List<Dictionary<string, object>> messages,
            Action<string> onDelta,
            Action onDone,
            Action<string> onError)
        {
            // A model change applies to the next request, never halfway through a reply.
            string requestModel = Model;
            Thread t = new Thread(delegate ()
            {
                try
                {
                    var payload = new Dictionary<string, object>();
                    payload["model"] = requestModel;
                    payload["messages"] = messages;
                    payload["stream"] = true;
                    payload["think"] = Think;

                    var options = new Dictionary<string, object>();
                    options["num_predict"] = NumPredict;
                    // Keep the desktop chat small enough to coexist with other local apps.
                    options["num_ctx"] = 4096;
                    payload["options"] = options;

                    var js = new JavaScriptSerializer();
                    byte[] body = Encoding.UTF8.GetBytes(js.Serialize(payload));

                    var req = (HttpWebRequest)WebRequest.Create(Endpoint + "/api/chat");
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.Proxy = null;              // 关键：绕过系统代理（Clash 会把 127.0.0.1 也代理掉）
                    req.Timeout = 300000;
                    req.ReadWriteTimeout = 300000;

                    using (Stream rs = req.GetRequestStream())
                    {
                        rs.Write(body, 0, body.Length);
                    }

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string line;
                        while ((line = sr.ReadLine()) != null)
                        {
                            if (line.Length == 0) continue;

                            Dictionary<string, object> obj;
                            try { obj = js.Deserialize<Dictionary<string, object>>(line); }
                            catch { continue; }

                            object errObj;
                            if (obj.TryGetValue("error", out errObj))
                            {
                                onError(Convert.ToString(errObj));
                                return;
                            }

                            object msgObj;
                            if (obj.TryGetValue("message", out msgObj))
                            {
                                var m = msgObj as Dictionary<string, object>;
                                if (m != null && m.ContainsKey("content"))
                                {
                                    string piece = Convert.ToString(m["content"]);
                                    if (!string.IsNullOrEmpty(piece)) onDelta(piece);
                                }
                            }

                            object doneObj;
                            if (obj.TryGetValue("done", out doneObj) && Convert.ToBoolean(doneObj))
                            {
                                break;
                            }
                        }
                    }

                    onDone();
                }
                catch (WebException ex)
                {
                    var response = ex.Response as HttpWebResponse;
                    if (response == null)
                    {
                        onError(ex.Status == WebExceptionStatus.Timeout
                            ? "模型响应超时，请稍后重试，或在【模型】中选择较小的模型。"
                            : "无法连接 Ollama，请确认 Ollama 已启动。");
                        return;
                    }
                    using (response)
                    {
                        string errorBody = "";
                        try
                        {
                            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                                errorBody = reader.ReadToEnd();
                        }
                        catch { }
                        onError(DescribeServerError(errorBody, (int)response.StatusCode));
                    }
                }
                catch (Exception ex)
                {
                    onError(ex.Message);
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        internal static string DescribeServerError(string body, int status)
        {
            string detail = body ?? "";
            try
            {
                var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(detail);
                object error;
                if (data != null && data.TryGetValue("error", out error)) detail = Convert.ToString(error);
            }
            catch { }
            string lower = detail.ToLowerInvariant();
            if (lower.Contains("unable to allocate") || lower.Contains("failed to allocate") ||
                lower.Contains("out of memory") || lower.Contains("requires more system memory"))
                return "模型加载失败：可用内存或显存不足。请点击【模型】选择较小的模型，再重试。";
            if (status == 404)
                return "找不到所选模型，请在【模型】中刷新列表并重新选择。";
            if (string.IsNullOrWhiteSpace(detail)) return "Ollama 返回错误（" + status + "），请稍后重试。";
            if (detail.Length > 600) detail = detail.Substring(0, 600) + "…";
            return "Ollama 错误（" + status + "）：" + detail;
        }
    }
}
