using System;
using System.Collections.Generic;
using System.Text;

namespace KruChaang.Games
{
    public sealed class LocalizationTable
    {
        private const string FallbackLanguage = "English";

        private readonly Dictionary<string, string[]> _rows = new Dictionary<string, string[]>();
        private readonly Dictionary<string, int> _columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Keys => _rows.Keys;

        public static LocalizationTable Parse(string csv)
        {
            var table = new LocalizationTable();
            var records = ReadRecords(csv ?? string.Empty);
            if (records.Count == 0)
            {
                return table;
            }

            var header = records[0];
            for (var i = 1; i < header.Count; i++)
            {
                table._columns[header[i].Trim()] = i;
            }

            for (var r = 1; r < records.Count; r++)
            {
                var record = records[r];
                var key = record[0].Trim();
                if (key.Length == 0)
                {
                    continue;
                }

                table._rows[key] = record.ToArray();
            }

            return table;
        }

        public bool TryGet(string key, string languageName, out string text)
        {
            text = null;
            if (key == null || !_rows.TryGetValue(key, out var row))
            {
                return false;
            }

            if (languageName != null && _columns.TryGetValue(languageName, out var column) && Read(row, column, out text))
            {
                return true;
            }

            text = null;
            if (_columns.TryGetValue(FallbackLanguage, out var english) && Read(row, english, out text))
            {
                return true;
            }

            text = null;
            return false;
        }

        private static bool Read(string[] row, int column, out string text)
        {
            text = column < row.Length ? row[column] : null;
            return !string.IsNullOrEmpty(text);
        }

        private static List<List<string>> ReadRecords(string csv)
        {
            var records = new List<List<string>>();
            var record = new List<string>();
            var field = new StringBuilder();
            var quoted = false;
            var i = csv.Length > 0 && csv[0] == '\uFEFF' ? 1 : 0;

            void EndField()
            {
                record.Add(field.ToString());
                field.Clear();
            }

            void EndRecord()
            {
                EndField();
                if (record.Count > 1 || record[0].Length > 0)
                {
                    records.Add(record);
                }

                record = new List<string>();
            }

            for (; i < csv.Length; i++)
            {
                var c = csv[i];
                if (quoted)
                {
                    if (c != '"')
                    {
                        field.Append(c);
                    }
                    else if (i + 1 < csv.Length && csv[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }

                    continue;
                }

                switch (c)
                {
                    case '"':
                        quoted = true;
                        break;
                    case ',':
                        EndField();
                        break;
                    case '\r':
                        if (i + 1 < csv.Length && csv[i + 1] == '\n')
                        {
                            i++;
                        }

                        EndRecord();
                        break;
                    case '\n':
                        EndRecord();
                        break;
                    default:
                        field.Append(c);
                        break;
                }
            }

            if (field.Length > 0 || record.Count > 0)
            {
                EndRecord();
            }

            return records;
        }
    }
}
