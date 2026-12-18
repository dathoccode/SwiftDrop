var builder = DistributedApplication.CreateBuilder(args);

// 1. PostgreSQL (Tủ hồ sơ chính) + pgAdmin (giao diện web xem DB)
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("swiftdrop-postgres-data")
    .WithPgAdmin();

var swiftDropDb = postgres.AddDatabase("swiftdropdb");

// 2. Redis (Bảng trắng siêu nhanh cho GPS tài xế & khóa nhận đơn) + Redis Insight
var redis = builder.AddRedis("redis")
    .WithDataVolume("swiftdrop-redis-data")
    .WithRedisInsight();

// 3. RabbitMQ (Hộp thư nội bộ truyền sự kiện bất đồng bộ) + Management UI
var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithDataVolume("swiftdrop-rabbitmq-data")
    .WithManagementPlugin();

// 4. MinIO (Kho lưu ảnh chứng từ giao hàng chuẩn S3)
builder.AddContainer("minio", "minio/minio", "latest")
    .WithEnvironment("MINIO_ROOT_USER", "swiftdrop")
    .WithEnvironment("MINIO_ROOT_PASSWORD", "swiftdrop123")
    .WithVolume("swiftdrop-minio-data", "/data")
    .WithHttpEndpoint(port: 9000, targetPort: 9000, name: "api")
    .WithHttpEndpoint(port: 9001, targetPort: 9001, name: "console")
    .WithArgs("server", "/data", "--console-address", ":9001");

// 5. Nối dây hạ tầng vào SwiftDrop.Api & bắt đợi hạ tầng sẵn sàng trước khi chạy
builder.AddProject<Projects.SwiftDrop_Api>("swiftdrop-api")
    .WithReference(swiftDropDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WaitFor(swiftDropDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WithExternalHttpEndpoints();

builder.Build().Run();