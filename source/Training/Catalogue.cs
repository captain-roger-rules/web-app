namespace CaptainRoger.Training;

public sealed record Rule(
    string Id, string Label, string Text, bool TestTogether, Rule[] Children,
    string? Section = null, string? OpeningLabel = null)
{
    public string DisplayId => Section is null || Id.StartsWith("Annex ", StringComparison.Ordinal)
        ? Id
        : $"Rule {Id}";

    public string ParagraphLabel => Id.StartsWith("Annex ", StringComparison.Ordinal) ? Id : $"{Id} ({Label})";

    public bool HasSeparateChildren => !TestTogether && Children.Length > 0;

    // For Rule 18(a)–(c), the opening is the cue and the numbered list is the answer.
    public string RecallText => TestTogether
        ? string.Join('\n', Children.Select(child => $"{child.Id[(Id.Length + 1)..^1]}. {child.Text}")).TrimEnd('.')
        : Text;

    public IEnumerable<Rule> DescendantsAndSelf()
    {
        yield return this;
        foreach (var child in Children)
        {
            foreach (var descendant in child.DescendantsAndSelf())
            {
                yield return descendant;
            }
        }
    }

    public IEnumerable<Rule> RecallUnits()
    {
        if (Text.Length > 0)
        {
            yield return this;
        }

        if (TestTogether) yield break;

        foreach (var child in Children)
        {
            foreach (var paragraph in child.RecallUnits())
            {
                yield return paragraph;
            }
        }
    }

    public string FullText() => string.Join('\n', FormatParagraph(this, ""));

    private static IEnumerable<string> FormatParagraph(Rule rule, string marker)
    {
        if (rule.Text.Length > 0)
        {
            yield return marker.Length > 0 ? $"{marker} {rule.Text}" : rule.Text;
        }

        foreach (var child in rule.Children)
        {
            // A heading without words shares its marker with the first numbered paragraph.
            var parentMarker = rule.Text.Length == 0 && ReferenceEquals(child, rule.Children[0]) ? marker : "";
            var childMarker = child.Id[child.Id.LastIndexOf('(')..];
            foreach (var line in FormatParagraph(child, parentMarker + childMarker))
            {
                yield return line;
            }
        }
    }
}

public sealed record ChoiceField(string Name, string[] Options, string Correct);

public sealed record Light(int Row, int Column, string Colour);

public sealed record PracticalQuestion(
    string Id, string RuleId, string Prompt, string Explanation,
    ChoiceField[]? Fields = null, Light[]? Lights = null, bool Draw = false, string[]? Shapes = null,
    int[]? Sound = null)
{
    public string Format => Draw ? "Place the lights" : Lights is not null ? "Identify the lights"
        : Shapes is not null ? "Recognise the shapes" : Sound is not null ? "Recognise the signal" : "Practical knowledge";

    public int Score(IReadOnlyDictionary<string, string> choices, IReadOnlyCollection<Light> placed)
    {
        if (Draw)
        {
            // Row numbers are only a drawing aid. Compare the order and alignment of the lights.
            return DrawPattern(placed) == DrawPattern(Lights ?? []) ? 100 : 0;
        }

        var fields = Fields ?? [];
        var correct = fields.Count(field =>
            choices.TryGetValue(field.Name, out var choice) && choice == field.Correct);
        return fields.Length == 0 ? 0 : (int)Math.Floor(100d * correct / fields.Length);
    }

    private static string DrawPattern(IEnumerable<Light> lamps) => string.Join('/',
        lamps.GroupBy(lamp => lamp.Row).OrderBy(group => group.Key)
            .Select(group => string.Join(',', group.OrderBy(lamp => lamp.Column)
                .Select(lamp => $"{lamp.Column}:{lamp.Colour}"))));
}

public sealed record TestPrompt(Rule Rule, Rule? Paragraph, PracticalQuestion? Question)
{
    public string Id => Paragraph?.Id ?? Question!.Id;
    public string Expected => Paragraph?.RecallText ?? "";
    public string PromptLabel => Paragraph is { HasSeparateChildren: true }
        ? $"{Paragraph.DisplayId} (opening)"
        : Paragraph?.Id ?? Rule.DisplayId;
}
