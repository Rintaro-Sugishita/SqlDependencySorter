using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SqlDependencySorter
{
    internal class MermaidCreater
    {

        public static string Run(Setting s)
        {

            var files = Sorter. GetFiles(s);

            var list = Sorter.SortSql(files);

            var text = CreateMermaid(list);

            return WriteFile(text);

        }

        public static string WriteFile(string mermaidText)
        {
            string path = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? string.Empty, $"mermaid{DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss")}.md");


            File.WriteAllText(path, mermaidText);

            return path;
        }

        public static string CreateMermaid(List<DbObject> dbObjects)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("``` mermaid");
            sb.AppendLine("    graph TD");

            sb.Append("    start");

            foreach (var dbObject in dbObjects)
            {
                sb.Append("-->");
                sb.Append(dbObject.Name);
            }
            sb.Append("-->");
            sb.AppendLine("end");

            foreach (var dbObject in dbObjects)
            {
                var depends = dbObject.DependOnObject;
                foreach (var depend in depends)
                {
                    sb.AppendLine($"    {depend.Name}-.->{dbObject.Name}");
                }
            }

            sb.AppendLine("```");
            return sb.ToString();
        }

    }
}
