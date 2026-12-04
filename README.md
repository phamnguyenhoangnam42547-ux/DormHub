# DormHub – Quản lý ký túc xá (ĐT02)

![CI](https://github.com/<ten-tai-khoan>/<ten-kho>/actions/workflows/ci.yml/badge.svg)

Bài tập lớn học phần **Phát triển phần mềm hướng đối tượng (IN4211)** – Trường Đại học Đồng Tháp.
Hệ thống xếp phòng, lập hợp đồng và thu tiền điện nước cho sinh viên ở ký túc xá.

## Quy tắc nghiệp vụ

| # | Quy tắc | Nơi cài đặt |
|---|---------|-------------|
| 1 | Phòng không vượt sức chứa (và không xếp vào phòng đang bảo trì) | `Room.EnsureCanAccommodate`, `ContractService.CreateAsync` |
| 2 | Mỗi sinh viên chỉ có một hợp đồng hiệu lực | `ContractService.CreateAsync` + chỉ mục duy nhất có điều kiện trong CSDL |
| 3 | Mã QR ra vào cổng hết hạn theo hợp đồng | `Contract.QrExpiresAtUtc`, `HmacQrTokenService`, `GateService` |

**Chức năng mở rộng đã chọn**
1. Tính tiền điện bậc thang + nước, chia đều theo số người trong phòng (`BillingCalculator`, `InvoiceService`).
2. Gia hạn / chấm dứt hợp đồng và tự động chuyển hợp đồng quá hạn sang *Expired* mỗi giờ (`ContractExpiryWorker`).
3. Nhật ký quét QR tại cổng, ghi cả lượt bị từ chối (`GateAccessLog`).

## Kiến trúc

```
src/
  DormHub.Domain          Thực thể, quy tắc nghiệp vụ, BillingCalculator (không phụ thuộc gì)
  DormHub.Application     Service nghiệp vụ, DTO, interface (IAppDbContext, IClock, IQrTokenService...)
  DormHub.Infrastructure  EF Core + PostgreSQL, JWT, BCrypt, QR (HMAC-SHA256 + QRCoder), seed
  DormHub.Api             Controller REST, Swagger, middleware xử lý lỗi
tests/DormHub.Tests       xUnit + EF Core InMemory
```

Sơ đồ lớp tầng Domain: xem [docs/class-diagram.md](docs/class-diagram.md).

## Chạy bằng Docker

Yêu cầu: Docker Desktop.

```bash
cp .env.example .env     # rồi sửa POSTGRES_PASSWORD, JWT_KEY, QR_SECRET (hoặc dùng sẵn .env đi kèm)
docker compose up --build
```

- Swagger: <http://localhost:8080/swagger>
- PostgreSQL trong Docker mở ra cổng **5433** của máy. Trong **pgAdmin 4** tạo server mới:
  Host `localhost`, Port `5433`, Username `postgres`, Password lấy từ `.env`, database `dormhub`.
- Lần chạy đầu API tự tạo bảng và nạp dữ liệu mẫu.

### Chạy không dùng Docker (dùng PostgreSQL có sẵn trong pgAdmin)

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=dormhub;Username=postgres;Password=<mat-khau>"
dotnet run --project src/DormHub.Api
```

Tạo trước database `dormhub` (pgAdmin → chuột phải *Databases* → *Create*). Bảng được API tự tạo.

## Tài khoản mẫu

| Vai trò | Tài khoản | Mật khẩu |
|---------|-----------|----------|
| Admin | `admin` | `Admin@123` |
| Manager | `manager` | `Manager@123` |
| Student | `SV001`, `SV002`, `SV003` | `Student@123` |

Cách dùng Swagger: gọi `POST /api/auth/login`, copy `accessToken`, bấm **Authorize**, dán token.

## Phân quyền

| Nhóm API | Admin | Manager | Student |
|----------|:-----:|:-------:|:-------:|
| Tạo tòa nhà, phòng, sửa phòng | ✔ | | |
| Sinh viên, xem phòng, hợp đồng, hóa đơn, thu tiền, quét QR cổng | ✔ | ✔ | |
| `GET /api/me/contracts`, `/api/me/invoices`, QR của chính mình | | | ✔ |

## Luồng demo nhanh

1. Đăng nhập `manager` → `GET /api/rooms?onlyWithVacancy=true`.
2. `POST /api/students` tạo sinh viên → `POST /api/contracts` xếp phòng.
3. Vi phạm quy tắc: xếp tiếp cùng sinh viên (409 *already has an active contract*) hoặc vào phòng đã đầy (409 *is full*).
4. Đăng nhập `SV001` → `GET /api/contracts/{id}/qr-token`; đăng nhập `manager` → `POST /api/gate/scan` với token đó.
5. `POST /api/invoices/generate` nhập chỉ số điện nước → `POST /api/invoices/{id}/pay`.

## Chạy kiểm thử và độ bao phủ

```bash
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage
```

Báo cáo tổng hợp tạo bằng `reportgenerator` (xem `.github/workflows/ci.yml`).

## Bảng phân công

| STT | MSSV | Họ và tên | Nhiệm vụ phụ trách (chức năng, lớp, tệp) |
|-----|------|-----------|-------------------------------------------|
| 1 | | Trần Minh Trung Kiên | *(điền theo Bảng 2 của đề bài)* |
| 2 | | | |

## Ghi chú kỹ thuật

- Hợp đồng được tạo trong transaction mức *Serializable* để hai yêu cầu đồng thời không cùng chiếm giường cuối.
- QR không chứa dữ liệu cá nhân: chỉ gồm mã hợp đồng, thời điểm hết hạn và chữ ký HMAC-SHA256.
- Mật khẩu băm BCrypt; JWT ký HS256; lỗi nghiệp vụ trả `409`, không tìm thấy `404`, sai quyền `403`.
- Dự án dùng `EnsureCreated` để tạo bảng cho gọn; nếu cần quản lý phiên bản lược đồ, chuyển sang EF Core Migrations.
