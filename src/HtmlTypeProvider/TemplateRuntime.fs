module HtmlTypeProvider.TemplateRuntime

open System.Globalization
open HtmlTypeProvider.TemplatingInternals

// `${Word}` is a hole; `$$` in a run of dollars ending at `{` is an escape
// that collapses to a literal `$` (so `$${name}` renders as literal `${name}`).
// These are the tokens of the regex `\$\$(?=\$*\{)|\$\{(\w+)\}`, scanned by hand
// so that the runtime needs no System.Text.RegularExpressions, which a zero03
// program doesn't have.
// Keep in sync with the compile-time tokenizer in HtmlTypeProvider.Provider/Parsing.fs.

/// What `\w` matches in a .NET regex: [\p{L}\p{Mn}\p{Nd}\p{Pc}].
let private isWordChar (c: char) =
    match System.Char.GetUnicodeCategory c with
    | UnicodeCategory.UppercaseLetter
    | UnicodeCategory.LowercaseLetter
    | UnicodeCategory.TitlecaseLetter
    | UnicodeCategory.ModifierLetter
    | UnicodeCategory.OtherLetter
    | UnicodeCategory.NonSpacingMark
    | UnicodeCategory.DecimalDigitNumber
    | UnicodeCategory.ConnectorPunctuation -> true
    | _ -> false

/// The token starting at `i`: its length, and for a hole its name (null for a
/// `$$` escape). The length is 0 when no token starts there.
let private tokenAt (s: string) (i: int) : struct (int * string) =
    if s.[i] <> '$' || i + 1 >= s.Length then struct (0, null)
    elif s.[i + 1] = '$' then
        let mutable j = i + 2
        while j < s.Length && s.[j] = '$' do
            j <- j + 1
        if j < s.Length && s.[j] = '{' then struct (2, null) else struct (0, null)
    elif s.[i + 1] = '{' then
        let mutable j = i + 2
        while j < s.Length && isWordChar s.[j] do
            j <- j + 1
        if j > i + 2 && j < s.Length && s.[j] = '}' then
            struct (j + 1 - i, s.Substring(i + 2, j - i - 2))
        else struct (0, null)
    else struct (0, null)

/// Extract unique hole names from a template string, in order of first occurrence.
/// Escaped holes ($${name}) are not counted.
let ExtractHoleNames (template: string) : string[] =
    let seen = System.Collections.Generic.HashSet<string>()
    let result = ResizeArray<string>()
    let mutable i = 0
    while i < template.Length do
        let struct (length, name) = tokenAt template i
        if length = 0 then
            i <- i + 1
        else
            if not (isNull name) && seen.Add(name) then
                result.Add(name)
            i <- i + length
    result.ToArray()

/// Validate that the runtime template has exactly the same holes as the compile-time template.
/// Returns null if valid, or an error message string if not.
let ValidateHoles (expectedHoles: string[]) (runtimeTemplate: string) : string =
    let runtimeHoles = ExtractHoleNames runtimeTemplate
    let expected = System.Collections.Generic.HashSet<string>(expectedHoles)
    let actual = System.Collections.Generic.HashSet<string>(runtimeHoles)
    if expected.SetEquals(actual) then null
    else
        let missing = expected |> Seq.filter (fun h -> not (actual.Contains h)) |> Seq.toArray
        let extra = actual |> Seq.filter (fun h -> not (expected.Contains h)) |> Seq.toArray
        let parts = ResizeArray<string>()
        if missing.Length > 0 then
            parts.Add(sprintf "Missing holes: %s" (System.String.Join(", ", missing)))
        if extra.Length > 0 then
            parts.Add(sprintf "Unexpected holes: %s" (System.String.Join(", ", extra)))
        System.String.Join("; ", parts)

/// Validate and set the runtime override on a TemplateNode.
/// Throws ArgumentException if holes don't match.
let InitWithOverride (node: TemplateNode) (holeNames: string[]) (runtimeTemplate: string) =
    let error = ValidateHoles holeNames runtimeTemplate
    if not (isNull error) then
        invalidArg "runtimeTemplate"
            (sprintf "Runtime template holes do not match compile-time template. %s" error)
    node.HoleNames <- holeNames
    node.RuntimeTemplate <- runtimeTemplate

/// Render a rawText template by substituting ${Hole} placeholders with hole values
/// and collapsing $$ escapes to a literal $.
let RenderRawText (template: string) (holeNames: string[]) (holes: obj[]) : string =
    let holeMap = System.Collections.Generic.Dictionary<string, int>()
    for i = 0 to holeNames.Length - 1 do
        holeMap.[holeNames.[i]] <- i
    let sb = System.Text.StringBuilder(template.Length)
    let mutable i = 0
    while i < template.Length do
        let struct (length, name) = tokenAt template i
        if length = 0 then
            sb.Append(template.[i]) |> ignore
            i <- i + 1
        else
            if isNull name then
                sb.Append('$') |> ignore
            else
                match holeMap.TryGetValue(name) with
                | true, idx -> sb.Append(string holes.[idx]) |> ignore
                | _ -> sb.Append(template, i, length) |> ignore
            i <- i + length
    sb.ToString()
