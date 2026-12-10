namespace Monze.Application.Commands;

public static class MonzeHelpCatalog
{
    public static IReadOnlyList<MonzeHelpEntry> Commands(
        MonzeCommandOptions options,
        bool isAdmin,
        bool canManageWelcome,
        bool isOwner = false)
    {
        var entries = new List<MonzeHelpEntry>(7)
        {
            Entry(options.DirectCommand(MonzeCommandNames.Meeting), "Xem lịch họp và gợi ý phòng voice đang trống."),
            Entry(options.DirectCommand(MonzeCommandNames.Summary), "Owner hoặc admin tra cứu bản tóm tắt cuộc họp theo mã."),
            Entry(options.DirectCommand(MonzeCommandNames.Welcome), canManageWelcome ? "Quản lý lời chào thành viên mới." : "Xem lời chào thành viên mới."),
            Entry(options.DirectCommand(MonzeCommandNames.Role), isAdmin ? "Bật, tắt và cấu hình tự động cấp vai trò." : "Tự động cấp vai trò, do owner hoặc admin quản lý."),
            Entry(options.DirectCommand(MonzeCommandNames.Ai), "Tóm tắt, dịch, biên soạn và rút gọn nội dung."),
            Entry(options.DirectCommand(MonzeCommandNames.Avatar), "Xem ảnh đại diện của bạn hoặc của thành viên trong clan.")
        };

        if (isOwner)
        {
            entries.Add(Entry(options.DirectCommand(MonzeCommandNames.Setup), "Quản lý admin được ủy quyền."));
        }

        return entries;
    }

    public static IReadOnlyList<MonzeHelpEntry> ForModule(
        string topic,
        MonzeCommandOptions options,
        bool isAdmin,
        bool canManageWelcome,
        bool isOwner = false)
    {
        var normalized = MonzeCommandNames.Normalize(topic);
        return normalized switch
        {
            MonzeCommandNames.Welcome => Welcome(options, canManageWelcome),
            MonzeCommandNames.Meeting => Meeting(options),
            MonzeCommandNames.Summary => Summary(options, isAdmin),
            MonzeCommandNames.Setup => Setup(options, isOwner),
            MonzeCommandNames.Role => Role(options, isAdmin),
            MonzeCommandNames.Ai => Ai(options),
            MonzeCommandNames.Avatar => Avatar(options),
            _ => [Entry(options.HasRoot ? options.Command(MonzeCommandNames.Help) : options.DirectCommand(MonzeCommandNames.Meeting), "Chọn một mục để xem hướng dẫn.")]
        };
    }

    private static IReadOnlyList<MonzeHelpEntry> Welcome(MonzeCommandOptions options, bool canManageWelcome)
        => canManageWelcome
            ?
            [
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, "on|off"), "Bật hoặc tắt lời chào thành viên mới."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Message, "<nội dung>"), "Lưu nội dung lời chào; dùng được {user}, {role:Tên}, {channel:tên-kênh}."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Message, MonzeCommandActions.Remove), "Xóa nội dung lời chào."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Setup), "Mở phần chỉnh tin nhắn chào mừng và thẻ đính kèm tùy chọn."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Preview), "Xem trước tin nhắn và thẻ đính kèm đã lưu."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Setup, MonzeCommandActions.Remove), "Xóa thẻ đính kèm của lời chào."),
                Entry(options.DirectCommand(MonzeCommandNames.Welcome, MonzeCommandActions.Message, "Chào mừng {user} đến {channel:general}!"), "Ví dụ: nhắc đến thành viên mới và một kênh.")
            ]
            : [new MonzeHelpEntry(string.Empty, MonzeMessages.WelcomeAdminOnly)];

    private static IReadOnlyList<MonzeHelpEntry> Meeting(MonzeCommandOptions options)
        =>
        [
            Entry(options.DirectCommand(MonzeCommandNames.Meeting), "Xem các lịch họp của kênh."),
            Entry(options.DirectCommand(MonzeCommandNames.Meeting, "now"), "Gợi ý phòng voice đang trống."),
            Entry(options.DirectCommand(MonzeCommandNames.Meeting, "cancel", "<ID_lịch_họp>"), "Hủy lịch họp đang chờ."),
            Entry(options.DirectCommand(MonzeCommandNames.Meeting, "<tên_cuộc_họp>", "dd/MM/yyyy", "HH:mm", "once"), "Lên lịch một lần."),
            Entry(options.DirectCommand(MonzeCommandNames.Meeting, "<tên_cuộc_họp>", "dd/MM/yyyy", "HH:mm", "daily"), "Lặp lại hằng ngày."),
            Entry(options.DirectCommand(MonzeCommandNames.Meeting, "<tên_cuộc_họp>", "dd/MM/yyyy", "HH:mm", "weekly"), "Lặp lại hằng tuần.")
        ];

    private static IReadOnlyList<MonzeHelpEntry> Summary(MonzeCommandOptions options, bool isAdmin)
        => isAdmin
            ? [Entry(options.DirectCommand(MonzeCommandNames.Summary, "<id>"), "Xem bản tóm tắt đã lưu theo mã cuộc họp.")]
            : [new MonzeHelpEntry(string.Empty, MonzeMessages.SummaryAdminOnly)];

    private static IReadOnlyList<MonzeHelpEntry> Setup(MonzeCommandOptions options, bool isOwner)
        => isOwner
            ?
            [
                Entry(options.DirectCommand(MonzeCommandNames.Setup, MonzeCommandActions.Admin, MonzeCommandActions.Add, "<@user>"), "Thêm admin được ủy quyền."),
                Entry(options.DirectCommand(MonzeCommandNames.Setup, MonzeCommandActions.Admin, MonzeCommandActions.Remove, "<@user>"), "Gỡ admin được ủy quyền.")
            ]
            : [new MonzeHelpEntry(string.Empty, MonzeMessages.OwnerOnly)];

    private static IReadOnlyList<MonzeHelpEntry> Role(MonzeCommandOptions options, bool isAdmin)
        => isAdmin
            ?
            [
                Entry(options.DirectCommand(MonzeCommandNames.Role, "on|off"), "Bật hoặc tắt tự động cấp vai trò."),
                Entry(options.DirectCommand(MonzeCommandNames.Role, "join", "<tên_role>"), "Cấp vai trò cho thành viên mới khi vào clan."),
                Entry(options.DirectCommand(MonzeCommandNames.Role, "tenure", "<tên_role>"), "Cấp vai trò khi thành viên ở trong clan đủ 30 ngày."),
                Entry(options.DirectCommand(MonzeCommandNames.Role, "join|tenure", "remove", "<tên_role>"), "Xóa quy tắc cấp vai trò tương ứng.")
            ]
            : [new MonzeHelpEntry(string.Empty, MonzeMessages.AdminOnly)];

    private static IReadOnlyList<MonzeHelpEntry> Ai(MonzeCommandOptions options)
        =>
        [
            Entry(options.DirectCommand(MonzeCommandNames.Ai, MonzeCommandNames.AiSummary, "<nội dung>"), "Tóm tắt nội dung hoặc đoạn chat trong tối đa một giờ."),
            Entry(options.DirectCommand(MonzeCommandNames.Ai, MonzeCommandNames.Translate, "<nội dung>"), "Dịch nội dung."),
            Entry(options.DirectCommand(MonzeCommandNames.Ai, MonzeCommandNames.Composer, "<nội dung>"), "Biên soạn hoặc viết lại nội dung."),
            Entry(options.DirectCommand(MonzeCommandNames.Ai, MonzeCommandNames.Simplify, "<nội dung>"), "Rút gọn nội dung.")
        ];

    private static IReadOnlyList<MonzeHelpEntry> Avatar(MonzeCommandOptions options)
        =>
        [
            Entry(options.DirectCommand(MonzeCommandNames.Avatar), "Xem ảnh đại diện của bạn."),
            Entry(options.DirectCommand(MonzeCommandNames.Avatar, "<username|@user>"), "Xem ảnh đại diện của thành viên đó."),
            Entry(options.DirectCommand(MonzeCommandNames.Avatar, "reply", "message"), "Trả lời một tin nhắn bằng lệnh này để xem ảnh đại diện của người gửi.")
        ];

    private static MonzeHelpEntry Entry(string command, string description)
        => new(command, description);
}
