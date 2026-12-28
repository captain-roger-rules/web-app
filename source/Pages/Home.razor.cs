using System.Net.Http.Json;
using CaptainRoger.Training;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace CaptainRoger.Pages;

public partial class Home
{
    // Keep each piece on the same trajectory while the speech bubble renders.
    private static readonly string[] ConfettiFlights = Enumerable.Range(0, 48)
        .Select(_ => $"--dx:{Random.Shared.Next(-120, 121)}vmin; --dy:{Random.Shared.Next(-170, 35)}vh; --spin:{Random.Shared.Next(-900, 901)}deg")
        .ToArray();
    private static readonly string[] CelebrationLines = ["Nice one, shag!", "Nice one, mush!", "Nice one, hen!"];
    private static readonly string[] Palette = ["White", "Red", "Green", "Yellow", "Eraser"];
    private readonly List<TrainingAttempt> Attempts = [];
    private readonly List<TrainingAttempt> PastAttempts = [];
    private readonly Dictionary<string, List<TrainingAttempt>> History = [];
    private readonly Dictionary<string, TrainingAttempt> LatestTests = [];
    private readonly Dictionary<string, LearningProgress> LearningByItem = [];
    private readonly Dictionary<string, Rule> Nodes = [];
    private readonly Dictionary<string, Rule> RootsByNode = [];
    private readonly Dictionary<string, TestPrompt[]> PromptsByRule = [];
    private readonly Dictionary<string, string> Choices = [];
    private readonly List<Light> Placed = [];
    private readonly Queue<TestPrompt> TestQueue = [];
    private Rule[] Rules = [];
    private IReadOnlyList<MarkedText> Marked = [];
    private Rule? Selection;
    private bool DetailsOpen;
    private Rule? ActiveRule;
    private Rule? Target;
    private Rule? NextLearnItem;
    private Rule? TestFocus;
    private TestPrompt? Current;
    private IJSObjectReference? Training;
    private readonly MarkingSettings Settings = new();
    private string? Celebration;
    private ElementReference SettingsDialog;
    private ElementReference ResetDialog;
    private ElementReference TestHint;
    private bool BookLeft;
    private readonly Dictionary<string, IReadOnlyList<MarkedText>> SubmittedMarks = [];
    private string? FocusTarget;
    private string? Error;
    private string? Greeting;
    private string Mode = "home";
    private string Written = "";
    private string Colour = Palette[0];
    private int? Result;
    private bool PulseMastery;
    private int ExerciseId;
    private TrainingAttempt? LastRecall;
    private bool ShowReference;
    private bool ShowAttempts;
    private bool ShowSolution;
    private bool LiveChecking = true;
    private bool ShowTestLabel = true;
    private bool StartingLetters;
    private bool InitialsTipChecked;
    private bool ShowInitialsTip;
    private bool Assisted;
    private bool Saving;
    private bool HistoryStarted;
    private bool ProgressReady;
    private bool OfflineReady;
    private bool UpdateReady;

    private bool Learning => Mode == "learn";
    private string ExpectedText => Learning ? Target?.RecallText ?? "" : Current?.Expected ?? "";
    private string? CompletionText => StartingLetters ? ExpectedText : null;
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
                    Nodes.Add(node.Id, node);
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
        // The first render can precede the HTTP response. Replay needs the item index.
        if (Rules.Length > 0 && !HistoryStarted)
        {
            HistoryStarted = true;
            try
            {
                Training = await JS.InvokeAsync<IJSObjectReference>("import", "./training.js");
                LiveChecking = await Training.InvokeAsync<bool>("readPreference", "live-checking");
                ShowTestLabel = await Training.InvokeAsync<bool>("readPreference", "show-test-label");
                Greeting = await Training.InvokeAsync<string>("openGreeting");
                var saved = await Training.InvokeAsync<TrainingAttempt[]>("readAttempts");
                Attempts.AddRange(saved.OrderBy(a => a.Date).ThenBy(a => a.Id));
                foreach (var attempt in Attempts)
                {
                    ApplyAttempt(attempt);
                }
                await Training.InvokeVoidAsync("observeScene");
                _ = CheckOfflineAsync(Training);
            }
            catch (JSException)
            {
                Error = "Progress storage is unavailable in this browser.";
            }
            finally
            {
                ProgressReady = Training is not null && Error is null;
                StateHasChanged();
            }
        }

        if (FocusTarget is { } selector && Training is not null)
        {
            FocusTarget = null;
            if (selector == "#write-rule" && !InitialsTipChecked)
            {
                InitialsTipChecked = true;
                if (!StartingLetters && await Training.InvokeAsync<bool>("shouldShowInitialsTip"))
                {
                    ShowInitialsTip = true;
                    FocusTarget = ".initials-tip";
                    StateHasChanged();
                    return;
                }
            }
            await Training.InvokeVoidAsync("focusControl", selector);
        }
    }

    private async Task CheckOfflineAsync(IJSObjectReference module)
    {
        try
        {
            OfflineReady = await module.InvokeAsync<bool>("offlineReady");
            await InvokeAsync(StateHasChanged);
            if (OfflineReady)
            {
                await module.InvokeVoidAsync("waitForUpdate");
                UpdateReady = true;
                await InvokeAsync(StateHasChanged);
            }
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
        if (Selection != node)
            DetailsOpen = false;
        Selection = node;
        if (Training is not null)
        {
            await Training.InvokeVoidAsync("showSelection");
        }
    }

    private TestPrompt[] PromptsFor(Rule selected)
    {
        var root = FindRoot(selected);
        var all = PromptsByRule[root.Id];
        if (selected == root || !IsRecall(root)) return all;
        var ids = selected.DescendantsAndSelf().Select(node => node.Id).ToHashSet();
        return all.Where(prompt => ids.Contains(prompt.Id)).ToArray();
    }

    private IEnumerable<Rule> ItemsFor(Rule? branch)
    {
        if (branch is null) return Rules.SelectMany(ItemsFor);
        return IsRecall(FindRoot(branch)) ? branch.RecallUnits() : [FindRoot(branch)];
    }

    private void ApplyAttempt(TrainingAttempt attempt)
    {
        var branch = Nodes.GetValueOrDefault(attempt.TargetId);
        // Before version 3 these IDs scored just the introductory sentence.
        if (branch?.TestTogether == true && attempt.Version < 3 && attempt.Mode is "learn" or "test")
            return;

        if (attempt.Mode == "test")
        {
            LatestTests[attempt.TargetId] = attempt;
            return;
        }

        // Old manual awards recorded only the root, even for child selections.
        if (attempt.Mode == "learned") return;
        if (attempt.Mode == "learn")
        {
            if (!RootsByNode.TryGetValue(attempt.RuleId, out var root)) return;
            if (!IsRecall(root))
            {
                RecordLearn(root, attempt);
                return;
            }
            if (branch is null || FindRoot(branch) != root) return;

            if (attempt.Version < 2 && branch.Children.Length > 0)
            {
                foreach (var passage in LegacyHistory.Passages(branch, attempt))
                {
                    var item = Nodes[passage.TargetId];
                    if (!item.TestTogether) RecordLearn(item, passage);
                }
            }
            else if (branch.Text.Length > 0 && !string.IsNullOrWhiteSpace(attempt.Text))
            {
                RecordLearn(branch, attempt);
            }
            return;
        }

        // "*" is reserved for confirmed catalogue-wide actions.
        if (branch is null && (attempt.TargetId != "*" || attempt.Version < 2)) return;
        if (attempt.Mode == "reset-mastery")
        {
            var prompts = branch is null ? PromptsByRule.Values.SelectMany(group => group) : PromptsFor(branch);
            foreach (var prompt in prompts) LatestTests.Remove(prompt.Id);
        }
        else if (attempt.Mode is "auto-learn" or "unlearned")
        {
            foreach (var item in ItemsFor(branch))
            {
                LearningByItem[item.Id] = LearningFor(item).Apply(attempt);
            }
        }
    }

    private void RecordLearn(Rule item, TrainingAttempt attempt)
    {
        if (!History.TryGetValue(item.Id, out var history))
        {
            history = [];
            History.Add(item.Id, history);
        }
        history.Add(attempt);
        LearningByItem[item.Id] = LearningFor(item).Apply(attempt);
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
            ItemsFor(node).Any() && ItemsFor(node).All(item => LearningFor(item).Learned));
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

    private LearningProgress LearningFor(Rule item) =>
        LearningByItem.GetValueOrDefault(item.Id, new(0, IsRecall(FindRoot(item)) ? 5 : 1, false));

    private int? ProficiencyFor(Rule item)
    {
        var tests = IsRecall(FindRoot(item))
            ? LatestTests.GetValueOrDefault(item.Id)?.Score
            : PromptsFor(item).Select(prompt => LatestTests.GetValueOrDefault(prompt.Id)?.Score).Min();
        return tests ?? History.GetValueOrDefault(item.Id)?.LastOrDefault()?.Score;
    }

    private string ProgressLabel(Rule item)
    {
        var progress = LearningFor(item);
        return progress.Learned ? "Learned" : $"{progress.Counter} until learned";
    }

    private Task<TrainingAttempt?> ApplyAction(Rule? branch, string action) =>
        SaveAsync(branch is null ? "*" : FindRoot(branch).Id, branch?.Id ?? "*", action, 0, false, "");

    private async Task OpenResets()
    {
        await Training!.InvokeVoidAsync("showResets", ResetDialog);
    }

    private async Task ResetAll(bool mastery)
    {
        var message = mastery
            ? "Reset all Test ratings? Learned badges, streaks and saved attempts will be kept."
            : "Unlearn all rules and clear every Learn streak? Test ratings and saved attempts will be kept.";
        var confirmed = await JS.InvokeAsync<bool>("confirm", message);
        await Training!.InvokeVoidAsync("closeResets", ResetDialog);
        if (confirmed)
            await ApplyAction(null, mastery ? "reset-mastery" : "unlearned");
    }

    private async Task UnlearnCurrent()
    {
        if (Target is { } item && await ApplyAction(item, "unlearned") is not null)
        {
            TestQueue.Clear();
            NextTest();
        }
    }

    private IEnumerable<Rule> LearnableItems(Rule? branch) => ItemsFor(branch)
        .Where(item => PromptsByRule[FindRoot(item).Id].Length > 0);

    private Rule? Weakest(Rule? branch) => LearnableItems(branch)
        .OrderBy(item => ProficiencyFor(item) ?? 0)
        .ThenBy(item => LearningFor(item).Learned)
        .FirstOrDefault();

    private void StartNextLearn()
    {
        if (Weakest(null) is { } item) StartLearn(item);
    }

    private Rule? NextUnlearned(Rule current)
    {
        Rule? first = null;
        var afterCurrent = false;
        foreach (var item in LearnableItems(null))
        {
            if (item.Id == current.Id)
            {
                afterCurrent = true;
                continue;
            }
            if (LearningFor(item).Learned) continue;
            if (afterCurrent) return item;
            first ??= item;
        }
        return first;
    }

    private async Task LearnNextRule()
    {
        if (Saving || NextLearnItem is not { } next) return;
        if (!string.IsNullOrWhiteSpace(Written) &&
            !await JS.InvokeAsync<bool>("confirm", $"Discard this unsaved answer and learn {next.DisplayId}?"))
        {
            FocusTarget = "#write-rule";
            return;
        }

        Celebration = null;
        StartLearn(next);
    }

    private void StartLearn(Rule selected)
    {
        if (!ProgressReady || Saving)
        {
            return;
        }
        var root = FindRoot(selected);
        var target = IsRecall(root) && selected.Text.Length == 0 ? Weakest(selected) : selected;
        if (target is null || PromptsByRule[root.Id].Length == 0)
        {
            return;
        }

        Mode = "learn";
        ActiveRule = root;
        ShowReference = true;
        ShowAttempts = true;
        PastAttempts.Clear();
        LastRecall = null;
        SubmittedMarks.Clear();
        if (IsRecall(root))
        {
            Target = target;
            NextLearnItem = NextUnlearned(target);
            Current = null;
            PastAttempts.AddRange(History.GetValueOrDefault(Target.Id) ?? []);
            // Older saves have no marking settings. Only show feedback that
            // reproduces the saved score, without rewriting the attempt.
            foreach (var attempt in PastAttempts.Where(a => a.Score < 100))
            {
                var marking = RecallMarking.Check(attempt.Text, ExpectedText, live: false, Settings);
                if (marking.Score == attempt.Score) SubmittedMarks[attempt.Id] = marking.Parts;
            }
            ResetAnswer();
        }
        else
        {
            NextPracticalLearn();
        }
    }

    private IEnumerable<TestPrompt> Eligible(Rule? branch)
    {
        var prompts = branch is null ? PromptsByRule.Values.SelectMany(group => group) : PromptsFor(branch);
        return prompts.Where(prompt => LearningFor(prompt.Paragraph ?? prompt.Rule).Learned);
    }

    private bool CanTest(Rule? selected = null) => ProgressReady && Eligible(selected).Any();

    private async Task TryStartTest()
    {
        if (CanTest())
            StartTest();
        else if (ProgressReady && !Saving && Training is not null)
            await Training.InvokeVoidAsync("showTestHint", TestHint);
    }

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
            var prompts = Eligible(TestFocus).ToArray();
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
        PulseMastery = false;
        Marked = [];
        ShowSolution = false;
        Assisted = Mode == "test" && Current?.Paragraph is not null && LiveChecking;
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
        Celebration = null;
        Mode = "home";
        Current = null;
        FocusTarget = "#rule-list";
    }

    private async Task OpenSettings()
    {
        ShowInitialsTip = false;
        if (Training is not null)
        {
            await Training.InvokeVoidAsync("showSettings", SettingsDialog);
        }
    }

    private async Task SaveTestLabel() =>
        await Training!.InvokeVoidAsync("savePreference", "show-test-label", ShowTestLabel);

    private void RefreshMarks() => UpdateText(Written);

    private async Task ChangeLive(ChangeEventArgs change)
    {
        LiveChecking = change.Value is true;
        Assisted |= Mode == "test" && LiveChecking;
        UpdateText(Written);
        await Training!.InvokeVoidAsync("savePreference", "live-checking", LiveChecking);
    }

    private void UpdateText(string text)
    {
        Assisted |= Mode == "test" && StartingLetters && text != Written;
        Written = text;
        Marked = LiveChecking ? RecallMarking.Check(Written, ExpectedText, live: true, Settings).Parts : [new(Written)];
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

    private async Task CelebrateAsync()
    {
        var line = Celebration = CelebrationLines[Random.Shared.Next(CelebrationLines.Length)];
        StateHasChanged();
        await Task.Delay(3200);
        if (Celebration == line)
        {
            Celebration = null;
            StateHasChanged();
        }
    }

    private async Task SubmitAsync()
    {
        if (Saving || !CanSubmit || ActiveRule is not { } root || Target is not { } target)
        {
            return;
        }

        var question = Current?.Question;
        var marking = question is null ? RecallMarking.Check(Written, ExpectedText, live: false, Settings) : null;
        var score = marking?.Score ?? question!.Score(Choices, Placed);
        var alreadyLearned = LearningFor(target).Learned;
        var previousColour = Learning ? null : GetStatus(target).Mastery.Colour;
        var attempt = await SaveAsync(root.Id, question?.Id ?? target.Id, Mode, score, Assisted, Written);
        if (attempt is null)
        {
            return;
        }

        if (Learning && question is null)
        {
            PastAttempts.Add(attempt);
            SubmittedMarks[attempt.Id] = marking!.Parts;
            LastRecall = alreadyLearned ? null : attempt;
            if (!alreadyLearned && LearningFor(target).Learned) _ = CelebrateAsync();
            ResetAnswer();
        }
        else
        {
            Result = score;
            PulseMastery = !Learning && previousColour != GetStatus(target).Mastery.Colour;
            if (marking is not null)
            {
                Marked = marking.Parts;
            }
            FocusTarget = "#practice-result";
        }
    }

    private async Task<TrainingAttempt?> SaveAsync(string ruleId, string targetId, string mode, int score, bool assisted, string text)
    {
        if (Saving || Training is null || !ProgressReady)
        {
            return null;
        }
        Saving = true;
        Error = null;
        var attempt = new TrainingAttempt(Guid.NewGuid().ToString("N"), ruleId, targetId,
            DateTimeOffset.UtcNow, mode, score, assisted, text, Version: 3);
        try
        {
            await Training.InvokeVoidAsync("saveAttempt", attempt);
            Attempts.Add(attempt);
            ApplyAttempt(attempt);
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
