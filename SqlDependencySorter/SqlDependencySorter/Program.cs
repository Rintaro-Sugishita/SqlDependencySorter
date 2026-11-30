using SqlDependencySorter;


bool isWait = false;

if (args.Length > 0)
{
    if (!args.Contains("--c"))
    {
        isWait = true;
    }


    if (args.Contains("--g"))
    {
        new Setting().Save();
        Console.WriteLine("sample setting file is generated.");
        if (isWait) { Console.ReadKey(); }
        return;
    }
    else if (args.Contains("--help") || args.Contains("/?"))
    {
        Console.WriteLine(
            "Sort DDL files and merge a file.\n" +
            "\n" +
            "SqlDependencySorter [--g] [--m] [--c] [--help] [/?]\n" +
            "options: \n" +
            "          --g: generate sample setting file.\n" +
            "          --m: generate a mermaid dependency graph instead of a merged sql file.\n" +
            "          --c: exit application without waiting for user key input.\n" +
            "" +
            "" +
            "");
        if (isWait) { Console.ReadKey(); }
        return;
    }
    else if (args.Contains("--m"))
    {
        if (File.Exists(Setting.GetSavePath()))
        {
            var mermaidFile = MermaidCreater.Run(Setting.Load());
            Console.WriteLine(mermaidFile);
            Console.WriteLine("mermaid file is generated.");
        }
        else
        {
            Console.WriteLine("setting file is not found.\n" +
                "please run with --g option.");
        }
        if (isWait) { Console.ReadKey(); }
        return;
    }

}

if (File.Exists(Setting.GetSavePath()))
{
    var file = Sorter.Run(Setting.Load());
    Console.WriteLine(file);
    Console.WriteLine($"sql file is generated.");
}
else
{
    Console.WriteLine("setting file is not found.\n" +
        "please run with --g option.");
}

if (isWait) { Console.ReadKey(); }

