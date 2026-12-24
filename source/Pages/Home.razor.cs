using System.Net.Http.Json;
using CaptainRoger.Training;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CaptainRoger.Pages;

public partial class Home
{
    private static readonly string[] Palette = ["White", "Red", "Green", "Yellow", "Eraser"];
    private readonly List<TrainingAttempt> Attempts = [];
    private readonly List<TrainingAttempt> PastAttempts = [];
    private readonly Dictionary<string, TrainingAttempt> LatestTests = [];
    private readonly Dictionary<string, LearningProgress> LearningByRule = [];
    private readonly Dictionary<string, Rule> RootsByNode = [];
    private readonly Dictionary<string, TestPrompt[]> PromptsByRule = [];
    private readonly Dictionary<string, string> Choices = [];
    private readonly List<Light> Placed = [];
    private readonly Queue<TestPrompt> TestQueue = [];
    private Rule[] Rules = [];
    private IReadOnlyList<MarkedText> Marked = [];
    private Rule? Selection;
    private Rule? ActiveRule;
    private Rule? Target;
    private Rule? TestFocus;
    private TestPrompt? Current;
    private IJSObjectReference? Training;
    private ElementReference RuleBookHeading;
    private string? FocusTarget;
    private string? Error;
    private string? Greeting;
    private string Mode = "home";
    private string Written = "";
    private string Colour = Palette[0];
    private int? Result;
    private int ExerciseId;
    private bool ShowReference;
    private bool ShowAttempts;
    private bool ShowSolution;
    private bool LiveChecking;
    private bool Assisted;
    private bool Saving;
    private bool ProgressReady;
    private bool OfflineReady;

    private bool Learning => Mode == "learn";
    private string ExpectedText => Learning ? Target?.FullText() ?? "" : Current?.Expected ?? "";
    private bool CanSubmit => Result is null && (Current?.Question is { } question
        ? question.Draw ? Placed.Count > 0 : Choices.Count == question.Fields?.Length
        : !string.IsNullOrWhiteSpace(Written));

    protected override async Task OnInitializedAsync()
    {
        try
        {
            Rules = await Http.GetFromJsonAsync<Rule[]>("data/rules.json") ?? [];
            foreach (var root in Rules)
            {
                foreach (var node in root.DescendantsAndSelf())
                {
                    RootsByNode.Add(node.Id, root);
                }

                PromptsByRule[root.Id] = IsRecall(root)
                    ? root.RecallUnits().Select(unit => new TestPrompt(root, unit, null)).ToArray()
                    : QuestionBank.Questions.Where(question => question.RuleId == root.Id)
                        .Select(question => new TestPrompt(root, null, question)).ToArray();
            }
            Selection = Rules.FirstOrDefault();
        }
        catch (HttpRequestException)
        {
            Error = "The rule book could not open. Reload the app once to retry.";
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                Training = await JS.InvokeAsync<IJSObjectReference>("import", "./training.js");
                Greeting = await Training.InvokeAsync<string>("openGreeting");
                Attempts.AddRange(await Training.InvokeAsync<TrainingAttempt[]>("readAttempts"));
                LearningByRule.Clear();
                foreach (var attempt in Attempts.Where(attempt => attempt.Mode == "test").OrderBy(attempt => attempt.Date))
                {
                    LatestTests[attempt.TargetId] = attempt;
                }
                _ = CheckOfflineAsync(Training);
            }
            catch (JSException)
            {
                Error = "Progress storage is unavailable in this browser.";
            }
            finally
            {
                ProgressReady = true;
                StateHasChanged();
            }
        }

        if (FocusTarget is { } selector && Training is not null)
        {
            FocusTarget = null;
            await Training.InvokeVoidAsync("focusControl", selector);
        }
    }

    private async Task CheckOfflineAsync(IJSObjectReference module)
    {
        try
        {
            OfflineReady = await module.InvokeAsync<bool>("offlineReady");
            await InvokeAsync(StateHasChanged);
        }
        catch (JSException)
        {
            // The page is usable even when the browser declines service-worker registration.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Training is not null)
        {
            await Training.DisposeAsync();
        }
    }

    private Rule FindRoot(Rule node) => RootsByNode[node.Id];
    private static bool IsRecall(Rule root) => int.TryParse(root.Id, out var number) && number is >= 1 and <= 19;

    private async Task SelectAsync(Rule node)
    {
        Selection = node;
        if (Training is not null)
        {
            await Training.InvokeVoidAsync("showSelection");
        }
    }

    private async Task JumpToRules() => await RuleBookHeading.FocusAsync();

    private TestPrompt[] PromptsFor(Rule selected)
    {
        var root = FindRoot(selected);
        var all = PromptsByRule[root.Id];
        if (selected == root || !IsRecall(root))
        {
            return all;
        }
        var descendants = selected.DescendantsAndSelf().ToHashSet();
        return all.Where(prompt => prompt.Paragraph is { } paragraph &&
            (descendants.Contains(paragraph) ||
             paragraph.TestTogether && paragraph.DescendantsAndSelf().Contains(selected))).ToArray();
    }

    private RuleStatus GetStatus(Rule node)
    {
        var prompts = PromptsFor(node);
        var tested = prompts.Select(prompt => LatestTests.GetValueOrDefault(prompt.Id)).OfType<TrainingAttempt>().ToArray();
        var lowest = tested.OrderBy(attempt => GradeOrder(Mastery.Of(attempt))).FirstOrDefault();
        var mastery = Mastery.Of(lowest);
        if (tested.Length < prompts.Length && mastery.Colour == "green")
        {
            mastery = new("yellow", "Partly tested");
        }
        return new(mastery, tested.Length, prompts.Length, tested.MaxBy(attempt => attempt.Date)?.Date,
            LearningFor(FindRoot(node)).Learned);
    }

    private static int GradeOrder(Mastery mastery) => mastery.Colour switch
    {
        "red" => 1,
        "amber" => 2,
        "yellow" => 3,
        "green" => 4,
        _ => 0,
    };

    private static string TimeLabel(DateTimeOffset? when)
    {
        if (when is not { } date)
        {
            return "Never";
        }
        var days = (DateTimeOffset.Now.Date - date.LocalDateTime.Date).Days;
        return days switch
        {
            <= 0 => "Today",
            1 => "Yesterday",
            < 30 => $"{days} days ago",
            _ => date.LocalDateTime.ToString("d MMM yyyy"),
        };
    }

    private LearningProgress LearningFor(Rule root)
    {
        if (!LearningByRule.TryGetValue(root.Id, out var progress))
        {
            progress = LearningProgress.From(root.Id, IsRecall(root), Attempts);
            LearningByRule[root.Id] = progress;
        }
        return progress;
    }

    private int? ProficiencyFor(Rule root)
    {
        var weakestTest = PromptsByRule[root.Id]
            .Select(prompt => LatestTests.GetValueOrDefault(prompt.Id)?.Score)
            .Min();
        return weakestTest ?? Attempts.Where(attempt => attempt.RuleId == root.Id && attempt.Mode == "learn" &&
            (!IsRecall(root) || attempt.TargetId == root.Id)).MaxBy(attempt => attempt.Date)?.Score;
    }

    private string RepetitionsToBadge(Rule root, Rule target)
    {
        var remaining = LearningFor(root).Remaining;
        if (!IsRecall(root))
        {
            return "1 correct answer to Learned";
        }
        var repetitions = remaining == 1 ? "repetition" : "repetitions";
        var scope = root == target ? "" : $" of the full {root.DisplayId}";
        return $"{remaining} correct {repetitions}{scope} to Learned";
    }

    private Task ToggleLearnedAsync(Rule root) =>
        SaveAsync(root.Id, root.Id, LearningFor(root).Learned ? "unlearned" : "learned", 0, false, "");

    private void StartNextLearn()
    {
        var candidate = Rules.Where(rule => PromptsByRule[rule.Id].Length > 0)
            .OrderBy(rule => ProficiencyFor(rule) ?? 0)
            .ThenBy(rule => LearningFor(rule).Learned)
            .FirstOrDefault();
        if (candidate is not null)
        {
            StartLearn(candidate);
        }
    }

    private void StartLearn(Rule selected)
    {
        if (!ProgressReady || Saving)
        {
            return;
        }
        var root = FindRoot(selected);
        if (PromptsByRule[root.Id].Length == 0)
        {
            return;
        }

        Mode = "learn";
        ActiveRule = root;
        ShowReference = true;
        ShowAttempts = true;
        PastAttempts.Clear();
        if (IsRecall(root))
        {
            Target = selected;
            Current = null;
            PastAttempts.AddRange(Attempts.Where(attempt => attempt.Mode == "learn" && attempt.TargetId == selected.Id)
                .OrderBy(attempt => attempt.Date).ThenBy(attempt => attempt.Id, StringComparer.Ordinal));
            ResetAnswer();
        }
        else
        {
            NextPracticalLearn();
        }
    }

    private bool IsTestable(Rule root) => LearningFor(root).Learned && PromptsByRule[root.Id].Length > 0;

    private bool CanTest(Rule? selected = null) => ProgressReady && (selected is { } target
        ? IsTestable(FindRoot(target)) && PromptsFor(target).Length > 0
        : Rules.Any(IsTestable));

    private void StartTest(Rule? selected = null)
    {
        if (Saving || !CanTest(selected))
        {
            return;
        }
        TestFocus = selected;
        Mode = "test";
        TestQueue.Clear();
        NextTest();
    }

    private void NextTest()
    {
        if (TestQueue.Count == 0)
        {
            var prompts = TestFocus is { } focus
                ? PromptsFor(focus)
                : Rules.Where(IsTestable).Select(rule => RandomPrompt(PromptsByRule[rule.Id])).ToArray();
            Random.Shared.Shuffle(prompts);
            foreach (var item in prompts)
            {
                TestQueue.Enqueue(item);
            }
        }
        if (TestQueue.TryDequeue(out var prompt))
        {
            OpenPrompt(prompt);
        }
        else
        {
            OpenMainMenu();
        }
    }

    private void NextPracticalLearn()
    {
        if (ActiveRule is { } root)
        {
            OpenPrompt(RandomPrompt(PromptsByRule[root.Id]));
        }
    }

    private void NextQuestion()
    {
        if (Learning)
        {
            NextPracticalLearn();
        }
        else
        {
            NextTest();
        }
    }

    private static TestPrompt RandomPrompt(TestPrompt[] prompts) => prompts[Random.Shared.Next(prompts.Length)];

    private void OpenPrompt(TestPrompt prompt)
    {
        if (prompt.Question is { Fields: { } fields } question)
        {
            prompt = prompt with { Question = question with { Fields = fields.Select(ShuffleField).ToArray() } };
        }
        Current = prompt;
        ActiveRule = prompt.Rule;
        Target = prompt.Paragraph ?? prompt.Rule;
        ResetAnswer();
    }

    private static ChoiceField ShuffleField(ChoiceField field)
    {
        var options = field.Options.ToArray();
        Random.Shared.Shuffle(options);
        return field with { Options = options };
    }

    private static string ChoiceShortcut(int number) => number <= 10
        ? (number % 10).ToString()
        : $"Alt+{number % 10}";

    private void ResetAnswer()
    {
        Written = "";
        Result = null;
        Marked = [];
        ShowSolution = false;
        Assisted = Mode == "test" && LiveChecking;
        Choices.Clear();
        Placed.Clear();
        Colour = Palette[0];
        ExerciseId++;
        FocusTarget = Current?.Question is null ? "#write-rule" : "#practice-heading";
    }

    private void OpenMainMenu()
    {
        if (Saving)
        {
            return;
        }
        Mode = "home";
        Current = null;
        FocusTarget = "#home-title";
    }

    private void ChangeLive(ChangeEventArgs change)
    {
        LiveChecking = change.Value is true;
        Assisted |= LiveChecking;
        UpdateText(Written);
    }

    private void UpdateText(string text)
    {
        Written = text;
        Marked = Learning || LiveChecking ? RecallMarking.Check(Written, ExpectedText, live: true).Parts : [new(Written)];
    }

    private void PlaceLamp((int Row, int Column) position)
    {
        Placed.RemoveAll(lamp => lamp.Row == position.Row && lamp.Column == position.Column);
        if (Colour != "Eraser")
        {
            Placed.Add(new(position.Row, position.Column, Colour.ToLowerInvariant()));
        }
    }

    private async Task InsertLineBreakAsync()
    {
        if (Training is not null)
        {
            await Training.InvokeVoidAsync("insertLineBreak");
        }
    }

    private async Task PlaySignalAsync(int[] lengths)
    {
        if (Training is not null)
        {
            await Training.InvokeVoidAsync("playBlasts", lengths);
        }
    }

    private async Task SubmitAsync()
    {
        if (Saving || !CanSubmit || ActiveRule is not { } root || Target is not { } target)
        {
            return;
        }

        var question = Current?.Question;
        var marking = question is null ? RecallMarking.Check(Written, ExpectedText, live: false) : null;
        var score = marking?.Score ?? question!.Score(Choices, Placed);
        var attempt = await SaveAsync(root.Id, question?.Id ?? target.Id, Mode, score, Assisted, Written);
        if (attempt is null)
        {
            return;
        }

        if (Learning && question is null)
        {
            PastAttempts.Add(attempt);
            ResetAnswer();
        }
        else
        {
            Result = score;
            if (marking is not null)
            {
                Marked = marking.Parts;
            }
            FocusTarget = "#practice-result";
        }
    }

    private async Task<TrainingAttempt?> SaveAsync(string ruleId, string targetId, string mode, int score, bool assisted, string text)
    {
        if (Saving || Training is null)
        {
            return null;
        }
        Saving = true;
        Error = null;
        var attempt = new TrainingAttempt(Guid.NewGuid().ToString("N"), ruleId, targetId,
            DateTimeOffset.UtcNow, mode, score, assisted, text);
        try
        {
            await Training.InvokeVoidAsync("saveAttempt", attempt);
            Attempts.Add(attempt);
            LearningByRule.Remove(ruleId);
            if (mode == "test")
            {
                LatestTests[targetId] = attempt;
            }
            return attempt;
        }
        catch (JSException)
        {
            Error = "This device could not save the attempt. Your answer is still here.";
            return null;
        }
        finally
        {
            Saving = false;
        }
    }
}
