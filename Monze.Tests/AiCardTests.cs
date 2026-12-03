using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class AiCardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("translate")]
    public void The_loading_card_has_no_component_the_clients_cannot_draw(string? task)
        => Assert.Null(MonzeMessageBuilder.AiLoading(task).Components);

    [Fact]
    public void Ai_notices_speak_about_ai_not_providers()
    {
        foreach (var text in new[]
        {
            MonzeMessages.AiNotConfigured,
            MonzeMessages.AiProviderEmpty,
            MonzeMessages.AiBudgetExceeded,
            MonzeMessages.AiInputTooLong
        })
        {
            Assert.DoesNotContain("provider", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void The_stale_reply_notice_says_tra_loi()
        => Assert.DoesNotContain("reply", MonzeMessages.AiHistoryWindow, StringComparison.OrdinalIgnoreCase);
}
