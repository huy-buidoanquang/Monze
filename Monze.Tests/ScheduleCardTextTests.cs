using Mezon.Net.Client;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class ScheduleCardTextTests
{
    private const string Zone = "Asia/Ho_Chi_Minh";
    private static readonly DateTimeOffset Next = new(2026, 12, 3, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_saved_message_names_the_repeat_in_vietnamese_without_the_zone()
        => Assert.Equal(
            "Đã lưu lịch \"Họp sprint\" (#1): một lần, lần tới 03/12/2026 10:00.",
            MonzeMessages.ScheduleSaved("Họp sprint", 1, MeetingScheduleKind.Once, Next, Zone));

    [Fact]
    public void A_listed_schedule_shows_its_next_run_and_repeat_without_a_command_hint()
    {
        var content = MonzeMessageBuilder.MeetingSchedules(
            [new MeetingScheduleSummary(21, "Họp sprint", MeetingScheduleKind.Daily, Next, Zone, 7)]);
        var field = Assert.Single(Assert.Single(content.Embeds!).Fields!);

        Assert.Equal("#21 · Họp sprint", field.Name);
        Assert.Equal("Lần tới: 03/12/2026 10:00\nTần suất: hằng ngày", field.Value);
        Assert.Equal((int)MessageButtonStyle.Secondary, Button(content, MeetingButtonId.CancelFor(21)).Style);
        Assert.Equal((int)MessageButtonStyle.Secondary, Button(content, MeetingButtonId.Help).Style);
    }

    [Fact]
    public void An_empty_list_says_so_without_a_second_heading()
    {
        var embed = Assert.Single(MonzeMessageBuilder.MeetingSchedules([]).Embeds!);

        Assert.DoesNotContain(embed.Fields ?? [], static field => field.Name.Length > 0);
        Assert.Contains(
            MonzeMessages.MeetingScheduleEmpty,
            embed.Description + string.Concat((embed.Fields ?? []).Select(static field => field.Value)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_form_asks_for_the_date_as_text_prefilled_with_today()
    {
        var content = MonzeMessageBuilder.MeetingScheduleForm(new DateOnly(2026, 12, 3));
        var embed = Assert.Single(content.Embeds!);
        var date = Assert.IsType<InputMessageComponent>(embed.Fields!.Single(static field => field.Name == "Ngày").Input);
        var cancel = Button(content, MeetingButtonId.ScheduleCancel);

        Assert.Equal("03/12/2026", date.DefaultValue);
        Assert.Equal("Lên lịch họp", embed.Title);
        Assert.DoesNotContain("Asia/", content.RawJson, StringComparison.Ordinal);
        Assert.Equal("Hủy", cancel.Label);
        Assert.Equal((int)MessageButtonStyle.Secondary, cancel.Style);
    }

    [Fact]
    public void A_postponed_schedule_has_no_second_heading()
    {
        var embed = Assert.Single(MonzeMessageBuilder.SchedulePostponed("Họp sprint", 21).Embeds!);

        Assert.DoesNotContain(embed.Fields ?? [], static field => field.Name.Length > 0);
    }

    private static ButtonMessageComponent Button(MessageContent content, string id)
        => content.Components!.SelectMany(static row => row.Components).OfType<ButtonMessageComponent>().Single(button => button.Id == id);
}
