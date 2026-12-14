# MCP Sunucusu

Uygulama, yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector) çağırabileceği araçlar sunar.

- **Adres:** `http://localhost:5128/mcp` (Streamable HTTP)
- **Kod:** `src/VeterinerKlinigi.Web/Mcp/KlinikAraclari.cs`
- **Yetki:** `Authorization: Bearer <token>` başlığı gerekir. Token yoksa 401 döner.
- Araçlar MVC ve REST API ile aynı servis katmanını kullanır. Kullanıcı sadece kendi hayvanlarına ulaşır.

## Araçlar

| Araç | Parametreler | Görevi |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` | O gün için uygun veterinerler ve boş saatleri |
| `asi_takvimi` | `hayvanAdi`, (`hayvanId`) | Hayvanın yapılmış ve yaklaşan aşıları |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic`, (`hayvanId`) | "Bekliyor" durumunda randevu oluşturur, çakışma varsa nedenini döner (veri yazar) |
| `hizmetleri_listele` | - | Hizmetler, süreleri ve ücretleri |
| `randevularim` | - | Kullanıcının kendi randevuları |

`tarih` örneği: `2026-12-21`, `baslangic` örneği: `2026-12-21T10:00`.
`hayvanId` sadece aynı adda birden fazla hayvan varsa gerekir.

## 1. Uygulamayı çalıştırma

```powershell
dotnet run --project src/VeterinerKlinigi.Web --launch-profile http
```

## 2. Token alma

Üye hesabınızın e-posta ve şifresini yazın. Token 1 saat geçerlidir.

```powershell
$govde = @{ eposta = "uye@example.com"; sifre = "sifreniz" } | ConvertTo-Json
(Invoke-RestMethod http://localhost:5128/api/giris -Method Post -ContentType "application/json" -Body $govde).accessToken
```

## 3. MCP Inspector ile deneme

```powershell
npx @modelcontextprotocol/inspector
```

Açılan sayfada:

1. Bağlantı türü (Transport): **Streamable HTTP**
2. Adres (URL): `http://localhost:5128/mcp`
3. Başlık (Header): `Authorization`, değeri `Bearer <token>`
4. Bağlandıktan sonra **Tools** bölümünde araçlar listelenir ve çalıştırılır.

## VS Code ayarı

`.vscode/mcp.json`:

```json
{
  "servers": {
    "veteriner-klinigi": {
      "type": "http",
      "url": "http://localhost:5128/mcp",
      "headers": { "Authorization": "Bearer <token>" }
    }
  }
}
```

## Claude Desktop ayarı

`claude_desktop_config.json` (bağlantıyı `mcp-remote` paketi kurar):

```json
{
  "mcpServers": {
    "veteriner-klinigi": {
      "command": "npx",
      "args": ["-y", "mcp-remote", "http://localhost:5128/mcp", "--header", "Authorization:${YETKI}"],
      "env": { "YETKI": "Bearer <token>" }
    }
  }
}
```
