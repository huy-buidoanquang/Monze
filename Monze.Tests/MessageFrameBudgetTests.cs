using System.Text.Json;
using Mezon.Net.Client;
using Mezon.Net.Internal.Api;
using Mezon.Net.Internal.Realtime;
using Mezon.Net.Models;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;
using Monze.Ui;
using Xunit;

namespace Monze.Tests;

public sealed class MessageFrameBudgetTests
{
    private const string LongLabel = "Họp đồng bộ tiến độ phát hành và kiểm thử ứng dụng trên môi trường thử nghiệm";
    private static readonly MonzeCommandOptions Options = new("*", MonzeCommandNames.Monze);

    [Fact]
    public void List_cards_with_many_long_entries_fit_the_budget_and_keep_whole_entries()
    {
        var schedules = Enumerable.Range(1, 25)
            .Select(static i => new MeetingScheduleSummary(
                100_000 + i,
                LongLabel,
                MeetingScheduleKind.Weekly,
                new DateTimeOffset(2026, 12, 1 + (i % 20), 9, 30, 0, TimeSpan.Zero),
                "Asia/Ho_Chi_Minh",
                1))
            .ToArray();
        var rules = Enumerable.Range(1, 25)
            .Select(static i => new RoleDashboardRule(
                1_000_000_000_000_000_000L + i,
                i % 2 == 0 ? RoleRuleKind.Tenure : RoleRuleKind.OnJoin,
                LongLabel,
                i % 2 == 0 ? "365" : null))
            .ToArray();
        var delegates = Enumerable.Range(1, 24)
            .Select(static i => new SetupDelegateEntry(2_000_000_000_000_000_000L + i, LongLabel))
            .ToArray();

        var cards = new (string Name, MessageContent Content, int Entries)[]
        {
            ("meeting", MonzeMessageBuilder.MeetingSchedules(schedules), schedules.Length),
            ("role", MonzeMessageBuilder.RoleDashboard(new RoleDashboardSummary(true, rules), Options), rules.Length),
            ("setup", MonzeMessageBuilder.SetupDashboard(new SetupDashboardSummary(delegates), Options), delegates.Length)
        };

        var oversized = cards
            .Select(static card => (card.Name, Bytes: MessageFrameBudget.WireBytes(card.Content)))
            .Where(static card => card.Bytes > MessageFrameBudget.ContentBytes)
            .Select(static card => $"{card.Name}: {card.Bytes} bytes")
            .ToList();
        Assert.Empty(oversized);
        foreach (var (name, content, entries) in cards)
        {
            var fields = JsonDocument.Parse(content.ToJson()).RootElement.GetProperty("embed")[0].GetProperty("fields");
            var shown = fields.EnumerateArray().Count(static field => field.GetProperty("name").GetString() is [('#' or (>= '0' and <= '9')), ..]);
            Assert.InRange(shown, 1, Math.Min(20, entries));
            Assert.All(fields.EnumerateArray(), field => Assert.DoesNotContain("…", field.GetProperty("value").GetString(), StringComparison.Ordinal));
            var buttons = content.Components!.SelectMany(static row => row.Components).Count(static button => button.Id.Contains('_') && char.IsDigit(button.Id[^1]));
            Assert.Equal(shown, buttons);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("meeting")]
    [InlineData("welcome")]
    [InlineData("setup")]
    [InlineData("role")]
    [InlineData("ai")]
    [InlineData("avatar")]
    [InlineData("summary")]
    public void Help_pages_fit_the_budget(string page)
    {
        var content = MonzeMessageBuilder.HelpPage(page, Options, isAdmin: true, canManageWelcome: true, isOwner: true);
        var bytes = MessageFrameBudget.WireBytes(content);
        Assert.True(bytes <= MessageFrameBudget.ContentBytes, $"help '{page}': {bytes} bytes");
    }

    [Theory]
    [InlineData(WelcomeSetupSection.General)]
    [InlineData(WelcomeSetupSection.Images)]
    [InlineData(WelcomeSetupSection.Author)]
    [InlineData(WelcomeSetupSection.Advanced)]
    public void Welcome_form_with_a_full_embed_fits_the_budget(WelcomeSetupSection section)
    {
        var url = "https://cdn.mezon.ai/0/1840000000000000000/1840000000000000001/" + new string('a', 120) + ".png";
        var settings = new WelcomeSettings(
            true,
            "Chào {user}! " + LongLabel,
            3,
            new WelcomeEmbedSettings(
                Title: LongLabel,
                Description: string.Concat(Enumerable.Repeat(LongLabel + ". ", 5)),
                Url: url,
                Color: "#5865F2",
                AuthorName: LongLabel,
                AuthorIconUrl: url,
                AuthorUrl: url,
                ThumbnailUrl: url,
                ImageUrl: url,
                FooterText: LongLabel,
                FooterIconUrl: url,
                FieldName: LongLabel,
                FieldValue: LongLabel));
        var content = MonzeMessageBuilder.WelcomeSettings(settings, section);
        var bytes = MessageFrameBudget.WireBytes(content);
        Assert.True(bytes <= MessageFrameBudget.ContentBytes, $"welcome form {section}: {bytes} bytes");
    }

    [Fact]
    public void Envelopes_around_a_full_budget_stay_under_the_frame_limit()
    {
        const long Id = long.MaxValue;
        var username = new string('u', 64);
        var avatar = "https://cdn.mezon.ai/avatar/" + new string('a', 200) + ".webp";
        var mentions = Enumerable.Range(0, 20)
            .Select(_ => new MessageMentionParams(userId: Id, username: username, s: 0, e: 10))
            .ToList();
        var referenced = 700;

        var reply = Send(2_000);
        reply.ChannelMessageSend.References.Add(Reference(
            MessageFrameBudget.ContentBytes - 2_000 - username.Length - avatar.Length,
            username,
            avatar));
        var welcome = Send(MessageFrameBudget.ContentBytes - MessageFrameBudget.MentionBytes(mentions));
        welcome.ChannelMessageSend.MentionEveryone = true;
        welcome.ChannelMessageSend.Mentions.AddRange(mentions.Select(_ => new MessageMention
        {
            Id = Id,
            UserId = Id,
            Username = username,
            CreateTimeSeconds = uint.MaxValue,
            S = int.MaxValue,
            E = int.MaxValue
        }));
        var outbox = Send(MessageFrameBudget.ContentBytes - referenced - 128);
        outbox.ChannelMessageSend.References.Add(Reference(referenced, username, string.Empty));
        var envelopes = new (string Name, Envelope Envelope)[]
        {
            ("ephemeral", new Envelope
            {
                Cid = int.MaxValue,
                EphemeralMessageSend = new EphemeralMessageSend
                {
                    Message = Send(MessageFrameBudget.ContentBytes).ChannelMessageSend,
                    ReceiverIds = { Id }
                }
            }),
            ("update", new Envelope
            {
                Cid = int.MaxValue,
                ChannelMessageUpdate = new ChannelMessageUpdate
                {
                    ClanId = Id,
                    ChannelId = Id,
                    MessageId = Id,
                    Content = new string('x', MessageFrameBudget.ContentBytes),
                    Mode = int.MaxValue,
                    IsPublic = true,
                    TopicId = Id
                }
            }),
            ("reply", reply),
            ("welcome", welcome),
            ("outbox", outbox)
        };

        Assert.All(envelopes, static item => Assert.True(
            item.Envelope.CalculateSize() <= MessageFrameBudget.FrameBytes,
            $"{item.Name}: {item.Envelope.CalculateSize()} bytes"));

        static Envelope Send(int contentBytes) => new()
        {
            Cid = int.MaxValue,
            ChannelMessageSend = new ChannelMessageSend
            {
                ClanId = Id,
                ChannelId = Id,
                Content = new string('x', contentBytes),
                Mode = int.MaxValue,
                IsPublic = true,
                Code = int.MaxValue,
                TopicId = Id
            }
        };

        static MessageRef Reference(int contentBytes, string username, string avatar) => new()
        {
            MessageId = Id,
            MessageRefId = Id,
            MessageSenderId = Id,
            Content = new string('x', contentBytes),
            MessageSenderUsername = username,
            MessageSenderAvatar = avatar
        };
    }

    [Fact]
    public void Fit_trims_the_longest_text_and_drops_mentions_past_the_cut()
    {
        var text = "#chung " + string.Concat(Enumerable.Repeat("Chào mừng bạn đến với nhóm phát hành. ", 120)) + "#cuối";
        var json = JsonSerializer.Serialize(new
        {
            t = text,
            hg = new object[]
            {
                new { channelId = "1", s = 0, e = 6 },
                new { channelId = "2", s = text.Length - 5, e = text.Length }
            }
        });
        var fitted = MessageFrameBudget.Fit(MessageContent.Parse(json), MessageFrameBudget.ContentBytes, out var textLength);

        Assert.True(MessageFrameBudget.Bytes(fitted.ToJson()) <= MessageFrameBudget.ContentBytes);
        Assert.NotNull(textLength);
        var root = JsonDocument.Parse(fitted.ToJson()).RootElement;
        var kept = root.GetProperty("t").GetString()!;
        Assert.Equal(textLength, kept.Length);
        Assert.StartsWith("#chung Chào mừng", kept, StringComparison.Ordinal);
        Assert.EndsWith("…", kept, StringComparison.Ordinal);
        var hashtags = root.GetProperty("hg");
        Assert.Equal(1, hashtags.GetArrayLength());
        Assert.Equal(6, hashtags[0].GetProperty("e").GetInt32());
    }

    [Fact]
    public void Fit_leaves_a_small_message_alone()
    {
        var content = MonzeMessageBuilder.Card("Tiêu đề", "Nội dung ngắn", MonzeTone.Info);
        Assert.Same(content, MessageFrameBudget.Fit(content));
    }

    [Fact]
    public void Fit_refuses_a_message_it_cannot_shorten()
    {
        var url = "https://cdn.mezon.ai/" + new string('a', 4_000) + ".png";
        var content = MessageContent.Parse(JsonSerializer.Serialize(new
        {
            t = "Xin chào",
            embed = new[] { new { title = "Chào", image = new { url } } }
        }));

        Assert.Throws<InvalidOperationException>(() => MessageFrameBudget.Fit(content));
    }

    [Fact]
    public void Split_keeps_every_word_and_breaks_at_spaces_under_the_budget()
    {
        var words = Enumerable.Range(1, 400).Select(static i => $"từ{i}").ToArray();
        var parts = MessageFrameBudget.Split(string.Join(' ', words), 900);

        Assert.True(parts.Count > 1);
        Assert.All(parts, static part => Assert.InRange(MessageFrameBudget.TextBytes(part), 1, 900));
        Assert.Equal(words, string.Join(' ', parts).Split(' '));
    }

    [Fact]
    public void Card_parts_split_a_long_answer_into_numbered_cards_under_the_budget()
    {
        var answer = string.Join(' ', Enumerable.Range(1, 120).Select(static i => $"Ý {i}: nhóm thống nhất kế hoạch."));
        var outcome = new CommandOutcome
        {
            Title = "Dịch",
            Text = string.Empty,
            Fields = [new CommandField(string.Empty, answer), new CommandField("Lưu ý", "Thiếu một phần lịch sử.")]
        };

        var parts = MonzeMessageBuilder.CardParts(outcome, Options);

        Assert.True(parts.Count > 1);
        var texts = new List<string>();
        for (var i = 0; i < parts.Count; i++)
        {
            Assert.True(MessageFrameBudget.WireBytes(parts[i]) <= MessageFrameBudget.ContentBytes);
            var embed = JsonDocument.Parse(parts[i].ToJson()).RootElement.GetProperty("embed")[0];
            Assert.Equal($"Dịch ({i + 1}/{parts.Count})", embed.GetProperty("title").GetString());
            texts.Add(embed.GetProperty("description").GetString()!);
            if (embed.TryGetProperty("fields", out var fields))
            {
                texts.AddRange(fields.EnumerateArray().Select(static field => field.GetProperty("value").GetString()!));
            }
        }

        Assert.Equal(answer, string.Join(' ', texts.Take(parts.Count)));
        Assert.Equal("Thiếu một phần lịch sử.", texts[^1]);
    }
}
