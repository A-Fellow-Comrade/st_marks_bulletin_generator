using LiturgyTools;

namespace st_mark_bulletin_generator.Models;

public class Bulletin
{
    public DateOnly? Date { get; set; }                // the Sunday
    public string ServiceTime { get; set; } = "";      // "10 a.m."
    public string SundayName { get; set; } = "";       // "the nineteenth Sunday after Pentecost"
    public string Minister { get; set; } = "";
    public string Organist { get; set; } = "";
    // Printed on the front cover under the date and time. "" = nothing is printed.
    public string CoverSundayName { get; set; } = "";
    public string SettingName { get; set; } = "";    // "Setting Three"
    public int? SettingPage { get; set; }            // 184
    public string Prelude { get; set; } = "";          // the title; printed in italics
    public string PreludeComposer { get; set; } = "";  // printed in (parentheses) after the title
    public int? OpeningHymn { get; set; }
    public string OpeningTitle { get; set; } = ""; //as shown in the form
    public string Creed { get; set; } = "";          // "Nicene Creed"
    public string CreedPages { get; set; } = "";     // "158"
    public int? HymnOfTheDay { get; set; }
    public string DayTitle { get; set; } = "";    
    public int? ClosingHymn { get; set; }
    public string ClosingTitle { get; set; } = "";
    public string Postlude { get; set; } = "";         // the title; printed in italics
    public string PostludeComposer { get; set; } = ""; // printed in (parentheses) after the title
    public string OffertoryTitle { get; set; } = "";   // optional; the whole Offertory line is left out when title and composer are both empty
    public string OffertoryComposer { get; set; } = "";
    public string PsalmTitle { get; set; } = "";
    public (string V, PsalmLine[] Lines)[] Psalm { get; set; } = Array.Empty<(string V, PsalmLine[] Lines)>();
    public string Announcements { get; set; } = "";  // rich text (HTML), one per paragraph
    public string Acknowledgements { get; set; } = ""; // rich text (HTML): thank-yous

    // null → pick randomly at render time
    public string? CoverImagePath { get; set; }
}