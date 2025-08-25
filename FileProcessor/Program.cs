FileProcessor processor = new FileProcessor();

Console.WriteLine("Starting file processing...");
Console.WriteLine("Press Ctrl+C to stop");

Console.CancelKeyPress += OnCancelKeyPress;

AppDomain.CurrentDomain.ProcessExit += (sender, e) => processor.SaveStateBeforeExit();

try
{
    while (true)
    {
        processor.ProcessFiles();
        Thread.Sleep(5000);
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    processor.SaveStateBeforeExit();
}

void OnCancelKeyPress(object sender, ConsoleCancelEventArgs e)
{
    Console.WriteLine("\nStopping processor...");
    processor.SaveStateBeforeExit();
    e.Cancel = true; 
    Environment.Exit(0);
}