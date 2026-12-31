/**
 * JATETXEA - Bezeroen Iritzien Bezero-mailako Fallback-a (iritziak.js)
 * PHP zerbitzari-mailako errenderizazioak (SSR) APIra iritsi ezin izan badu,
 * nabigatzaileak zuzenean kargatzen ditu iritziak eta estatistikak API-tik.
 */

async function egiaztatuEdoKargatuIritziak() {
  const zerrenda = document.getElementById("iritziak-zerrenda");
  const estatistikakKaxa = document.getElementById("balorazio-estatistikak");
  if (!zerrenda) return;

  // PHPk dagoeneko iritziak errenderizatu baditu, ez da beharrezkoa berriro kargatzea
  if (zerrenda.querySelectorAll(".iritzi-txartela").length > 0) {
    return;
  }

  const esc = (balioa) => {
    const testua = balioa == null ? "" : String(balioa);
    const base =
      typeof eskapatuHtml === "function"
        ? eskapatuHtml(testua)
        : testua
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;");
    return base.replace(/"/g, "&quot;").replace(/'/g, "&#039;");
  };

  try {
    const [resIritziak, resEstatistikak] = await Promise.all([
      fetch(`${API_BASE}/iritziak`, {
        mode: "cors",
        headers: { "X-App-Id": "web_php" },
      }),
      fetch(`${API_BASE}/iritziak/estatistikak`, {
        mode: "cors",
        headers: { "X-App-Id": "web_php" },
      }),
    ]);

    if (!resIritziak.ok) return;
    const jsonIritziak = await resIritziak.json();
    const iritziak =
      jsonIritziak && jsonIritziak.status === "success" && Array.isArray(jsonIritziak.dataList)
        ? jsonIritziak.dataList
        : [];

    let est = null;
    if (resEstatistikak.ok) {
      const jsonEst = await resEstatistikak.json();
      if (jsonEst && jsonEst.status === "success" && jsonEst.data) {
        est = jsonEst.data;
      }
    }

    if (iritziak.length === 0 && (!est || Number(est.guztiraIritziak || 0) === 0)) {
      return;
    }

    // 1. Eguneratu izenburua: "Azken Iritziak (N)"
    const titulua = document.querySelector(".azken-iritziak-titulua");
    if (titulua) {
      titulua.textContent = `Azken Iritziak (${iritziak.length})`;
    }

    // 2. Renderizatu iritzi-txartelak
    if (iritziak.length > 0) {
      zerrenda.innerHTML = iritziak
        .map((i) => {
          const bezeroa = esc(i.bezeroIzena || "Bezeroa");
          const dataIritzi = esc(String(i.sortzeData || "").slice(0, 10));
          const puntuak = Math.max(0, Math.min(5, parseInt(i.balorazioa ?? 5, 10) || 0));
          const testua = esc(i.testua || "");
          const egiaztatua = Boolean(i.tiketZenbakia || i.egiaztatua);
          let izarrakHtml = "";
          for (let x = 1; x <= 5; x++) {
            izarrakHtml += x <= puntuak ? "★" : "☆";
          }
          return `
            <div class="iritzi-txartela">
              <div class="iritzi-goiburua">
                <strong class="iritzi-egilea">
                  ${bezeroa}
                  ${egiaztatua ? '<span style="font-size:0.75em;color:#2D9D5B;margin-left:6px;">✓ Egiaztatua</span>' : ""}
                </strong>
                <span class="iritzi-data">${dataIritzi}</span>
              </div>
              <div class="iritzi-izarrak">${izarrakHtml}</div>
              ${testua ? `<p class="iritzi-testua">${testua}</p>` : ""}
            </div>
          `;
        })
        .join("");
    }

    // 3. Eguneratu estatistikak (ezkerreko kaxa)
    if (estatistikakKaxa) {
      const guztira = est ? Number(est.guztiraIritziak ?? iritziak.length) : iritziak.length;
      const mediaNum = est
        ? Number(est.batazBestekoBalorazioa ?? 0)
        : iritziak.reduce((acc, cur) => acc + (Number(cur.balorazioa) || 0), 0) /
          Math.max(1, iritziak.length);
      const mediaStr = mediaNum.toFixed(1);
      const borobildua = Math.round(mediaNum);

      let mediaIzarrak = "";
      for (let x = 1; x <= 5; x++) {
        mediaIzarrak += x <= borobildua ? "★" : "☆";
      }

      const mailak = [
        [5, Number(est?.bostIzarrak ?? iritziak.filter((i) => Number(i.balorazioa) === 5).length)],
        [4, Number(est?.lauIzarrak ?? iritziak.filter((i) => Number(i.balorazioa) === 4).length)],
        [3, Number(est?.hiruIzarrak ?? iritziak.filter((i) => Number(i.balorazioa) === 3).length)],
        [2, Number(est?.biIzarrak ?? iritziak.filter((i) => Number(i.balorazioa) === 2).length)],
        [1, Number(est?.izarBat ?? iritziak.filter((i) => Number(i.balorazioa) === 1).length)],
        [0, Number(est?.zeroIzar ?? iritziak.filter((i) => Number(i.balorazioa) === 0).length)],
      ];

      const lerroakHtml = mailak
        .map(([izar, kop]) => {
          const pct = guztira > 0 ? Math.round((kop / guztira) * 100) : 0;
          return `
            <div class="distribuzio-lerroa">
              <span class="distribuzio-izarrak">${izar} ★</span>
              <div class="barra-hutsik">
                <div class="barra-beteta" style="width: ${pct}%;"></div>
              </div>
              <span class="lerro-kopurua">${kop}</span>
            </div>
          `;
        })
        .join("");

      estatistikakKaxa.innerHTML = `
        <div class="estatistika-puntuazioa">${mediaStr}</div>
        <div class="estatistika-izarrak">${mediaIzarrak}</div>
        <div class="estatistika-guztira">${guztira} bezeroren balorazioak</div>
        <div class="izar-distribuzioa">${lerroakHtml}</div>
      `;
    }
  } catch (e) {
    // Isilik utzi: PHPk errenderizatutakoa mantentzen da
  }
}
