using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml;

public class XmlToJsonServer
{
    private HttpListener listener;
    private readonly string baseUrl = "http://127.0.0.1:9091/";
    private readonly string logDirectory = "Logs";

    public XmlToJsonServer()
    {
        Directory.CreateDirectory(logDirectory);
        listener = new HttpListener();
        listener.Prefixes.Add(baseUrl);
    }

    public void Start()
    {
        listener.Start();
        Console.WriteLine($"Server started at {baseUrl}");

        while (true)
        {
            try
            {
                var context = listener.GetContext();
                ThreadPool.QueueUserWorkItem((state) => ProcessRequest(context));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }

    private void ProcessRequest(HttpListenerContext context)
    {
        try
        {
            if (context.Request.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                {
                    string xmlContent = reader.ReadToEnd();
                    string jsonResult = ConvertXmlToJson(xmlContent);

                    // Сохраняем в файл
                    SaveToFile(xmlContent, jsonResult);

                    // Отправляем ответ
                    byte[] buffer = Encoding.UTF8.GetBytes(jsonResult);
                    context.Response.ContentType = "application/json";
                    context.Response.ContentLength64 = buffer.Length;
                    context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                    context.Response.StatusCode = 200;
                }
            }
            else
            {
                context.Response.StatusCode = 405;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Processing error: {ex.Message}");
            context.Response.StatusCode = 500;
        }
        finally
        {
            context.Response.Close();
        }
    }

    private string ConvertXmlToJson(string xmlContent)
    {
        try
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xmlContent);

            // Извлекаем тип из XML
            XmlNode typeNode = doc.SelectSingleNode("/Data/Type");
            string messageType = typeNode?.InnerText ?? "Unknown";

            // Конвертируем XML в JSON вручную
            string json = ConvertXmlNodeToJson(doc.DocumentElement);

            return json;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"XML conversion error: {ex.Message}");
            return $"{{\"error\": \"Failed to convert XML: {ex.Message}\"}}";
        }
    }

    private string ConvertXmlNodeToJson(XmlNode node)
    {
        var result = new Dictionary<string, object>();

        // Обрабатываем атрибуты
        if (node.Attributes != null && node.Attributes.Count > 0)
        {
            foreach (XmlAttribute attr in node.Attributes)
            {
                result[$"@{attr.Name}"] = attr.Value;
            }
        }

        // Обрабатываем дочерние элементы
        foreach (XmlNode childNode in node.ChildNodes)
        {
            if (childNode.NodeType == XmlNodeType.Element)
            {
                string nodeName = childNode.Name;

                if (result.ContainsKey(nodeName))
                {
                    // Если элемент уже существует, преобразуем в массив
                    if (result[nodeName] is List<object> list)
                    {
                        list.Add(ProcessChildNode(childNode));
                    }
                    else
                    {
                        result[nodeName] = new List<object> { result[nodeName], ProcessChildNode(childNode) };
                    }
                }
                else
                {
                    result[nodeName] = ProcessChildNode(childNode);
                }
            }
            else if (childNode.NodeType == XmlNodeType.Text)
            {
                return childNode.Value?.Trim();
            }
        }

        return JsonSerializer.Serialize(new { Data = result }, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private object ProcessChildNode(XmlNode node)
    {
        if (node.ChildNodes.Count == 1 && node.ChildNodes[0].NodeType == XmlNodeType.Text)
        {
            return node.InnerText?.Trim();
        }
        else
        {
            var childResult = new Dictionary<string, object>();

            // Обрабатываем атрибуты
            if (node.Attributes != null && node.Attributes.Count > 0)
            {
                foreach (XmlAttribute attr in node.Attributes)
                {
                    childResult[$"@{attr.Name}"] = attr.Value;
                }
            }

            // Обрабатываем дочерние элементы
            foreach (XmlNode childNode in node.ChildNodes)
            {
                if (childNode.NodeType == XmlNodeType.Element)
                {
                    childResult[childNode.Name] = ProcessChildNode(childNode);
                }
            }

            return childResult;
        }
    }

    private void SaveToFile(string xmlContent, string jsonContent)
    {
        try
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xmlContent);

            XmlNode typeNode = doc.SelectSingleNode("/Data/Type");
            string messageType = typeNode?.InnerText ?? "Unknown";

            string date = DateTime.Now.ToString("yyyy-MM-dd");
            string filename = $"{messageType}-{date}.log";
            string filepath = Path.Combine(logDirectory, filename);

            // Читаем текущее количество записей
            int recordCount = 0;
            bool fileExists = File.Exists(filepath);

            if (fileExists)
            {
                string firstLine = File.ReadLines(filepath).FirstOrDefault();
                if (firstLine != null && firstLine.StartsWith("Records:"))
                {
                    int.TryParse(firstLine.Split(':')[1].Trim(), out recordCount);
                }
            }

            recordCount++;

            // Если файл существует, обновляем счетчик в начале
            if (fileExists)
            {
                var lines = File.ReadAllLines(filepath).ToList();
                if (lines.Count > 0 && lines[0].StartsWith("Records:"))
                {
                    lines[0] = $"Records:{recordCount}";
                    File.WriteAllLines(filepath, lines);
                }
            }

            // Записываем новую запись в файл
            using (var writer = new StreamWriter(filepath, true))
            {
                // Если файл новый, записываем счетчик первым
                if (!fileExists)
                {
                    writer.WriteLine($"Records:{recordCount}");
                }

                writer.WriteLine($"=== Record {recordCount} ===");
                writer.WriteLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine("XML:");
                writer.WriteLine(xmlContent);
                writer.WriteLine("JSON:");
                writer.WriteLine(jsonContent);
                writer.WriteLine("=== End Record ===");
                writer.WriteLine();
            }

            Console.WriteLine($"Saved {messageType} message to {filename}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"File save error: {ex.Message}");
        }
    }

    public void Stop()
    {
        listener?.Stop();
        listener?.Close();
    }
}