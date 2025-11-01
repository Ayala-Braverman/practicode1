using System.CommandLine;

var rootCommand = new RootCommand("Bla Bla Bla");
var bundleCommand = new Command("bundle", "bla bla bla");

rootCommand.Add(bundleCommand);
var output = new Option<FileInfo>(aliases:new[]{"--output", "-o"});
var language = new Option<List<String>>(aliases: new[] { "--language", "-l" })
{
    IsRequired = true,
    AllowMultipleArgumentsPerToken = true
};
var note = new Option<bool>(aliases: new[] { "--note", "-n" });
var sort = new Option<String>(aliases: new[] { "--sort", "-s" },getDefaultValue:()=>"name");
var removeEmptyLines = new Option<bool>(aliases: new[] { "--remove-empty-lines", "-rel" });
var author = new Option<String>(aliases: new[] { "--author", "-a" });
bundleCommand.AddOption(output);
bundleCommand.AddOption(language);
bundleCommand.AddOption(note);
bundleCommand.AddOption(sort);
bundleCommand.AddOption(author);
bundleCommand.AddOption(removeEmptyLines);

bundleCommand.SetHandler((output, language, note, sort, removeEmptyLines, author) =>
{
    string path = Directory.GetCurrentDirectory();
    var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);

    if (!(language.Count == 1 && language[0].Equals("all", StringComparison.OrdinalIgnoreCase)))
    {
        files = files.Where(f => language.Any(lang =>
            f.EndsWith($".{lang}", StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    if (files.Length == 0)
    {
        Console.WriteLine("⚠️ No files found for the given languages.");
        return;
    }

    try
    {
        using var bundledFile = File.Create(output.FullName);
        using var writer = new StreamWriter(bundledFile);

        writer.WriteLine($"שם הספק: {author}");
        foreach (var f in files)
        {
            if (note)
            {
                string relativePath = Path.GetRelativePath(path, f);
                writer.WriteLine($"// מקור: {relativePath}");
            }

            string content = File.ReadAllText(f);
            if (removeEmptyLines)
            {
                content = string.Join(Environment.NewLine,
                    content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
                           .Where(line => !string.IsNullOrWhiteSpace(line)));
            }

            writer.WriteLine(content);
            writer.WriteLine();
        }

        writer.Flush();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error writing file: {ex.Message}");
    }
}, output, language, note, sort, removeEmptyLines, author);

await rootCommand.InvokeAsync(args);


// יצירת קובץ rsp
var createRsp = new Command("create-rsp", "Create response file for bundle command");
rootCommand.AddCommand(createRsp);

createRsp.SetHandler(() =>
{
    Console.Write("Select languages (or 'all'): ");
    string languagesInput = Console.ReadLine()?.Trim() ?? "all";

    Console.Write("Include source comments? (yes/no): ");
    string noteInput = Console.ReadLine()?.Trim().ToLower() ?? "no";

    Console.Write("Sort files (name/type, default = name): ");
    string sortInput = Console.ReadLine()?.Trim().ToLower();
    if (string.IsNullOrWhiteSpace(sortInput)) sortInput = "name";

    Console.Write("Remove empty lines? (yes/no): ");
    string removeEmptyInput = Console.ReadLine()?.Trim().ToLower() ?? "no";

    Console.Write("Author name (optional): ");
    string authorInput = Console.ReadLine()?.Trim();

    Console.Write("Output file name: ");
    string outputInput = Console.ReadLine()?.Trim() ?? "bundle.txt";

    var cmdParts = new List<string> { };

    if (!string.IsNullOrWhiteSpace(languagesInput))
        cmdParts.Add($"--language {languagesInput}");

    if (noteInput == "yes" || noteInput == "y")
        cmdParts.Add("--note");

    if (!string.IsNullOrWhiteSpace(sortInput))
        cmdParts.Add($"--sort {sortInput}");

    if (removeEmptyInput == "yes" || removeEmptyInput == "y")
        cmdParts.Add("--remove-empty-lines");

    if (!string.IsNullOrWhiteSpace(authorInput))
        cmdParts.Add($"--author \"{authorInput}\"");

    if (!string.IsNullOrWhiteSpace(outputInput))
        cmdParts.Add($"--output \"{outputInput}\"");

    string fullCommand = string.Join(" ", cmdParts);

    string rspFileName = "bundle-response.rsp";
    File.WriteAllText(rspFileName, fullCommand);

    Console.WriteLine($"✅ Response file created: {rspFileName}");
    Console.WriteLine($"Run it with: dotnet @{rspFileName}");
});


