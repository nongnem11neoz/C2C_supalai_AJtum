using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Backend.Data.Seed;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// SPEC ข้อ 14.2 Phase 9: วงล้อและของรางวัล รวมเรื่องที่ตกลงใน docs/decisions.md (Phase 9)
public class Phase9PrizesTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Palm = "NH-1001", Nat = "NH-0987";

    /// <summary>ให้ตั๋วตรงๆ ในฐานข้อมูล เทสต์นี้ดูเรื่องวงล้อ ไม่ใช่เรื่องส่งภารกิจ</summary>
    private Task GiveTicketsAsync(string externalId, int count) => Factory.WithDbAsync(async db =>
    {
        var n = await db.NewHires.SingleAsync(x => x.ManpowerExternalId == externalId);
        for (var i = 0; i < count; i++)
            db.Tickets.Add(new Ticket { Id = Guid.CreateVersion7(), NewHireId = n.Id, MissionCode = $"test-{i}", EarnedOn = new DateOnly(2027, 1, 13) });
        await db.SaveChangesAsync();
    });

    private Task SetStockAsync(Func<Prize, int> stock) => Factory.WithDbAsync(async db =>
    {
        foreach (var p in await db.Prizes.ToListAsync()) p.Stock = stock(p);
        await db.SaveChangesAsync();
    });

    private Task<int> UnspentAsync(string externalId) => Factory.WithDbAsync(db =>
        db.Tickets.CountAsync(t => t.SpentOn == null && db.NewHires.Any(n => n.Id == t.NewHireId && n.ManpowerExternalId == externalId)));

    private static Task<HttpResponseMessage> SpinAsync(HttpClient client) => client.PostAsync("/api/me/spin", null);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> CodeAsync(HttpResponseMessage r) =>
        (await JsonAsync(r)).TryGetProperty("code", out var c) ? c.GetString() : null;

    private static async Task<List<JsonElement>> PrizesAsync(HttpClient hr) =>
        (await hr.GetFromJsonAsync<JsonElement>("/api/hr/prizes")).EnumerateArray().ToList();

    private static async Task<JsonElement> MineAsync(HttpClient client) => await client.GetFromJsonAsync<JsonElement>("/api/me/missions");

    private static object Update(JsonElement p, string? name = null, object? stock = null, bool? active = null, int? expected = null) => new
    {
        name = name ?? p.GetProperty("name").GetString(),
        unitCost = p.GetProperty("unitCost").GetInt32(),
        stock = stock ?? p.GetProperty("stock").GetInt32(),
        isActive = active ?? p.GetProperty("isActive").GetBoolean(),
        expectedStock = expected ?? p.GetProperty("stock").GetInt32(),
    };

    [Fact(DisplayName = "ตั๋ว 1 ใบหมุนพร้อมกัน 5 ครั้ง ได้คูปองใบเดียว อีก 4 ครั้ง 409 NO_TICKET")]
    public async Task OneTicketFiveSpins()
    {
        await GiveTicketsAsync(Palm, 1);
        var clients = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Factory.LoginAsync(SeedIds.PalmUser)));

        var results = await Task.WhenAll(clients.Select(SpinAsync));

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        foreach (var r in results.Where(r => r.StatusCode != HttpStatusCode.OK))
        {
            Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
            Assert.Equal("NO_TICKET", await CodeAsync(r));
        }
        Assert.Equal(1, await Factory.WithDbAsync(db => db.Coupons.CountAsync()));
        Assert.Equal(30, await Factory.WithDbAsync(db => db.Prizes.SumAsync(p => p.Stock)));
    }

    [Fact(DisplayName = "ของเหลือ 1 ชิ้น 2 คนหมุนพร้อมกัน ได้คนเดียว อีกคน 409 NO_PRIZE_LEFT และตั๋วยังอยู่")]
    public async Task LastPrize()
    {
        await SetStockAsync(p => p.SortOrder == 5 ? 1 : 0);
        await GiveTicketsAsync(Palm, 1);
        await GiveTicketsAsync(Nat, 1);
        var (palm, nat) = (await Factory.LoginAsync(SeedIds.PalmUser), await Factory.LoginAsync(SeedIds.NatUser));

        var results = await Task.WhenAll(SpinAsync(palm), SpinAsync(nat));

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        var lost = Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        var lostBody = await JsonAsync(lost);
        Assert.Equal(("NO_PRIZE_LEFT", "ของรางวัลหมดแล้ว ตั๋วของคุณยังอยู่"),
            (lostBody.GetProperty("code").GetString(), lostBody.GetProperty("title").GetString()));
        Assert.Equal(1, await UnspentAsync(Palm) + await UnspentAsync(Nat));
        Assert.Equal(0, await Factory.WithDbAsync(db => db.Prizes.SumAsync(p => p.Stock)));
        Assert.Empty((await MineAsync(palm)).GetProperty("segments").EnumerateArray());
    }

    [Fact(DisplayName = "หมุน 20 ครั้ง stopAngle อยู่ใน 20–80% ของช่องที่ได้ รหัสคูปองตรงรูปแบบ ช่องคิดจากจำนวนก่อนหัก")]
    public async Task StopAngleInsideSegment()
    {
        await GiveTicketsAsync(Palm, 20);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var codes = new HashSet<string>();

        for (var i = 0; i < 20; i++)
        {
            var r = await SpinAsync(palm);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var body = await JsonAsync(r);
            var segments = body.GetProperty("segments").EnumerateArray().ToList();
            Assert.Equal(31 - i, segments.Sum(s => s.GetProperty("stock").GetInt32()));
            Assert.Equal(360, segments[^1].GetProperty("endAngle").GetDouble(), 6);
            Assert.Equal(Enumerable.Range(1, segments.Count), segments.Select(s => s.GetProperty("no").GetInt32()));

            var won = segments.Single(s => s.GetProperty("name").GetString() == body.GetProperty("prizeName").GetString());
            var (start, end) = (won.GetProperty("startAngle").GetDouble(), won.GetProperty("endAngle").GetDouble());
            var stop = body.GetProperty("stopAngle").GetDouble();
            Assert.InRange(stop, start + (end - start) * 0.2 - 1e-9, start + (end - start) * 0.8 + 1e-9);

            var code = body.GetProperty("couponCode").GetString()!;
            Assert.Matches(new Regex("^C2C-[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{6}$"), code);
            Assert.True(codes.Add(code));
            Assert.Equal(19 - i, body.GetProperty("ticketsLeft").GetInt32());
        }
        var coupons = (await MineAsync(palm)).GetProperty("coupons").EnumerateArray().ToList();
        Assert.Equal(20, coupons.Count);
        Assert.All(coupons, c => Assert.Equal(JsonValueKind.Null, c.GetProperty("redeemedOn").ValueKind));
    }

    [Fact(DisplayName = "ของเหลือชนิดเดียว ช่องเต็มวง 0–360")]
    public async Task SinglePrizeFullCircle()
    {
        await SetStockAsync(p => p.SortOrder == 2 ? 3 : 0);
        var segments = (await MineAsync(await Factory.LoginAsync(SeedIds.PalmUser))).GetProperty("segments").EnumerateArray().ToList();
        var s = Assert.Single(segments);
        Assert.Equal((0d, 360d), (s.GetProperty("startAngle").GetDouble(), s.GetProperty("endAngle").GetDouble()));
        Assert.Equal("คูปองข้าว 50 บาท", s.GetProperty("name").GetString());
    }

    [Fact(DisplayName = "ของหมดแล้วกดหมุน ตั๋วไม่หาย")]
    public async Task NothingLeftKeepsTicket()
    {
        await SetStockAsync(_ => 0);
        await GiveTicketsAsync(Palm, 1);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);

        var r = await SpinAsync(palm);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("NO_PRIZE_LEFT", await CodeAsync(r));
        Assert.Equal(1, (await MineAsync(palm)).GetProperty("ticketsLeft").GetInt32());
    }

    [Fact(DisplayName = "ตั้งจำนวนเป็น 0 หรือปิดใช้ ช่องนั้นหายจากวงล้อ HR ยังเห็นของนั้นอยู่")]
    public async Task ZeroOrInactiveLeaveWheel()
    {
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var prizes = await PrizesAsync(prae);
        var coffee = prizes.Single(p => p.GetProperty("name").GetString() == "กาแฟ 1 แก้ว");
        var notebook = prizes.Single(p => p.GetProperty("name").GetString() == "สมุดโน้ต");

        Assert.Equal(HttpStatusCode.OK, (await prae.PutAsJsonAsync($"/api/hr/prizes/{coffee.GetProperty("id")}", Update(coffee, stock: 0))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await prae.PutAsJsonAsync($"/api/hr/prizes/{notebook.GetProperty("id")}", Update(notebook, active: false))).StatusCode);

        var segments = (await MineAsync(palm)).GetProperty("segments").EnumerateArray().ToList();
        Assert.Equal(["คูปองข้าว 50 บาท", "แก้วน้ำ", "กระเป๋าผ้า"], segments.Select(s => s.GetProperty("name").GetString()));
        Assert.Equal(360, segments[^1].GetProperty("endAngle").GetDouble(), 6);
        Assert.Equal(5, (await PrizesAsync(prae)).Count);
        Assert.False((await PrizesAsync(prae)).Single(p => p.GetProperty("name").GetString() == "สมุดโน้ต").GetProperty("isActive").GetBoolean());
    }

    [Fact(DisplayName = "HR แก้ชื่อของ คูปองที่ออกไปแล้วยังใช้ชื่อเดิม")]
    public async Task RenameKeepsCouponName()
    {
        await SetStockAsync(p => p.SortOrder == 4 ? 2 : 0);
        await GiveTicketsAsync(Palm, 1);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        Assert.Equal("แก้วน้ำ", (await JsonAsync(await SpinAsync(palm))).GetProperty("prizeName").GetString());

        var cup = (await PrizesAsync(prae)).Single(p => p.GetProperty("name").GetString() == "แก้วน้ำ");
        Assert.Equal(1, cup.GetProperty("givenCount").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await prae.PutAsJsonAsync($"/api/hr/prizes/{cup.GetProperty("id")}", Update(cup, name: "แก้วเก็บความเย็น"))).StatusCode);

        Assert.Equal("แก้วน้ำ", (await MineAsync(palm)).GetProperty("coupons")[0].GetProperty("prizeName").GetString());
        Assert.Equal("แก้วน้ำ", (await prae.GetFromJsonAsync<JsonElement>("/api/hr/coupons"))[0].GetProperty("prizeName").GetString());
        Assert.Equal("แก้วเก็บความเย็น", (await MineAsync(palm)).GetProperty("segments")[0].GetProperty("name").GetString());
    }

    [Fact(DisplayName = "เพิ่มหรือแก้ของ ค่าว่าง ติดลบ หรือไม่ใช่จำนวนเต็ม ได้ 400 บอกทุกช่อง ตัดช่องว่างก่อนนับ")]
    public async Task Validation()
    {
        var prae = await Factory.LoginAsync(SeedIds.Prae);

        var bad = await prae.PostAsJsonAsync("/api/hr/prizes", new { name = "  ก  ", unitCost = -1, stock = (int?)null });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var body = await JsonAsync(bad);
        Assert.Equal("ข้อมูลไม่ถูกต้อง", body.GetProperty("title").GetString());
        var errors = body.GetProperty("errors");
        Assert.Equal(["name", "stock", "unitCost"], errors.EnumerateObject().Select(e => e.Name).Order());
        Assert.Equal("กรอกจำนวน", errors.GetProperty("stock")[0].GetString());

        var coffee = (await PrizesAsync(prae))[0];
        var half = await prae.PutAsJsonAsync($"/api/hr/prizes/{coffee.GetProperty("id")}", Update(coffee, stock: 1.5));
        Assert.Equal(HttpStatusCode.BadRequest, half.StatusCode);
        Assert.True((await JsonAsync(half)).GetProperty("errors").TryGetProperty("stock", out _));
        Assert.Equal(10, (await PrizesAsync(prae))[0].GetProperty("stock").GetInt32());

        var ok = await prae.PostAsJsonAsync("/api/hr/prizes", new { name = "  ร่มพับ  ", unitCost = 0, stock = 2 });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        var added = await JsonAsync(ok);
        Assert.Equal(("ร่มพับ", true, 0), (added.GetProperty("name").GetString(), added.GetProperty("isActive").GetBoolean(), added.GetProperty("givenCount").GetInt32()));
        Assert.Equal("ร่มพับ", (await PrizesAsync(prae))[^1].GetProperty("name").GetString());
        var segments = (await MineAsync(await Factory.LoginAsync(SeedIds.PalmUser))).GetProperty("segments").EnumerateArray().ToList();
        Assert.Equal(("ร่มพับ", 6), (segments[^1].GetProperty("name").GetString(), segments[^1].GetProperty("no").GetInt32()));
    }

    [Fact(DisplayName = "HR เปิดหน้าค้างไว้ตอนเหลือ 10 มีคนหมุนจนเหลือ 9 แล้วกดบันทึก ได้ 409 จำนวนไม่กลับเป็น 10")]
    public async Task StockChangedWhileEditing()
    {
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var coffee = (await PrizesAsync(prae))[0];
        Assert.Equal(10, coffee.GetProperty("stock").GetInt32());
        await SetStockAsync(p => p.SortOrder == 1 ? 9 : p.Stock);

        var r = await prae.PutAsJsonAsync($"/api/hr/prizes/{coffee.GetProperty("id")}", Update(coffee, name: "กาแฟเย็น"));

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal("PRIZE_STOCK_CHANGED", await CodeAsync(r));
        var now = (await PrizesAsync(prae))[0];
        Assert.Equal((9, "กาแฟ 1 แก้ว"), (now.GetProperty("stock").GetInt32(), now.GetProperty("name").GetString()));

        Assert.Equal(HttpStatusCode.OK, (await prae.PutAsJsonAsync($"/api/hr/prizes/{coffee.GetProperty("id")}", Update(now, name: "กาแฟเย็น"))).StatusCode);
    }

    [Fact(DisplayName = "HR กดให้ของแล้ว ซ้ำหรือพร้อมกันได้ 409 COUPON_REDEEMED พนักงานใหม่เห็นว่ารับของแล้ว")]
    public async Task Redeem()
    {
        await GiveTicketsAsync(Palm, 2);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await SpinAsync(palm);
        await SpinAsync(palm);
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var coupons = (await prae.GetFromJsonAsync<JsonElement>("/api/hr/coupons")).EnumerateArray().ToList();
        Assert.Equal(2, coupons.Count);
        Assert.All(coupons, c => Assert.Equal("ปาล์ม", c.GetProperty("newHireName").GetString()));

        var first = await prae.PostAsync($"/api/hr/coupons/{coupons[0].GetProperty("id")}/redeem", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("2027-01-13", (await JsonAsync(first)).GetProperty("redeemedOn").GetString());
        var again = await prae.PostAsync($"/api/hr/coupons/{coupons[0].GetProperty("id")}/redeem", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        var againBody = await JsonAsync(again);
        Assert.Equal(("COUPON_REDEEMED", "ให้ของไปแล้ว"), (againBody.GetProperty("code").GetString(), againBody.GetProperty("title").GetString()));

        var prae2 = await Factory.LoginAsync(SeedIds.Prae);
        var both = await Task.WhenAll(
            prae.PostAsync($"/api/hr/coupons/{coupons[1].GetProperty("id")}/redeem", null),
            prae2.PostAsync($"/api/hr/coupons/{coupons[1].GetProperty("id")}/redeem", null));
        Assert.Single(both, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(both, r => r.StatusCode == HttpStatusCode.Conflict);

        Assert.All((await MineAsync(palm)).GetProperty("coupons").EnumerateArray(), c => Assert.Equal("2027-01-13", c.GetProperty("redeemedOn").GetString()));
    }

    [Fact(DisplayName = "หัวหน้า ฝ่าย และพนักงานใหม่เรียกของรางวัล รายการคูปอง และปุ่มให้ของได้ 403 HR หมุนไม่ได้ ไม่มีเส้นทางลบ")]
    public async Task Access()
    {
        await GiveTicketsAsync(Palm, 1);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        await SpinAsync(palm);
        var prae = await Factory.LoginAsync(SeedIds.Prae);
        var prizeId = (await PrizesAsync(prae))[0].GetProperty("id").GetString();
        var couponId = (await prae.GetFromJsonAsync<JsonElement>("/api/hr/coupons"))[0].GetProperty("id").GetString();

        foreach (var user in new[] { SeedIds.Ake, SeedIds.Kong, SeedIds.PalmUser })
        {
            var c = await Factory.LoginAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/hr/prizes")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/hr/prizes", new { name = "ของ", unitCost = 1, stock = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PutAsJsonAsync($"/api/hr/prizes/{prizeId}", new { name = "ของ", unitCost = 1, stock = 1, isActive = true, expectedStock = 10 })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/hr/coupons")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync($"/api/hr/coupons/{couponId}/redeem", null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await SpinAsync(prae)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SpinAsync(await Factory.LoginAsync(SeedIds.Ake))).StatusCode);
        Assert.False((await prae.DeleteAsync($"/api/hr/prizes/{prizeId}")).IsSuccessStatusCode);
        Assert.Equal(5, (await PrizesAsync(prae)).Count);
    }

    [Fact(DisplayName = "หัวหน้าไม่เห็นตั๋ว คูปอง หรือของที่ได้ นัทไม่เห็นคูปองของปาล์ม")]
    public async Task NobodyElseSeesCoupons()
    {
        await GiveTicketsAsync(Palm, 2);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        var code = (await JsonAsync(await SpinAsync(palm))).GetProperty("couponCode").GetString()!;
        var palmId = (await Factory.NewHireAsync(Palm)).Id;

        var ake = await Factory.LoginAsync(SeedIds.Ake);
        foreach (var path in new[] { "/api/new-hires", $"/api/new-hires/{palmId}", $"/api/new-hires/{palmId}/progress",
                     $"/api/new-hires/{palmId}/mission-notes", "/api/alerts" })
        {
            var text = await ake.GetStringAsync(path);
            Assert.DoesNotContain(code, text);
            Assert.DoesNotContain("coupon", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ticket", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("prize", text, StringComparison.OrdinalIgnoreCase);
        }

        var nat = await Factory.LoginAsync(SeedIds.NatUser);
        var natText = await nat.GetStringAsync("/api/me/missions");
        Assert.DoesNotContain(code, natText);
        Assert.Empty((await MineAsync(nat)).GetProperty("coupons").EnumerateArray());
    }

    [Fact(DisplayName = "เริ่มเดโมใหม่ ของกลับเป็น 31 ชิ้น ไม่มีคูปอง")]
    public async Task ResetRestores()
    {
        await GiveTicketsAsync(Palm, 1);
        var palm = await Factory.LoginAsync(SeedIds.PalmUser);
        Assert.Equal(HttpStatusCode.OK, (await SpinAsync(palm)).StatusCode);
        var prae = await Factory.LoginAsync(SeedIds.Prae);

        Assert.Equal(HttpStatusCode.NoContent, (await prae.PostAsync("/api/demo/reset", null)).StatusCode);

        var prizes = await PrizesAsync(prae);
        Assert.Equal(31, prizes.Sum(p => p.GetProperty("stock").GetInt32()));
        Assert.Equal(2190, prizes.Sum(p => p.GetProperty("stock").GetInt32() * p.GetProperty("unitCost").GetInt32()));
        Assert.Empty((await prae.GetFromJsonAsync<JsonElement>("/api/hr/coupons")).EnumerateArray());
    }
}
