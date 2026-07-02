using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ParkIQ.Api.Data;
using ParkIQ.Api.Services;
using ParkIQ.Api.Models; // تم إضافة الـ Models عشان الـ SlotStatus والـ ParkingSlot
using System.IO.Ports;   // مكتبة السيريال بورت
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ITokenService, TokenService>();

var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// 📡 تسجيل خدمة قراءة السيريال في الخلفية لتقرأ من الآردوينو تلقائياً
builder.Services.AddHostedService<ArduinoSerialWorker>();

var app = builder.Build();

app.UseStaticFiles();

// 🚨 التعديل هنا: تم إضافة التأكد وصناعة الأماكن تلقائياً في دور Level B1 أول ما السيرفر يقوم
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // إضافة المكان A02 لو مش موجود
    if (!db.ParkingSlots.Any(s => s.Code == "A02"))
    {
        db.ParkingSlots.Add(new ParkingSlot 
        { 
            Code = "A02", 
            Zone = "Zone A", 
            Floor = "Level B1", 
            Status = SlotStatus.Available, 
            Type = SlotType.Regular 
        });
    }

    // إضافة المكان A03 لو مش موجود
    if (!db.ParkingSlots.Any(s => s.Code == "A03"))
    {
        db.ParkingSlots.Add(new ParkingSlot 
        { 
            Code = "A03", 
            Zone = "Zone A", 
            Floor = "Level B1", 
            Status = SlotStatus.Available, 
            Type = SlotType.Regular 
        });
    }

    db.SaveChanges();
    Console.WriteLine("✅ [Database Seed] Live slots A02 and A03 checked/created in Level B1.");
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapFallbackToFile("index.html");

app.Run();

// =========================================================================
// 🛠️ الكلاس المسؤول عن قراءة السيريال بورت تلقائياً وتحديث قاعدة البيانات
// =========================================================================
public class ArduinoSerialWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private SerialPort? _serialPort;

    public ArduinoSerialWorker(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Console.WriteLine("🌐 [Serial Worker] Starting auto-detection...");

        while (!stoppingToken.IsCancellationRequested)
        {
            // 1. الكشف التلقائي عن الـ COM Port المفتوح
            if (_serialPort == null || !_serialPort.IsOpen)
            {
                try
                {
                    string[] ports = SerialPort.GetPortNames();

                    foreach (var portName in ports)
                    {
                        Console.WriteLine($"🔍 [Serial Worker] Trying to connect to {portName}...");
                        
                        _serialPort = new SerialPort(portName, 9600); // معدل البود المتوافق مع الآردوينو
                        _serialPort.ReadTimeout = 3000;
                        _serialPort.WriteTimeout = 3000;

                        try
                        {
                            _serialPort.Open();
                            Console.WriteLine($"✅ [Serial Worker] Connected successfully to {portName}!");
                            break; 
                        }
                        catch
                        {
                            _serialPort.Dispose();
                            _serialPort = null;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ [Serial Worker] Search error: {ex.Message}");
                }
            }

            // 2. قراءة خط الداتا المبعوث وترجمته
            if (_serialPort != null && _serialPort.IsOpen)
            {
                try
                {
                    string incomingLine = _serialPort.ReadLine();
                    
                    if (!string.IsNullOrWhiteSpace(incomingLine))
                    {
                        Console.WriteLine($"📥 [Serial] Raw Data: {incomingLine}");

                        using var doc = JsonDocument.Parse(incomingLine);
                        var root = doc.RootElement;

                        if (root.TryGetProperty("slotCode", out var slotCodeProp) && 
                            root.TryGetProperty("status", out var statusProp))
                        {
                            string slotCode = slotCodeProp.GetString()!;
                            int status = statusProp.GetInt32();

                            // تأمين تطابق الكود (تحويل Ao لـ A0 ليتوافق مع قاعدة البيانات)
                            if (slotCode == "Ao2") slotCode = "A02";
                            if (slotCode == "Ao3") slotCode = "A03";

                            using var scope = _serviceProvider.CreateScope();
                            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                            // تم التعديل لـ s.Code المظبوطة
                            var slot = await db.ParkingSlots.FirstOrDefaultAsync(s => s.Code == slotCode, stoppingToken);
                            if (slot != null)
                            {
                                // تحويل الـ int القادم من الآردوينو إلى الـ Enum المظبوط في الموديل عندك
                                slot.Status = (status == 2) ? SlotStatus.Occupied : SlotStatus.Available; 

                                await db.SaveChangesAsync(stoppingToken);
                                Console.WriteLine($"💾 [Database] Slot {slotCode} updated to status: {slot.Status}");
                            }
                        }
                    }
                }
                catch (TimeoutException) { }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ [Serial Error] Loop error: {ex.Message}");
                    if (_serialPort != null)
                    {
                        try { _serialPort.Close(); } catch { }
                        _serialPort = null;
                    }
                }
            }

            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        if (_serialPort != null)
        {
            if (_serialPort.IsOpen) _serialPort.Close();
            _serialPort.Dispose();
        }
        base.Dispose();
    }
}