using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace SqlDependencySorter
{
    public class Sorter
    {

        public static string Run(Setting s)
        {

            var files = GetFiles(s);

            var list = SortSql(files);

            return WriteFile(files, list);

        }

        public static List<(string fileName, Encoding? encoding)> GetFiles(Setting s)
        {
            EncodingAutoDetection.EncodingDetector encodingDetector = new EncodingAutoDetection.EncodingDetector();

            List<(string fileName, Encoding? encoding)> files = new List<(string, Encoding?)>();
            foreach (var directory in s.Directories)
            {
                files.AddRange(Directory.GetFiles(directory, s.Pattern, s.Option).Select(x => (x, (Encoding?)encodingDetector.GetFileEncoding(x))));
            }

            return files;
        }

        public static List<DbObject> SortSql(List<(string fileName, Encoding? encoding)> files)
        {

            List<DbObject> list = new List<DbObject>();



            foreach (var file in files)
            {
                if (file.encoding != null)
                {
                    var lines = File.ReadAllLines(file.fileName, file.encoding);
                    var obj = ReadSqlFile(lines, file.fileName);
                    if (obj != null)
                    {
                        list.Add(obj);
                    }
                }
            }

            Console.WriteLine(list.Count);


            foreach (var file in files)
            {
                if (file.encoding != null)
                {
                    var text = File.ReadAllText(file.fileName, file.encoding).Trim();

                    AnalyzeContainsObject(file.fileName, text, ref list);
                }
            }


            list = list.OrderBy(x => x.ObjectType).ThenBy(x => x.DependOnObject.Count).ThenBy(x => x.Name).ToList();

            list = Sort(list);
            return list;
        }

        public static string WriteFile(List<(string fileName, Encoding? encoding)> files, List<DbObject> list)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("SET CLIENT_ENCODING TO \"UTF-8\";");
            for (int i = 0; i < list.Count; i++)
            {
                var fileObj = files.First(x => x.fileName == list[i].DeclaredFilePath);

                Console.WriteLine(fileObj.fileName);

                var fileText = File.ReadAllText(fileObj.fileName, fileObj.encoding ?? Encoding.UTF8);
                if (!fileText.EndsWith(";"))
                {
                    //ファイル末尾にセミコロンがない場合つける
                    fileText += ";";
                }
                if (fileText.StartsWith("SET CLIENT_ENCODING TO ") || fileText.StartsWith("set client_encoding to "))
                {
                    //Encoding設定はコメント化する
                    fileText = "--" + fileText;
                }

                sb.AppendLine(fileText);

            }

            string path = Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? string.Empty, $"combinedfile{DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss")}.sql");


            File.WriteAllText(path, sb.ToString());

            return path;
        }


        private static DbObject? ReadSqlFile(string[] lines, string filePath)
        {
            // 1ファイル＝先頭のCREATE文1つを、そのファイルの主オブジェクトとして扱う。
            // (プロシージャ本体内の一時テーブル等は無視され、出力の二重書き出しも防げる)
            foreach (var line in lines)
            {
                var upperLine = line.ToUpper();

                if (upperLine.Contains("DROP ")) { continue; }

                if (!upperLine.Contains("CREATE ") && !upperLine.Contains("OR REPLACE ")) { continue; }

                if (upperLine.Contains(" TABLE "))
                {
                    string tableName = ExtractObjectName(line, " TABLE ", skipIfNotExists: true);
                    return new DbObject { ObjectType = DbObjectTypes.Table, Name = tableName, DeclaredFilePath = filePath };
                }
                else if (upperLine.Contains(" VIEW "))
                {
                    const string TYPE_TEXT = " VIEW ";
                    int startIdx = upperLine.IndexOf(TYPE_TEXT) + TYPE_TEXT.Length;

                    int endIdx = upperLine.IndexOf(" AS ", startIdx);
                    if (endIdx == -1) { endIdx = upperLine.Length; }
                    string viewName = line.Substring(startIdx, endIdx - startIdx).Trim();
                    return new DbObject { ObjectType = DbObjectTypes.View, Name = viewName, DeclaredFilePath = filePath };
                }
                else if (upperLine.Contains(" PROCEDURE "))
                {
                    const string TYPE_TEXT = " PROCEDURE ";
                    int startIdx = upperLine.IndexOf(TYPE_TEXT) + TYPE_TEXT.Length;
                    int endIdx = upperLine.IndexOf("(", startIdx);
                    if (endIdx == -1) { endIdx = upperLine.Length; }

                    string funcName = line.Substring(startIdx, endIdx - startIdx).Trim();
                    return new DbObject { ObjectType = DbObjectTypes.Procedure, Name = funcName, DeclaredFilePath = filePath };
                }
                else if (upperLine.Contains(" FUNCTION "))
                {
                    const string TYPE_TEXT = " FUNCTION ";
                    int startIdx = upperLine.IndexOf(TYPE_TEXT) + TYPE_TEXT.Length;
                    int endIdx = upperLine.IndexOf("(", startIdx);
                    if (endIdx == -1) { endIdx = upperLine.Length; }

                    string funcName = line.Substring(startIdx, endIdx - startIdx).Trim();
                    return new DbObject { ObjectType = DbObjectTypes.Function, Name = funcName, DeclaredFilePath = filePath };
                }
                else if (upperLine.Contains(" TRIGGER "))
                {
                    const string TYPE_TEXT = " TRIGGER ";
                    int startIdx = upperLine.IndexOf(TYPE_TEXT) + TYPE_TEXT.Length;
                    int endIdx = upperLine.IndexOf(" ", startIdx);
                    if (endIdx == -1) { endIdx = upperLine.Length; }

                    string triggerName = line.Substring(startIdx, endIdx - startIdx).Trim();
                    return new DbObject { ObjectType = DbObjectTypes.Trigger, Name = triggerName, DeclaredFilePath = filePath };
                }
            }

            return null;
        }

        /// <summary>
        /// CREATE文の型キーワード(例 " TABLE ")の後ろからオブジェクト名を切り出す。
        /// 名前は "(" もしくは空白で終わるものとして扱う。
        /// </summary>
        private static string ExtractObjectName(string line, string typeText, bool skipIfNotExists)
        {
            var upperLine = line.ToUpper();
            int startIdx = upperLine.IndexOf(typeText) + typeText.Length;

            // 先頭の空白を読み飛ばす
            while (startIdx < line.Length && char.IsWhiteSpace(line[startIdx])) { startIdx++; }

            // "IF NOT EXISTS" を読み飛ばす
            if (skipIfNotExists)
            {
                const string IF_NOT_EXISTS = "IF NOT EXISTS";
                if (startIdx + IF_NOT_EXISTS.Length <= upperLine.Length
                    && upperLine.Substring(startIdx, IF_NOT_EXISTS.Length) == IF_NOT_EXISTS)
                {
                    startIdx += IF_NOT_EXISTS.Length;
                    while (startIdx < line.Length && char.IsWhiteSpace(line[startIdx])) { startIdx++; }
                }
            }

            // オブジェクト名は "(" または空白で終わる
            int endIdx = line.Length;
            for (int i = startIdx; i < line.Length; i++)
            {
                if (line[i] == '(' || char.IsWhiteSpace(line[i]))
                {
                    endIdx = i;
                    break;
                }
            }

            return line.Substring(startIdx, endIdx - startIdx).Trim();
        }

        private static void AnalyzeContainsObject(string filePath, string text, ref List<DbObject> list)
        {
            var obj = list.First(x => x.DeclaredFilePath == filePath);

            foreach (var item in list)
            {
                if (text.ToLower().Contains(item.Name.ToLower()) && item.Name.ToLower() != obj.Name.ToLower())
                {
                    obj.DependOnObject.Add(item);
                }
            }
        }

        private static List<DbObject> Sort(List<DbObject> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var child = list[i].DependOnObject;
                if (child.Count > 0)
                {

                    int newIdx = i;
                    foreach (var item in child)
                    {
                        int idx = list.FindIndex(x => x.Name == item.Name);
                        if (idx > newIdx)
                        {
                            newIdx = idx + 1;
                        }
                    }
                    if (i != newIdx)
                    {
                        var moveItem = list[i];
                        list.Insert(newIdx, moveItem);
                        list.RemoveAt(i);
                        i--;
                    }
                }
            }

            return list;

        }

    }
}
