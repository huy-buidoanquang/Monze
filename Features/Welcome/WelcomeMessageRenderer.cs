using System.Text;
using Mezon.Net.Client;
using Mezon.Net.Models;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Ui;

namespace Monze;

internal static class WelcomeMessageRenderer
{
    public static bool RequiresLookup(WelcomeSettings settings)
    {
        var text = settings.Text ?? string.Empty;
        var description = settings.Embed?.Description ?? string.Empty;
        return text.Contains("{user", StringComparison.OrdinalIgnoreCase)
            || text.Contains("{role:", StringComparison.OrdinalIgnoreCase)
            || text.Contains("{channel:", StringComparison.OrdinalIgnoreCase)
            || description.Contains("{user", StringComparison.OrdinalIgnoreCase)
            || description.Contains("{role:", StringComparison.OrdinalIgnoreCase)
            || description.Contains("{channel:", StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<string> ExtractUserPlaceholders(WelcomeSettings settings)
    {
        var handles = new List<string>();
        CollectUserPlaceholders(settings.Text, handles);
        CollectUserPlaceholders(settings.Embed?.Description, handles);
        return handles;
    }

    private static void CollectUserPlaceholders(string? template, List<string> handles)
    {
        if (string.IsNullOrEmpty(template))
        {
            return;
        }

        var cursor = 0;
        while (cursor < template.Length)
        {
            var open = template.IndexOf('{', cursor);
            if (open < 0)
            {
                break;
            }

            var close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                break;
            }

            var inner = template.LastIndexOf('{', close - 1);
            if (inner > open)
            {
                open = inner;
            }

            var token = template[(open + 1)..close];
            if (token.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
            {
                var name = token[5..].Trim().TrimStart('@');
                if (name.Length > 0)
                {
                    handles.Add(name);
                }
            }

            cursor = close + 1;
        }
    }

    public static WelcomeRenderedMessage Render(
        WelcomeSettings settings,
        long newUserId,
        string newUserLabel,
        IReadOnlyDictionary<string, (long Id, string Label)> users,
        IReadOnlyDictionary<string, (long Id, string Label)> roles,
        IReadOnlyDictionary<string, (long Id, string Label)> channels)
    {
        var hasText = !string.IsNullOrWhiteSpace(settings.Text);
        var embed = settings.Embed is { HasVisibleContent: true } configured ? configured : null;
        var hashtags = new List<HashtagOnMessage>();
        var mentions = new List<MessageMentionParams>();
        string? text = null;

        if (hasText)
        {
            text = RenderText(
                settings.Text!,
                newUserId,
                newUserLabel,
                users,
                roles,
                channels,
                out hashtags,
                out mentions);
        }
        else if (embed is null)
        {
            text = MonzeMessages.DefaultWelcomeText;
        }

        if (embed?.Description is not null)
        {
            embed = embed with
            {
                Description = RenderText(
                    embed.Description,
                    newUserId,
                    newUserLabel,
                    users,
                    roles,
                    channels,
                    out _,
                    out _)
            };
        }

        var builder = new MessageContentBuilder();
        if (text is not null)
        {
            builder.SetText(text);
        }

        if (embed is not null)
        {
            var embedOnly = MonzeMessageBuilder.WelcomeCard(
                settings with { Text = null, Embed = embed });
            if (embedOnly.Embeds is { Count: > 0 } embeds)
            {
                builder.AddEmbed(embeds[0]);
            }
        }

        for (var i = 0; i < hashtags.Count; i++)
        {
            var hashtag = hashtags[i];
            builder.AddHashtag(hashtag.ChannelId, hashtag.Start, hashtag.End);
        }

        return new WelcomeRenderedMessage(builder.Build(), mentions);
    }

    private static string RenderText(
        string template,
        long newUserId,
        string newUserLabel,
        IReadOnlyDictionary<string, (long Id, string Label)> users,
        IReadOnlyDictionary<string, (long Id, string Label)> roles,
        IReadOnlyDictionary<string, (long Id, string Label)> channels,
        out List<HashtagOnMessage> hashtags,
        out List<MessageMentionParams> mentions)
    {
        hashtags = new List<HashtagOnMessage>();
        mentions = new List<MessageMentionParams>();
        var result = new StringBuilder(template.Length + 32);
        var cursor = 0;
        while (cursor < template.Length)
        {
            var open = template.IndexOf('{', cursor);
            if (open < 0)
            {
                result.Append(template, cursor, template.Length - cursor);
                break;
            }

            result.Append(template, cursor, open - cursor);
            var close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                result.Append(template, open, template.Length - open);
                break;
            }

            // A stray "{" before a token: the token opens at the last "{" before
            // its "}", and the stray text stays verbatim (CAND-13).
            var inner = template.LastIndexOf('{', close - 1);
            if (inner > open)
            {
                result.Append(template, open, inner - open);
                open = inner;
            }

            var token = template[(open + 1)..close];
            if (!TryResolveToken(
                    token,
                    newUserId,
                    newUserLabel,
                    users,
                    roles,
                    channels,
                    out var replacement,
                    out var mention,
                    out var hashtagChannelId))
            {
                result.Append(template, open, close - open + 1);
                cursor = close + 1;
                continue;
            }

            var start = result.Length;
            result.Append(replacement);
            var end = result.Length;
            if (mention is MessageMentionParams resolvedMention)
            {
                mentions.Add(new MessageMentionParams(
                    id: resolvedMention.Id,
                    userId: resolvedMention.UserId,
                    username: resolvedMention.Username,
                    roleId: resolvedMention.RoleId,
                    rolename: resolvedMention.Rolename,
                    createTimeSeconds: resolvedMention.CreateTimeSeconds,
                    s: start,
                    e: end));
            }

            if (hashtagChannelId is not null)
            {
                hashtags.Add(new HashtagOnMessage(hashtagChannelId, start, end));
            }

            cursor = close + 1;
        }

        return result.ToString();
    }

    private static bool TryResolveToken(
        string token,
        long newUserId,
        string newUserLabel,
        IReadOnlyDictionary<string, (long Id, string Label)> users,
        IReadOnlyDictionary<string, (long Id, string Label)> roles,
        IReadOnlyDictionary<string, (long Id, string Label)> channels,
        out string replacement,
        out MessageMentionParams? mention,
        out string? hashtagChannelId)
    {
        replacement = string.Empty;
        mention = null;
        hashtagChannelId = null;
        if (token.Equals("user", StringComparison.OrdinalIgnoreCase))
        {
            replacement = "@" + newUserLabel;
            mention = new MessageMentionParams(
                userId: newUserId,
                username: newUserLabel);
            return true;
        }

        if (TryReadNamedToken(token, "user", users, out var user))
        {
            replacement = "@" + user.Label;
            mention = new MessageMentionParams(
                userId: user.Id,
                username: user.Label);
            return true;
        }

        if (TryReadNamedToken(token, "role", roles, out var role))
        {
            replacement = "@" + role.Label;
            mention = new MessageMentionParams(
                roleId: role.Id,
                rolename: role.Label);
            return true;
        }

        if (TryReadNamedToken(token, "channel", channels, out var channel))
        {
            replacement = "#" + channel.Label;
            hashtagChannelId = channel.Id.ToString();
            return true;
        }

        return false;
    }

    private static bool TryReadNamedToken(
        string token,
        string kind,
        IReadOnlyDictionary<string, (long Id, string Label)> values,
        out (long Id, string Label) value)
    {
        value = default;
        var prefix = kind + ":";
        if (!token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var name = token[prefix.Length..].Trim();
        return name.Length > 0 && values.TryGetValue(name, out value);
    }
}
