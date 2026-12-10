using System.Globalization;
using Monze.Domain;

namespace Monze.Ui;

public static class MonzeButtonId
{
    public const string HelpHome = "monze_help_home";
    public const string HelpMeeting = "monze_help_meeting";
    public const string HelpSummary = "monze_help_summary";
    public const string HelpWelcome = "monze_help_welcome";
    public const string HelpRole = "monze_help_role";
    public const string HelpAi = "monze_help_ai";
    public const string HelpSetup = "monze_help_setup";
    public const string HelpClose = "monze_help_close";
    public const string WelcomeHelp = "monze_welcome_help";
    public const string WelcomeSettings = "monze_welcome_settings";
    public const string WelcomeQuickPreview = "monze_welcome_quick_preview";
    public const string WelcomePreview = "monze_welcome_preview";
    public const string WelcomeSave = "monze_welcome_save";
    public const string WelcomeSavePrefix = "monze_welcome_save:";
    public const string WelcomeCancel = "monze_welcome_cancel";
    public const string WelcomeStatus = "monze_welcome_status";
    public const string WelcomeGeneral = "monze_welcome_general";
    public const string WelcomeImages = "monze_welcome_images";
    public const string WelcomeAuthorSection = "monze_welcome_author_section";
    public const string WelcomeAdvanced = "monze_welcome_advanced";
    public const string WelcomeMessage = "monze_welcome_message";
    public const string WelcomeTitle = "monze_welcome_title";
    public const string WelcomeDescription = "monze_welcome_description";
    public const string WelcomeUrl = "monze_welcome_url";
    public const string WelcomeColor = "monze_welcome_color";
    public const string WelcomeAuthor = "monze_welcome_author";
    public const string WelcomeAuthorIcon = "monze_welcome_author_icon";
    public const string WelcomeAuthorUrl = "monze_welcome_author_url";
    public const string WelcomeThumbnail = "monze_welcome_thumbnail";
    public const string WelcomeImage = "monze_welcome_image";
    public const string WelcomeFooter = "monze_welcome_footer";
    public const string WelcomeFooterIcon = "monze_welcome_footer_icon";
    public const string WelcomeFieldName = "monze_welcome_field_name";
    public const string WelcomeFieldValue = "monze_welcome_field_value";
    public const string RoleToggle = "monze_role_toggle";
    public const string RoleRefresh = "monze_role_refresh";
    public const string RoleHelp = "monze_role_help";
    public const string RoleRemovePrefix = "monze_role_remove:";
    public const string SetupRefresh = "monze_setup_refresh";
    public const string SetupHelp = "monze_setup_help";
    public const string SetupRemovePrefix = "monze_setup_remove:";
    public const string AvatarOpenLink = "monze_avatar_open";
    public const string MeetingTranscriptLink = "monze_meeting_transcript";

    public static string WelcomeSaveFor(string token)
        => WelcomeSavePrefix + token;

    public static bool TryReadWelcomeSaveToken(string buttonId, out string token)
    {
        if (buttonId.StartsWith(WelcomeSavePrefix, StringComparison.Ordinal)
            && buttonId.Length > WelcomeSavePrefix.Length)
        {
            token = buttonId[WelcomeSavePrefix.Length..];
            return true;
        }

        token = string.Empty;
        return false;
    }

    public static string RoleRemoveFor(RoleRuleKind kind, long roleId)
    {
        var kindToken = kind == RoleRuleKind.Tenure ? "tenure" : "join";
        return $"{RoleRemovePrefix}{kindToken}:{roleId.ToString(CultureInfo.InvariantCulture)}";
    }

    public static bool TryReadRoleRemove(string buttonId, out RoleRuleKind kind, out long roleId)
    {
        kind = RoleRuleKind.OnJoin;
        roleId = 0;
        if (!buttonId.StartsWith(RoleRemovePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var payload = buttonId[RoleRemovePrefix.Length..];
        var separator = payload.IndexOf(':');
        if (separator <= 0 || separator >= payload.Length - 1)
        {
            return false;
        }

        var kindPart = payload[..separator];
        var idPart = payload[(separator + 1)..];
        if (kindPart == "join")
        {
            kind = RoleRuleKind.OnJoin;
        }
        else if (kindPart == "tenure")
        {
            kind = RoleRuleKind.Tenure;
        }
        else
        {
            return false;
        }

        return long.TryParse(idPart, NumberStyles.None, CultureInfo.InvariantCulture, out roleId) && roleId > 0;
    }

    public static string SetupRemoveFor(long userId)
        => SetupRemovePrefix + userId.ToString(CultureInfo.InvariantCulture);

    public static bool TryReadSetupRemove(string buttonId, out long userId)
    {
        userId = 0;
        if (!buttonId.StartsWith(SetupRemovePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        return long.TryParse(
            buttonId[SetupRemovePrefix.Length..],
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out userId) && userId > 0;
    }
}
