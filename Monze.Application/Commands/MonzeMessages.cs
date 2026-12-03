using Monze.Domain;

namespace Monze.Application.Commands;

public static class MonzeMessages
{
    public const string TitleMonze = "Monze";
    public const string TitleMeeting = "Cuộc họp";
    public const string TitleSummary = "Tóm tắt cuộc họp";
    public const string TitleRole = "Vai trò";
    public const string TitleHelp = "Hướng dẫn";
    public const string TitleWelcome = "Lời chào";
    public const string TitleClanSetup = "Cấu hình clan";
    public const string TitleWelcomeSetup = "Cấu hình lời chào";
    public const string TitleRateLimited = "Giới hạn thao tác";
    public const string TitleAvatar = "Ảnh đại diện";
    public const string AdminOnly = "Chỉ owner của clan hoặc admin được ủy quyền mới dùng được lệnh này.";
    public const string WelcomeAdminOnly = "Chỉ owner của clan hoặc admin được ủy quyền mới quản lý được lời chào.";
    public const string OwnerOnly = "Chỉ owner của clan mới thay đổi được admin được ủy quyền.";
    public const string NoVoiceRoom = "Không còn phòng voice trống.";
    public const string AiNotConfigured = "Monze chưa được bật AI. Hãy báo người quản lý bot.";
    public const string AiProviderEmpty = "AI chưa trả lời được lúc này. Hãy thử lại sau.";
    public const string AiBudgetExceeded = "Clan đã dùng hết hạn mức AI hôm nay hoặc chưa được cấp hạn mức AI.";
    public const string AiInputEmpty = "Hãy nhập nội dung cần xử lý.";
    public const string AiInputTooLong = "Nội dung quá dài để AI xử lý. Hãy rút ngắn rồi thử lại.";
    public const string AiHistoryWindow = "Tin nhắn được chọn đã quá một giờ. Hãy trả lời một tin nhắn gần đây hơn.";
    public const string AiBusy = "AI đang xử lý các yêu cầu khác. Hãy thử lại sau.";
    public const string OwnerAlreadyAdmin = "Owner đã có quyền quản trị sẵn.";
    public const string DelegateAdded = "Đã thêm admin được ủy quyền.";
    public const string DelegateRemoved = "Đã gỡ admin được ủy quyền.";
    public const string DelegateAlreadyExists = "Người này đã được ủy quyền trước đó.";
    public const string DelegateNotFound = "Người này không có trong danh sách ủy quyền.";
    public const string DelegateMustBeClanMember = "Chỉ có thể thêm thành viên hiện đang thuộc clan làm admin.";
    public const string VoiceClaimConflict = "Phòng voice vừa được giữ bởi meeting khác. Hãy thử lại sau.";
    public const string MeetingAgentInstruction = "Muốn có bản tóm tắt, hãy bật Mezon Agent trong phòng voice. Monze sẽ gửi bản tóm tắt sau khi cuộc họp kết thúc.";
    public const string InvalidTime = "Thời điểm không hợp lệ.";
    public const string MeetingScheduleNotFound = "Không tìm thấy lịch họp đang chờ trong kênh này.";
    public const string MeetingScheduleCancelled = "Đã hủy lịch họp.";
    public const string MeetingScheduleEmpty = "Chưa có lịch họp đang chờ trong kênh này.";
    public const string NoSummary = "Chưa có bản tóm tắt cho cuộc họp này.";
    public const string SummaryFailed = "Không thể lấy bản tóm tắt sau nhiều lần thử. Hãy bật Agent lại hoặc tra cứu lại sau khi có dữ liệu.";
    public const string SummaryAdminOnly = "Chỉ owner của clan hoặc admin được ủy quyền mới tra cứu được bản tóm tắt.";
    public const string WelcomeEnabled = "Đã bật lời chào.";
    public const string WelcomeDisabled = "Đã tắt lời chào.";
    public const string WelcomeEmbedSaved = "Đã lưu mẫu lời chào.";
    public const string WelcomeEmbedRemoved = "Đã xóa mẫu lời chào.";
    public const string WelcomeMessageSaved = "Đã lưu nội dung lời chào.";
    public const string WelcomeMessageRemoved = "Đã xóa nội dung lời chào.";
    public const string WelcomeMessageRequired = "Hãy nhập nội dung lời chào.";
    public const string WelcomeSetupCancelled = "Đã hủy cấu hình lời chào. Chưa lưu thay đổi.";
    public const string WelcomeDraftInvalid = "Bản nháp đã hết hạn, đã được dùng hoặc không thuộc kênh này. Hãy mở lại cấu hình lời chào.";
    public const string WelcomeConfigurationChanged = "Cấu hình lời chào vừa thay đổi. Hãy mở lại cấu hình rồi lưu.";
    public const string WelcomePreview = "Bản xem trước lời chào";
    public const string RoleGatewayNotReady = "Chưa cấp được vai trò lúc này. Hãy thử lại sau.";
    public const string RoleNotFound = "Không tìm thấy vai trò này trong clan.";
    public const string RoleSelfNotAllowed = "Vai trò này chưa được owner cho phép tự chọn.";
    public const string RoleAssignFailed = "Không cấp được vai trò: vai trò không thuộc clan, đã tắt hoặc bot không đủ quyền.";
    public const string RoleAssigned = "Đã cấp vai trò.";
    public const string RoleRuleInvalid = "Quy tắc cấp vai trò không hợp lệ hoặc thiếu điều kiện.";
    public const string RoleRuleNotFound = "Không tìm thấy quy tắc cấp vai trò này.";
    public const string RoleAutomationEnabled = "Đã bật tự động cấp vai trò.";
    public const string RoleAutomationDisabled = "Đã tắt tự động cấp vai trò.";
    public const string UnknownClan = "Chưa xác định được clan.";
    public const string TemporaryFailure = "Lệnh gặp lỗi tạm thời. Hãy thử lại sau.";
    public const string InteractionExpired = "Tương tác đã hết hạn hoặc không thuộc về bạn. Hãy chạy lại lệnh.";
    public const string AvatarNotFound = "Không tìm thấy người dùng trong clan này.";
    public const string AvatarUnavailable = "Người dùng này chưa có ảnh đại diện công khai.";
    public const string AvatarReplyRequired = "Hãy trả lời một tin nhắn bằng lệnh *avatar reply message.";
    public const string MemberFallbackLabel = "thành viên";
    public const string DefaultWelcomeText = "Chào mừng bạn đến clan. Hãy xem kênh hướng dẫn và đọc quy định của clan.";

    public static string WelcomeSetupText()
        => "Chọn nhóm để sửa. Preview để xem trước, Submit để lưu.";

    public static string ScheduleSaved(
        string name,
        long id,
        MeetingScheduleKind kind,
        DateTimeOffset next,
        string timeZoneId)
        => $"Đã lưu lịch \"{name}\" (#{id}): {ScheduleKindLabel(kind)}, lần tới {LocalSchedule.Describe(next, timeZoneId)}.";

    public static string ScheduleKindLabel(MeetingScheduleKind kind)
        => kind switch
        {
            MeetingScheduleKind.Daily => "hằng ngày",
            MeetingScheduleKind.Weekly => "hằng tuần",
            _ => "một lần"
        };

    /// <summary>CAND-27: the creator's other schedules in the channel less than 30 minutes from the new one.</summary>
    public static string ScheduleOverlap(IReadOnlyList<MeetingScheduleSummary> schedules)
        => "Lưu ý: lịch này cách chưa tới 30 phút so với "
            + string.Join(", ", schedules.Select(static schedule => $"\"{schedule.Name}\" (#{schedule.Id}, {LocalSchedule.Describe(schedule.NextRunAt, schedule.TimeZoneId)})"))
            + ". Các cuộc họp có thể tranh phòng voice.";

    public static string MeetingSchedulesHidden(int count, bool atLeast)
        => atLeast
            ? $"Còn ít nhất {count} lịch khác không hiện."
            : $"Còn {count} lịch khác không hiện.";

    /// <summary>CAND-27: told to the requester once per occurrence that waits for a free voice room.</summary>
    public static string SchedulePostponed(string name, long id)
        => $"Lịch \"{name}\" (#{id}) chưa bắt đầu được vì không còn phòng voice trống. Monze sẽ thử lại mỗi 5 phút.";

    public static string UnknownCommand(MonzeCommandOptions options)
        => $"Lệnh không rõ. Gõ {options.HelpCommand}.";

    public static string MonzeHelp(MonzeCommandOptions options, bool isAdmin = true)
        => isAdmin
            ? $"Dùng {options.HelpCommand} <chủ đề> để xem hướng dẫn và ví dụ."
            : $"Dùng {options.HelpCommand} <chủ đề> để xem hướng dẫn dành cho thành viên.";

    public static string WelcomeDraftReady()
        => "Mẫu đã kiểm tra. Nhấn Submit để lưu.";

    public static string RateLimited(TimeSpan retryAfter)
        => $"Bạn thao tác quá nhanh. Hãy thử lại sau {Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))} giây.";
}
