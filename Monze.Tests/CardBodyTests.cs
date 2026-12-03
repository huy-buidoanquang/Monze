using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class CardBodyTests
{
    [Fact]
    public void A_text_card_shows_its_text_as_the_description()
    {
        var embed = Assert.Single(MonzeMessageBuilder.Card("Cuộc họp", "Không còn phòng voice trống.", MonzeTone.Warn).Embeds!);

        Assert.Equal("Không còn phòng voice trống.", embed.Description);
        Assert.Empty(embed.Fields ?? []);
    }

    [Fact]
    public void An_unnamed_lead_field_becomes_the_description_and_named_fields_stay_fields()
    {
        var embed = Assert.Single(MonzeMessageBuilder.Card(new CommandOutcome
        {
            Title = "AI · Dịch thuật",
            Text = string.Empty,
            Fields = [new(string.Empty, "Bản dịch"), new("Lưu ý", "Thiếu tin nhắn")]
        }).Embeds!);

        Assert.Equal("Bản dịch", embed.Description);
        Assert.Equal("Lưu ý", Assert.Single(embed.Fields!).Name);
    }

    [Fact]
    public void Every_part_of_a_long_answer_carries_its_text_in_the_description()
    {
        var outcome = new CommandOutcome
        {
            Title = "AI · Dịch thuật",
            Text = string.Empty,
            Fields = [new(string.Empty, string.Join(' ', Enumerable.Repeat("dòng dài", 900)))]
        };

        var parts = MonzeMessageBuilder.CardParts(outcome, MonzeCommandOptions.Default);

        Assert.True(parts.Count > 1);
        Assert.All(parts, part =>
        {
            var embed = Assert.Single(part.Embeds!);
            Assert.False(string.IsNullOrEmpty(embed.Description));
            Assert.Empty(embed.Fields ?? []);
        });
    }
}
