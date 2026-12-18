# Nguyên tắc Kỹ thuật — SwiftDrop (.NET 9 On-Demand Delivery & Dispatch)

Tài liệu này quy định các nguyên tắc kỹ thuật bắt buộc xuyên suốt quá trình xây dựng hệ thống **SwiftDrop** (từ giai đoạn **Modular Monolith + Async Worker** đến giai đoạn **tách `Dispatch.Service` qua gRPC + RabbitMQ + YARP API Gateway**).

---

## 1. 5 Nguyên tắc Cốt lõi (Bắt buộc giữ chặt từ ngày đầu)

1. **Tuyệt đối không gọi chéo `DbContext` hoặc chia sẻ Entity giữa các module:**
   - Các module chỉ giao tiếp qua `Contracts` (interface nội bộ / DTO công khai) hoặc **Integration Events** qua RabbitMQ.
   - Mục tiêu: giữ ranh giới module tuyệt đối sạch để đến giai đoạn cuối tách module `Dispatch` sang service riêng qua gRPC + RabbitMQ không phải đập đi xây lại.

2. **Không dùng `Task.Delay` hay in-memory Timer cho các tác vụ có thời hạn:**
   - Mọi bộ đếm thời gian nghiệp vụ như **timeout 15 giây** của *Sequential Offer* hay **mở rộng bán kính sau 30 giây** của *Broadcast Dispatch* đều không được giữ trong RAM (vì restart server sẽ mất đơn).
   - Luôn dùng **MassTransit Scheduled Messages** hoặc **persistent Worker** lưu trạng thái bền vững.

3. **Mọi thay đổi trạng thái đơn hàng phải đi qua Domain Methods (`OrderStateMachine`):**
   - Tuyệt đối không gán trực tiếp `order.Status = ...` từ tầng Application, Infrastructure hay API.
   - Mọi chuyển đổi trạng thái phải được kiểm tra hợp lệ ngay trong Aggregate/Domain Method và phát sinh **Domain Event** tương ứng.

4. **Kỷ luật hạ tầng local:**
   - Cài đặt **Docker Desktop** và cấp tối thiểu **4–6 GB RAM** để chạy đồng thời PostgreSQL, Redis, RabbitMQ, MinIO và bộ Testcontainers khi chạy Integration Test.

5. **Phát triển theo lát cắt dọc (Vertical Increment):**
   - Kết thúc mỗi tuần/sprint đều phải có API chạy được thật, bộ test liên quan pass xanh và commit nhỏ gọn, rõ ràng — không đợi đến cuối dự án mới chạy tích hợp.

---

## 2. Quy tắc Kiến trúc & Clean Architecture (Kiểm tra tự động bằng `NetArchTest`)

Mọi module (`Identity`, `Drivers`, `Pricing`, `Orders`, `Dispatch`, `Payments`) tuân thủ cấu trúc 4 tầng (`Domain` / `Application` / `Infrastructure` / `Presentation`) và được kiểm tra tự động trong `SwiftDrop.ArchitectureTests`:

- **Cô lập tầng `Domain`:** Tầng `Domain` không được phép phụ thuộc vào `EF Core`, `ASP.NET Core`, `StackExchange.Redis`, `MassTransit` hay bất kỳ framework hạ tầng nào.
- **Tách riêng 6 Schema PostgreSQL:** Mỗi module sở hữu một schema độc lập (`identity`, `drivers`, `pricing`, `orders`, `dispatch`, `payments`) kèm `DbContext` và bộ EF Core Migration riêng. Không dùng khóa ngoại (Foreign Key) xuyên schema giữa các module; chỉ tham chiếu bằng ID.
- **CQRS rõ ràng:**
  - **Luồng Ghi (Commands):** Dùng **EF Core** để tận dụng Change Tracking, Migration, Optimistic Concurrency và Transactional Outbox.
  - **Luồng Đọc (Queries):** Dùng **Dapper** với SQL tường minh cho các truy vấn phức tạp, lọc, tìm kiếm và phân trang nhằm tối ưu hiệu năng đọc.

---

## 3. Quy tắc Concurrency, Reliability & Idempotency

- **Bảo vệ nhận đơn đồng thời bằng 2 lớp:**
  1. **Lớp nhanh:** **Redis Distributed Lock** (`lock:order:claim:{orderId}`, có TTL) để chặn phần lớn request tranh chấp ngay tại bộ nhớ.
  2. **Lớp bền vững:** **PostgreSQL Optimistic Concurrency** (`xmin` / `RowVersion`) trên bảng đơn hàng và bảng `DispatchOffers` để đảm bảo tại database chỉ duy nhất **1 tài xế** nhận đơn thành công (kể cả khi request đến đúng thời điểm hết hạn offer).
- **Transactional Outbox & Message Reliability:**
  - Mọi Integration Event phát ra phải đi qua **EF Core Transactional Outbox (MassTransit)** trong cùng database transaction với thay đổi nghiệp vụ, đảm bảo không mất sự kiện khi RabbitMQ tạm gián đoạn.
  - Cấu hình **Retry với Exponential Backoff** và **Dead-Letter Queue (DLQ)** cho các consumer.
- **Bảo mật Webhook & Idempotency:**
  - Mọi request tới Mock Payment Webhook bắt buộc phải xác thực chữ ký **HMAC-SHA256** (`X-Signature`).
  - Đảm bảo **Idempotency** ở cả 2 tầng: kiểm tra nhanh bằng Redis (`idempotency:webhook:{eventId}`) kết hợp **Unique Constraint** trong PostgreSQL để chống xử lý trùng lặp tuyệt đối.
- **Sổ cái thu nhập tài xế (Ledger) bất biến:**
  - Áp dụng mô hình **append-only** cho thu nhập/giao dịch tài xế (`payments` schema): tuyệt đối không `UPDATE` hoặc `DELETE` các bản ghi lịch sử; mọi điều chỉnh phải ghi bằng một bút toán bù trừ mới.

---

## 4. Quy tắc Bảo mật, API & Observability

- **Chuẩn hóa phản hồi API & Xử lý lỗi:**
  - Dùng pattern `Result<T>` cho lỗi nghiệp vụ thông thường thay vì ném Exception để điều khiển luồng.
  - Mọi lỗi trả ra HTTP API phải tuân thủ chuẩn **RFC 7807 (`ProblemDetails`)** với mã lỗi và thông điệp nhất quán.
- **Xác thực & Phân quyền (`Identity`):**
  - Custom Auth sạch (không rò rỉ bảng framework vào Domain) với **JWT Access Token** thời hạn ngắn + **Refresh Token Rotation & Reuse Detection** (phát hiện dùng lại token cũ để thu hồi toàn bộ chuỗi phiên).
  - Phân quyền bằng **Policy-based RBAC** cho 3 vai trò (`Customer`, `Driver`, `Admin`) và áp dụng **Built-in Rate Limiting** cho các endpoint nhạy cảm (đăng nhập, ping GPS, nhận đơn).
- **Bảo vệ dữ liệu nhạy cảm trong Logs:**
  - Tuyệt đối không ghi log mật khẩu, JWT, Refresh Token, mã OTP giao hàng, Presigned URL bí mật hay secret key ký HMAC.
- **Observability xuyên suốt:**
  - Chuẩn hóa Structured Logging, Metrics và **Distributed Tracing** qua **OpenTelemetry** tích hợp sẵn trong **.NET Aspire** (`ServiceDefaults`), đảm bảo theo dõi được toàn bộ luồng request đi qua API → gRPC → RabbitMQ → PostgreSQL/Redis.
