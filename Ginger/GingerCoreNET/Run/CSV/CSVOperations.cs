using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using Amdocs.Ginger.Common.InterfacesLib;

namespace Amdocs.Ginger.CoreNET.ActionsLib
{
    /// <summary>
    /// Reads and writes delimited text files for the File Data action.
    /// </summary>
    public sealed class CSVOperations : ICSVOperations
    {
        public static string SourceRowNumberMetadataKey { get; } = "__GingerCsvSourceRowNumber";

        public static bool IsSourceRowNumberColumn(DataColumn column)
        {
            return column?.ExtendedProperties.ContainsKey(SourceRowNumberMetadataKey) == true;
        }

        public static DataColumn GetSourceRowNumberColumn(DataTable table)
        {
            return table?.Columns.Cast<DataColumn>().FirstOrDefault(IsSourceRowNumberColumn);
        }

        public DataTable CSVReadData(
            string fileName,
            string filter,
            bool selectAllRows,
            string headerRowNumber,
            string delimiter,
            bool includeSourceRowNumber = false)
        {
            List<List<string>> records = Parse(File.ReadAllText(fileName), GetDelimiter(delimiter));
            int headerIndex = GetHeaderIndex(headerRowNumber);
            if (records.Count <= headerIndex)
            {
                throw new InvalidDataException("The CSV file does not contain the configured header row.");
            }

            DataTable dataTable = CreateDataTable(records[headerIndex]);
            for (int rowIndex = headerIndex + 1; rowIndex < records.Count; rowIndex++)
            {
                AddRecord(dataTable, records[rowIndex]);
            }

            string metadataColumnName = null;
            if (includeSourceRowNumber)
            {
                metadataColumnName = GetUniqueMetadataColumnName(dataTable);
                DataColumn sourceRowNumberColumn = dataTable.Columns.Add(metadataColumnName, typeof(int));
                sourceRowNumberColumn.ExtendedProperties[SourceRowNumberMetadataKey] = true;
                for (int rowIndex = 0; rowIndex < dataTable.Rows.Count; rowIndex++)
                {
                    dataTable.Rows[rowIndex][sourceRowNumberColumn] = headerIndex + 2 + rowIndex;
                }
            }

            DataView view = dataTable.DefaultView;
            if (!string.IsNullOrWhiteSpace(filter))
            {
                view.RowFilter = NormalizeFilterOperators(filter);
            }

            DataTable result;
            if (selectAllRows)
            {
                result = view.ToTable();
            }
            else
            {
                result = view.Count == 0 ? dataTable.Clone() : view.ToTable().AsEnumerable().Take(1).CopyToDataTable();
            }

            if (metadataColumnName != null && result.Columns.Contains(metadataColumnName))
            {
                result.Columns[metadataColumnName].ExtendedProperties[SourceRowNumberMetadataKey] = true;
            }

            return result;
        }

        private static string GetUniqueMetadataColumnName(DataTable dataTable)
        {
            string candidate = SourceRowNumberMetadataKey;
            int suffix = 1;
            while (dataTable.Columns.Contains(candidate))
            {
                candidate = $"{SourceRowNumberMetadataKey}_{suffix++}";
            }

            return candidate;
        }

        public bool CSVWriteData(
            string fileName,
            string filter,
            List<Tuple<string, object>> updateValues,
            string headerRowNumber,
            string delimiter,
            bool updateAllRows)
        {
            if (updateValues == null || updateValues.Count == 0)
            {
                return false;
            }

            char separator = GetDelimiter(delimiter);
            List<List<string>> records = Parse(File.ReadAllText(fileName), separator);
            int headerIndex = GetHeaderIndex(headerRowNumber);
            if (records.Count <= headerIndex)
            {
                throw new InvalidDataException("The CSV file does not contain the configured header row.");
            }

            DataTable dataTable = CreateDataTable(records[headerIndex]);
            for (int rowIndex = headerIndex + 1; rowIndex < records.Count; rowIndex++)
            {
                AddRecord(dataTable, records[rowIndex]);
            }

            DataRow[] matchingRows = string.IsNullOrWhiteSpace(filter)
                ? dataTable.Select()
                : dataTable.Select(NormalizeFilterOperators(filter));

            if (!updateAllRows)
            {
                matchingRows = matchingRows.Take(1).ToArray();
            }

            if (matchingRows.Length == 0)
            {
                return false;
            }

            foreach (DataRow row in matchingRows)
            {
                foreach (Tuple<string, object> update in updateValues)
                {
                    string columnName = update.Item1.Replace("[", string.Empty).Replace("]", string.Empty).Trim();
                    if (!dataTable.Columns.Contains(columnName))
                    {
                        throw new ArgumentException($"CSV column '{columnName}' does not exist.");
                    }

                    row[columnName] = update.Item2?.ToString() ?? string.Empty;
                }
            }

            for (int rowIndex = 0; rowIndex < dataTable.Rows.Count; rowIndex++)
            {
                int recordIndex = headerIndex + 1 + rowIndex;
                List<string> updatedRecord = dataTable.Rows[rowIndex].ItemArray
                    .Select(value => value?.ToString() ?? string.Empty)
                    .ToList();
                if (records[recordIndex].Count > updatedRecord.Count)
                {
                    updatedRecord.AddRange(records[recordIndex].Skip(updatedRecord.Count));
                }

                records[recordIndex] = updatedRecord;
            }

            string output = string.Join(
                Environment.NewLine,
                records.Select(record => string.Join(separator, record.Select(value => Escape(value, separator)))));
            if (records.Count > 0)
            {
                output += Environment.NewLine;
            }

            File.WriteAllText(fileName, output, new UTF8Encoding(false));
            return true;
        }

        private static string NormalizeFilterOperators(string filter)
        {
            StringBuilder normalized = new();
            for (int index = 0; index < filter.Length;)
            {
                if (filter[index] == '\'')
                {
                    normalized.Append(filter[index++]);
                    while (index < filter.Length)
                    {
                        normalized.Append(filter[index]);
                        if (filter[index] == '\'')
                        {
                            if (index + 1 < filter.Length && filter[index + 1] == '\'')
                            {
                                normalized.Append(filter[++index]);
                            }
                            else
                            {
                                index++;
                                break;
                            }
                        }
                        index++;
                    }
                    continue;
                }

                if (filter[index] == '[')
                {
                    normalized.Append(filter[index++]);
                    while (index < filter.Length)
                    {
                        normalized.Append(filter[index]);
                        if (filter[index] == ']')
                        {
                            index++;
                            break;
                        }
                        index++;
                    }
                    continue;
                }

                if (char.IsLetter(filter[index]) || filter[index] == '_')
                {
                    int tokenStart = index;
                    while (index < filter.Length && (char.IsLetterOrDigit(filter[index]) || filter[index] == '_'))
                    {
                        index++;
                    }

                    string token = filter[tokenStart..index];
                    if (token.Equals("and", StringComparison.OrdinalIgnoreCase) ||
                        token.Equals("or", StringComparison.OrdinalIgnoreCase))
                    {
                        int lookahead = index;
                        while (lookahead < filter.Length && char.IsWhiteSpace(filter[lookahead]))
                        {
                            lookahead++;
                        }

                        if (lookahead < filter.Length && filter[lookahead] == '=')
                        {
                            normalized.Append('[').Append(token).Append(']');
                        }
                        else
                        {
                            normalized.Append(token.ToUpperInvariant());
                        }
                    }
                    else
                    {
                        normalized.Append(token);
                    }
                    continue;
                }

                normalized.Append(filter[index++]);
            }

            return normalized.ToString();
        }

        private static DataTable CreateDataTable(List<string> headers)
        {
            DataTable dataTable = new();
            HashSet<string> columnNames = new(StringComparer.OrdinalIgnoreCase);

            for (int index = 0; index < headers.Count; index++)
            {
                string name = string.IsNullOrWhiteSpace(headers[index]) ? $"Column{index + 1}" : headers[index].Trim();
                string uniqueName = name;
                int suffix = 2;
                while (!columnNames.Add(uniqueName))
                {
                    uniqueName = $"{name}_{suffix++}";
                }

                dataTable.Columns.Add(uniqueName);
            }

            return dataTable;
        }

        private static void AddRecord(DataTable dataTable, List<string> values)
        {
            DataRow row = dataTable.NewRow();
            for (int index = 0; index < dataTable.Columns.Count; index++)
            {
                row[index] = index < values.Count ? values[index] : string.Empty;
            }

            dataTable.Rows.Add(row);
        }

        private static List<List<string>> Parse(string content, char separator)
        {
            List<List<string>> records = [];
            List<string> record = [];
            StringBuilder field = new();
            bool insideQuotes = false;
            bool recordStarted = false;

            for (int index = 0; index < content.Length; index++)
            {
                char current = content[index];
                if (current == '"')
                {
                    recordStarted = true;
                    if (insideQuotes && index + 1 < content.Length && content[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        insideQuotes = !insideQuotes;
                    }
                }
                else if (current == separator && !insideQuotes)
                {
                    recordStarted = true;
                    record.Add(field.ToString());
                    field.Clear();
                }
                else if ((current == '\r' || current == '\n') && !insideQuotes)
                {
                    if (current == '\r' && index + 1 < content.Length && content[index + 1] == '\n')
                    {
                        index++;
                    }

                    record.Add(field.ToString());
                    field.Clear();
                    records.Add(record);

                    record = [];
                    recordStarted = false;
                }
                else
                {
                    recordStarted = true;
                    field.Append(current);
                }
            }

            if (recordStarted || field.Length > 0 || record.Count > 0)
            {
                record.Add(field.ToString());
                records.Add(record);
            }

            return records;
        }

        private static string Escape(string value, char separator)
        {
            if (value.Contains('"') || value.Contains(separator) || value.Contains('\r') || value.Contains('\n'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            return value;
        }

        private static char GetDelimiter(string delimiter)
        {
            return delimiter switch
            {
                "\\t" or "Tab" => '\t',
                ";" or "Semicolon (;)" => ';',
                "|" or "Pipe (|)" => '|',
                _ => ','
            };
        }

        private static int GetHeaderIndex(string headerRowNumber)
        {
            return int.TryParse(headerRowNumber, out int rowNumber) && rowNumber > 0 ? rowNumber - 1 : 0;
        }

        public void Dispose()
        {
            // CSV operations use short-lived File APIs and do not own disposable resources.
        }
    }
}
