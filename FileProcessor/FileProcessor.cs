using System.Text.Json;

public class FileProcessor
{
    private readonly string sourceDirectory = "Logs";
    private readonly string targetDirectory = "ProcessedLogs";
    private readonly string stateFile = "processing_state.json";

    private ProcessingState currentState;

    public FileProcessor()
    {
        Directory.CreateDirectory(targetDirectory);
        LoadState();
    }

    public void ProcessFiles()
    {
        // Проверяем существование папки
        if (!Directory.Exists(sourceDirectory))
        {
            Console.WriteLine($"Directory not found: {sourceDirectory}");
            Console.WriteLine("Please create Logs folder with test files");
            return;
        }

        var logFiles = Directory.GetFiles(sourceDirectory, "*.log")
            .OrderBy(f => f)
            .ToList();

        Console.WriteLine($"Found {logFiles.Count} log files");

        foreach (var file in logFiles)
        {
            string filename = Path.GetFileName(file);
            Console.WriteLine($"Processing: {filename}");

            // Пропускаем файлы, которые уже обработаны полностью
            if (currentState.ProcessedFiles.Contains(filename) &&
                currentState.CurrentRecordIndex >= GetTotalRecords(file))
            {
                Console.WriteLine($"Skipping fully processed file: {filename}");
                continue;
            }

            ProcessFile(file);
        }

        SaveState();
    }

    private void ProcessFile(string filePath)
    {
        string filename = Path.GetFileName(filePath);
        string fileType = filename.Split('-')[0];
        string datePart = filename.Split('-')[1] + "-" + filename.Split('-')[2].Split('.')[0];

        var records = ReadRecords(filePath);
        int startIndex = currentState.CurrentRecordIndex;

        for (int i = startIndex; i < records.Count; i += 100)
        {
            var batch = records.Skip(i).Take(100).ToList();
            SaveBatch(fileType, datePart, batch, i / 100 + 1);

            currentState.CurrentRecordIndex = i + batch.Count;
            currentState.LastProcessedFile = filename;
            SaveState();

            Console.WriteLine($"Processed batch {i / 100 + 1} of {filename}, records {i}-{i + batch.Count - 1}");

            // Если обработали все записи, отмечаем файл как обработанный
            if (i + batch.Count >= records.Count)
            {
                currentState.ProcessedFiles.Add(filename);
                currentState.CurrentRecordIndex = 0;
                SaveState();
            }
        }
    }

    private List<string> ReadRecords(string filePath)
    {
        var records = new List<string>();

        if (!File.Exists(filePath))
            return records;

        var lines = File.ReadAllLines(filePath).ToList();

        if (lines.Count == 0)
            return records;

        // Пропускаем первую строку с количеством записей
        for (int i = 1; i < lines.Count; i++)
        {
            if (lines[i].StartsWith("=== Record"))
            {
                var recordLines = new List<string>();
                int j = i;

                while (j < lines.Count && !lines[j].StartsWith("=== End Record ==="))
                {
                    recordLines.Add(lines[j]);
                    j++;
                }

                if (j < lines.Count)
                {
                    recordLines.Add(lines[j]); // Добавляем End Record
                    records.Add(string.Join(Environment.NewLine, recordLines));
                    i = j;
                }
            }
        }

        return records;
    }

    private void SaveBatch(string fileType, string datePart, List<string> batch, int batchNumber)
    {
        string batchFilename = $"{fileType}-{datePart}-{batchNumber:0000}.log";
        string batchPath = Path.Combine(targetDirectory, batchFilename);

        using (var writer = new StreamWriter(batchPath))
        {
            writer.WriteLine($"Records:{batch.Count}");
            writer.WriteLine($"Batch:{batchNumber}");
            writer.WriteLine($"Processed:{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine();

            foreach (var record in batch)
            {
                writer.WriteLine(record);
                writer.WriteLine();
            }
        }
    }

    private int GetTotalRecords(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return 0;

            string firstLine = File.ReadLines(filePath).First();
            if (firstLine.StartsWith("Records:"))
            {
                return int.Parse(firstLine.Split(':')[1].Trim());
            }
        }
        catch { }
        return 0;
    }

    private void LoadState()
    {
        try
        {
            if (File.Exists(stateFile))
            {
                string json = File.ReadAllText(stateFile);
                currentState = JsonSerializer.Deserialize<ProcessingState>(json) ?? new ProcessingState();
            }
            else
            {
                currentState = new ProcessingState();
            }
        }
        catch
        {
            currentState = new ProcessingState();
        }
    }

    private void SaveState()
    {
        try
        {
            string json = JsonSerializer.Serialize(currentState, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(stateFile, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving state: {ex.Message}");
        }
    }

    // Публичный метод для сохранения состояния при завершении
    public void SaveStateBeforeExit()
    {
        SaveState();
        Console.WriteLine("Processing state saved successfully.");
    }
}

public class ProcessingState
{
    public string LastProcessedFile { get; set; } = string.Empty;
    public int CurrentRecordIndex { get; set; } = 0;
    public HashSet<string> ProcessedFiles { get; set; } = new HashSet<string>();
}