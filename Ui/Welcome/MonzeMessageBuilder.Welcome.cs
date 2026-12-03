using Mezon.Net.Client;
using Mezon.Net.Sdk.Builders;
using Monze.Application;
using Monze.Application.Commands;
using Monze.Domain;

namespace Monze.Ui;

public static partial class MonzeMessageBuilder
{
    public static MessageContent WelcomeCard(WelcomeSettings settings)
    {
        var draft = settings.Embed;
        if (draft is null)
        {
            draft = new WelcomeEmbedSettings(Title: "Chào mừng");
        }

        return BuildEmbedMessage(
            draft,
            components: null,
            messageText: settings.Text);
    }

    public static MessageContent WelcomeSettings(WelcomeSettings? settings)
        => WelcomeSettings(settings, WelcomeSetupSection.General);

    public static MessageContent WelcomeSettings(
        WelcomeSettings? settings,
        WelcomeSetupSection section)
    {
        var current = settings ?? new WelcomeSettings(false, null, 0);
        var draft = current.Embed ?? new WelcomeEmbedSettings(
            Title: "Chào mừng");
        var fields = new List<MessageEmbedField>
        {
            new(
                "Trạng thái",
                current.Enabled ? "Đang bật. Không chọn thì giữ nguyên." : "Đang tắt. Không chọn thì giữ nguyên.",
                input: new RadioMessageComponent(
                    MonzeButtonId.WelcomeStatus,
                    [
                        new MessageRadioOption("Bật", "on", Name: MonzeButtonId.WelcomeStatus),
                        new MessageRadioOption("Tắt", "off", Name: MonzeButtonId.WelcomeStatus)
                    ],
                    maxOptions: 1)),
        };

        // The web client keeps uncontrolled inputs by their positional React
        // key. Reserve disjoint, invisible rows so a section switch unmounts
        // the previous inputs instead of reusing them for another field.
        for (var i = 0; i < RefreshSlotCount(section); i++)
        {
            fields.Add(new MessageEmbedField(
                string.Empty,
                string.Empty,
                input: new AnimationMessageComponent(
                    $"monze_welcome_refresh_{(int)section}_{i}")));
        }

        switch (section)
        {
            case WelcomeSetupSection.General:
                fields.Add(InputField("Tiêu đề", "Dòng chữ đậm ở đầu lời chào.", "Chào mừng bạn mới", MonzeButtonId.WelcomeTitle, draft.Title));
                fields.Add(InputField("Nội dung", "Dùng được {user}, {role:Tên}, {channel:tên-kênh}.", "Chào {user}! Hãy đọc {channel:quy-dinh} trước nhé.", MonzeButtonId.WelcomeDescription, draft.Description, textarea: true));
                fields.Add(InputField("Liên kết", "Mở khi bấm vào tiêu đề. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeUrl, draft.Url));
                fields.Add(InputField("Màu", "Màu viền, dạng mã hex.", "#5865F2", MonzeButtonId.WelcomeColor, draft.Color));
                break;
            case WelcomeSetupSection.Images:
                fields.Add(InputField("Ảnh nhỏ", "Ảnh nhỏ ở góc trên. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeThumbnail, draft.ThumbnailUrl));
                fields.Add(InputField("Ảnh lớn", "Ảnh lớn dưới nội dung. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeImage, draft.ImageUrl));
                break;
            case WelcomeSetupSection.Author:
                fields.Add(InputField("Tác giả", "Tên hiện phía trên tiêu đề.", "Ban quản trị", MonzeButtonId.WelcomeAuthor, draft.AuthorName));
                fields.Add(InputField("Icon", "Ảnh nhỏ cạnh tên tác giả. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeAuthorIcon, draft.AuthorIconUrl));
                fields.Add(InputField("Liên kết", "Mở khi bấm vào tên tác giả. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeAuthorUrl, draft.AuthorUrl));
                break;
            case WelcomeSetupSection.Advanced:
                fields.Add(InputField("Chân trang", "Dòng chữ nhỏ ở cuối lời chào.", "Chúc bạn vui vẻ", MonzeButtonId.WelcomeFooter, draft.FooterText));
                fields.Add(InputField("Icon chân trang", "Ảnh nhỏ cạnh chân trang. Chỉ nhận https://", "https://", MonzeButtonId.WelcomeFooterIcon, draft.FooterIconUrl));
                fields.Add(InputField("Tiêu đề phụ", "Tên của mục thêm dưới nội dung.", "Quy định", MonzeButtonId.WelcomeFieldName, draft.FieldName));
                fields.Add(InputField("Nội dung phụ", "Nội dung của mục thêm.", "Không spam, tôn trọng mọi người.", MonzeButtonId.WelcomeFieldValue, draft.FieldValue, textarea: true));
                break;
        }

        var categories = new ButtonBuilder()
            .AddButton(MonzeButtonId.WelcomeGeneral, "Chung", style: TabStyle(WelcomeSetupSection.General, section))
            .AddButton(MonzeButtonId.WelcomeImages, "Hình ảnh", style: TabStyle(WelcomeSetupSection.Images, section))
            .AddButton(MonzeButtonId.WelcomeAuthorSection, "Tác giả", style: TabStyle(WelcomeSetupSection.Author, section))
            .AddButton(MonzeButtonId.WelcomeAdvanced, "Mở rộng", style: TabStyle(WelcomeSetupSection.Advanced, section))
            .BuildComponents();
        var actions = new ButtonBuilder()
            .AddButton(MonzeButtonId.WelcomePreview, "Xem trước", style: (int)MessageButtonStyle.Secondary)
            .AddButton(MonzeButtonId.WelcomeSave, "Lưu", style: (int)MessageButtonStyle.Success)
            .AddButton(MonzeButtonId.WelcomeCancel, "Hủy", style: (int)MessageButtonStyle.Secondary)
            .BuildComponents();
        return BuildWithRows(
            MonzeMessages.TitleWelcomeSetup,
            MonzeEmbedColors.For(MonzeTone.Info),
            fields,
            [categories, actions]);
    }

    public static MessageContent WelcomePreview(
        WelcomeEmbedSettings draft,
        MonzeCommandOptions? options = null,
        string? token = null,
        string? messageText = null)
    {
        var content = BuildEmbedMessage(
            draft,
            components: null,
            messageText: messageText);
        var buttons = new ButtonBuilder()
            .AddButton(MonzeButtonId.WelcomeSettings, "Chỉnh sửa", style: (int)MessageButtonStyle.Secondary)
            .AddButton(
                token is null ? MonzeButtonId.WelcomeSave : MonzeButtonId.WelcomeSaveFor(token),
                "Lưu",
                style: (int)MessageButtonStyle.Success)
            .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
            .BuildComponents();
        return AddComponents(content, buttons);
    }
    private static IReadOnlyList<MessageComponent> WelcomeHelpButton()
        => new ButtonBuilder()
            .AddButton(MonzeButtonId.WelcomeSettings, "Cấu hình lời chào", style: (int)MessageButtonStyle.Primary)
            .AddButton(MonzeButtonId.WelcomeQuickPreview, "Xem trước", style: (int)MessageButtonStyle.Secondary)
            .AddButton(MonzeButtonId.HelpClose, "Đóng", style: (int)MessageButtonStyle.Secondary)
            .BuildComponents();

    private static MessageEmbedField InputField(
        string name,
        string hint,
        string example,
        string id,
        string? value,
        bool textarea = false)
        => new(
            name,
            hint,
            input: new InputMessageComponent(
                id,
                example,
                inputType: "text",
                defaultValue: value,
                textarea: textarea,
                required: false));

    private static int TabStyle(WelcomeSetupSection tab, WelcomeSetupSection open)
        => (int)(tab == open ? MessageButtonStyle.Primary : MessageButtonStyle.Secondary);

    private static int RefreshSlotCount(WelcomeSetupSection section)
        => section switch
        {
            WelcomeSetupSection.General => 0,
            WelcomeSetupSection.Images => 4,
            WelcomeSetupSection.Author => 8,
            WelcomeSetupSection.Advanced => 12,
            _ => 0
        };

    private static MessageContent BuildEmbedMessage(
        WelcomeEmbedSettings draft,
        IReadOnlyList<MessageComponent>? components,
        string? messageText = null)
    {
        var embedBuilder = new MessageEmbedBuilder()
            .SetColor(string.IsNullOrWhiteSpace(draft.Color)
                ? MonzeEmbedColors.For(MonzeTone.Info)
                : draft.Color)
            .SetTitle(string.IsNullOrWhiteSpace(draft.Title) ? "Chào mừng" : draft.Title);

        if (!string.IsNullOrWhiteSpace(draft.Url)) embedBuilder.SetUrl(draft.Url);
        if (!string.IsNullOrWhiteSpace(draft.Description)) embedBuilder.SetDescription(draft.Description);
        if (!string.IsNullOrWhiteSpace(draft.AuthorName)) embedBuilder.SetAuthor(draft.AuthorName, draft.AuthorIconUrl, draft.AuthorUrl);
        if (!string.IsNullOrWhiteSpace(draft.ThumbnailUrl)) embedBuilder.SetThumbnail(draft.ThumbnailUrl);
        if (!string.IsNullOrWhiteSpace(draft.ImageUrl)) embedBuilder.SetImage(draft.ImageUrl);
        if (!string.IsNullOrWhiteSpace(draft.FooterText)) embedBuilder.SetFooter(draft.FooterText, draft.FooterIconUrl);
        if (!string.IsNullOrWhiteSpace(draft.FieldValue))
        {
            embedBuilder.AddField(draft.FieldName ?? string.Empty, draft.FieldValue);
        }

        var contentBuilder = new MessageContentBuilder().AddEmbed(embedBuilder.Build());
        if (!string.IsNullOrWhiteSpace(messageText))
        {
            contentBuilder.SetText(messageText);
        }
        if (components is not null)
        {
            contentBuilder.AddActionRow(components);
        }

        return contentBuilder.Build();
    }

    private static MessageContent AddComponents(
        MessageContent content,
        IReadOnlyList<MessageComponent> components)
    {
        var builder = new MessageContentBuilder();
        if (!string.IsNullOrWhiteSpace(content.Text))
        {
            builder.SetText(content.Text);
        }

        if (content.Embeds is not null)
        {
            foreach (var embed in content.Embeds)
            {
                builder.AddEmbed(embed);
            }
        }

        builder.AddActionRow(components);
        return builder.Build();
    }
}
