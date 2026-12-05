using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LiturgyTools;

public sealed record PsalmLine(string Text, bool Indented);

public class PsalmParser
{
    public static (string V, PsalmLine[] Lines)[] GetPsalm(string book, int chapter, string verseRange, string translation)
    {
        string fileName = Path.Combine(LiturgicalData.FindDataDirectory(), $"{book}_{translation}.csv");
        if (!File.Exists(fileName))
        {
            throw new FileNotFoundException($"File '{fileName}' not found.");
        }

        var verseData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string csvContent = File.ReadAllText(fileName);
        var parsedCsv = ParseCsv(csvContent);

        var chapterVerses = new List<int>();

        // Populate dictionary: Key is PSALM:1:1, Value is the verse text
        foreach (var row in parsedCsv)
        {
            if (row.Count >= 2)
            {
                string key = row[0].Trim();
                verseData[key] = row[1];

                // Keep track of verses in the requested chapter to handle the "none" fallback
                var parts = key.Split(':');
                if (parts.Length == 3 && 
                    parts[0].Equals(book, StringComparison.OrdinalIgnoreCase) && 
                    int.TryParse(parts[1], out int c) && c == chapter &&
                    int.TryParse(parts[2], out int v))
                {
                    chapterVerses.Add(v);
                }
            }
        }

        var versesToFetch = new HashSet<int>();

        // Handle full chapters where required verses were parsed as "none"
        if (string.IsNullOrWhiteSpace(verseRange) || verseRange.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var v in chapterVerses) versesToFetch.Add(v);
        }
        else
        {
            // Split by commas for disjointed ranges
            var segments = verseRange.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var segment in segments)
            {
                var cleanSegment = segment.Trim();
                if (cleanSegment.Contains("-"))
                {
                    var rangeParts = cleanSegment.Split('-');
                    int start = ParseVerseNumber(rangeParts[0]);
                    int end = ParseVerseNumber(rangeParts[1]);
                    for (int i = start; i <= end; i++)
                    {
                        versesToFetch.Add(i);
                    }
                }
                else
                {
                    versesToFetch.Add(ParseVerseNumber(cleanSegment));
                }
            }
        }

        var resultList = new List<(string V, PsalmLine[] Lines)>();
        var sortedVerses = versesToFetch.OrderBy(v => v).ToList();

        for (int i = 0; i < sortedVerses.Count; i++)
        {
            int v = sortedVerses[i];
            string key = $"{book.ToUpper()}:{chapter}:{v}";
            
            if (!verseData.TryGetValue(key, out string? text) || text is null)
            {
                throw new KeyNotFoundException($"Verse {key} does not exist in the file.");
            }

            var verseLines = ParsePoeticLines(text);
            
            resultList.Add((v.ToString(), verseLines));
        }

        return resultList.ToArray();
    }

    private static PsalmLine[] ParsePoeticLines(string text)
    {
        var lines = new List<PsalmLine>();
        var current = new StringBuilder();
        bool indented = false;

        void FlushLine()
        {
            var line = current.ToString().Trim();
            if (line.Length > 0)
                lines.Add(new PsalmLine(line, indented));
            current.Clear();
            indented = false;
        }

        for (int i = 0; i < text.Length;)
        {
            if (text.AsSpan(i).StartsWith("<newline>", StringComparison.OrdinalIgnoreCase))
            {
                FlushLine();
                i += "<newline>".Length;
            }
            else if (text.AsSpan(i).StartsWith("<indent>", StringComparison.OrdinalIgnoreCase))
            {
                indented = true;
                i += "<indent>".Length;
            }
            else if (text[i] == '\r' || text[i] == '\n')
            {
                FlushLine();
                if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                i++;
            }
            else
            {
                current.Append(text[i]);
                i++;
            }
        }

        FlushLine();
        return lines.ToArray();
    }

    /// <summary>
    /// Strips alphabetical characters (like 'a' or 'b') to safely parse the integer verse number.
    /// </summary>
    private static int ParseVerseNumber(string verseStr)
    {
        var digitsOnly = new string(verseStr.Where(char.IsDigit).ToArray());
        if (int.TryParse(digitsOnly, out int result))
        {
            return result;
        }
        throw new ArgumentException($"Invalid verse format: {verseStr}");
    }

    /// <summary>
    /// A robust CSV parser that correctly handles commas and newlines inside quoted fields.
    /// </summary>
    private static List<List<string>> ParseCsv(string text)
    {
        var result = new List<List<string>>();
        var currentRow = new List<string>();
        var currentValue = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '\"')
                {
                    // Handle escaped quotes ("")
                    if (i + 1 < text.Length && text[i + 1] == '\"')
                    {
                        currentValue.Append('\"');
                        i++; 
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentValue.Append(c);
                }
            }
            else
            {
                if (c == '\"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(currentValue.ToString());
                    currentValue.Clear();
                }
                else if (c == '\r')
                {
                    // Skip carriage returns outside quotes to handle \r\n cleanly
                }
                else if (c == '\n')
                {
                    currentRow.Add(currentValue.ToString());
                    result.Add(currentRow);
                    currentRow = new List<string>();
                    currentValue.Clear();
                }
                else
                {
                    currentValue.Append(c);
                }
            }
        }

        // Add the final row if the file doesn't end with a newline
        if (currentValue.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentValue.ToString());
            result.Add(currentRow);
        }

        return result;
    }

    public record ReadingDetails(string Book, string Chapter, string RequiredVerses, string OptionalVerses);

    public static ReadingDetails ParseReading(string reading)
    {
        if (string.IsNullOrWhiteSpace(reading))
            return new ReadingDetails("None", "None", "None", "none");

        // Regex breakdown:
        // (?<book>...)     Captures the book name, including optional leading numbers (e.g., "1 John", "Psalm")
        // (?<chapter>\d+)  Captures the chapter number before the colon
        // (?<required>...) Captures the required verse range after the colon
        // (?<optional>...) Captures anything inside trailing parentheses
        var pattern = @"^(?<book>(?:\d\s+)?[A-Za-z\s]+)\s+(?<chapter>\d+)(?::\s*(?<required>[0-9\-,a-z]+))?\s*(?:\((?<optional>[0-9\-,a-z]+)\))?";
        
        var match = Regex.Match(reading.Trim(), pattern);
        
        if (!match.Success)
            return new ReadingDetails("Unknown", "Unknown", "Unknown", "none");

        string book = match.Groups["book"].Value.Trim();
        string chapter = match.Groups["chapter"].Value.Trim();
        
        string required = match.Groups["required"].Success 
            ? match.Groups["required"].Value.Trim() 
            : "none"; // Fallback if it's just a whole chapter like "Psalm 23"
            
        string optional = match.Groups["optional"].Success 
            ? match.Groups["optional"].Value.Trim() 
            : "none";

        return new ReadingDetails(book, chapter, required, optional);
    }
}