using DevExpress.XtraEditors;
using VetNexus.Business.Ai;
using VetNexus.Business.Animals;
using VetNexus.UI.Modules.Animals;
using VetNexus.UI.Modules.Clinic;
using VetNexus.UI.Modules.Field;
using VetNexus.UI.Modules.Finance;
using VetNexus.UI.Modules.Laboratory;
using VetNexus.UI.Modules.Preventive;
using VetNexus.UI.Modules.Stock;

namespace VetNexus.UI.Modules.Assistant;

/// <summary>Klinik asistanı: serbest soru, kayıtlardan yanıt ve ilgili sayfaya geçiş.</summary>
public sealed class AssistantPage : ModulePage
{
    private static readonly Dictionary<AssistantTopic, Type> Pages = new()
    {
        [AssistantTopic.Appointments] = typeof(AppointmentsPage), [AssistantTopic.Preventive] = typeof(PreventivePage), [AssistantTopic.Balance] = typeof(AccountsPage),
        [AssistantTopic.Finance] = typeof(CashPage), [AssistantTopic.Stock] = typeof(StockPage), [AssistantTopic.Withdrawal] = typeof(WithdrawalsPage),
        [AssistantTopic.Risk] = typeof(RegionalRiskPage), [AssistantTopic.Laboratory] = typeof(LaboratoryPage), [AssistantTopic.Animal] = typeof(AnimalsPage),
        [AssistantTopic.Inpatients] = typeof(InpatientsPage), [AssistantTopic.FieldPlan] = typeof(FieldPlanPage)
    };

    private readonly IAssistantService _service;
    private readonly TextEdit _question = new() { Width = 520, Margin = new Padding(0, 4, 8, 0), AccessibleName = "Soru" };
    private readonly SimpleButton _openPage;
    private readonly LabelControl _answer = Theme.Label("Sorunuzu yazın ya da sağdaki örneklerden birini çift tıklayın.", Theme.SectionFont, Theme.Primary);
    private readonly DataGrid _lines = new(), _examples = new();
    private AssistantTopic _topic;

    public AssistantPage(IAssistantService service, Navigator navigator) : base("Klinik asistanı")
    {
        _service = service;
        _question.Properties.NullValuePrompt = "Örnek: Bugün hangi randevular var?";
        _question.Properties.MaxLength = 300;
        _question.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Ask();
        };
        Toolbar.Controls.Add(_question);
        Command("Sor", Ask, ButtonKind.Primary);
        _openPage = Command("İlgili sayfayı aç", () => navigator.Open(Pages[_topic]));
        _openPage.Enabled = false;

        _answer.AutoSizeMode = LabelAutoSizeMode.None;
        _answer.Dock = DockStyle.Top;
        _answer.Height = 56;
        _answer.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lines.Column("Kayıt", nameof(DetailLine.Label), 240).Column("Bilgi", nameof(DetailLine.Value), 520).Wrap(nameof(DetailLine.Value));
        _lines.Dock = DockStyle.Fill;
        _examples.Column("Örnek sorular", nameof(LookupItem.Text), 260);
        _examples.RowActivated += (_, _) =>
        {
            if (_examples.Selected<LookupItem>() is not { } example) return;
            _question.Text = example.Text;
            Ask();
        };
        var answer = new Panel();
        answer.Controls.AddRange([_lines, _answer]);
        Body.Controls.Add(Split(answer, _examples, 320));
    }

    public override void Reload()
    {
        _examples.SetRows(_service.Examples.Select(e => new LookupItem(Guid.NewGuid(), e)));
        Idle($"Soruyu yorumlayan: {_service.ModelName}. Yanıttaki bütün bilgiler klinik kayıtlarından gelir; asistan kayıt değiştirmez.");
        _question.Focus();
    }

    private void Ask()
    {
        var question = _question.Text;
        RunAsync(() => _service.AskAsync(question), result =>
        {
            if (!result.IsSuccess)
            {
                Dialogs.Info(FindForm(), result.Message);
                return;
            }

            var answer = result.Value;
            _topic = answer.Topic;
            _answer.Text = answer.Text;
            _lines.SetRows(answer.Lines);
            _openPage.Enabled = Pages.ContainsKey(answer.Topic);
            Idle($"Soruyu yorumlayan: {answer.Source}. Bilgiler klinik kayıtlarından alındı.");
            _question.SelectAll();
            _question.Focus();
        });
    }
}
