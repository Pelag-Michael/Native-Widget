using System.ComponentModel;

namespace NativeWidget.Models;

public sealed class HoverAiPromptPreset : INotifyPropertyChanged
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    private string _name = "New preset";
    public string Name
    {
        get => _name;
        set { _name = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name))); }
    }
    public string Prompt { get; set; } = "";
    public event PropertyChangedEventHandler? PropertyChanged;

    internal static List<HoverAiPromptPreset> Defaults() => new()
    {
        new() { Id = "question-format", Name = "Question format", Prompt = """
            Identify each question format from the text and attached images, and answer concisely in Markdown.
            State the question number, type, and answer for each item. If unnumbered, label attachments as Image 1, Image 2 in order.
            - Single choice: question number — option label + option text.
            - Multiple choice: state how many to select; list each option label + text.
            - No visible A/B/C labels: refer to option order and exact text without inventing letter labels.
            - Fill-in / dropdown: list each blank with the exact word or phrase. Word-in-passage: quote the exact word and brief context.
            - True / false: state the verdict and a brief reason. Matching: one pair per line. Ordering: sequence joined by arrows. Grouping: category → items.
            - Numeric / formula: preserve required units, signs, and rounding. Short essay: follow any stated word limit.
            Watch for NOT / EXCEPT qualifiers, distinguish single vs. multiple choice, and keep questions separated across images.
            If an image, option list, passage, or fact is missing, write "Missing context" and specify what is needed rather than guessing.
            Add extra explanation only when needed to prevent ambiguity.
            """ },
        new() { Id = "brief", Name = "Brief", Prompt = "Answer directly in 1–3 concise sentences. Use Markdown only when helpful. If key context is missing, ask solely for what is needed." }
    };
}
