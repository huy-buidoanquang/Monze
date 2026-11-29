# Monze — báo cáo chiến dịch kiểm thử tự động `20261128-2008-full-soak`

> **Verdict: NOT READY — failures** · profile `full-soak` · 2026-11-28 20:08 UTC

Đây là báo cáo duy nhất của lần chạy. Mọi số liệu được dựng tự động từ artifact trong `raw/` (không commit). Báo cáo không chứa secret, DSN hay ID thô.

## 1. Môi trường và commit

| Mục | Giá trị |
|---|---|
| Commit | `e2f96b9` |
| Branch | `feat/monze-f122-sdk-ui` |
| Bắt đầu / kết thúc (UTC) | 2026-11-28 20:08:42 / 2026-11-29 00:48:39 |
| Thời lượng | 4:39:57 |
| .NET SDK | 10.0.402 |
| CPU logic | 14 |
| Docker | 29.9.2 |
| Hệ điều hành | Microsoft Windows 10.0.26200 |
| Image | postgres:17-alpine@b0f9560a2de0, postgres:16@1a6ab3f5345e, redis:7-alpine@e7723ff73d96 |
| Namespace dữ liệu | container label monze.campaign=20261128-2008-full-soak, DB monze_t_*, cổng 55432/55433/56379 |
| Profile | full-soak |
| Seed | mặc định |
| mezube-redis-1 sau | không tồn tại |
| mezube-redis-1 trước | không tồn tại |

## 2. Ma trận phạm vi

| Tier | Trạng thái | Thời lượng | Ghi chú |
|---|---|---|---|
| preflight | ✅ PASS | 1.8 s | branch feat/monze-f122-sdk-ui |
| build | ✅ PASS | 7.7 s | Release, restore --locked-mode |
| inventory | ✅ PASS | 3.0 s | 15/15 pass, 0 fail, 0 skip |
| unit | ✅ PASS | 3.6 s | 328/328 pass, 0 fail, 0 skip |
| property | ✅ PASS | 14.0 s | 51/51 pass, 0 fail, 0 skip |
| integration | ✅ PASS | 25.0 s | 73/73 pass, 0 fail, 0 skip |
| e2e | ✅ PASS | 0:08:36 | 73/73 pass, 0 fail, 0 skip |
| micro | ❌ FAIL | 0:03:40 | 24 benchmark, 9 gate 0 B/op, 2 mean vượt 1,2 × baseline |
| component | ✅ PASS | 0:03:48 | 9/9 PASS, 0 KNOWN_GAP |
| load | ❌ FAIL | 1:09:37 | 4/12 PASS, 4 KNOWN_GAP (L-V1-S100: DEF-13, L-V1-S1000: DEF-13, L-V3L-S1: CAND-20, L-V3L-S10: CAND-20), FAIL: L-V1-S1=FAIL, L-V1-S10=FAIL, L-V3L-S100=KNOWN_GAP_NOT_REPRODUCED, L-V3L-S1000=KNOWN_GAP_NOT_REPRODUCED |
| k6 | ✅ PASS | 0:02:02 | 1/1 PASS, 0 KNOWN_GAP |
| capacity | ✅ PASS | 0:03:17 | 9/10 PASS, 1 KNOWN_GAP (BP-8-DEF06: DEF-06) |
| chaos | ❌ FAIL | 1:07:51 | 48/49 PASS, 0 KNOWN_GAP, FAIL: MZ-05=FAIL |
| soak | ❌ FAIL | 2:00:02 | 0/1 PASS, 0 KNOWN_GAP, FAIL: SOAK-120M=FAIL |
| live | — NOT_RUN | — | Không thuộc profile full-soak |

## 3. Tổng hợp theo tier

| Nhóm | Test/case | Pass | Fail | Skip | Thời lượng |
|---|---|---|---|---|---|
| e2e (xUnit) | 73 | 73 | 0 | 0 | 0:08:34 |
| integration (xUnit) | 73 | 73 | 0 | 0 | 0:01:24 |
| inventory (xUnit) | 15 | 15 | 0 | 0 | 0.8 s |
| property (xUnit) | 51 | 51 | 0 | 0 | 0:01:08 |
| unit (xUnit) | 328 | 328 | 0 | 0 | 6.4 s |
| Case sinh tự động (ledger) | 1,438,849 | 1,438,849 | 0 | 0 | — |
| capacity (kịch bản) | 10 | 9 | 1 | 0 | — |
| chaos (kịch bản) | 49 | 48 | 1 | 0 | — |
| component (kịch bản) | 9 | 9 | 0 | 0 | — |
| k6 (kịch bản) | 1 | 1 | 0 | 0 | — |
| load (kịch bản) | 12 | 4 | 6 | 0 | — |
| micro (kịch bản) | 1 | 0 | 1 | 0 | — |
| soak (kịch bản) | 1 | 0 | 1 | 0 | — |
| traceability (kịch bản) | 1 | 1 | 0 | 0 | — |

**Tổng số case đã thực thi: 1,439,473** (test xUnit + case sinh tự động + kịch bản perf/chaos).

## 4. Kết quả chức năng

| Project | Tổng | Pass | Fail | Skip |
|---|---|---|---|---|
| e2e.Monze.Tests.E2E | 73 | 73 | 0 | 0 |
| integration.Monze.Tests.Integration | 73 | 73 | 0 | 0 |
| inventory.Monze.Tests | 15 | 15 | 0 | 0 |
| property.Monze.Tests.Property | 51 | 51 | 0 | 0 |
| unit.Monze.Tests | 328 | 328 | 0 | 0 |

## 5. Case sinh tự động (property/generative)

| Generator | Số check | Yêu cầu | Input khác nhau | Pass | Xfail | Fail | Pairwise |
|---|---|---|---|---|---|---|---|
| property/G01 | 150,000 | 150,000 | 99,508 | 150,000 | 0 | 0 | 138/138 (100.0%) |
| property/G01b | 20,000 | 20,000 | 2,041 | 20,000 | 0 | 0 | 12/12 (100.0%) |
| property/G02 | 300,000 | 300,000 | 299,991 | 300,000 | 0 | 0 | 95/95 (100.0%) |
| property/G03 | 80,000 | 80,000 | 78,616 | 79,902 | 0 | 0 | 70/70 (100.0%) |
| property/G04 | 60,000 | 60,000 | 38,155 | 60,000 | 0 | 0 | 273/273 (100.0%) |
| property/G05 | 20,000 | 20,000 | 16 | 20,000 | 0 | 0 | 32/32 (100.0%) |
| property/G06 | 100,000 | 100,000 | 65,187 | 100,000 | 0 | 0 | 31/31 (100.0%) |
| property/G07 | 50,000 | 50,000 | 29,152 | 50,000 | 0 | 0 | 8/8 (100.0%) |
| property/G07b | 30,000 | 30,000 | 15,875 | 30,000 | 0 | 0 | 15/15 (100.0%) |
| property/G08 | 720 | — | 720 | 720 | 0 | 0 | 240/240 (100.0%) |
| property/G09 | 20,000 | 20,000 | 5,499 | 20,000 | 0 | 0 | 12/12 (100.0%) |
| property/G09b | 20,000 | 20,000 | 11,960 | 20,000 | 0 | 0 | 4/4 (100.0%) |
| property/G10 | 50,000 | 50,000 | 40,096 | 50,000 | 0 | 0 | 3/3 (100.0%) |
| property/G10b | 50,000 | 50,000 | 38,152 | 50,000 | 0 | 0 | 18/18 (100.0%) |
| property/G11 | 30,000 | 30,000 | 7,076 | 30,000 | 0 | 0 | 15/15 (100.0%) |
| property/G12 | 10,000 | 10,000 | 2,863 | 10,000 | 0 | 0 | 20/20 (100.0%) |
| property/G13 | 20,000 | 20,000 | 16,299 | 20,000 | 0 | 0 | 48/48 (100.0%) |
| property/G14 | 4,000 | 4,000 | 4,000 | 4,000 | 0 | 0 | 6/6 (100.0%) |
| property/G14b | 300 | — | 39 | 300 | 0 | 0 | — |
| property/G15 | 30,000 | 30,000 | 1,536 | 30,000 | 0 | 0 | 12/12 (100.0%) |
| property/G15b | 200 | — | 200 | 200 | 0 | 0 | — |
| property/G15c-random | 1 | — | 1 | 1 | 0 | 0 | — |
| property/G15c-sequential | 1 | — | 1 | 1 | 0 | 0 | — |
| property/G15c-snowflake | 1 | — | 1 | 1 | 0 | 0 | — |
| property/G16 | 40,000 | 40,000 | 13,372 | 40,000 | 0 | 0 | 12/12 (100.0%) |
| property/G17 | 40,000 | 40,000 | 14,585 | 40,000 | 0 | 0 | 5/5 (100.0%) |
| property/G17b | 20,000 | 20,000 | 2,485 | 20,000 | 0 | 0 | 16/16 (100.0%) |
| property/G18 | 30,000 | 30,000 | 28,180 | 30,000 | 0 | 0 | 36/36 (100.0%) |
| property/G18b | 5,000 | — | 5,000 | 5,000 | 0 | 0 | — |
| property/G19 | 20,000 | 20,000 | 41 | 20,000 | 0 | 0 | — |
| property/G20 | 10,000 | 10,000 | 217 | 10,000 | 0 | 0 | 6/6 (100.0%) |
| property/G21 | 30,000 | 30,000 | 4,038 | 30,000 | 0 | 0 | 26/26 (100.0%) |
| property/G21b | 2,000 | 2,000 | 41 | 2,000 | 0 | 0 | — |
| property/G22 | 20,000 | 20,000 | 13,073 | 20,000 | 0 | 0 | — |
| property/G23 | 63 | — | 63 | 63 | 0 | 0 | — |
| property/G23b | 20,000 | 20,000 | 20,000 | 20,000 | 0 | 0 | — |
| property/G23c | 10,000 | 10,000 | 10,000 | 10,000 | 0 | 0 | 8/8 (100.0%) |
| property/G24 | 20,000 | 20,000 | 19,811 | 20,000 | 0 | 0 | 20/20 (100.0%) |
| property/G25 | 6,000 | 6,000 | 14 | 6,000 | 0 | 0 | — |
| property/G26 | 30,000 | 30,000 | 28,965 | 30,000 | 0 | 0 | 25/25 (100.0%) |
| property/G26b | 2,000 | — | 2,000 | 2,000 | 0 | 0 | — |
| property/G26c | 20,000 | 20,000 | 15,313 | 20,000 | 0 | 0 | 4/4 (100.0%) |
| property/G27 | 30,000 | 30,000 | 29,988 | 30,000 | 0 | 0 | — |
| property/G28 | 20,000 | 20,000 | 17,956 | 20,000 | 0 | 0 | — |
| property/G29 | 5,000 | 5,000 | 1 | 5,000 | 0 | 0 | 239/239 (100.0%) |
| property/G30 | 5,000 | 5,000 | 4,986 | 5,000 | 0 | 0 | 9/9 (100.0%) |
| property/G31 | 5,000 | 5,000 | 1,601 | 5,000 | 0 | 0 | — |
| integration/concurrency-agent-inbox | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-ai-budget | 100 | — | 100 | 100 | 0 | 0 | — |
| integration/concurrency-command-inbox | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-interaction-inbox | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-outbox | 1 | — | 1 | 1 | 0 | 0 | — |
| integration/concurrency-schedules | 1 | — | 1 | 1 | 0 | 0 | — |
| integration/concurrency-summary-lease | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-voice-suggest | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-welcome-cas | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/concurrency-welcome-delivery | 200 | — | 200 | 200 | 0 | 0 | — |
| integration/migration-idempotency | 30 | — | 30 | 30 | 0 | 0 | — |
| integration/migration-split-points | 31 | — | 31 | 31 | 0 | 0 | — |
| integration/twin-model | 2,000 | — | 2,000 | 2,000 | 0 | 0 | 63/63 (100.0%) |

**Tổng: 1,438,849 check trên 60 generator.**

## 6. Coverage

| Assembly | Line | Branch | Dòng phủ/tổng | Nhánh phủ/tổng |
|---|---|---|---|---|
| Monze | 82.6% | 77.1% | 4,714/5,708 | 1,677/2,176 |
| Monze.Application | 94.8% | 91.3% | 1,554/1,640 | 757/829 |
| Monze.Domain | 96.2% | 76.1% | 305/317 | 216/284 |
| Monze.Infrastructure | 98.2% | 80.6% | 2,889/2,943 | 470/583 |
| **Tổng** | **89.2%** | **80.6%** | 9,462/10,608 | 3,120/3,872 |

Gộp từ mọi file cobertura của lần chạy theo (assembly, file, dòng); nhánh gộp là xấp xỉ. 183 file nguồn.

### Ngưỡng coverage

| Assembly | Line: đo / ngưỡng / mục tiêu | Branch: đo / ngưỡng / mục tiêu | Verdict |
|---|---|---|---|
| Monze | 82.6% / 81.5% / 90.0% | 77.1% / 76.0% / 80.0% | ✅ đạt ngưỡng |
| Monze.Application | 94.8% / 94.0% / 97.0% | 91.3% / 91.0% / 92.0% | ✅ đạt ngưỡng |
| Monze.Domain | 96.2% / 96.0% / 100.0% | 76.1% / 75.5% / 98.0% | ✅ đạt ngưỡng |
| Monze.Infrastructure | 98.2% / 97.5% / 93.0% | 80.6% / 79.5% / 85.0% | ✅ đạt ngưỡng |

### 50 vùng chưa phủ lớn nhất

| Assembly | File | Dòng | Số dòng |
|---|---|---|---|
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Ingress.cs | 156–179 | 24 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.cs | 139–159 | 21 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionResponses.cs | 63–81 | 19 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionInbox.cs | 110–126 | 17 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.Agent.cs | 156–171 | 16 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.ScheduledMeetings.cs | 103–118 | 16 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.CommandInbox.cs | 67–82 | 16 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionInbox.cs | 19–31 | 13 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionInbox.cs | 49–61 | 13 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MeetingMaintenanceWorker.cs | 125–136 | 12 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Commands.cs | 308–319 | 12 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Ingress.cs | 294–305 | 12 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Commands.cs | 177–187 | 11 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Connection.cs | 61–71 | 11 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.Meetings.cs | 84–93 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.Meetings.cs | 151–160 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.Meetings.cs | 164–173 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Welcome/MonzeBot.WelcomeInteraction.cs | 57–66 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.CommandInbox.cs | 121–130 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Ingress.cs | 76–85 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Lifecycle.cs | 33–42 | 10 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Avatar/MonzeBot.Avatar.cs | 164–172 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.MeetingInteraction.cs | 64–72 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.MeetingScheduleInteraction.cs | 132–140 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.VoiceRooms.cs | 197–205 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Roles/SdkRoleGateway.cs | 247–255 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Connection.cs | 34–42 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionResponses.cs | 43–51 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Outbox.cs | 110–118 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeHostComposition.cs | 96–104 | 9 |
| Monze.Application | F:/projects/mezon/.tmp/monze-work/Monze.Application/Features/Welcome/MonzeApp.Welcome.cs | 180–188 | 9 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Avatar/MonzeBot.Avatar.cs | 43–50 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.Agent.cs | 90–97 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.MeetingIngress.cs | 121–128 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.VoiceRooms.cs | 106–113 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Meeting/MonzeBot.VoiceRooms.cs | 142–149 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Roles/MonzeBot.Roles.cs | 15–22 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Roles/SdkRoleGateway.cs | 159–166 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Welcome/MonzeBot.WelcomeIngress.cs | 135–142 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Welcome/MonzeBot.WelcomeIngress.cs | 162–169 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/Logging/DailyFileLoggerProvider.cs | 102–109 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Ingress.cs | 65–72 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.InteractionInbox.cs | 95–102 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Outbox.cs | 75–82 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Outbox.cs | 224–231 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Outbox.cs | 270–277 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.Outbox.cs | 337–344 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Hosting/MonzeBot.cs | 277–284 | 8 |
| Monze.Application | F:/projects/mezon/.tmp/monze-work/Monze.Application/Features/Welcome/MonzeApp.Welcome.cs | 170–177 | 8 |
| Monze | F:/projects/mezon/.tmp/monze-work/Features/Avatar/MonzeBot.Avatar.cs | 86–92 | 7 |

## 7. Traceability

| Nhóm | Tổng | Đã map | Đã quan sát | Exclusion |
|---|---|---|---|---|
| btn | 53 | 53 | 0 | 0 |
| cfg | 45 | 45 | 0 | 0 |
| cmd | 15 | 15 | 0 | 0 |
| hosted | 3 | 3 | 0 | 0 |
| http | 4 | 4 | 0 | 0 |
| log | 138 | 138 | 0 | 0 |
| metric | 28 | 28 | 0 | 0 |
| migration | 30 | 30 | 0 | 0 |
| msg | 71 | 71 | 0 | 0 |
| port | 102 | 102 | 0 | 0 |
| sdk | 31 | 31 | 0 | 0 |
| table | 20 | 20 | 0 | 0 |

Inventory 540 mục: 540 đã khai báo, 0 chưa khai báo, 540 có test (100%). Requirement có test: 61/61.

### 37 TEST-ID của capability-inventory.json

| TEST-ID | Requirement | Số test |
|---|---|---|
| CMD-AI | REQ-AI-001 | 29 |
| CMD-AVATAR | REQ-AVA-001 | 7 |
| CMD-HELP | REQ-HELP-001 | 20 |
| CMD-MEETING | REQ-MTG-001 | 60 |
| CMD-ROLE | REQ-ROLE-001 | 46 |
| CMD-SETUP | REQ-SETUP-001 | 12 |
| CMD-SUMMARY | REQ-MTG-004 | 30 |
| CMD-WELCOME | REQ-WEL-001 | 16 |
| DB-MIGRATIONS | REQ-DB-001 | 40 |
| EVT-AGENT | REQ-MTG-003 | 31 |
| EVT-CHANNEL | REQ-MTG-005 | 4 |
| EVT-MESSAGE | REQ-ING-001 | 9 |
| EVT-VOICE | REQ-MTG-005 | 4 |
| EVT-WELCOME | REQ-WEL-003 | 12 |
| INT-HELP | REQ-HELP-001 | 20 |
| INT-MEETING | REQ-MTG-001 | 60 |
| INT-WELCOME | REQ-WEL-002 | 11 |
| PORT-AI-USAGE | REQ-AI-001 | 29 |
| PORT-AUTH | REQ-SETUP-001 | 12 |
| PORT-CLAN | REQ-CONN-001 | 13 |
| PORT-COMMAND-INBOX | REQ-INBOX-001 | 7 |
| PORT-HISTORY | REQ-ING-001 | 9 |
| PORT-INTERACTION-INBOX | REQ-INBOX-002 | 8 |
| PORT-MEETING | REQ-MTG-006 | 22 |
| PORT-OUTBOX | REQ-OUT-001 | 28 |
| PORT-PROFILE | REQ-AVA-001 | 7 |
| PORT-ROLE | REQ-ROLE-001 | 46 |
| PORT-SCHEDULED | REQ-MTG-002 | 46 |
| PORT-SCHEDULING | REQ-MTG-002 | 46 |
| PORT-WELCOME | REQ-WEL-001 | 16 |
| WRK-INGRESS | REQ-ING-001 | 9 |
| WRK-MEETING | REQ-MTG-003 | 31 |
| WRK-OUTBOX | REQ-OUT-001 | 28 |
| WRK-ROLE | REQ-ROLE-002 | 7 |
| WRK-SCHEDULE | REQ-MTG-002 | 46 |
| WRK-SUMMARY | REQ-MTG-004 | 30 |
| WRK-WELCOME | REQ-WEL-003 | 12 |

## 8. Hiệu năng

### 8.1 Micro benchmark

| Benchmark | Tham số | Mean | Allocated/op |
|---|---|---|---|
| CacheBenchmarks.L1Miss |  | 13.50 ns | 0 B |
| CacheBenchmarks.L1ReplaceNewerVersion |  | 151.48 ns | 512 B |
| CacheBenchmarks.CacheKeyHash |  | 9.61 ns | 0 B |
| IngressCallbackBenchmarks.MessageCallbackAccepted |  | 32.61 ns | 0 B |
| MonzeCacheHotPathBenchmarks.L1TypedKeyHit |  | 29.93 ns | 0 B |
| MonzeCapacityBenchmarks.ActiveClanIngressTryWrite | ClanCount=1&ActiveClanCount=100 | 29.45 ns | 0 B |
| MonzeCapacityBenchmarks.ActiveClanIngressTryWrite | ClanCount=10&ActiveClanCount=100 | 29.89 ns | 0 B |
| MonzeCapacityBenchmarks.ActiveClanIngressTryWrite | ClanCount=100&ActiveClanCount=100 | 31.84 ns | 0 B |
| MonzeCapacityBenchmarks.ActiveClanIngressTryWrite | ClanCount=1000&ActiveClanCount=100 | 31.22 ns | 0 B |
| MonzeHotPathBenchmarks.PartitionedIngressTryWrite |  | 28.95 ns | 0 B |
| MonzeHotPathBenchmarks.CommandArgumentsSingleItem |  | 0.81 ns | 0 B |
| MonzeHotPathBenchmarks.CommandRateLimitKnownKey |  | 20.67 ns | 0 B |
| MonzeMetricsBenchmarks.UpstreamRateLimitCallback |  | 2.15 ns | 0 B |
| MonzeMetricsBenchmarks.CommandInflightAndDuration |  | 2.48 ns | 0 B |
| MonzeMetricsBenchmarks.CommandModuleTag |  | 3.63 ns | 0 B |
| ParserBenchmarks.MeetingCommandSchedule |  | 137.11 ns | 144 B |
| ParserBenchmarks.MeetingScheduleForm |  | 1.82 µs | 544 B |
| ParserBenchmarks.ScheduleNextDaily |  | 370.12 ns | 0 B |
| ParserBenchmarks.AgentSummaryPayload |  | 1.89 µs | 2688 B |
| RateLimiterBenchmarks.KnownKeyOverLimit |  | 20.64 ns | 0 B |
| RateLimiterBenchmarks.NewKeyRejectedAtEntryBound |  | 34.31 ns | 0 B |
| RendererBenchmarks.WelcomeTemplate |  | 960.13 ns | 6376 B |
| RendererBenchmarks.HelpCommandsPage |  | 2.60 µs | 14096 B |
| RendererBenchmarks.ResultCard |  | 541.81 ns | 7384 B |

### 8.2 Component

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| C-INBOX | Inbox race: 20 vòng × 2,000 claim cùng key | ✅ PASS | rounds=20; claims=80,000; claimP50Ms=134.143; claimP99Ms=309.247; claimMaxMs=342.611 | 2/2 |  |
| C-MIGRATE | Migrate từ DB rỗng và chạy lại, 5 lần mỗi server | ✅ PASS | pg17.fromZeroP50Ms=150.527; pg17.fromZeroP99Ms=159.42; pg17.fromZeroMaxMs=159.42; pg17.rerunP50Ms=13.439; pg17.rerunP99Ms=16.556; pg17.rerunMaxMs=16.556 | 4/4 |  |
| C-OUTBOX-CLAIM | Outbox claim: 50,000 dòng due trên 200,000 dòng đã gửi, 1/2/4/8 worker, rồi poll rảnh | ✅ PASS | rows=50,000; batch=32; idleTuplesPerPoll=2; idleFreshStatsTuplesPerPoll=2; idlePollP50Ms=0.987; idlePollP99Ms=19.428 | 9/9 |  |
| C-POOL | Pool 64 + 128 thao tác đồng thời + ~200 ms/round trip qua proxy, 10 vòng | ✅ PASS | operations=1,280; operationP50Ms=540.671; operationP99Ms=2198.461; operationMaxMs=2198.461; peakServerConnections=64; errors=0 | 2/2 |  |
| C-REDIS | Redis L2: 5,000 key, 500 lần lan truyền invalidation giữa 2 instance | ✅ PASS | keys=5,000; writeP50Ms=0.687; writeP99Ms=1.095; writeMaxMs=11.376; readP50Ms=0.317; readP99Ms=0.543 | 4/4 |  |
| C-SCHED | Scheduler: 10,000 lịch due, 8 worker | ✅ PASS | schedules=10,000; schedulesPerSecond=2070.96; claimP50Ms=3.807; claimP99Ms=18.726; claimMaxMs=18.726; commitP50Ms=3.631 | 5/5 |  |
| C-SKIPLOCKED | SKIP LOCKED fairness với 8 worker | ✅ PASS | workers=8; jainIndex=1; minRows=6,208; maxRows=6,304 | 1/1 |  |
| C-SQLITE | SqliteMessageStore 200/1.000/2.000 msg/s trong 30 s mỗi mức | ✅ PASS | r200.achievedPerSecond=200; r200.visibleP50Ms=10.687; r200.visibleP99Ms=15.409; r200.visibleMaxMs=15.409; r200.flushMs=0.843; r200.generatorLagP50Ms=0 | 12/12 |  |
| C-SUMMARY-LEASE | Summary lease: 2,000 meeting chờ tóm tắt, 8 worker, ~60 % lần thử lỗi | ✅ PASS | rooms=2,000; posted=1,973; summaryFailed=27; leaseP50Ms=1.503; leaseP99Ms=2.735; leaseMaxMs=15.367 | 6/6 |  |

### 8.3 Load toàn tiến trình

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| L-V1-S1 | Load V1 (giới hạn transport mặc định của Monze), 1 clan đăng ký, 1 active | ❌ FAIL | commandP95Ms=7602.175; commandP99Ms=9699.327; outboxP99Ms=0; outboundWritesPerSecond=6.029; apiReadsPerSecond=1.904; commandsAnswered=447 | 3/12 | DEF-13 |
| L-V1-S10 | Load V1 (giới hạn transport mặc định của Monze), 10 clan đăng ký, 10 active | ❌ FAIL | commandP95Ms=8716.287; commandP99Ms=9764.863; outboxP99Ms=0; outboundWritesPerSecond=5.5; apiReadsPerSecond=2.433; commandsAnswered=691 | 3/12 | DEF-13 |
| L-V1-S100 | Load V1 (giới hạn transport mặc định của Monze), 100 clan đăng ký, 100 active | ⚠️ KNOWN_GAP | commandP95Ms=8978.431; commandP99Ms=9895.935; outboxP99Ms=0; outboundWritesPerSecond=5.517; apiReadsPerSecond=2.417; commandsAnswered=728 | 4/12 | DEF-13 |
| L-V1-S1000 | Load V1 (giới hạn transport mặc định của Monze), 1,000 clan đăng ký, 100 active | ⚠️ KNOWN_GAP | commandP95Ms=9043.967; commandP99Ms=9961.471; outboxP99Ms=0; outboundWritesPerSecond=5.075; apiReadsPerSecond=2.858; commandsAnswered=717 | 4/12 | DEF-13 |
| L-V3-S1 | Load V3 (không giới hạn transport (hook test)), 1 clan đăng ký, 1 active | ✅ PASS | commandP95Ms=3.247; commandP99Ms=4.863; outboxP99Ms=252.927; outboundWritesPerSecond=224.15; apiReadsPerSecond=7.033; commandsAnswered=4,800 | 11/11 |  |
| L-V3-S10 | Load V3 (không giới hạn transport (hook test)), 10 clan đăng ký, 10 active | ✅ PASS | commandP95Ms=3.471; commandP99Ms=5.631; outboxP99Ms=252.927; outboundWritesPerSecond=225.088; apiReadsPerSecond=9.892; commandsAnswered=4,800 | 11/11 |  |
| L-V3-S100 | Load V3 (không giới hạn transport (hook test)), 100 clan đăng ký, 100 active | ✅ PASS | commandP95Ms=3.519; commandP99Ms=6.271; outboxP99Ms=252.927; outboundWritesPerSecond=225.154; apiReadsPerSecond=17.238; commandsAnswered=4,800 | 11/11 |  |
| L-V3-S1000 | Load V3 (không giới hạn transport (hook test)), 1,000 clan đăng ký, 100 active | ✅ PASS | commandP95Ms=3.487; commandP99Ms=6.047; outboxP99Ms=252.927; outboundWritesPerSecond=225.088; apiReadsPerSecond=18.8; commandsAnswered=4,800 | 11/11 |  |
| L-V3L-S1 | Load V3L (V3 + ack log-normal p50 30 ms, p99 150 ms), 1 clan đăng ký, 1 active | ⚠️ KNOWN_GAP | commandP95Ms=176.127; commandP99Ms=280.575; outboxP99Ms=225443.839; outboundWritesPerSecond=87.542; apiReadsPerSecond=7.608; commandsAnswered=4,800 | 9/11 | CAND-20 |
| L-V3L-S10 | Load V3L (V3 + ack log-normal p50 30 ms, p99 150 ms), 10 clan đăng ký, 10 active | ⚠️ KNOWN_GAP | commandP95Ms=169.983; commandP99Ms=231.423; outboxP99Ms=62652.415; outboundWritesPerSecond=188.508; apiReadsPerSecond=9.95; commandsAnswered=4,800 | 9/11 | CAND-20 |
| L-V3L-S100 | Load V3L (V3 + ack log-normal p50 30 ms, p99 150 ms), 100 clan đăng ký, 100 active | 🔁 KNOWN_GAP_NOT_REPRODUCED | commandP95Ms=183.295; commandP99Ms=262.143; outboxP99Ms=358.399; outboundWritesPerSecond=225.071; apiReadsPerSecond=17.058; commandsAnswered=4,800 | 11/11 | CAND-20 |
| L-V3L-S1000 | Load V3L (V3 + ack log-normal p50 30 ms, p99 150 ms), 1,000 clan đăng ký, 100 active | 🔁 KNOWN_GAP_NOT_REPRODUCED | commandP95Ms=186.367; commandP99Ms=264.191; outboxP99Ms=358.399; outboundWritesPerSecond=225.054; apiReadsPerSecond=18.3; commandsAnswered=4,800 | 11/11 | CAND-20 |

### 8.4 Capacity và backpressure

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| BP-1 | Burst 50,000 tin vào một lane ingress (capacity 8,192/16 lane) | ✅ PASS | pushed=50,000; pushPerSecond=106432.187; dropped=5,659; maxDepth=512; gapChannels=3; heapGrowthMiB=27.781 | 5/5 |  |
| BP-2 | Tràn hàng đợi gap: 150,000 tin vào 300 channel lưu lịch sử cùng lúc (MessageCapacity 1,024) | ✅ PASS | pushed=150,000; pushPerSecond=89074.026; messagesDropped=1,817; gapMarkersDropped=0; maxGapDepth=256; channelsWithLoss=240 | 5/5 |  |
| BP-3 | Burst 1,998 event Agent vào hàng đợi Agent capacity 128 | ✅ PASS | events=1,998; eventsLostUpstream=0; publishSeconds=0.025; drainSeconds=5.629; roomsPosted=666; maxDepth=128 | 6/6 |  |
| BP-4 | Bão 2,000 join qua hàng đợi welcome | ✅ PASS | joins=2,000; drainSeconds=2.329; welcomesSent=2,000; unwelcomed=0; welcomeDeliveries=2,000; maxPendingWriters=7 | 4/4 |  |
| BP-5 | Bão 2.000 lệnh/s trong 5 s (V3: không giới hạn transport (hook test)) | ✅ PASS | commandsSent=9,977; commandsPerSecond=1993.717; outputs=9,900; commandInboxRows=9,900; maxInflight=64; settleSeconds=0.049 | 4/4 |  |
| BP-5-V1 | Bão 2.000 lệnh/s trong 5 s (V1: giới hạn transport mặc định của Monze) | ✅ PASS | commandsSent=9,982; commandsPerSecond=1993.526; outputs=76; commandInboxRows=76; maxInflight=64; settleSeconds=10.205 | 4/4 |  |
| BP-6 | Backlog 100,000 dòng outbox due khi khởi động | ✅ PASS | rows=100,000; drainSeconds=120.111; deliveredPerSecond=832.565; undelivered=0; duplicates=0; heapGrowthMiB=59.588 | 3/3 |  |
| BP-7 | Rejoin sau mất socket với 1.000 clan đăng ký, 100 active | ✅ PASS | timeToReadyMs=351.004; rejoinSeconds=1.091; clansRejoined=1,000; registryInactive=0 | 3/3 |  |
| BP-8 | Biên discovery: 99 clan thấy được + 5 clan chỉ có trong registry | ✅ PASS | registryInactive=5 | 2/2 |  |
| BP-8-DEF06 | Cài mới (registry rỗng), bot là thành viên của 150 clan, discovery trả tối đa 100 | ⚠️ KNOWN_GAP | memberClans=150; joinedClans=100 | 1/2 | DEF-06 |

### 8.5 Soak

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| SOAK-120M | Soak 120 phút: 1,000 clan đăng ký, V3L, 4 chu kỳ tải + nghỉ (reconnect) | ❌ FAIL | minutes=120.001; heapSlopeMiBPerHour=1.247; heapTrendP=0.099; privateSlopeMiBPerHour=2.404; earlyP99Ms=270.335; lateP99Ms=235.519 | 6/8 |  |

### 8.6 k6 cross-check

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| K6-CROSSCHECK | k6 constant-arrival-rate 20 lệnh/s trong 120 s qua endpoint loopback, so với đo nội bộ | ✅ PASS | k6P95Ms=3.506; internalP95Ms=3.231; differenceMs=0.275; k6P99Ms=6.361; internalP99Ms=6.111; requests=2,401 | 3/3 |  |

## 9. Ma trận chaos

| ID | Mô tả | Verdict | Chỉ số chính | Invariant | Defect |
|---|---|---|---|---|---|
| AG-01 | Agent: server ngắt stream SSE 3 lần cách 7 s | ✅ PASS | rtoMs=10.325; lostDuringFault=0; answeredDuringFault=210; duringFaultP95Ms=8.095; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| AG-02 | Agent: stream SSE half-open (kết nối còn, không byte nào tới) và không bao giờ được thay | ✅ PASS | rtoMs=7.69; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=7.775; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| AG-03 | Agent: mọi event Agent được giao hai lần trong 20 s | ✅ PASS | rtoMs=14.108; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=9.599; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| AG-04 | Agent: room_ended tới trước room_started trong 20 s | ✅ PASS | rtoMs=5.202; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=8.095; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| AG-05 | Agent: event hỏng, JSON không phải object và event của clan khác trong 20 s | ✅ PASS | rtoMs=4.708; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=8.191; lostAfterRecovery=0; outboxDuplicates=0 | 17/17 |  |
| AG-06 | Agent: burst 1.998 event Agent (666 phòng × 3 event) | ✅ PASS | rtoMs=5.016; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=9.151; lostAfterRecovery=0; outboxDuplicates=0 | 17/17 |  |
| AI-01 | AI/Transcript: provider AI chậm 35 s (client timeout 30 s) | ✅ PASS | rtoMs=13.784; lostDuringFault=0; answeredDuringFault=400; duringFaultP95Ms=7.839; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| AI-02 | AI/Transcript: provider AI trả 429/500/503 xen kẽ | ✅ PASS | rtoMs=10.764; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=8.511; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| AI-03 | AI/Transcript: provider AI trả body 3 MiB (giới hạn 2 MiB) | ✅ PASS | rtoMs=18.685; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=11.711; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| AI-04 | AI/Transcript: provider AI nhỏ giọt body 150 ms/byte | ✅ PASS | rtoMs=17.042; lostDuringFault=0; answeredDuringFault=300; duringFaultP95Ms=8.159; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| AI-05 | AI/Transcript: provider AI trả JSON hỏng | ✅ PASS | rtoMs=99.632; lostDuringFault=0; answeredDuringFault=201; duringFaultP95Ms=11.391; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| AI-06 | AI/Transcript: AI bão hoà: provider chậm 10 s và 10 lệnh AI/s trong 30 s | ✅ PASS | rtoMs=0.442; lostDuringFault=0; answeredDuringFault=300; duringFaultP95Ms=8.703; lostAfterRecovery=0; outboxDuplicates=0 | 18/18 |  |
| CLK-01 | Clock: đồng hồ app nhảy +2 h | ✅ PASS | rtoMs=9.089; lostDuringFault=0; answeredDuringFault=100; duringFaultP95Ms=11.711; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| CLK-02 | Clock: đồng hồ app lùi −2 h | ✅ PASS | rtoMs=8.4; lostDuringFault=0; answeredDuringFault=100; duringFaultP95Ms=12.671; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| CLK-03 | Clock: đồng hồ app nhảy tới trước ngày đổi giờ mùa hè (Europe/Berlin 28/03/2027) khi lịch đến hạn | ✅ PASS | rtoMs=61.006; lostDuringFault=0; answeredDuringFault=151; duringFaultP95Ms=8.959; lostAfterRecovery=0; outboxDuplicates=0 | 10/10 |  |
| CLK-04 | Clock: app lệch database 90 s | ✅ PASS | rtoMs=0.639; lostDuringFault=0; answeredDuringFault=100; duringFaultP95Ms=11.711; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| EV-01 | Event: mọi tin nhắn được giao hai lần trong 20 s | ✅ PASS | rtoMs=95.097; lostDuringFault=0; answeredDuringFault=201; duringFaultP95Ms=9.535; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| EV-03 | Event: sự kiện voice đảo thứ tự trong 20 s | ✅ PASS | rtoMs=7.054; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=9.663; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| EV-04 | Event: join được giao hai lần trong 20 s | ✅ PASS | rtoMs=12.112; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=8.703; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-01 | Mezon: server đóng socket | ✅ PASS | rtoMs=12.125; lostDuringFault=10; answeredDuringFault=40; duringFaultP95Ms=13.119; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-02 | Mezon: 20 lần đóng socket trong 60 s | ✅ PASS | rtoMs=10713.409; lostDuringFault=240; answeredDuringFault=47; duringFaultP95Ms=12.927; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-03 | Mezon: ack gửi tin chậm 2 s trong 30 s | ✅ PASS | rtoMs=80.996; lostDuringFault=0; answeredDuringFault=300; duringFaultP95Ms=2392.063; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-04 | Mezon: mất ack của 50 lần gửi | ✅ PASS | rtoMs=16.482; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=3031.039; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-05 | Mezon: ack lỗi 403/404/500 cho 60 lần gửi | ❌ FAIL | rtoMs=97.071; lostDuringFault=0; answeredDuringFault=201; duringFaultP95Ms=8.831; lostAfterRecovery=0; outboxDuplicates=56 | 7/8 |  |
| MZ-07 | Mezon: đăng nhập/handshake bị từ chối 5 lần sau khi mất socket | ✅ PASS | rtoMs=10300.745; lostDuringFault=80; answeredDuringFault=0; duringFaultP95Ms=0; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| MZ-08 | Mezon: discovery lỗi 3 lần khi kết nối lại | ✅ PASS | rtoMs=99.526; lostDuringFault=40; answeredDuringFault=100; duringFaultP95Ms=11.903; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-01 | PostgreSQL: treo mạng 20 s (blackhole) | ✅ PASS | rtoMs=92.656; lostDuringFault=50; answeredDuringFault=53; duringFaultP95Ms=14024.703; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-02 | PostgreSQL: stop rồi start container | ✅ PASS | rtoMs=76.616; lostDuringFault=0; answeredDuringFault=145; duringFaultP95Ms=4112.383; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-03 | PostgreSQL: SIGKILL rồi khởi động lại | ✅ PASS | rtoMs=90.518; lostDuringFault=0; answeredDuringFault=95; duringFaultP95Ms=4110.393; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-04a | PostgreSQL: trễ 200 ms mỗi chiều trong 30 s | ✅ PASS | rtoMs=4.666; lostDuringFault=0; answeredDuringFault=300; duringFaultP95Ms=2441.215; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-04b | PostgreSQL: trễ 2 s mỗi chiều trong 20 s | ✅ PASS | rtoMs=513.158; lostDuringFault=25; answeredDuringFault=111; duringFaultP95Ms=8043.39; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-05 | PostgreSQL: reset mọi kết nối 3 lần cách 5 s | ✅ PASS | rtoMs=16.142; lostDuringFault=0; answeredDuringFault=150; duringFaultP95Ms=12.927; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-06 | PostgreSQL: blackhole ngay sau ack của một lần gửi outbox, 20 s | ✅ PASS | rtoMs=60.385; lostDuringFault=39; answeredDuringFault=78; duringFaultP95Ms=8847.359; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-07 | PostgreSQL: database không sẵn sàng lúc khởi động 20 s | ✅ PASS | rtoMs=20.35; lostDuringFault=0; answeredDuringFault=0; duringFaultP95Ms=0; lostAfterRecovery=0; outboxDuplicates=0 | 8/8 |  |
| PG-08 | PostgreSQL: mất event Agent ended trong 20 s (upstream không giao room_ended) | ✅ PASS | rtoMs=4.88; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=7.615; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| PR-01 | Process: kill Monze giữa tải, khởi động lại sau 10 s trên cùng database | ✅ PASS | rtoMs=103.154; lostDuringFault=40; answeredDuringFault=0; duringFaultP95Ms=0; lostAfterRecovery=0; outboxDuplicates=0 | 17/17 |  |
| PR-06 | Process: dừng Monze bình thường giữa tải khi outbox đang gửi (ack chậm 500 ms), khởi động lại sau 15 s trên cùng database | ✅ PASS | rtoMs=4954.063; lostDuringFault=80; answeredDuringFault=23; duringFaultP95Ms=524.287; lostAfterRecovery=0; outboxDuplicates=0 | 17/17 |  |
| PR-07 | Process: hai instance chồng nhau 30 s trên cùng database và platform, rồi một instance dừng | ✅ PASS | rtoMs=25.599; lostDuringFault=0; answeredDuringFault=301; duringFaultP95Ms=9.279; lostAfterRecovery=0; outboxDuplicates=0 | 19/19 |  |
| RD-01 | Redis: stop container 20 s | ✅ PASS | rtoMs=31.407; lostDuringFault=0; answeredDuringFault=205; duringFaultP95Ms=9.663; lostAfterRecovery=0; outboxDuplicates=0 | 13/13 |  |
| RD-02 | Redis: pause container 10 s (Redis chậm) | ✅ PASS | rtoMs=70.484; lostDuringFault=0; answeredDuringFault=102; duringFaultP95Ms=12.031; lostAfterRecovery=0; outboxDuplicates=0 | 13/13 |  |
| RD-03 | Redis: trễ 200 ms mỗi chiều trong 20 s | ✅ PASS | rtoMs=14.687; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=7.967; lostAfterRecovery=0; outboxDuplicates=0 | 13/13 |  |
| RD-04 | Redis: reset kết nối (mất pub/sub) 3 lần | ✅ PASS | rtoMs=10.596; lostDuringFault=0; answeredDuringFault=150; duringFaultP95Ms=11.007; lostAfterRecovery=0; outboxDuplicates=0 | 13/13 |  |
| RD-05 | Redis: mất toàn bộ dữ liệu (FLUSHALL) | ✅ PASS | rtoMs=3.218; lostDuringFault=0; answeredDuringFault=50; duringFaultP95Ms=11.839; lostAfterRecovery=0; outboxDuplicates=0 | 13/13 |  |
| RD-06 | Redis: Redis xuất hiện sau khi bot đã chạy | ✅ PASS | rtoMs=17.326; lostDuringFault=0; answeredDuringFault=50; duringFaultP95Ms=13.375; lostAfterRecovery=0; outboxDuplicates=0 | 10/10 |  |
| TR-01 | AI/Transcript: transcript treo (client timeout 30 s) trong 40 s | ✅ PASS | rtoMs=13.586; lostDuringFault=0; answeredDuringFault=400; duringFaultP95Ms=8.255; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| TR-02 | AI/Transcript: access token transcript bị thu hồi mỗi 3 s (401 → refresh) | ✅ PASS | rtoMs=2.899; lostDuringFault=0; answeredDuringFault=200; duringFaultP95Ms=9.215; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| TR-03 | AI/Transcript: transcript trả 500 trong 30 s | ✅ PASS | rtoMs=11.904; lostDuringFault=0; answeredDuringFault=300; duringFaultP95Ms=8.255; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |
| TR-04 | AI/Transcript: transcript hợp lệ 600 KiB (trên giới hạn cũ 512 KiB) trong 20 s | ✅ PASS | rtoMs=99.469; lostDuringFault=0; answeredDuringFault=201; duringFaultP95Ms=10.431; lostAfterRecovery=0; outboxDuplicates=0 | 17/17 |  |
| TR-05 | AI/Transcript: transcript rỗng: tám lần retry hết hạn (retry được warp) | ✅ PASS | rtoMs=4.28; lostDuringFault=0; answeredDuringFault=600; duringFaultP95Ms=7.679; lostAfterRecovery=0; outboxDuplicates=0 | 16/16 |  |

## 10. Defect

| Defect | Mức | Khu vực | Lần chạy này | Mô tả | Vị trí | Đề xuất sửa | Khối sửa |
|---|---|---|---|---|---|---|---|
| CAND-19 | P0 | security | ⚠️ tái hiện | Actor của button click do client gửi: Monze đã bỏ fallback binding theo user (thành viên không còn giả owner để lưu welcome); còn lại: giả id của owner ngay trên thẻ ephemeral của owner (cần biết message id) chỉ đóng được ở mezon-api | mezon-api server/api_interactive_message.go:10 (không ghi đè UserId); SDK 1.12.0 Interactions/InteractionRouter.cs; Hosting/MonzeBot.InteractionResponses.cs EnsurePrivateInteractionAsync | Đã chuẩn bị nhánh sửa upstream mezon-api (fix/button-click-actor-id: ghi đè UserId từ session ctxUserIDKey như DropdownBoxSelected, kèm unit test). Chờ merge/deploy mezon-api và phát hành SDK đánh dấu click ServerAuthenticated để bật lại bắt buộc server-authenticated actor trong Monze. | 1 |
| CAND-21 | P1 | outbox | ✅ đã sửa | Socket đóng khi outbox đang gửi: dòng bị giữ uncertain vĩnh viễn kể cả khi tin chưa từng ra wire (mất tin ~1 giây lưu lượng mỗi lần mất kết nối) | Hosting/MonzeBot.Outbox.cs:228 IsUncertainDeliveryFailure | Đã sửa (khối 2): lỗi gửi được phân loại (OutboxDeliveryFailure); lỗi trước khi ra wire (socket đóng) trả về pending mà không tính lượt, lỗi có thể đã gửi thành uncertain rồi được đối soát với lịch sử kênh. Regression: OutboxWorkflowTests (socket close: 0 mất, 0 trùng), OutboxReconciliationRepositoryTests. | 2 |
| DEF-07 | P1 | outbox | ✅ đã sửa | Tin đã được ack nhưng database mất trước khi ghi hoàn tất bị gửi lại sau khi lease 60 s hết hạn | Hosting/MonzeBot.Outbox.cs (ack rồi CompleteOutboxAsync không nguyên tử) | Đã sửa (khối 2): lease sending hết hạn không còn bị claim gửi lại; dòng chuyển uncertain và chỉ được ghi sent (tìm thấy trên kênh) hoặc requeue (không thấy) sau đối soát. Regression: OutboxReconciliationRepositoryTests, OutboxWorkflowTests (restart không gửi lại). Khối 11: chạy lại chaos vẫn còn trùng khi database chậm hoặc không tới được (PG-04b 6/7.500, PG-06 1/11.000) vì ghi hoàn tất thất bại để dòng cho đối soát, mà đối soát chỉ đọc 100 tin mới nhất của kênh bận. Nay ghi hoàn tất được thử lại tối đa 5 lần (cách 1, 2, 4, 8 s) khi tiến trình còn giữ lease, và đối soát lật lịch sử kênh tối đa 5 trang × 100 (cache theo kênh trong mỗi lượt). Regression: OutboxWorkflowTests.A_completion_that_fails_twice_is_retried_and_recorded, A_lost_completion_is_found_behind_a_page_of_newer_messages; chaos PG-04b, PG-06. | 2 |
| SEC-01 | P1 | dependency | không tái hiện được | SQLitePCLRaw.lib.e_sqlite3 2.1.11 có lỗ hổng mức high (GHSA-2m69-gcr7-jv3q), kéo vào qua Mezon.Net.Sdk.Caching.Sqlite 1.6.2 | packages.lock.json (Monze, Monze.Infrastructure) | Không tái hiện: Monze, Monze.Infrastructure và các project test đã tham chiếu trực tiếp SQLitePCLRaw.lib.e_sqlite3 3.53.3 nên mọi lockfile resolve 3.53.3 (không phải 2.1.11); restore --force không có NU1903 và dotnet list package --vulnerable --include-transitive sạch trên 13 project. Cảnh báo chỉ xuất hiện ở project thử không có pin này. Giữ pin khi nâng SDK. | 2 |
| DEF-03 | P1 | capacity | ✅ đã sửa | Giới hạn transport 500 request/phút (cửa sổ trượt, không ưu tiên) thấp hơn workload tài liệu ~26 lần: burst ~2 s rồi im ~58 s | Hosting/MonzeBot.cs:320-331; SDK 1.6.2 Queue/SlidingWindowRateLimiter.cs | Đã sửa (khối 3): ngân sách transport dàn đều (mặc định Mezon:RateLimit:RequestsPerSecond = RequestsPerMinute/60, V1 nay phục vụ ~7,8 request/s thay vì 0 trong cửa sổ đo); outbox hàng loạt tự giới hạn ở Monze:Outbox:TransportSharePercent (50 %) và chỉ claim số dòng gửi kịp trong lease; lệnh vượt Monze:Commands:MaxInFlight (64) bị bỏ, nên BP-5 hồi phục trong 0,1 s. Regression: UpstreamPacerTests, MonzeClientOptionsTests, CommandSheddingAreaTests, load/L-V1 budget-paced, capacity/BP-5. Phần trần năng lực của nền tảng chuyển sang DEF-13. | 3 |
| DEF-08 | P1 | agent | ✅ đã sửa | Agent SSE không phát hiện stream half-open và không gửi Last-Event-ID: mọi sự kiện Agent sau đó mất tới khi restart | SDK 1.6.2 Mezon.Net.Sdk/Agent/AgentSseManager.cs ReadOnceAsync (HttpClient timeout vô hạn, không idle timeout, không Last-Event-ID) | Đã sửa phía Monze (khối 4): Monze tự chạy AgentSseManager trên HttpClient riêng (Infrastructure/Agent/AgentEventStream.cs); sau 2 keepalive, stream im quá 3 khoảng keepalive (≥ Mezon:AgentSse:IdleTimeoutSeconds, mặc định 45) bị đóng để SDK kết nối lại, và kết nối lại gửi Last-Event-ID của sự kiện cuối đã dispatch. Regression: AgentSseWorkflowTests (half-open), AgentSseResumeTests. Khối 11: cursor Last-Event-ID được lưu cạnh message store (<db>.agent-cursor) mỗi khi hàng đợi meeting đã xử lý hết, và được đọc lại khi khởi động, nên event phát lúc không instance nào subscribe (kill/dừng rồi khởi động lại, chaos PR-01, PR-06) được phát lại. Regression: AgentSseWorkflowTests.An_event_published_while_the_bot_is_down_is_replayed_after_a_restart. Chưa xác minh trên server Agent thật: chu kỳ keepalive và khả năng resume. Handoff SDK: docs/campaign-upstream-handoff.md §4. | 4 |
| DEF-13 | P1 | capacity | ⚠️ tái hiện | Workload tài liệu (~240 request/s: 200 outbox/s, 20 lệnh/s, ~16 đọc/s) vượt xa giới hạn một kết nối bot: mezon-proto-server giới hạn tin gửi 60/s và 200/phút mỗi kết nối (dev 100/s, 500/phút), SDK 500 request/phút | mezon-proto-server include/ratelimit.h:22-62, src/config.c:19-20 (rate_limit.per_second/per_minute), lỗi 429 ở src/pipeline_channel.c:184-188; Hosting/MonzeBot.cs CreateClientOptions | Handoff nền tảng (docs/campaign-upstream-handoff.md §3): xác nhận rate_limit production cho bot, nâng giới hạn cho kết nối bot hoặc chia tải qua nhiều kết nối; đặt Mezon:RateLimit:RequestsPerMinute ≤ rate_limit.per_minute. Cho tới khi đó không tuyên bố năng lực theo workload tài liệu. | 4 |
| CAND-31 | P2 | memory | ✅ đã sửa | Soak 120 phút: heap tăng 84,5 MiB/h do cache tin nhắn theo channel của SDK (EntityCache<Message> mặc định 512/kênh) | Mezon.Net.Sdk 1.12.0 Entities/Channel.cs (MessageCacheCapacity); Hosting/MonzeBot.cs CreateClientOptions | Đã sửa trong Mezon.Net 1.12.0 (tách MezonClientOptions.MessageCacheCapacity khỏi CacheCapacity) và Monze đặt mặc định Mezon:MessageCacheCapacity = 16 (giữ CacheCapacity cho clan/channel). Kiểm chứng bằng soak 120 phút (SOAK-120M). | — |
| DEF-09 | P2 | mezon | không tái hiện được | Gửi mất ack chờ không giới hạn | SDK socket timeout | SDK timeout ack; dòng giữ uncertain, tin không bị gửi lại. | — |
| DEF-11 | P2 | agent | không tái hiện được | Transcript trả 500 không được retry | Infrastructure/Agent/HttpTranscriptClient.cs IsTransient (500 không retry trong cùng lần gọi) | Không cần sửa: 500 không retry trong cùng lần gọi nhưng worker bảo trì retry với backoff (5 s … 300 s) có lease; TR-03 tóm tắt đủ mọi cuộc họp sau khi transcript hồi phục. | — |
| WF-02 | P2 | outbox | ✅ đã sửa | Dòng outbox phụ thuộc (action items của summary) kẹt 'pending' vĩnh viễn khi dòng cha thành 'uncertain' | Monze.Infrastructure/Persistence/Outbox/PostgresOutboxRepository.Delivery.cs ClaimDueOutboxAsync (depends_on_id chỉ chấp nhận cha 'sent') | Đã sửa (khối 2): cha uncertain được đối soát rồi con gửi sau; cha bị giữ cho admin thì con chuyển uncertain với lý do dependency-held. Regression: OutboxWorkflowTests, OutboxReconciliationRepositoryTests. | 2 |
| WF-05 | P2 | outbox | ✅ đã sửa | Dừng Monze bình thường khi đang gửi outbox: tin đã được ack nhưng bước hoàn tất chạy trên stopping token đã huỷ nên dòng vẫn giữ lease 'sending' và bị gửi lại sau khi lease 60 s hết hạn (PR-06: 14–20 tin trùng sau một lần restart) | Hosting/MonzeBot.Outbox.cs:167-173 và 200-226 (TryCompleteOutboxAsync dùng cancellationToken của worker; các catch bỏ qua khi token đã huỷ) | Đã sửa (khối 9): TryCompleteOutboxAsync ghi kết quả trên OutcomeTimeout thay vì stopping token: không bị huỷ khi bot đang chạy (database chậm không biến tin đã gửi thành uncertain, chaos PG-04b) và khi dừng có tối đa MonzeWorkerTimings.UncertainMarkTimeout, nên tin đã ack vẫn được ghi sent khi đang dừng (reconciliation dùng cùng đường); dừng khi đang chờ pacer thì trả dòng về pending (delivery-not-sent, không tính attempt); dừng khi gửi đang dở thì ghi delivery-uncertain để reconcile thay vì gửi lại sau khi lease hết hạn. Kiểm chứng: chaos PR-06. | 2 |
| CAND-17 | P2 | performance | ✅ đã sửa | Claim outbox duyệt khoá chính qua toàn bộ lịch sử đã gửi (bảng không có retention); poll rảnh sau burst đọc toàn bảng | Monze.Infrastructure/Persistence/Outbox/PostgresOutboxRepository.Delivery.cs:16-31 | Đã sửa (khối 2-3): claim chỉ lọc status = pending (bỏ nhánh OR lease hết hạn) nên dùng được index outbox_due; poll rảnh sau burst đọc 2 tuple thay vì 50.002, claim đọc 23 thay vì 208 tuple/dòng (C-OUTBOX-CLAIM quick); worker claim tối đa 32 dòng mỗi lần. Retention cho dòng sent vẫn chưa có (theo dõi trong dự phóng tăng bảng của soak). | 3 |
| WF-07 | P2 | ingress | ✅ đã sửa | Hàng đợi gap đầy thì marker gap bị bỏ, không có đường dự phòng: channel mất tin nhưng has_gap vẫn false nên tóm tắt AI bỏ sót tin mà không báo (BP-2: 21/237 channel mất tin không được đánh dấu) | Hosting/MonzeBot.Ingress.cs:91-109 (TryQueueMessageGap chỉ tăng metric khi TryWrite thất bại); Hosting/MonzeBot.Ingress.cs:141-150 (hết retry cũng bỏ) | Đã sửa (khối 9): hàng đợi gap đầy thì marker được giữ trong map theo channel (giữ message id lớn nhất, tối đa 4096 channel); consumer và bước drain lúc dừng lấy chúng ra, nên has_gap vẫn được đặt. Chỉ khi vượt 4096 channel marker mới bị bỏ (metric MessageGapIngressDropped). Kiểm chứng: capacity BP-2. | 3 |
| CAND-18 | P2 | sdk | ✅ đã sửa | Write pump SQLite của SDK chết sau một batch lỗi: ghi sau đó xếp hàng vô hạn, FlushAsync/DisposeAsync treo khi tắt | SDK 1.6.2 Mezon.Net.Sdk.Caching.Sqlite/Internal/BatchWritePump.cs:64-120 | Đã sửa ở SDK 1.7.0 (commit d4d58ce): batch lỗi được rollback, pump chạy tiếp và FlushAsync kế tiếp báo lỗi đó một lần. Monze nâng lên 1.12.0: MonzeBot.CloseMessageStoreAsync log lỗi flush rồi vẫn đóng store (mỗi bước tối đa 5 s). Regression: SqliteMessageStoreFaultTests (ghi sau batch lỗi vẫn được lưu), MessageStoreCloseTests. | 4 |
| CAND-20 | P2 | capacity | 🔁 không còn tái hiện | Với ack trung vị 30 ms outbox chỉ đạt ~160/s < 200/s tài liệu khi tải dồn vào ít kênh: SDK gửi tuần tự từng tin trên mỗi kênh (trần 1/RTT FIFO) | Mezon.Net.Sdk Caching/ChannelSendQueue.cs (SemaphoreSlim(1) mỗi channel, dùng ở Entities/Channel.cs và Message.cs); load world 10 kênh outbox | Không phải lỗi batch của Monze (outbox đã là pipeline ở khối 3). Trần 1 tin/RTT mỗi kênh để giữ thứ tự FIFO đã được ghi nhận rõ trong Mezon.Net 1.12.0 CHANGELOG.md và docs/capacity-gate.md; muốn vượt trần cần phân bổ tải qua nhiều kênh hoặc pipeline theo sequence ở SDK. | 4 |
| DEF-06 | P2 | discovery | ⚠️ tái hiện | Discovery chỉ nhận tối đa 100 clan từ mezon-api chưa vá: Monze đã hỗ trợ phân trang cursor nhưng server chưa vá vẫn lặp 100 clan | mezon-api server/core_clan_desc.go:48-67 (LIMIT 100 không ORDER BY, bỏ qua limit/cursor), server/api_clan_desc.go:38-55 (cache theo user); Hosting/MonzeBot.Connection.cs RefreshClansAsync | Monze đã đọc phân trang theo cursor (limit 100) với guard phát hiện server lặp trang, và đã chuẩn bị nhánh sửa upstream mezon-api (fix/list-clan-descs-pagination, ORDER BY c.id ASC + keyset cursor + test). Khi server vá xong, Monze khám phá đủ >100 clan (kiểm chứng bởi ScaleDefectWorkflowTests.A_bot_in_150_clans_discovers_all_clans_when_server_paginates). | 4 |
| CAND-15 | P2 | meeting | ✅ đã sửa | Đề xuất thua voice claim đóng context của meeting đang giữ phòng | Monze.Infrastructure/Persistence/Meeting/PostgresMeetingRepository.cs:85-120 | Đã sửa (khối 5): chỉ đóng context cũ của phòng sau khi giành được voice claim. Regression: RepositoryIsolationTests.A_rejected_suggestion_leaves_the_winning_meeting_untouched. | 5 |
| CAND-23 | P2 | roles | ✅ đã sửa | Bot nhận role tự động vì snapshot thành viên không có cờ bot | Features/Roles/SdkRoleGateway.cs; Monze.Infrastructure/Persistence/Migrations/029_clan_member_roster.sql | Đã sửa cùng F-122: thay vì gọi ListClanUsers (bị 403 và thiếu is_bot), Monze duy trì roster cục bộ clan_user_profile từ ClanUserAdded (mang is_bot) và UserClanRemovedData; SdkRoleGateway bỏ qua cả tài khoản Monze lẫn mọi bot khác được ghi nhận. Regression: RoleAreaTests.The_periodic_scan_never_grants_a_role_to_monze_itself (kiểm tra cả BotId, OtherBotId và thành viên đã rời clan). | 5 |
| CAND-25 | P2 | connection | ✅ đã sửa | Clan bot được thêm vào sau khi khởi động không được đăng ký tới khi restart (owner bị coi như member) | Hosting/MonzeBot.cs:241; Features/Welcome/MonzeBot.WelcomeIngress.cs:65 | Đã sửa (khối 5): sự kiện ClanUserAdded của chính bot làm mới registry (worker welcome, ngoài callback), clan và owner được đăng ký ngay. Regression: CommandRoutingAreaTests.A_clan_joined_after_start_up_is_registered_with_its_owner. | 5 |
| DEF-04 | P2 | welcome | ✅ đã sửa | Một worker welcome cho mọi clan: tra cứu chậm 4 s ở clan A làm welcome của clan B trễ 4 s | Features/Welcome/MonzeBot.WelcomeIngress.cs ConsumeWelcomeAsync; Hosting/MonzeBot.cs (SingleReader = true) | Đã sửa (khối 5): ingress welcome chia 8 làn theo clan (PartitionedIngressQueue, có backpressure), mỗi làn một worker; thứ tự trong một clan giữ nguyên. Regression: ScaleDefectWorkflowTests.A_slow_welcome_in_one_clan_does_not_delay_another_clan. | 5 |
| DEF-10 | P2 | rate-limit | ✅ đã sửa | Rate limiter lệnh theo đồng hồ tường: lùi giờ làm khoá người dùng, tiến giờ xoá giới hạn | Monze.Application/Commands/MonzeCommandRateLimiter.cs | Đã sửa (khối 5): MonzeCommandRateLimiter đo cửa sổ bằng TimeProvider.GetTimestamp (đơn điệu); nhảy giờ tường không kéo dài lockout cũng không kết thúc cửa sổ sớm. Regression: G14 (toàn bộ case kể cả forward/backward jump), DomainRulesTests.Command_rate_limiter_ignores_wall_clock_jumps. | 5 |
| WF-01 | P2 | welcome | ✅ đã sửa | Gửi welcome bị platform từ chối (error envelope) vẫn log 'đã gửi' và giữ claim: thành viên không bao giờ được chào | Features/Welcome/MonzeBot.WelcomeIngress.cs:138-142 (không kiểm ack); SDK 1.6.2 Generated/BaseMezonSocketClient.Realtime.g.cs SendChatMessageRtAsync (error envelope thành ack rỗng) | Đã sửa (khối 5): ack không có message id được coi là thất bại, claim được nhả và lần join sau chào đúng một lần. Regression: WelcomeWorkflowTests.A_rejected_welcome_send_releases_the_claim_and_the_next_join_is_welcomed. Phần SDK (error envelope thành ack rỗng) vẫn nên ném MezonApiException. | 5 |
| CAND-01 | P2 | agent | ✅ đã sửa | Root JSON không phải object làm AgentEventPayload/Identity ném lỗi | Monze.Application/Features/Meeting/AgentEventPayload.cs; AgentEventIdentity.cs | Đã sửa (khối 6): root JSON không phải object là payload không có trường (AgentEventPayload) và không có event id (AgentEventIdentity). Regression: G17 (mọi root), AgentSseWorkflowTests (không còn cảnh báo Agent event worker failed). | 6 |
| CAND-05 | P2 | ai | ✅ đã sửa | Ngân sách AI không được hoàn khi provider lỗi (429/5xx/timeout/body rỗng, hỏng, quá lớn đều vẫn trừ token) | Monze.Application/Features/Ai/MonzeApp.Ai.cs CompleteAiAsync (ConsumeAiAsync trước khi gọi provider, không có đường hoàn) | Đã sửa (khối 6): CompleteAiAsync hoàn token (IAiUsageRepository.RefundAiAsync, không xuống dưới 0) khi provider không trả nội dung hoặc ném lỗi. Regression: MonzeAppCommandTests.Ai_refunds_the_budget_when_the_provider_gives_no_answer, RepositoryConcurrencyTests.Ai_refund_gives_tokens_back_without_going_below_zero, AiWorkflowTests (ai_usage = 0 sau 7 lỗi provider). | 6 |
| DEF-01 | P2 | cache | ✅ đã sửa | RedisTimeoutException không phải RedisException: Redis chậm thoát khỏi fallback và cooldown | Monze.Infrastructure/Caching/MonzeRedis.cs (catch RedisException) | Đã sửa (khối 6): MonzeRedis coi RedisTimeoutException là lỗi Redis (IsRedisFailure) nên Redis chậm trả miss và vào cooldown. Regression: RedisCacheResilienceTests.A_slow_redis_is_a_miss_and_starts_the_cooldown. | 6 |
| DEF-12 | P2 | meeting | ✅ đã sửa | Mất room_ended thì phiên ở 'live' mãi; chu kỳ Agent sau trong cùng phòng tạo phiên live thứ hai (vi phạm meeting.live-per-voice) | Features/Meeting/MonzeBot.Agent.cs; Monze.Infrastructure/Persistence/Meeting/PostgresMeetingRepository.Context.cs CloseMeetingContextAsync/ExpireSuggestedAsync | Đã sửa (khối 6): room mới trong cùng kênh voice kết thúc phiên live cũ (summary_pending, summary được hỏi như room_ended), nên mỗi kênh voice chỉ có một phiên live. Regression: PostgresMeetingCycleTests.A_new_room_ends_a_live_session_whose_end_was_lost, MeetingAgentWorkflowTests.A_lost_room_ended_is_closed_by_the_next_agent_cycle. Còn lại: nếu không có chu kỳ Agent nào sau đó, phiên vẫn live tới khi có (đóng theo thời gian dễ kết thúc nhầm phòng còn người; cần hợp đồng trạng thái phòng từ Agent). | 6 |
| WF-04 | P2 | agent | ✅ đã sửa | Lấy transcript chạy ngay trong worker Agent duy nhất: một request transcript treo (timeout 30 s) giữ mọi event Agent và voice-empty; TR-01 hàng đợi Agent lên 150, room_started được áp dụng p99 ~9 s | Features/Meeting/MonzeBot.Agent.cs:66 (FetchSummaryAsync trong ProcessAgentAsync); Features/Meeting/MonzeBot.MeetingIngress.cs ConsumeAgentEventsAsync (một reader) | Đã sửa (khối 9): room_summary_done được đưa vào hàng đợi riêng (bounded 256) do worker riêng lấy transcript (Features/Meeting/MonzeBot.SummaryFetch.cs), nên worker Agent không còn bị transcript treo giữ lại; hàng đợi đầy thì session để summary_pending cho maintenance worker và nhả claim inbox. Kiểm chứng: chaos TR-01. | 6 |
| CAND-09 | P2 | schedule | ✅ đã sửa | Lịch daily/weekly bỏ cuộc khi cửa sổ ngắn không có giờ địa phương hợp lệ (DST, ngày bị bỏ) | Monze.Domain/Features/Meeting/MeetingScheduleCalculator.cs; Features/Meeting/MonzeBot.ScheduledMeetings.cs:46 (hoàn tất lịch trước khi chạy lần đến hạn: lần đó cũng mất) | Đã sửa (khối 7): daily tìm trong hôm qua..+8 ngày, weekly trong 14 ngày tới, lấy thời điểm hợp lệ sớm nhất sau now và bỏ qua giờ không tồn tại thay vì bỏ cuộc. Regression: G02 (mọi múi giờ, kể cả quanh chuyển giờ). | 7 |
| WF-08 | P2 | commands | ✅ đã sửa | Dừng Monze khi lệnh hoặc tương tác đang chạy: SDK 1.6.2 chạy handler trên task riêng với CancellationToken.None và host không chờ chúng; lệnh đã trả lời nhưng ghi hoàn tất sau khi database đã đóng nên dòng command_inbox vẫn 'processing' (đánh dấu uncertain cũng hỏng vì gắn với runtime token đã huỷ), và lần giao lại sau khi khởi động trả lời lần hai (PR-06: 1 câu trả lời thừa kèm log Error) | Hosting/MonzeBot.Routing.cs (client.UseCommands); Hosting/MonzeBot.CommandInbox.cs (CompleteAsync theo token của lệnh, MarkCommandUncertainAsync liên kết _runtimeToken); Hosting/MonzeBot.InteractionInbox.cs (tương tự cho tương tác) | Đã sửa (khối 10): lệnh và tương tác chạy qua RunHandlerAsync với token riêng và được đếm; khi dừng, host chờ chúng tối đa UncertainMarkTimeout, rồi huỷ token và chờ thêm chừng đó để chúng ghi kết quả, trước khi client và database đóng; handler mới không bắt đầu khi đang dừng (tin không được claim nên lần giao lại vẫn chạy). Ghi completed/uncertain dùng OutcomeTimeout (không huỷ khi bot chạy, khi dừng tối đa UncertainMarkTimeout) thay vì token đã huỷ. Regression: HostLifecycleWorkflowTests.A_command_answered_while_stopping_is_recorded_as_completed; chaos PR-06. | 10 |
| CAND-30 | P2 | cache | ✅ đã sửa | L1 cache của Redis read model giữ token eviction của mọi lần ghi: token chỉ được lấy ra khi cache vượt 64 MiB, nên khi cache dưới giới hạn (trường hợp thường gặp) mỗi lần ghi, ghi đè, hết hạn hoặc invalidate để lại một token trong ConcurrentQueue và hàng đợi tăng không giới hạn suốt vòng đời tiến trình (chỉ khi bật Redis) | Monze.Infrastructure/Caching/MonzeL1Cache.cs (Set enqueue mỗi lần ghi; TrimToLimit chỉ dequeue khi _usedBytes > MaxCacheBytes; RemoveExpiredEntries và Remove không dọn token) | Đã sửa (khối 11): lần bảo trì 30 s gọi CompactEvictionQueue, chỉ giữ token của entry còn sống (cùng key và token), nên hàng đợi tối đa bằng số entry sống cộng các lần ghi trong 30 s gần nhất. Regression: MonzeL1CacheTests.Maintenance_drops_eviction_tokens_of_replaced_expired_and_removed_entries. | 11 |
| CAND-22 | P2 | roles | ✅ đã sửa | Rule role on-join áp cho mọi thành viên hiện có ở lần quét định kỳ (help nói chỉ người mới) | Monze.Application/Features/Roles/MonzeApp.Roles.cs:248 | Đã sửa (khối 12, quyết định của người dùng: rule on-join chỉ áp cho người mới): lần quét định kỳ chỉ cấp role on-join cho thành viên tham gia từ lúc rule được đặt (role_rule.updated_at, AutoRoleRule.EffectiveSince), để bắt kịp lần join bị lỡ khi bot offline hoặc lần cấp lỗi; thành viên cũ hoặc không rõ thời điểm join không được cấp hồi tố. Sự kiện join vẫn cấp như cũ. Regression: MonzeAppCommandTests.The_periodic_scan_applies_an_on_join_rule_only_to_members_who_joined_after_it. | 12 |
| CAND-04 | P3 | meeting | không tái hiện được | Tìm phòng voice giới hạn limit 100 | Features/Meeting | Chưa có kịch bản > 100 phòng voice. | — |
| DEF-02 | P3 | benchmark | ✅ đã sửa | Benchmark hot path đo nhầm lane | Monze.Benchmarks/MonzeHotPathBenchmarks.cs | Đã sửa trong commit benchmark. | — |
| CAND-11 | P3 | agent | ✅ đã sửa | AgentSummaryParser ném lỗi với phần tử khác kiểu mong đợi | Monze.Application/Features/Meeting/AgentSummaryParser.cs | Đã sửa (khối 6): status không phải chuỗi và phần tử không phải object trong data/participants/speech_durations bị từ chối hoặc bỏ qua. Regression: G16. | 6 |
| CAND-14 | P3 | ai | ✅ đã sửa | OpenAiCompatibleProvider ném lỗi với root/choice không phải object | Features/Ai/OpenAiCompatibleProvider.cs | Đã sửa (khối 6): root hoặc choice không phải object trả null như mọi phản hồi hỏng. Regression: G25. | 6 |
| WF-03 | P3 | agent | ✅ đã sửa | Transcript hợp lệ lớn hơn 512 KiB bị coi như chưa có tóm tắt ở mọi lần retry (không log cảnh báo): cuộc họp rất dài không bao giờ được tóm tắt, cuối cùng summary_failed | Infrastructure/Http/HttpPayloadLimits.cs:5 (TranscriptResponseBytes); Infrastructure/Agent/HttpTranscriptClient.cs:64-68 | Đã sửa (khối 9): HttpPayloadLimits.TranscriptResponseBytes nâng lên 8 MiB (response tóm tắt mang toàn bộ transcript); response vượt giới hạn được log Warning kèm RoomId thay vì âm thầm coi như chưa có tóm tắt. Regression: HttpTranscriptClientTests.FetchSummary_reads_a_long_transcript_and_reports_one_over_the_limit; chaos TR-04. | 6 |
| WF-06 | P3 | ai | ✅ đã sửa | Dừng Monze khi lệnh AI đang chạy: lệnh bị huỷ, OperationCanceledException bị nuốt nên thẻ 'Đang xử lý yêu cầu…' không bao giờ được cập nhật; lệnh bị đánh dấu uncertain nên không chạy lại sau khi khởi động | Hosting/MonzeBot.Commands.cs:148 (catch OperationCanceledException rỗng); Hosting/MonzeBot.CommandInbox.cs:82 | Đã sửa (khối 10; thay đổi ở khối 9 không có tác dụng: SDK 1.6.2 cho lệnh CancellationToken.None nên nhánh huỷ không bao giờ chạy): khi dừng, lệnh AI đang chạy được chờ trong UncertainMarkTimeout rồi bị huỷ bằng token handler (RunHandlerAsync), và thẻ "Đang xử lý yêu cầu…" được cập nhật thành TemporaryFailure trong khi client còn kết nối; rồi lệnh được ghi uncertain nên không chạy lại. Regression: AiWorkflowTests.A_request_running_when_the_host_stops_closes_its_loading_card; chaos PR-06. | 6 |
| CAND-02 | P3 | schedule | ✅ đã sửa | Lịch có tên không nhận giờ dạng H:mm | Monze.Domain/Features/Meeting/MeetingCommandParser.cs | Đã sửa (khối 7): dạng lịch có tên và lịch once nhận cả H:mm như dạng daily (MeetingCommandParser, MeetingScheduleCalculator); grammar tham chiếu G01 cập nhật theo. Regression: G01b. | 7 |
| CAND-03 | P3 | commands | ✅ đã sửa | `cancel +5` được chấp nhận (long.TryParse theo culture) | Monze.Domain/Features/Meeting/MeetingCommandParser.cs | Đã sửa (khối 7): id của cancel chỉ nhận chữ số ASCII (NumberStyles.None, InvariantCulture). Regression: G01 (cancel-signed). | 7 |
| CAND-08 | P3 | schedule | ✅ đã sửa | Hai tần suất được chấp nhận, tần suất sau thắng | Ui/Meeting/MeetingScheduleFormParser.cs | Đã sửa (khối 7): lệnh lịch có tên chỉ nhận một tần suất (trước ngày hoặc sau giờ). Regression: G01 (named-two-kinds). | 7 |
| CAND-10 | P3 | schedule | ✅ đã sửa | LocalSchedule.Describe dùng culture của host (tr-TR, ar-SA Hijri) | Monze.Domain/Features/Meeting/LocalSchedule.cs | Đã sửa (khối 7): LocalSchedule.Describe định dạng bằng InvariantCulture (lịch Gregorian, dấu /). Regression: G03 (mọi culture). | 7 |
| CAND-12 | P3 | schedule | ✅ đã sửa | Ngày ISO có offset bị đổi sang múi giờ server trước khi lấy ngày | Ui/Meeting/MeetingScheduleFormParser.cs | Đã sửa (khối 7): timestamp ISO có offset giữ ngày của payload (bỏ định dạng K gây đổi múi giờ). Regression: G04 (iso-offset). | 7 |
| CAND-13 | P3 | welcome | ✅ đã sửa | Một dấu `{` lạc làm token welcome kế tiếp không được thay | Features/Welcome/WelcomeMessageRenderer.cs | Đã sửa (khối 7): token bắt đầu ở dấu { cuối cùng trước }, phần { lạc giữ nguyên. Regression: G06 (stray). | 7 |
| CAND-06 | P3 | performance | ✅ đã sửa | Limiter quét O(MaxEntries) dưới lock khi bảng đầy | Monze.Application/Commands/MonzeCommandRateLimiter.cs | Đã sửa: thay quét tuyến tính bằng min-heap PriorityQueue theo thời điểm hết hạn (O(1) khi từ chối bảng đầy sống, O(log N) khi dọn mục hết hạn), giữ nguyên 0 B/op trên đường nóng. Regression: DomainRulesTests.Command_rate_limiter_evicts_expired_entries_and_rejects_full_table_without_allocation. | 8 |
| CAND-07 | P3 | ai | ✅ đã sửa | AiBudget tràn int (class chưa được dùng ở production) | Monze.Domain/Features/Ai/AiBudget.cs | Đã sửa: cộng ngân sách bằng kiểu long và kiểm tra giới hạn trước khi chuyển sang int; G10 không còn xfail. Regression: G10AiRulesProperties (50.000 case pass 100%), DomainRulesTests.Ai_budget_stops_at_cap. | 8 |
| CAND-16 | P3 | migrations | quan sát | Migration 001, 002, 004, 005, 008, 014, 015, 027 không idempotent nếu chạy lại ngoài migrator | Monze.Infrastructure/Persistence/Migrations | Không sửa migration đã áp dụng; migration mới phải idempotent. | 8 |
| CAND-24 | P3 | roles | ✅ đã sửa | RoleAssignFailed không bao giờ được gửi; UpdateRole lỗi được thử lại mỗi lần quét, không backoff | Features/Roles/SdkRoleGateway.cs:189 | Đã sửa (khối 8): lần quét định kỳ backoff theo (clan, role, user): sau lỗi đầu thử lại ở lần quét kế, rồi bỏ 1, 3, 7… (tối đa 64) lần quét; thành công thì xoá. Regression: MonzeAppCommandTests.Automatic_roles_back_off_a_grant_that_keeps_failing. MonzeMessages.RoleAssignFailed vẫn không dùng (gán tự động không có người nhận để báo; cần quyết định nơi báo admin). | 8 |
| CAND-26 | P3 | commands | ✅ đã sửa | Lệnh gửi trong DM (clan 0) bị nuốt: không trả lời, không log | SDK CommandService.cs:90,179; Hosting/MonzeBot.Commands.cs:48 | Đã sửa phần Monze (khối 8): lệnh gửi trong DM được log Information ("A Monze command sent in a direct message was ignored…") thay vì biến mất không dấu vết. Trả lời hướng dẫn trong DM cần SDK giao context DM cho CommandService. Regression: CommandRoutingAreaTests. | 8 |
| CAND-28 | P3 | observability | ✅ đã sửa | Dừng bình thường ghi warning kèm TaskCanceledException; Monze không subscribe client.Log nên mất cảnh báo SDK; NpgsqlDataSource không được dispose cùng host | Hosting/MonzeBot.Connection.cs; Hosting/MonzeBot.Subscriptions.cs; Hosting/MonzeHostComposition.cs | Đã sửa: disconnect khi tắt host ghi Information; client.Log nối vào ILogger có lọc token; NpgsqlDataSource đăng ký qua DI factory nên được dispose khi host dừng. Regression: MonzeHostCompositionTests.Postgres_data_source_is_registered_by_factory_and_disposed_with_provider. | 8 |
| DEF-05 | P3 | memory | ✅ đã sửa | IMemoryCache SizeLimit 64 MiB đếm số entry (Size = 1), không phải byte | Hosting/MonzeHostComposition.cs (MemoryCacheOptions) | Đã sửa (khối 8): SizeLimit của policy cache là số entry có chủ đích (MonzeHostComposition.PolicyCacheEntryLimit = 100.000, mỗi entry Size = 1), giữ cache quanh mức 64 MiB. Regression: PolicyCacheBoundTests. | 8 |
| CAND-29 | P3 | startup | ✅ đã sửa | Khởi động kiểm schema một lần: PostgreSQL chưa sẵn sàng (khởi động cùng lúc, mạng chậm) làm host dừng ngay, chỉ hồi phục nếu có supervisor khởi động lại | Hosting/StartupSchemaValidator.cs StartAsync (ValidateAsync một lần, lỗi thì throw) | Đã sửa (khối 9): StartupSchemaValidator thử lại khi NpgsqlException.IsTransient (không kết nối được, PostgreSQL đang khởi động) với delay 1 s nhân đôi tới 30 s, tối đa 5 phút, log Warning mỗi lần; readiness chờ trong lúc thử lại. Lỗi schema hoặc đăng nhập bị từ chối vẫn dừng ngay. Regression: StartupSchemaValidatorTests, HostLifecycleWorkflowTests.A_database_that_answers_late_passes_the_schema_check (và A_database_without_the_schema_never_gets_a_login giới hạn 60 s); chaos PG-07. | 9 |
| CAND-27 | P3 | schedule | ✅ đã sửa | Lịch trùng khung giờ không bị kiểm tra; lịch once không có phòng thử lại mỗi 5 phút không báo | Features/Meeting/MonzeBot.ScheduledMeetings.cs:37 | Đã sửa (khối 12, quyết định của người dùng: báo người tạo): khi lưu lịch cách dưới 30 phút so với lịch khác mà người tạo thấy trong channel, lịch vẫn được lưu kèm cảnh báo nêu tên lịch gần đó (MonzeMessages.ScheduleOverlap); khi lịch đến hạn mà không còn phòng voice, lịch lùi 5 phút (last_error = no-voice-room) và người tạo nhận một tin ephemeral trong channel của lịch, chỉ một lần cho mỗi lần chạy (MonzeMessages.SchedulePostponed). Regression: MonzeAppCommandTests.A_schedule_near_another_is_saved_with_a_warning, MeetingAreaTests.A_schedule_with_every_room_busy_tells_its_requester_once. | 12 |

1 P0, 6 P1, 25 P2, 21 P3 trong registry. Khối sửa tăng dần theo mức ưu tiên.

### Bằng chứng của lần chạy

| Defect | Nguồn | Kết quả | Số lần |
|---|---|---|---|
| CAND-19 | known-defect test | xfail | 1 |
| DEF-06 | known-defect test | xfail | 1 |
| DEF-13 | load/L-V1-S1 | FAIL | 1 |
| DEF-13 | load/L-V1-S10 | FAIL | 1 |
| DEF-13 | load/L-V1-S100 | KNOWN_GAP | 1 |
| DEF-13 | load/L-V1-S1000 | KNOWN_GAP | 1 |
| CAND-20 | load/L-V3L-S1 | KNOWN_GAP | 1 |
| CAND-20 | load/L-V3L-S10 | KNOWN_GAP | 1 |
| CAND-20 | load/L-V3L-S100 | KNOWN_GAP_NOT_REPRODUCED | 1 |
| CAND-20 | load/L-V3L-S1000 | KNOWN_GAP_NOT_REPRODUCED | 1 |
| DEF-06 | capacity/BP-8-DEF06 | KNOWN_GAP | 1 |

`xfail` = lỗi đã biết vẫn tái hiện (test giữ hành vi đúng làm kỳ vọng); `xpass` = lỗi không còn tái hiện, cần gỡ marker cùng bản sửa.

## 11. Blocked / không chạy

- **live** — NOT_RUN: Không thuộc profile full-soak

## 12. Dọn dẹp và an toàn dữ liệu

| Kiểm tra | Kết quả |
|---|---|
| Container campaign còn lại | 0 |
| mezube-redis-1 không đổi | True |
| Guard kết nối | TestPostgres từ chối cổng 5432 và host không phải loopback; TestRedis từ chối cổng 6379 |
| Thư mục tạm (gồm file secret) | đã xoá sau khi dựng báo cáo |
| Lệnh dọn dữ liệu live | không chạy (campaign không bao giờ gọi cleanup-live-test.ps1) |

Quét redaction trên `raw/`: không có phát hiện.

## 13. Verdict G0–G4

| Gate | Nội dung | Verdict | Bằng chứng |
|---|---|---|---|
| G0 | Inventory và hygiene | **READY** | build=PASS, inventory=PASS |
| G1 | Logic xác định (unit, property, E2E offline) | **READY** | unit=PASS, property=PASS, e2e=PASS |
| G2 | PostgreSQL từ zero, migration, concurrency | **READY** | integration=PASS |
| G3 | Fault injection và chaos | **FAILED** | chaos=FAIL, capacity=PASS |
| G4 | Quy mô, soak 2 giờ và bằng chứng live | **FAILED** | micro=FAIL, component=PASS, load=FAIL, soak=FAIL, live=NOT_RUN |

**Kết luận: NOT READY — failures.** G4 chỉ READY khi load V3 đạt, có soak đủ 2 giờ và có bằng chứng live.

## 14. Phụ lục

### Lệnh đã chạy

- `build`: `dotnet build Monze.slnx -c Release --no-restore --nologo` (exit 0)
- `inventory`: `dotnet test Monze.Tests/Monze.Tests.csproj -c Release --no-build --nologo --logger trx;LogFileName=inventory.Monze.Tests.trx --results-directory F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\testresults\inventory --blame-hang-timeout 10m --blame-hang-dump-type none --filter FullyQualifiedName~Monze.Tests.Inventory` (exit 0)
- `unit`: `dotnet test Monze.Tests/Monze.Tests.csproj -c Release --no-build --nologo --logger trx;LogFileName=unit.Monze.Tests.trx --results-directory F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\testresults\unit --blame-hang-timeout 10m --blame-hang-dump-type none --filter FullyQualifiedName!~Monze.Tests.Inventory --collect "Code Coverage;Format=cobertura" --settings F:\projects\mezon\.tmp\monze-work\tests\campaign.runsettings` (exit 0)
- `property`: `dotnet test tests/Monze.Tests.Property/Monze.Tests.Property.csproj -c Release --no-build --nologo --logger trx;LogFileName=property.Monze.Tests.Property.trx --results-directory F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\testresults\property --blame-hang-timeout 10m --blame-hang-dump-type none --collect "Code Coverage;Format=cobertura" --settings F:\projects\mezon\.tmp\monze-work\tests\campaign.runsettings` (exit 0)
- `integration`: `dotnet test tests/Monze.Tests.Integration/Monze.Tests.Integration.csproj -c Release --no-build --nologo --logger trx;LogFileName=integration.Monze.Tests.Integration.trx --results-directory F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\testresults\integration --blame-hang-timeout 10m --blame-hang-dump-type none --collect "Code Coverage;Format=cobertura" --settings F:\projects\mezon\.tmp\monze-work\tests\campaign.runsettings` (exit 0)
- `e2e`: `dotnet test tests/Monze.Tests.E2E/Monze.Tests.E2E.csproj -c Release --no-build --nologo --logger trx;LogFileName=e2e.Monze.Tests.E2E.trx --results-directory F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\testresults\e2e --blame-hang-timeout 10m --blame-hang-dump-type none --collect "Code Coverage;Format=cobertura" --settings F:\projects\mezon\.tmp\monze-work\tests\campaign.runsettings` (exit 0)
- `micro`: `dotnet F:\projects\mezon\.tmp\monze-work\Monze.Benchmarks\bin\Release\net10.0\Monze.Benchmarks.dll --filter * --artifacts "C:\Users\Huy Bui\AppData\Local\Temp\monze-campaign-20261128-2008-full-soak\bdn" --exporters json --campaign-artifact F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw\micro\micro.json --baseline F:\projects\mezon\.tmp\monze-work\tests\perf-baseline.json` (exit 1)
- `component`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll component --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --full` (exit 0)
- `load`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll load --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --full` (exit 1)
- `k6`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll k6 --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --full` (exit 0)
- `capacity`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll capacity --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --full` (exit 0)
- `chaos`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll chaos --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --full` (exit 1)
- `soak`: `dotnet F:\projects\mezon\.tmp\monze-work\tests\Monze.Campaign\bin\Release\net10.0\Monze.Campaign.dll soak --artifacts F:\projects\mezon\.tmp\monze-work\docs\test-artifacts\20261128-2008-full-soak-campaign\raw --minutes 120` (exit 1)

### Chỉ mục artifact

197 file trong `raw/`.

| File | Kích thước | SHA-256 (16 ký tự đầu) |
|---|---|---|
| bdn/CacheBenchmarks-report-full-compressed.json | 31,142 B | `70d16074dc4a9c0f` |
| bdn/IngressCallbackBenchmarks-report-full-compressed.json | 11,086 B | `758c6e62da011ab5` |
| bdn/MonzeCacheHotPathBenchmarks-report-full-compressed.json | 11,184 B | `e88bc181c856d654` |
| bdn/MonzeCapacityBenchmarks-report-full-compressed.json | 43,042 B | `d49570567b3928fe` |
| bdn/MonzeHotPathBenchmarks-report-full-compressed.json | 32,435 B | `e73cfbf771b02303` |
| bdn/MonzeMetricsBenchmarks-report-full-compressed.json | 32,367 B | `73d6a2b9631373b7` |
| bdn/ParserBenchmarks-report-full-compressed.json | 38,581 B | `557d594dac27327a` |
| bdn/RateLimiterBenchmarks-report-full-compressed.json | 21,283 B | `a3971719dc8f6b5a` |
| bdn/RendererBenchmarks-report-full-compressed.json | 26,648 B | `1d39242351a97f93` |
| capacity/bp-1.json | 1,323 B | `139986130c674ac8` |
| capacity/bp-2.json | 1,639 B | `5c64a927f35ee400` |
| capacity/bp-3.json | 1,556 B | `54e4b8a9d1d21852` |
| capacity/bp-4.json | 1,373 B | `5fdeb81b2e505c7b` |
| capacity/bp-5-v1.json | 1,158 B | `66c507d4f81ec000` |
| capacity/bp-5.json | 1,142 B | `e6031a234b83c86a` |
| capacity/bp-6.json | 1,093 B | `d16144960a225e00` |
| capacity/bp-7.json | 1,036 B | `298045c3e60054a1` |
| capacity/bp-8-def06.json | 840 B | `612619ab8e446f7e` |
| capacity/bp-8.json | 776 B | `7c53f85576f5e53d` |
| chaos/ag-01.json | 5,700 B | `986ae9826c853fa4` |
| chaos/ag-02.json | 5,790 B | `f390dc923a166f83` |
| chaos/ag-03.json | 5,716 B | `f190636f497c70d8` |
| chaos/ag-04.json | 5,706 B | `ac0648051038dea7` |
| chaos/ag-05.json | 6,000 B | `c6b9460a212cc90e` |
| chaos/ag-06.json | 5,961 B | `7097d51cfb725ad3` |
| chaos/ai-01.json | 6,274 B | `51e17c87dbe36f9e` |
| chaos/ai-02.json | 6,267 B | `9068ab5abb87a5d9` |
| chaos/ai-03.json | 6,285 B | `87d6bd86b2a46a4f` |
| chaos/ai-04.json | 6,273 B | `285adbb9637477f9` |
| chaos/ai-05.json | 6,258 B | `24875add6e2b6fdc` |
| chaos/ai-06.json | 6,309 B | `8555ff9565bd2ec2` |
| chaos/clk-01.json | 2,407 B | `952a340f976dd647` |
| chaos/clk-02.json | 2,405 B | `c2d605ae7965fcdf` |
| chaos/clk-03.json | 3,244 B | `1dc188ed98af9d1b` |
| chaos/clk-04.json | 2,389 B | `8c3830550eb6852d` |
| chaos/ev-01.json | 2,429 B | `de82c1b022218a84` |
| chaos/ev-03.json | 2,423 B | `63bc26641f8676a0` |
| chaos/ev-04.json | 2,414 B | `218976d8d315a76e` |
| chaos/mz-01.json | 2,739 B | `ee24f5d8febfe71d` |
| chaos/mz-02.json | 2,769 B | `299fb60169baab02` |
| chaos/mz-03.json | 2,405 B | `4cc2dd9b041ec80e` |
| chaos/mz-04.json | 2,435 B | `7072a73d071a4368` |
| chaos/mz-05.json | 2,439 B | `a420419418770222` |
| chaos/mz-07.json | 2,808 B | `dcd55a7d072cbc0d` |
| chaos/mz-08.json | 2,773 B | `66861d2585e912ca` |
| chaos/pg-01.json | 2,784 B | `701e8bb43f1f9aa4` |
| chaos/pg-02.json | 2,430 B | `5469eb05ccdfc30e` |
| chaos/pg-03.json | 2,451 B | `98e8473471959d6b` |
| chaos/pg-04a.json | 2,415 B | `32582439dad20127` |
| chaos/pg-04b.json | 2,796 B | `ed160f0dccddd5d6` |
| chaos/pg-05.json | 2,451 B | `f439f9e562e70b46` |
| chaos/pg-06.json | 2,825 B | `82d4429858121faa` |
| chaos/pg-07.json | 2,437 B | `af19d3a66d275d02` |
| chaos/pg-08.json | 5,729 B | `563f7519ae449b13` |
| chaos/pr-01.json | 6,391 B | `e4ad7aab406b27f2` |
| chaos/pr-06.json | 6,483 B | `1b352d3a7b939bc5` |
| chaos/pr-07.json | 6,621 B | `abd55e4f65e0b98d` |
| chaos/rd-01.json | 3,985 B | `f655aca7da2dcee2` |
| chaos/rd-02.json | 4,001 B | `cdbc44a811bec036` |
| chaos/rd-03.json | 4,008 B | `31eb391207625cb3` |
| chaos/rd-04.json | 4,013 B | `0a0f4ec89c7ea10c` |
| chaos/rd-05.json | 4,009 B | `39c2719f957888a4` |
| chaos/rd-06.json | 3,205 B | `24f5e20a95561205` |
| chaos/tr-01.json | 5,704 B | `16541177b6827810` |
| chaos/tr-02.json | 5,733 B | `b83bd5ebe33051ac` |
| chaos/tr-03.json | 5,693 B | `8098c0f3e664dcb3` |
| chaos/tr-04.json | 6,029 B | `bbdd5cf8aff940d6` |
| chaos/tr-05.json | 5,757 B | `b0107c762e6a8383` |
| cleanup.json | 410 B | `594f2a3223273751` |
| component/c-inbox.json | 927 B | `fa02bc250101a49b` |
| component/c-migrate.json | 1,343 B | `216d8a6c0b9fecb6` |
| component/c-outbox-claim.json | 3,442 B | `1a728b5fa3c940df` |
| component/c-pool.json | 882 B | `3d65dd53055c96dd` |
| component/c-redis.json | 1,395 B | `32f0d113db3e8dc9` |
| component/c-sched.json | 1,402 B | `cca299262e1116fb` |
| component/c-skiplocked.json | 578 B | `202136f4e4508f7b` |
| component/c-sqlite.json | 3,362 B | `cd7f9dc85fe8eb9b` |
| component/c-summary-lease.json | 1,754 B | `e48e0b6d6a429de8` |
| coverage/e2e.Monze.Tests.E2E.0.cobertura.xml | 2,323,498 B | `c91716799483a160` |
| coverage/e2e.Monze.Tests.E2E.1.cobertura.xml | 2,323,498 B | `c91716799483a160` |
| coverage/integration.Monze.Tests.Integration.0.cobertura.xml | 2,308,501 B | `2e61bbd79f3bc1d0` |
| coverage/integration.Monze.Tests.Integration.1.cobertura.xml | 2,308,501 B | `2e61bbd79f3bc1d0` |
| coverage/property.Monze.Tests.Property.0.cobertura.xml | 2,312,915 B | `0b5b9d40026b4e39` |
| coverage/property.Monze.Tests.Property.1.cobertura.xml | 2,312,915 B | `0b5b9d40026b4e39` |
| coverage/unit.Monze.Tests.0.cobertura.xml | 2,315,726 B | `9055793ef209cd7d` |
| coverage/unit.Monze.Tests.1.cobertura.xml | 2,315,726 B | `9055793ef209cd7d` |
| k6/k6-crosscheck.json | 1,155 B | `aff19f6b20724a97` |
| ledgers/integration.concurrency-agent-inbox.jsonl | 50,978 B | `540ec63503115455` |
| ledgers/integration.concurrency-ai-budget.jsonl | 25,376 B | `685ed55c8a20c2fd` |
| ledgers/integration.concurrency-command-inbox.jsonl | 51,380 B | `50769217dc8a92cf` |
| ledgers/integration.concurrency-interaction-inbox.jsonl | 52,184 B | `1667be975e8364dd` |
| ledgers/integration.concurrency-outbox.jsonl | 562 B | `2e347981c8a9c8f8` |
| ledgers/integration.concurrency-schedules.jsonl | 566 B | `978dc4847a8428ec` |
| ledgers/integration.concurrency-summary-lease.jsonl | 51,380 B | `e878288f98755db0` |
| ledgers/integration.concurrency-voice-suggest.jsonl | 51,380 B | `d458b59a096e00cd` |
| ledgers/integration.concurrency-welcome-cas.jsonl | 50,978 B | `e40e3068e7b65f7e` |
| ledgers/integration.concurrency-welcome-delivery.jsonl | 51,983 B | `35a3119b8ff44e2c` |
| ledgers/integration.migration-idempotency.jsonl | 8,474 B | `4eb385dbfd6f0a99` |
| ledgers/integration.migration-split-points.jsonl | 8,892 B | `d2ce39674961fa61` |
| ledgers/integration.twin-model.jsonl | 596,857 B | `922fd6fe7e32f919` |
| ledgers/known-defects.jsonl | 361 B | `6727b371649138c0` |
| ledgers/property.G01.jsonl | 2,668,953 B | `abc7ab45166f90c8` |
| ledgers/property.G01b.jsonl | 2,444,741 B | `e6a1ed17330a47ec` |
| ledgers/property.G02.jsonl | 3,088,706 B | `3bb6b077d446c47d` |
| ledgers/property.G03.jsonl | 2,724,184 B | `a20465a95e6b3d4b` |
| ledgers/property.G04.jsonl | 2,875,680 B | `a18ba2a9711f71f4` |
| ledgers/property.G05.jsonl | 2,678,055 B | `329dddfd2c040848` |
| ledgers/property.G06.jsonl | 2,545,690 B | `fa1c8b6bc64d6afb` |
| ledgers/property.G07.jsonl | 2,398,674 B | `b618cff6456c9e78` |
| ledgers/property.G07b.jsonl | 2,537,251 B | `4736a7d2b31c1647` |
| ledgers/property.G08.jsonl | 224,265 B | `f3bbc1d603160043` |
| ledgers/property.G09.jsonl | 2,465,515 B | `12f8c30ac9d84732` |
| ledgers/property.G09b.jsonl | 2,494,304 B | `a657484931d21fe9` |
| ledgers/property.G10.jsonl | 2,463,112 B | `20998721b35cb7c1` |
| ledgers/property.G10b.jsonl | 2,676,046 B | `33857ef57323c2ce` |
| ledgers/property.G11.jsonl | 2,393,612 B | `35fd1c205cbb4665` |
| ledgers/property.G12.jsonl | 2,724,458 B | `9b6f43efcd4b50f8` |
| ledgers/property.G13.jsonl | 2,524,816 B | `da3f7aead1130a6d` |
| ledgers/property.G14.jsonl | 1,144,976 B | `8eb1538362891b55` |
| ledgers/property.G14b.jsonl | 69,069 B | `e3d55bd78d07ea0d` |
| ledgers/property.G15.jsonl | 2,422,380 B | `b62b3883d955ea0e` |
| ledgers/property.G15b.jsonl | 47,556 B | `d269ebbdda873533` |
| ledgers/property.G15c-random.jsonl | 525 B | `454b7f5115333b96` |
| ledgers/property.G15c-sequential.jsonl | 537 B | `08d87b1684a9e6e9` |
| ledgers/property.G15c-snowflake.jsonl | 534 B | `68c0eff319fc55e9` |
| ledgers/property.G16.jsonl | 2,811,829 B | `42e31555344be953` |
| ledgers/property.G17.jsonl | 2,464,729 B | `84f702f0d201fabe` |
| ledgers/property.G17b.jsonl | 2,687,683 B | `d7f6f31159befda1` |
| ledgers/property.G18.jsonl | 2,533,809 B | `2b8b71c3ac55fd4c` |
| ledgers/property.G18b.jsonl | 1,066,559 B | `fd08275681f7f236` |
| ledgers/property.G19.jsonl | 2,323,644 B | `2a51c4da52328fe2` |
| ledgers/property.G20.jsonl | 2,460,885 B | `8f9d96360083318a` |
| ledgers/property.G21.jsonl | 2,493,846 B | `71f58559a60c86d4` |
| ledgers/property.G21b.jsonl | 457,608 B | `e9d404396115cda2` |
| ledgers/property.G22.jsonl | 2,282,311 B | `b7d889bf20e9fcd0` |
| ledgers/property.G23.jsonl | 14,495 B | `781633754ea66334` |
| ledgers/property.G23b.jsonl | 2,243,520 B | `c8b2ffd19f0862e6` |
| ledgers/property.G23c.jsonl | 2,405,537 B | `06586e1ba37263f2` |
| ledgers/property.G24.jsonl | 2,587,982 B | `fb90505210e2e476` |
| ledgers/property.G25.jsonl | 1,380,462 B | `f1a8e684afd4dfba` |
| ledgers/property.G26.jsonl | 2,448,554 B | `ba69b6b9d29d376a` |
| ledgers/property.G26b.jsonl | 429,759 B | `ef3b6aac73346de0` |
| ledgers/property.G26c.jsonl | 2,405,695 B | `0ed44aa37b91e2b8` |
| ledgers/property.G27.jsonl | 2,276,248 B | `362b4bbb4c082d98` |
| ledgers/property.G28.jsonl | 2,236,465 B | `06222a82f12d7fed` |
| ledgers/property.G29.jsonl | 1,323,024 B | `f57ee6d8ee07eb7b` |
| ledgers/property.G30.jsonl | 1,257,602 B | `7f35c500a96e1802` |
| ledgers/property.G31.jsonl | 1,119,697 B | `569257419e148a69` |
| load/l-v1-s1.json | 5,080 B | `e4808456c3b1399f` |
| load/l-v1-s10.json | 5,143 B | `241d7d761063ead6` |
| load/l-v1-s100.json | 5,142 B | `f91cc13d0c3747db` |
| load/l-v1-s1000.json | 5,191 B | `0e67f3408b686e18` |
| load/l-v3-s1.json | 4,683 B | `1dbe184a731a2649` |
| load/l-v3-s10.json | 4,686 B | `bbdc01576eaf40c9` |
| load/l-v3-s100.json | 4,745 B | `7ed8fe89bee60465` |
| load/l-v3-s1000.json | 4,745 B | `2c3e6bcbdfaecf8f` |
| load/l-v3l-s1.json | 4,752 B | `7df6956e6e5cc57e` |
| load/l-v3l-s10.json | 4,752 B | `4133c1e2a2391ea5` |
| load/l-v3l-s100.json | 4,805 B | `c77b9c558762a727` |
| load/l-v3l-s1000.json | 4,806 B | `6b922bed60173687` |
| logs/build.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/build.log | 1,580 B | `0e9c37dcc1c453d6` |
| logs/build.restore.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/build.restore.log | 82 B | `2ad9967f2280d019` |
| logs/capacity.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/capacity.log | 548 B | `f37b9777a9ac7395` |
| logs/chaos.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/chaos.log | 2,418 B | `ed40a8e7caed8cba` |
| logs/component.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/component.log | 559 B | `bac6d721707fc783` |
| logs/e2e.Monze.Tests.E2E.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/e2e.Monze.Tests.E2E.log | 778 B | `5ddd532803710e25` |
| logs/integration.Monze.Tests.Integration.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/integration.Monze.Tests.Integration.log | 830 B | `c9be696020bc2259` |
| logs/inventory.Monze.Tests.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/inventory.Monze.Tests.log | 551 B | `199875714dbd0698` |
| logs/k6.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/k6.log | 36 B | `42ead8f479483b41` |
| logs/load.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/load.log | 728 B | `45dd0304b9e0b9cd` |
| logs/micro.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/micro.log | 160,781 B | `415d0e5ff7ccf08f` |
| logs/property.Monze.Tests.Property.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/property.Monze.Tests.Property.log | 809 B | `ffc8c606fe2a5aa0` |
| logs/soak.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/soak.log | 217 B | `ab25eaf96b8ef38c` |
| logs/unit.Monze.Tests.err.log | 0 B | `e3b0c44298fc1c14` |
| logs/unit.Monze.Tests.log | 754 B | `cd3e120dc50aa372` |
| manifest.json | 8,104 B | `4fb199b59b46ea21` |
| micro/micro.json | 4,939 B | `c39fe43112b65b54` |
| soak/soak-120m.json | 3,265 B | `6f42be6afa8eba1d` |
| traceability/trace-map.json | 21,872 B | `6e0c754c0bd57441` |
| trx/e2e.Monze.Tests.E2E.trx | 116,417 B | `61997603d1f10f5e` |
| trx/integration.Monze.Tests.Integration.trx | 106,395 B | `8f9c96d7f62c868f` |
| trx/inventory.Monze.Tests.trx | 22,656 B | `c8091c28ff443ba4` |
| trx/property.Monze.Tests.Property.trx | 74,411 B | `e8ab57aee43e574c` |
| trx/unit.Monze.Tests.trx | 432,542 B | `8cbd2b1ad7ae77d6` |
