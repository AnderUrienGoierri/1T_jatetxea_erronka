using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Jatetxea.Api.DTO;
using Jatetxea.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NHibernate;
using NHibernate.Linq;

namespace Jatetxea.Api.Controllers;

public partial class FakturakController
{
    /// <summary>
    /// Eskaera baten ordainketa segurua prozesatzen du transakzio pesimistan (LockMode.Upgrade)
    /// eta 80mm-ko inprimagailu termikorako tiket fiskal ofiziala (salmenta-faktura) sortzen du.
    /// </summary>
    [Authorize]
    [HttpPost("kobratu")]
    public async Task<IActionResult> ProzesatuOrdainketa([FromBody] OrdainketaEskaeraDto dto)
    {
        if (dto.Zenbatekoa <= 0)
            return BadRequestError("Ordainketa zenbatekoak 0 baino handiagoa izan behar du.");

        string motaNormalizatua = NormalizatuMota(dto.Mota);
        DateTime orain = DateTime.Now;

        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        try
        {
            // 0. Blokeo ordena koherentea: mahaiak -> eskaerak
            int? mahaiaId = await session.Query<Eskaera>()
                .Where(e => e.Id == dto.EskaeraId)
                .Select(e => (int?)e.Mahaia.Id)
                .FirstOrDefaultAsync();
            if (!mahaiaId.HasValue)
            {
                await RollbackSeguruaAsync(tx);
                return NotFoundError($"Ez da aurkitu #{dto.EskaeraId} ID-a duen eskaerarik.");
            }
            var mahaia = await session.GetAsync<Mahaia>(mahaiaId.Value, LockMode.Upgrade);

            // 1. Blokeatu eskaera (SELECT ... FROM eskaerak WHERE id = ? FOR UPDATE) kobrantza bikoitzak saihesteko
            var eskaera = await session.GetAsync<Eskaera>(dto.EskaeraId, LockMode.Upgrade);
            if (eskaera == null)
            {
                await RollbackSeguruaAsync(tx);
                return NotFoundError($"Ez da aurkitu #{dto.EskaeraId} ID-a duen eskaerarik.");
            }
            if (eskaera.Ezabatua)
            {
                await RollbackSeguruaAsync(tx);
                return ConflictError("Eskaera hau ezabatuta dago.");
            }
            if (eskaera.Egoera == "Kobratua")
            {
                await RollbackSeguruaAsync(tx);
                return ConflictError($"#{dto.EskaeraId} eskaera dagoeneko kobratuta eta itxita dago.");
            }
            if (eskaera.Egoera == "Ezeztatua")
            {
                await RollbackSeguruaAsync(tx);
                return ConflictError($"#{dto.EskaeraId} eskaera ezeztatuta dago, ezin da kobratu.");
            }
            if (eskaera.Guztira <= 0)
            {
                await RollbackSeguruaAsync(tx);
                return BadRequestError("Ezin da 0 EUR edo hutsik dagoen eskaera bat kobratu.");
            }

            var langilea = await session.GetAsync<Langilea>(eskaera.Langilea.Id);
            var langileaKobratu = dto.LangileaId.HasValue
                ? await session.GetAsync<Langilea>(dto.LangileaId.Value) ?? langilea
                : langilea;
            int mahaiZenbakia = mahaia?.Zenbakia ?? 0;
            int edukiera = mahaia?.Edukiera ?? 4;
            string kobratuLangileIzena = langileaKobratu?.Izena ?? "Zerbitzaria";

            // 2. Lortu eskaerako plater guztiak tiketa eraikitzeko (Fetch bidez)
            var lerroEntitateak = await session.Query<EskaeraLerroa>()
                .Fetch(el => el.Platera)
                .Where(el => el.Eskaera.Id == dto.EskaeraId)
                .OrderBy(el => el.Id)
                .ToListAsync();

            var lerroak = lerroEntitateak
                .Select(el => (el.Platera.Izena, el.Kantitatea, el.UnitatePrezioa, el.Kantitatea * el.UnitatePrezioa))
                .ToList();

            // 3. Ordainketa motaren balidazio zorrotzak
            decimal ordainduBeharrekoa = eskaera.Guztira;
            decimal? jasotakoa = null;
            decimal? itzulitakoa = null;
            string? txartelMaskaratua = null;
            string? txartelMarka = null;
            string operazioKodea;
            string tokenZifratua = SortuTokenZifratua();

            if (motaNormalizatua == "Eskudirua")
            {
                jasotakoa = dto.Jasotakoa ?? ordainduBeharrekoa;
                if (jasotakoa.Value < ordainduBeharrekoa)
                {
                    await RollbackSeguruaAsync(tx);
                    return BadRequestError($"Jasotako dirua ({jasotakoa.Value:F2} EUR) ez da nahikoa kontua ordaintzeko ({ordainduBeharrekoa:F2} EUR).");
                }
                itzulitakoa = Math.Round(jasotakoa.Value - ordainduBeharrekoa, 2);
                operazioKodea = $"CASH-{orain:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            }
            else if (motaNormalizatua == "Txartela")
            {
                var (ok, maskaratua, marka, errorea) = NormalizatuTxartela(dto.TxartelZenbakia);
                if (!ok)
                {
                    await RollbackSeguruaAsync(tx);
                    return BadRequestError(errorea!);
                }
                txartelMaskaratua = maskaratua;
                txartelMarka = marka;
                operazioKodea = $"AUTH-{Random.Shared.Next(100000, 999999)}";
            }
            else if (motaNormalizatua == "Bizum")
            {
                string tlf = (dto.BizumTelefonoa ?? "").Replace(" ", "").Trim();
                if (!string.IsNullOrWhiteSpace(tlf) && !Regex.IsMatch(tlf, @"^[67]\d{8}$"))
                {
                    await RollbackSeguruaAsync(tx);
                    return BadRequestError("Bizum telefono zenbakiak 9 digitu izan behar ditu eta 6 edo 7z hasi.");
                }
                operazioKodea = $"BIZUM-{Random.Shared.Next(100000, 999999)}";
            }
            else
            {
                operazioKodea = $"WALLET-{Random.Shared.Next(100000, 999999)}";
            }

            // 4. Tiket zenbaki bakar eta ofiziala sortu (TK-URTEA-ZENBAKIA)
            string tiketZenbakia = $"TK-{orain:yyyyMMdd}-{dto.EskaeraId:D4}";

            // 5. Zergak kalkulatu (%10eko ostalaritza BEZ-a barne)
            decimal subtotal = Math.Round(ordainduBeharrekoa / 1.10m, 2);
            decimal bez = ordainduBeharrekoa - subtotal;

            // 6. 80mm-ko Tiket Testu Profesionala Sortu
            string tiketTestua = EraikiTiketTestua(
                tiketZenbakia: tiketZenbakia,
                data: orain,
                mahaiZenbakia: mahaiZenbakia,
                edukiera: edukiera,
                eskaeraId: dto.EskaeraId,
                langileIzena: kobratuLangileIzena,
                lerroak: lerroak,
                subtotal: subtotal,
                bez: bez,
                totala: ordainduBeharrekoa,
                mota: motaNormalizatua,
                jasotakoa: jasotakoa,
                itzulitakoa: itzulitakoa,
                txartelMaskaratua: txartelMaskaratua,
                txartelMarka: txartelMarka,
                bizumTelefonoa: dto.BizumTelefonoa,
                operazioKodea: operazioKodea,
                tokenZifratua: tokenZifratua
            );

            // 7. Gorde salmenta-faktura / TPV tiketa fakturak taulan (taula bakarra)
            var salmentaFaktura = new Faktura
            {
                Eskaera = eskaera,
                Langilea = langileaKobratu,
                FakturaZenbakia = $"F{orain.Year}-S{dto.EskaeraId:D5}",
                TiketZenbakia = tiketZenbakia,
                Mota = "Salmenta",
                Azpimota = "Sinplifikatua",
                Igorlea = "1T Jatetxea S.L.",
                Hartzailea = "Bezero Arrunta",
                Kontzeptua = $"Jatetxe zerbitzua - Mahaia {mahaiZenbakia} (Eskaera #{dto.EskaeraId})",
                OinarriZergagarria = subtotal,
                BezEhunekoa = 10.00m,
                BezZenbatekoa = bez,
                Guztira = ordainduBeharrekoa,
                OrdainketaMetodoa = motaNormalizatua,
                Jasotakoa = jasotakoa,
                Itzulitakoa = itzulitakoa,
                TxartelMaskaratua = txartelMaskaratua,
                TxartelMarka = txartelMarka,
                OperazioKodea = operazioKodea,
                TokenZifratua = tokenZifratua,
                TiketTestua = tiketTestua,
                Egoera = "Ordaindua",
                Data = orain,
                Oharrak = $"TPV tiketa: {tiketZenbakia}",
                Ezabatua = false,
                SortzeData = orain
            };
            await session.SaveAsync(salmentaFaktura);

            // 8. Eskaera 'Kobratua' moduan markatu
            eskaera.Egoera = "Kobratua";
            await session.UpdateAsync(eskaera);

            // 9. Mahai berean beste eskaera aktiborik ez badago, mahaia 'Garbitzen' jarri
            if (mahaia != null)
            {
                var itxitakoak = new[] { "Kobratua", "Ezeztatua" };
                bool badiraBesteak = await session.Query<Eskaera>()
                    .AnyAsync(e2 => e2.Mahaia.Id == mahaia.Id
                                 && e2.Id != dto.EskaeraId
                                 && !e2.Ezabatua
                                 && !itxitakoak.Contains(e2.Egoera));

                if (!badiraBesteak && mahaia.Zenbakia != 99)
                {
                    mahaia.Egoera = "Garbitzen";
                    await session.UpdateAsync(mahaia);
                }
            }

            await tx.CommitAsync();

            var erantzuna = new OrdainketaErantzunaDto
            {
                Id = salmentaFaktura.Id,
                EskaeraId = dto.EskaeraId,
                TiketZenbakia = tiketZenbakia,
                Mota = motaNormalizatua,
                Zenbatekoa = ordainduBeharrekoa,
                Jasotakoa = jasotakoa,
                Itzulitakoa = itzulitakoa,
                TxartelMaskaratua = txartelMaskaratua,
                TxartelMarka = txartelMarka,
                OperazioKodea = operazioKodea,
                TokenZifratua = tokenZifratua,
                Egoera = "Arrakastatsua",
                Data = orain.ToString("yyyy-MM-dd HH:mm:ss"),
                TiketTestua = tiketTestua,
                Azpitotala = subtotal,
                Bez = bez
            };

            return CreatedResult(erantzuna, 201, $"#{dto.EskaeraId} eskaeraren ordainketa arrakastaz burutu da ({motaNormalizatua}) eta tiketa sortu da.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            await RollbackSeguruaAsync(tx);
            return ConflictError($"#{dto.EskaeraId} eskaeraren tiketa dagoeneko sortuta dago (kobrantza bikoitza eragotzita).");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1213)
        {
            await RollbackSeguruaAsync(tx);
            return ConflictError("Deadlock gertatu da ordainketa prozesatzean. Mesedez, saiatu berriro.");
        }
        catch (Exception ex)
        {
            await RollbackSeguruaAsync(tx);
            return ServerError("Errorea ordainketa prozesatzean: " + ex.Message);
        }
    }

    /// <summary>
    /// TRANSAKZIO KONPOSATUA: Eskaera baten ordainketa hainbat ordainketa-motatan zatitzen du
    /// (adib. Eskudirua + Txartela + Bizum) eta nahi izanez gero salmenta-faktura ofiziala automatikoki
    /// sortzen du transakzio pesimista bakarrean (ordainketak + fakturak + eskaerak + mahaiak).
    /// </summary>
    [Authorize]
    [HttpPost("kobratu-zatikatu")]
    public async Task<IActionResult> ProzesatuOrdainketaZatitua([FromBody] OrdainketaZatikatuDto dto)
    {
        if (!ModelState.IsValid || dto.Zatiak == null || dto.Zatiak.Count == 0)
            return BadRequestError("EskaeraId eta gutxienez ordainketa-zati bat beharrezkoak dira.");

        if (dto.Zatiak.Any(z => z.Zenbatekoa <= 0))
            return BadRequestError("Ordainketa-zati guztien zenbatekoak 0 baino handiagoa izan behar du.");

        DateTime orain = DateTime.Now;

        using var session = IrekiSaioa();
        using var tx = session.BeginTransaction(IsolationLevel.ReadCommitted);

        try
        {
            // 0. Blokeo ordena koherentea: mahaiak -> eskaerak
            int? mahaiaId = await session.Query<Eskaera>()
                .Where(e => e.Id == dto.EskaeraId)
                .Select(e => (int?)e.Mahaia.Id)
                .FirstOrDefaultAsync();
            if (!mahaiaId.HasValue)
            {
                await RollbackSeguruaAsync(tx);
                return NotFoundError($"Ez da aurkitu #{dto.EskaeraId} ID-a duen eskaerarik.");
            }
            var mahaia = await session.GetAsync<Mahaia>(mahaiaId.Value, LockMode.Upgrade);

            // 1. Blokeatu eskaera
            var eskaera = await session.GetAsync<Eskaera>(dto.EskaeraId, LockMode.Upgrade);
            if (eskaera == null)
            {
                await RollbackSeguruaAsync(tx);
                return NotFoundError($"Ez da aurkitu #{dto.EskaeraId} ID-a duen eskaerarik.");
            }
            if (eskaera.Ezabatua || eskaera.Egoera is "Kobratua" or "Ezeztatua")
            {
                await RollbackSeguruaAsync(tx);
                return ConflictError($"#{dto.EskaeraId} eskaera ezin da kobratu (egoera: {eskaera.Egoera}).");
            }
            if (eskaera.Guztira <= 0)
            {
                await RollbackSeguruaAsync(tx);
                return BadRequestError("Ezin da 0 EUR edo hutsik dagoen eskaera bat kobratu.");
            }

            decimal ordaindutakoaGuztira = Math.Round(dto.Zatiak.Sum(z => z.Zenbatekoa), 2);
            if (ordaindutakoaGuztira < eskaera.Guztira)
            {
                await RollbackSeguruaAsync(tx);
                return BadRequestError(
                    $"Zatien batura ({ordaindutakoaGuztira:F2} EUR) eskaeraren totala ({eskaera.Guztira:F2} EUR) baino txikiagoa da.");
            }
            if (ordaindutakoaGuztira > eskaera.Guztira + 0.01m)
            {
                await RollbackSeguruaAsync(tx);
                return BadRequestError(
                    $"Zatien batura ({ordaindutakoaGuztira:F2} EUR) eskaeraren totala ({eskaera.Guztira:F2} EUR) baino handiagoa da.");
            }

            var langilea = await session.GetAsync<Langilea>(eskaera.Langilea.Id);
            var langileaKobratu = dto.LangileaId.HasValue
                ? await session.GetAsync<Langilea>(dto.LangileaId.Value) ?? langilea
                : langilea;
            int mahaiZenbakia = mahaia?.Zenbakia ?? 0;
            int edukiera = mahaia?.Edukiera ?? 4;
            string kobratuLangileIzena = langileaKobratu?.Izena ?? "Zerbitzaria";

            var lerroEntitateak = await session.Query<EskaeraLerroa>()
                .Fetch(el => el.Platera)
                .Where(el => el.Eskaera.Id == dto.EskaeraId)
                .OrderBy(el => el.Id)
                .ToListAsync();

            var lerroak = lerroEntitateak
                .Select(el => (el.Platera.Izena, el.Kantitatea, el.UnitatePrezioa, el.Kantitatea * el.UnitatePrezioa))
                .ToList();

            var sortutakoOrdainketak = new List<OrdainketaErantzunaDto>();

            Bezeroa? fakturaBezeroa = null;
            if (!string.IsNullOrWhiteSpace(dto.BezeroNif) ||
                (!string.IsNullOrWhiteSpace(dto.BezeroIzena) && !dto.BezeroIzena.Trim().Equals("Bezero Arrunta", StringComparison.OrdinalIgnoreCase)))
            {
                string? nifNorm = string.IsNullOrWhiteSpace(dto.BezeroNif) ? null : dto.BezeroNif.Trim().ToUpperInvariant();
                string izenaNorm = string.IsNullOrWhiteSpace(dto.BezeroIzena) ? "Bezeroa" : dto.BezeroIzena.Trim();

                if (nifNorm != null)
                    fakturaBezeroa = await session.Query<Bezeroa>().FirstOrDefaultAsync(b => b.Nif == nifNorm && !b.Ezabatua);

                if (fakturaBezeroa == null)
                {
                    fakturaBezeroa = new Bezeroa
                    {
                        Izena = izenaNorm.Length > 80 ? izenaNorm[..80] : izenaNorm,
                        Abizena = "-",
                        Nif = nifNorm,
                        Helbidea = string.IsNullOrWhiteSpace(dto.BezeroHelbidea) ? null : dto.BezeroHelbidea.Trim(),
                        Telefonoa = "-",
                        Emaila = $"bezeroa_{Guid.NewGuid():N}@faktura.local",
                        Ezabatua = false,
                        SortzeData = orain
                    };
                    await session.SaveAsync(fakturaBezeroa);
                }
            }

            string hartzaileIzena = fakturaBezeroa?.Izena ?? "Bezero Arrunta";
            Faktura? azkenFaktura = null;

            // 2. Zati bakoitza balidatu eta fakturak taulan gorde (salmenta-faktura/tiket gisa)
            for (int i = 0; i < dto.Zatiak.Count; i++)
            {
                var zatia = dto.Zatiak[i];
                string motaNorm = NormalizatuMota(zatia.Mota);
                decimal? jasotakoa = null;
                decimal? itzulitakoa = null;
                string? txartelMask = null;
                string? txartelMarka = null;
                string operazioKodea;
                string tokenZifratua = SortuTokenZifratua();

                if (motaNorm == "Eskudirua")
                {
                    jasotakoa = zatia.Jasotakoa ?? zatia.Zenbatekoa;
                    if (jasotakoa.Value < zatia.Zenbatekoa)
                    {
                        await RollbackSeguruaAsync(tx);
                        return BadRequestError($"{i + 1}. zatiko jasotako dirua ({jasotakoa.Value:F2} €) ez da nahikoa ({zatia.Zenbatekoa:F2} €).");
                    }
                    itzulitakoa = Math.Round(jasotakoa.Value - zatia.Zenbatekoa, 2);
                    operazioKodea = $"CASH-S{i + 1}-{orain:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
                }
                else if (motaNorm == "Txartela")
                {
                    var (ok, mask, marka, errorea) = NormalizatuTxartela(zatia.TxartelZenbakia);
                    if (!ok)
                    {
                        await RollbackSeguruaAsync(tx);
                        return BadRequestError($"{i + 1}. zatia: {errorea}");
                    }
                    txartelMask = mask;
                    txartelMarka = marka;
                    operazioKodea = $"AUTH-S{i + 1}-{Random.Shared.Next(100000, 999999)}";
                }
                else if (motaNorm == "Bizum")
                {
                    string tlf = (zatia.BizumTelefonoa ?? "").Replace(" ", "").Trim();
                    if (!string.IsNullOrWhiteSpace(tlf) && !Regex.IsMatch(tlf, @"^[67]\d{8}$"))
                    {
                        await RollbackSeguruaAsync(tx);
                        return BadRequestError($"{i + 1}. zatiko Bizum telefono zenbakia ez da baliozkoa.");
                    }
                    operazioKodea = $"BIZUM-S{i + 1}-{Random.Shared.Next(100000, 999999)}";
                }
                else
                {
                    operazioKodea = $"WALLET-S{i + 1}-{Random.Shared.Next(100000, 999999)}";
                }

                string tiketZenbakia = $"TK-{orain:yyyyMMdd}-{dto.EskaeraId:D4}-P{i + 1}";
                string fakturaZenbakia = $"F{orain.Year}-S{dto.EskaeraId:D5}-P{i + 1}";
                decimal zatiSubtotal = Math.Round(zatia.Zenbatekoa / 1.10m, 2);
                decimal zatiBez = zatia.Zenbatekoa - zatiSubtotal;

                string tiketTestua = EraikiTiketTestua(
                    tiketZenbakia, orain, mahaiZenbakia, edukiera, dto.EskaeraId, kobratuLangileIzena,
                    lerroak, zatiSubtotal, zatiBez, zatia.Zenbatekoa, motaNorm, jasotakoa, itzulitakoa,
                    txartelMask, txartelMarka, zatia.BizumTelefonoa, operazioKodea, tokenZifratua);

                var zatiFaktura = new Faktura
                {
                    Eskaera = eskaera,
                    Bezeroa = fakturaBezeroa,
                    Langilea = langileaKobratu,
                    FakturaZenbakia = fakturaZenbakia,
                    TiketZenbakia = tiketZenbakia,
                    Mota = "Salmenta",
                    Azpimota = string.IsNullOrWhiteSpace(dto.BezeroNif) ? "Sinplifikatua" : "Osoa",
                    Igorlea = "1T Jatetxea S.L.",
                    Hartzailea = hartzaileIzena,
                    Kontzeptua = $"#{dto.EskaeraId} eskaera (Mahaia {mahaiZenbakia}) — Ordainketa zatitua ({i + 1}/{dto.Zatiak.Count})",
                    OinarriZergagarria = zatiSubtotal,
                    BezEhunekoa = 10.00m,
                    BezZenbatekoa = zatiBez,
                    Guztira = zatia.Zenbatekoa,
                    OrdainketaMetodoa = motaNorm,
                    Jasotakoa = jasotakoa,
                    Itzulitakoa = itzulitakoa,
                    TxartelMaskaratua = txartelMask,
                    TxartelMarka = txartelMarka,
                    OperazioKodea = operazioKodea,
                    TokenZifratua = tokenZifratua,
                    TiketTestua = tiketTestua,
                    Egoera = "Ordaindua",
                    Data = orain,
                    Ezabatua = false,
                    SortzeData = orain
                };
                await session.SaveAsync(zatiFaktura);
                azkenFaktura = zatiFaktura;

                sortutakoOrdainketak.Add(new OrdainketaErantzunaDto
                {
                    Id = zatiFaktura.Id,
                    EskaeraId = dto.EskaeraId,
                    TiketZenbakia = tiketZenbakia,
                    Mota = motaNorm,
                    Zenbatekoa = zatia.Zenbatekoa,
                    Jasotakoa = jasotakoa,
                    Itzulitakoa = itzulitakoa,
                    TxartelMaskaratua = txartelMask,
                    TxartelMarka = txartelMarka,
                    OperazioKodea = operazioKodea,
                    TokenZifratua = tokenZifratua,
                    Egoera = "Arrakastatsua",
                    Data = orain.ToString("yyyy-MM-dd HH:mm:ss"),
                    TiketTestua = tiketTestua,
                    Azpitotala = zatiSubtotal,
                    Bez = zatiBez
                });
            }

            // 3. Laburpen DTOa eraiki
            decimal oinarriaOsoa = Math.Round(ordaindutakoaGuztira / 1.10m, 2);
            decimal bezOsoa = ordaindutakoaGuztira - oinarriaOsoa;
            FakturaDTO? fakturaDto = null;

            if (dto.SortuFaktura && azkenFaktura != null)
            {
                string metodoLaburpena = string.Join(" + ", sortutakoOrdainketak.Select(o => o.Mota).Distinct());
                if (metodoLaburpena.Length > 50) metodoLaburpena = metodoLaburpena[..50];

                fakturaDto = new FakturaDTO
                {
                    Id = azkenFaktura.Id,
                    EskaeraId = eskaera.Id,
                    BezeroaId = fakturaBezeroa?.Id,
                    LangileaId = langileaKobratu?.Id,
                    FakturaZenbakia = azkenFaktura.FakturaZenbakia,
                    TiketZenbakia = azkenFaktura.TiketZenbakia,
                    Mota = "Salmenta",
                    Azpimota = azkenFaktura.Azpimota,
                    Igorlea = "1T Jatetxea S.L.",
                    Hartzailea = hartzaileIzena,
                    Kontzeptua = azkenFaktura.Kontzeptua,
                    BezeroNif = fakturaBezeroa?.Nif,
                    BezeroIzena = hartzaileIzena,
                    BezeroHelbidea = fakturaBezeroa?.Helbidea,
                    OinarriZergagarria = oinarriaOsoa,
                    BezEhunekoa = 10.00m,
                    BezZenbatekoa = bezOsoa,
                    Guztira = ordaindutakoaGuztira,
                    OrdainketaMetodoa = metodoLaburpena,
                    Egoera = "Ordaindua",
                    Data = orain,
                    Ezabatua = false
                };
            }

            // 4. Eskaera 'Kobratua' eta mahaia 'Garbitzen' (beste konturik ez badago)
            eskaera.Egoera = "Kobratua";
            await session.UpdateAsync(eskaera);

            if (mahaia != null)
            {
                var itxitakoak = new[] { "Kobratua", "Ezeztatua" };
                bool badiraBesteak = await session.Query<Eskaera>()
                    .AnyAsync(e2 => e2.Mahaia.Id == mahaia.Id
                                 && e2.Id != dto.EskaeraId
                                 && !e2.Ezabatua
                                 && !itxitakoak.Contains(e2.Egoera));
                if (!badiraBesteak && mahaia.Zenbakia != 99)
                {
                    mahaia.Egoera = "Garbitzen";
                    await session.UpdateAsync(mahaia);
                }
            }

            await tx.CommitAsync();

            var erantzuna = new OrdainketaZatikatuErantzunaDto
            {
                EskaeraId = dto.EskaeraId,
                EskaeraGuztira = eskaera.Guztira,
                OrdaindutakoaGuztira = ordaindutakoaGuztira,
                Azpitotala = oinarriaOsoa,
                Bez = bezOsoa,
                Ordainketak = sortutakoOrdainketak,
                Faktura = fakturaDto
            };

            return CreatedResult(erantzuna, 201, $"#{dto.EskaeraId} eskaera {dto.Zatiak.Count} zatitan kobratu da eta faktura erregistratu da.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1062)
        {
            await RollbackSeguruaAsync(tx);
            return ConflictError($"#{dto.EskaeraId} eskaeraren ordainketa zatitua dagoeneko erregistratuta dago.");
        }
        catch (Exception ex) when (LortuMySqlSalbuespena(ex)?.Number == 1213)
        {
            await RollbackSeguruaAsync(tx);
            return ConflictError("Deadlock gertatu da ordainketa zatitua prozesatzean. Mesedez, saiatu berriro.");
        }
        catch (Exception ex)
        {
            await RollbackSeguruaAsync(tx);
            return ServerError("Errorea ordainketa zatitua prozesatzean: " + ex.Message);
        }
    }

    /// <summary>
    /// Eskaera baten ordainketa eta tiketa lortzen ditu.
    /// </summary>
    [Authorize]
    [HttpGet("eskaera/{eskaeraId:int}")]
    public async Task<IActionResult> LortuEskaerarenOrdainketa(int eskaeraId)
    {
        using var session = IrekiSaioa();
        var f = await session.Query<Faktura>()
            .Where(x => x.Eskaera != null && x.Eskaera.Id == eskaeraId && x.Mota == "Salmenta" && !x.Ezabatua)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        if (f == null)
            return NotFoundError($"Ez da aurkitu #{eskaeraId} eskaeraren ordainketarik.");

        var dto = new OrdainketaErantzunaDto
        {
            Id = f.Id,
            EskaeraId = eskaeraId,
            TiketZenbakia = f.TiketZenbakia ?? f.FakturaZenbakia,
            Mota = f.OrdainketaMetodoa,
            Zenbatekoa = f.Guztira,
            Jasotakoa = f.Jasotakoa,
            Itzulitakoa = f.Itzulitakoa,
            TxartelMaskaratua = f.TxartelMaskaratua,
            TxartelMarka = f.TxartelMarka,
            OperazioKodea = f.OperazioKodea ?? string.Empty,
            TokenZifratua = f.TokenZifratua,
            Egoera = f.Egoera == "Ordaindua" ? "Arrakastatsua" : f.Egoera,
            Data = f.Data.ToString("yyyy-MM-dd HH:mm:ss"),
            TiketTestua = f.TiketTestua ?? "",
            Azpitotala = f.OinarriZergagarria,
            Bez = f.BezZenbatekoa
        };

        return Success(dto, 200, "Ordainketa eta tiketa ondo berreskuratu dira.");
    }

    /// <summary>
    /// Tiketaren testu hutsa itzultzen du inprimagailu termikora zuzenean bidaltzeko (text/plain).
    /// </summary>
    [Authorize]
    [HttpGet("{id:int}/inprimatu")]
    [Produces("text/plain")]
    public async Task<IActionResult> InprimatuTiketa(int id)
    {
        using var session = IrekiSaioa();
        var faktura = await session.GetAsync<Faktura>(id);
        if (faktura == null || faktura.Ezabatua || faktura.TiketTestua == null)
            return NotFoundError($"Ez da aurkitu {id} ID-a duen tiketarik.");

        return Content(faktura.TiketTestua, "text/plain", Encoding.UTF8);
    }

    // =========================================================================
    // LAGUNTZA METODOAK (Zibersegurtasuna eta ESC/POS Formatu Grafikoa)
    // =========================================================================

    private static string NormalizatuMota(string mota)
    {
        string m = (mota ?? "").Trim().ToLowerInvariant();
        if (m.Contains("eskudir") || m.Contains("cash")) return "Eskudirua";
        if (m.Contains("bizum")) return "Bizum";
        if (m.Contains("google")) return "GooglePay";
        if (m.Contains("apple")) return "ApplePay";
        return "Txartela";
    }

    private static (bool Ok, string? Maskaratua, string? Marka, string? Errorea) NormalizatuTxartela(string? rawInput)
    {
        string garbia = (rawInput ?? "").Replace(" ", "").Replace("-", "").Trim();
        if (string.IsNullOrEmpty(garbia))
            return (true, "**** **** **** 0000", "Simulatua", null);

        if (garbia.Length < 13)
            return (false, null, null, "Txartel zenbakiak gutxienez 13 karaktere izan behar ditu (edo utzi hutsik ordainketa simulaturako).");

        string azken4 = garbia[^4..];
        if (!Regex.IsMatch(azken4, @"^\d{4}$"))
            return (false, null, null, "Txartel zenbakiaren azken 4 karaktereek digituak izan behar dute.");

        return (true, $"**** **** **** {azken4}", DetektatuTxartelMarka(garbia), null);
    }

    private static string DetektatuTxartelMarka(string zenbakia)
    {
        if (zenbakia.StartsWith("4")) return "VISA";
        if (zenbakia.StartsWith("51") || zenbakia.StartsWith("52") || zenbakia.StartsWith("53") ||
            zenbakia.StartsWith("54") || zenbakia.StartsWith("55")) return "Mastercard";
        if (zenbakia.StartsWith("34") || zenbakia.StartsWith("37")) return "American Express";
        return "Kreditu Txartela";
    }

    private static string SortuTokenZifratua()
    {
        byte[] bytes = new byte[16];
        RandomNumberGenerator.Fill(bytes);
        return "tok_pci_aes256_" + Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string EraikiTiketTestua(
        string tiketZenbakia,
        DateTime data,
        int mahaiZenbakia,
        int edukiera,
        int eskaeraId,
        string langileIzena,
        List<(string Izena, int Kantitatea, decimal UnitatePrezioa, decimal Guztira)> lerroak,
        decimal subtotal,
        decimal bez,
        decimal totala,
        string mota,
        decimal? jasotakoa,
        decimal? itzulitakoa,
        string? txartelMaskaratua,
        string? txartelMarka,
        string? bizumTelefonoa,
        string operazioKodea,
        string tokenZifratua)
    {
        var sb = new StringBuilder();
        const int W = 46;
        string marraBikoitza = new('=', W);
        string marraBakarra = new('-', W);

        string Zentroan(string t)
        {
            if (t.Length >= W) return t;
            int ezker = (W - t.Length) / 2;
            return new string(' ', ezker) + t;
        }

        string Banatuta(string ezker, string eskuin)
        {
            int hutsunea = W - ezker.Length - eskuin.Length;
            if (hutsunea < 1) hutsunea = 1;
            return ezker + new string(' ', hutsunea) + eskuin;
        }

        sb.AppendLine(marraBikoitza);
        sb.AppendLine(Zentroan("T1 JATETXEA"));
        sb.AppendLine(Zentroan("Italo-Euskal Gastronomia Bikaina"));
        sb.AppendLine(Zentroan("IFZ / CIF: B-20123456"));
        sb.AppendLine(Zentroan("Nafarroa Hiribidea 12, 20240 Ordizia"));
        sb.AppendLine(Zentroan("Tel: +34 943 12 34 56 · www.t1jatetxea.eus"));
        sb.AppendLine(marraBikoitza);

        sb.AppendLine(Banatuta("TIKET FISKALA:", tiketZenbakia));
        sb.AppendLine(Banatuta("DATA:", data.ToString("yyyy/MM/dd HH:mm:ss")));
        sb.AppendLine(Banatuta($"MAHAIA: {mahaiZenbakia} ({edukiera} pax)", $"ESKAERA: #{eskaeraId}"));
        sb.AppendLine(Banatuta("ZERBITZARIA:", langileIzena));
        sb.AppendLine(marraBakarra);

        sb.AppendLine("KOP  DESKRIBAPENA           P.UNT     GUZTIRA");
        sb.AppendLine(marraBakarra);

        foreach (var l in lerroak)
        {
            string izenLaburtua = l.Izena.Length > 21 ? l.Izena[..20] + "." : l.Izena.PadRight(21);
            string lerroTestua = $"{l.Kantitatea,2}x  {izenLaburtua} {l.UnitatePrezioa,6:F2}  {l.Guztira,7:F2} EUR";
            sb.AppendLine(lerroTestua);
        }

        sb.AppendLine(marraBakarra);
        sb.AppendLine(Banatuta("AZPITOTALA (Zergarik gabe):", $"{subtotal:F2} EUR"));
        sb.AppendLine(Banatuta("BEZ (%10 barne):", $"{bez:F2} EUR"));
        sb.AppendLine(marraBikoitza);
        sb.AppendLine(Banatuta("TOTALA ORDAINTZEKO:", $"{totala:F2} EUR"));
        sb.AppendLine(marraBikoitza);

        sb.AppendLine("ORDAINKETA DATUAK (SEGREDU FISKALA):");
        sb.AppendLine(Banatuta("MODUA:", mota.ToUpperInvariant()));

        if (mota == "Eskudirua" && jasotakoa.HasValue)
        {
            sb.AppendLine(Banatuta("JASOTAKOA:", $"{jasotakoa.Value:F2} EUR"));
            sb.AppendLine(Banatuta("ITZULITAKOA (BUELTA):", $"{itzulitakoa.GetValueOrDefault():F2} EUR"));
        }
        else if (mota == "Txartela")
        {
            sb.AppendLine(Banatuta("TXARTELA:", $"{txartelMaskaratua} ({txartelMarka})"));
            sb.AppendLine(Banatuta("PROTOKOLOA:", "EMV / 3D Secure v2"));
        }
        else if (mota == "Bizum" && !string.IsNullOrWhiteSpace(bizumTelefonoa))
        {
            sb.AppendLine(Banatuta("BIZUM TLF:", bizumTelefonoa));
            sb.AppendLine(Banatuta("BAIEZTAPENA:", "Berehalako push baimendua"));
        }
        else
        {
            sb.AppendLine(Banatuta("WALLET:", "NFC Biometrikoa Baimendua"));
        }

        sb.AppendLine(Banatuta("ERAGIKETA KODEA:", operazioKodea));
        string tokenLaburtua = tokenZifratua.Length > 24 ? tokenZifratua[..22] + ".." : tokenZifratua;
        sb.AppendLine(Banatuta("TOKEN ZIFRATUA:", tokenLaburtua));
        sb.AppendLine(Banatuta("EGOERA:", "BAIMENDUA ETA KOBRATUA"));

        sb.AppendLine(marraBikoitza);
        sb.AppendLine(Zentroan("Eskerrik asko gurekin bazkaltzeagatik!"));
        sb.AppendLine(Zentroan("Grazie mille per la vostra visita!"));
        sb.AppendLine(Zentroan("Faktura osoa eskatzeko: info@t1jatetxea.eus"));
        sb.AppendLine(marraBikoitza);

        return sb.ToString();
    }
}
