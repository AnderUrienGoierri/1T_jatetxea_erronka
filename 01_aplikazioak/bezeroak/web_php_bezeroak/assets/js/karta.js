/**
 * JATETXEA - Karta eta Plateren Kudeaketa (karta.js)
 * PHP zerbitzariak sortutako elementuekin lan egiten du, bezeroan iragazketa azkarra eskainiz.
 */

let unekoKategoria = "Guztiak";
let unekoEdariAzpikategoria = "Guztiak";

const EDARI_KATEGORIAK = new Set([
  "Edaria",
  "Edariak",
  "Urak",
  "Freskagarriak",
  "Garagardoak",
  "Sagardoak",
  "Ardoak",
  "Kafeak",
  "Infusioak",
  "Likoreak",
  "Konbinatuak",
  "Koktailak",
]);

const ALLERGEN_ALIASES = {
  glutena: "gluten",
  gluten: "gluten",
  garia: "gluten",
  krustazeoak: "crustaceans",
  krustazeoa: "crustaceans",
  crustaceos: "crustaceans",
  crustaceans: "crustaceans",
  arrautza: "eggs",
  arrautzak: "eggs",
  huevo: "eggs",
  huevos: "eggs",
  eggs: "eggs",
  arraina: "fish",
  arrainak: "fish",
  pescado: "fish",
  fish: "fish",
  kakahueteak: "peanuts",
  kakahuetea: "peanuts",
  cacahuetes: "peanuts",
  peanuts: "peanuts",
  soja: "soy",
  soy: "soy",
  laktosa: "dairy",
  esnea: "dairy",
  esnekiak: "dairy",
  lactosa: "dairy",
  leche: "dairy",
  lacteos: "dairy",
  dairy: "dairy",
  "fruitu lehorrak": "nuts",
  "frutos secos": "nuts",
  "frutos de cascara": "nuts",
  nuts: "nuts",
  apioa: "celery",
  apio: "celery",
  celery: "celery",
  mostaza: "mustard",
  ziapea: "mustard",
  mustard: "mustard",
  sesamoa: "sesame",
  sesamo: "sesame",
  sesame: "sesame",
  sulfitoak: "sulfites",
  sulfito: "sulfites",
  sulfitos: "sulfites",
  sulfites: "sulfites",
  moluskuak: "mollusks",
  moluskua: "mollusks",
  moluscos: "mollusks",
  mollusks: "mollusks",
  lupinua: "lupin",
  lupinuak: "lupin",
  altramuces: "lupin",
  lupin: "lupin",
};

// EB 1169/2011 ikono bektorial profesionalak (SVG minimalista, emotikonorik gabe)
const ALLERGEN_SVGS = {
  gluten: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M12 21V4"/><path d="M12 6c-2.5 0-4-1.5-4-3.5 2.2 0 4 1.3 4 3.5Z"/><path d="M12 6c2.5 0 4-1.5 4-3.5-2.2 0-4 1.3-4 3.5Z"/><path d="M12 11c-2.8 0-4.5-1.6-4.5-3.8 2.5 0 4.5 1.4 4.5 3.8Z"/><path d="M12 11c2.8 0 4.5-1.6 4.5-3.8-2.5 0-4.5 1.4-4.5 3.8Z"/><path d="M12 16c-2.8 0-4.5-1.6-4.5-3.8 2.5 0 4.5 1.4 4.5 3.8Z"/><path d="M12 16c2.8 0 4.5-1.6 4.5-3.8-2.5 0-4.5 1.4-4.5 3.8Z"/></svg>`,
  crustaceans: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><ellipse cx="12" cy="14" rx="5.5" ry="4"/><path d="M7.5 11.5C5.5 9.5 5 6.5 7 5c1 1.2 1.2 2.4.5 3.8"/><path d="M16.5 11.5C18.5 9.5 19 6.5 17 5c-1 1.2-1.2 2.4-.5 3.8"/><path d="M6.5 14H3.5"/><path d="M17.5 14h3"/><path d="M7.5 17l-2.5 2"/><path d="M16.5 17l2.5 2"/><circle cx="10.2" cy="12.5" r=".6" fill="currentColor"/><circle cx="13.8" cy="12.5" r=".6" fill="currentColor"/></svg>`,
  eggs: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3.5c-3.8 0-6.8 5.2-6.8 9.8A6.8 6.8 0 0 0 12 20.5a6.8 6.8 0 0 0 6.8-7.2c0-4.6-3-9.8-6.8-9.8Z"/><path d="M9.5 14.2a2.5 2.5 0 0 0 2.5 2.5" opacity=".75"/></svg>`,
  fish: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M3 12c2.8-4.2 7.5-5.5 12-3.5l5-3v13l-5-3c-4.5 2-9.2.7-12-3.5Z"/><circle cx="8" cy="11.5" r=".9" fill="currentColor"/><path d="M12.5 9.3c-.9 1.7-.9 3.7 0 5.4"/></svg>`,
  peanuts: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M15.8 4.2a3.8 3.8 0 0 1 4 4c0 2.2-1.8 3.3-3.1 4.6-1.3 1.3-2.4 3.1-4.6 3.1a3.8 3.8 0 1 1-4-4c1.3-1.3 2.4-2.4 3.7-3.7 1.3-1.3 1.8-4 4-4Z"/><path d="M8.5 13.5l2 2"/><path d="M13.5 8.5l2 2"/></svg>`,
  soy: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M19 5c-6.5.5-12 5.5-13.5 13.5 8-1.5 13-7 13.5-13.5Z"/><circle cx="10.2" cy="14.2" r="1.4"/><circle cx="14.2" cy="10.2" r="1.4"/></svg>`,
  dairy: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M9.5 3h5"/><path d="M10 3v3.2L7.5 9.8V19a2 2 0 0 0 2 2h5a2 2 0 0 0 2-2V9.8L14 6.2V3"/><path d="M7.5 13.5h9"/></svg>`,
  nuts: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M12 4.5V2.8"/><path d="M5.5 10.5C5.5 7.2 8.4 5 12 5s6.5 2.2 6.5 5.5H5.5Z"/><path d="M6.8 10.5c0 4.8 2.2 8.3 5.2 9.8 3-1.5 5.2-5 5.2-9.8"/></svg>`,
  celery: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M10 20V9.5"/><path d="M14 20V9.5"/><path d="M10 9.5C7 9 5.5 6.8 6.5 4.5c2 .2 3.5 1.8 3.5 5Z"/><path d="M14 9.5c3-.5 4.5-2.7 3.5-5-2 .2-3.5 1.8-3.5 5Z"/><path d="M12 10V4"/><path d="M8.5 20h7"/></svg>`,
  mustard: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M10.5 3h3l.5 3.5h-4L10.5 3Z"/><rect x="7.5" y="6.5" width="9" height="14" rx="2.5"/><path d="M7.5 11.5h9"/><path d="M7.5 16h9"/></svg>`,
  sesame: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M12 4.5c-1.8 2.4-2.2 4.5 0 6.5 2.2-2 1.8-4.1 0-6.5Z"/><path d="M7 12.2c-1.8 2.4-2.2 4.5 0 6.5 2.2-2 1.8-4.1 0-6.5Z"/><path d="M17 12.2c-1.8 2.4-2.2 4.5 0 6.5 2.2-2 1.8-4.1 0-6.5Z"/></svg>`,
  sulfites: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M9 3h6"/><path d="M10 3v5.5L5.2 17.6A2.2 2.2 0 0 0 7.1 21h9.8a2.2 2.2 0 0 0 1.9-3.4L14 8.5V3"/><path d="M7.6 15.5h8.8"/></svg>`,
  mollusks: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M4 13a8 8 0 0 1 16 0c0 3.2-2.6 5.5-5.5 6.3L12 20.5l-2.5-1.2C6.6 18.5 4 16.2 4 13Z"/><path d="M12 5v15"/><path d="M8.5 6.3 11 19"/><path d="M15.5 6.3 13 19"/></svg>`,
  lupin: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="2.2"/><path d="M12 4a2.4 2.4 0 0 1 0 5.6A2.4 2.4 0 0 1 12 4Z"/><path d="M12 14.4A2.4 2.4 0 0 1 12 20a2.4 2.4 0 0 1 0-5.6Z"/><path d="M4 12a2.4 2.4 0 0 1 5.6 0A2.4 2.4 0 0 1 4 12Z"/><path d="M14.4 12A2.4 2.4 0 0 1 20 12a2.4 2.4 0 0 1-5.6 0Z"/></svg>`,
  generic: `<svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><path d="M12 8v5"/><circle cx="12" cy="16.2" r=".7" fill="currentColor"/></svg>`,
};

function normalizeAllergenKey(rawName) {
  const clean = String(rawName || "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase()
    .trim();
  return ALLERGEN_ALIASES[clean] || null;
}

function kokatuAlergenoTooltipa(etiketa) {
  const tooltip = etiketa.querySelector(".alergeno-tooltip");
  if (!tooltip) return;
  etiketa.classList.remove("tooltip-align-right", "tooltip-align-left");
  const rect = etiketa.getBoundingClientRect();
  const margin = 16;
  const tooltipWidth = 248;
  const centerX = rect.left + rect.width / 2;
  if (centerX - tooltipWidth / 2 < margin) {
    etiketa.classList.add("tooltip-align-left");
  } else if (centerX + tooltipWidth / 2 > window.innerWidth - margin) {
    etiketa.classList.add("tooltip-align-right");
  }
}

function erakutsiAlergenoIkurrak(edukiontzia) {
  if (!edukiontzia) return;
  const i18n = window.T1_I18N;
  const regText = i18n ? i18n.t("menu.allergenReg") : "EB 1169/2011 Araudia";
  const labelPrefix = i18n ? i18n.t("menu.allergensLabel") : "Alergenoak";

  edukiontzia.querySelectorAll(".plater-alergenoak").forEach((elementua) => {
    const raw = elementua.dataset.alergenoak || "";
    const izenak = raw.split(",").map((izena) => izena.trim()).filter(Boolean);
    if (!izenak.length) return;

    const zerrenda = document.createDocumentFragment();
    izenak.forEach((izena) => {
      const key = normalizeAllergenKey(izena);
      const info = key && i18n ? i18n.getAllergenInfo(key) : null;
      const localizedTitle = info ? info.name : izena;
      const localizedDesc = info ? info.desc : `${labelPrefix}: ${izena}`;
      const svgMarkup = (key && ALLERGEN_SVGS[key]) ? ALLERGEN_SVGS[key] : ALLERGEN_SVGS.generic;

      const etiketa = document.createElement("span");
      etiketa.className = `alergeno-ikurra${key ? ` alergeno-${key}` : ""}`;
      etiketa.setAttribute("role", "button");
      etiketa.setAttribute("aria-label", `${localizedTitle} — ${localizedDesc}`);
      etiketa.tabIndex = 0;

      const iconSpan = document.createElement("span");
      iconSpan.className = "alergeno-svg";
      iconSpan.setAttribute("aria-hidden", "true");
      iconSpan.innerHTML = svgMarkup;

      const tooltip = document.createElement("span");
      tooltip.className = "alergeno-tooltip";
      tooltip.setAttribute("role", "tooltip");

      const header = document.createElement("span");
      header.className = "alergeno-tooltip-header";

      const titleEl = document.createElement("strong");
      titleEl.className = "alergeno-tooltip-title";
      titleEl.textContent = localizedTitle;

      const regEl = document.createElement("span");
      regEl.className = "alergeno-tooltip-reg";
      regEl.textContent = regText;

      header.appendChild(titleEl);
      header.appendChild(regEl);

      const descEl = document.createElement("span");
      descEl.className = "alergeno-tooltip-desc";
      descEl.textContent = localizedDesc;

      tooltip.appendChild(header);
      tooltip.appendChild(descEl);

      etiketa.appendChild(iconSpan);
      etiketa.appendChild(tooltip);

      etiketa.addEventListener("mouseenter", () => kokatuAlergenoTooltipa(etiketa));
      etiketa.addEventListener("focus", () => kokatuAlergenoTooltipa(etiketa));

      zerrenda.appendChild(etiketa);
    });

    elementua.replaceChildren(zerrenda);
    elementua.classList.add("ikurrak");
    elementua.setAttribute("aria-label", labelPrefix);
  });
}

/**
 * Kategoria-iragazkien eta edarien azpikategorien gertaerak konfiguratzen ditu.
 */
function konfiguratuIragazkiak() {
  const botoiak = document.querySelectorAll(".filter-btn");
  const subBar = document.getElementById("edari-azpikategoriak");
  const subBotoiak = document.querySelectorAll(".subfilter-btn");

  if (!botoiak || botoiak.length === 0) return;

  botoiak.forEach((btn) => {
    btn.addEventListener("click", () => {
      botoiak.forEach((b) => b.classList.remove("active"));
      btn.classList.add("active");
      unekoKategoria = btn.getAttribute("data-kategoria") || "Guztiak";

      if (subBar) {
        if (unekoKategoria === "Edaria") {
          subBar.style.display = "flex";
        } else {
          subBar.style.display = "none";
          unekoEdariAzpikategoria = "Guztiak";
          subBotoiak.forEach((sb) =>
            sb.classList.toggle("active", sb.getAttribute("data-edari-kat") === "Guztiak")
          );
        }
      }
      iragaziPlaterak();
    });
  });

  subBotoiak.forEach((sbtn) => {
    sbtn.addEventListener("click", () => {
      subBotoiak.forEach((sb) => sb.classList.remove("active"));
      sbtn.classList.add("active");
      unekoEdariAzpikategoria = sbtn.getAttribute("data-edari-kat") || "Guztiak";
      iragaziPlaterak();
    });
  });
}

/**
 * DOM-eko plater txartelak ezkutatu edo erakusten ditu hautatutako kategoriaren arabera.
 */
function iragaziPlaterak() {
  const txartelak = document.querySelectorAll("#platerak-zerrenda .plater-card");
  if (!txartelak || txartelak.length === 0) return;

  txartelak.forEach((card) => {
    const kategoria = card.getAttribute("data-kategoria") || "";
    let erakutsi = false;

    if (unekoKategoria === "Guztiak") {
      erakutsi = true;
    } else if (unekoKategoria === "Edaria") {
      if (unekoEdariAzpikategoria === "Guztiak") {
        erakutsi = EDARI_KATEGORIAK.has(kategoria);
      } else {
        erakutsi = kategoria === unekoEdariAzpikategoria;
      }
    } else {
      erakutsi = kategoria === unekoKategoria;
    }

    card.style.display = erakutsi ? "" : "none";
  });
}

/**
 * PHPk platerik kargatu ez balu (adibidez zerbitzariak huts egin duelako),
 * JavaScript-ek bigarren aukera bezala APIari dei diezaioke.
 */
async function egiaztatuEdoKargatuKarta() {
  const edukiontzia = document.getElementById("platerak-zerrenda");
  if (!edukiontzia) return;

  const existitzenDira = edukiontzia.querySelectorAll(".plater-card");
  if (existitzenDira.length > 0) {
    erakutsiAlergenoIkurrak(edukiontzia);
    return;
  }

  try {
    const res = await fetch(`${API_BASE}/platerak`, {
      headers: { "X-App-Id": "web_php" },
    });
    const json = await res.json();
    if (json.status === "success" && json.dataList && json.dataList.length > 0) {
      const katFallback = {
        Sarrerakoa: "sarrerakoa.jpg",
        Lehena: "lehena.jpg",
        Bigarrena: "bigarrena.jpg",
        Postrea: "postrea.jpg",
        Edaria: "ardoak.jpg",
        Urak: "urak.jpg",
        Freskagarriak: "freskagarriak.jpg",
        Garagardoak: "garagardoak.jpg",
        Sagardoak: "sagardoak.jpg",
        Ardoak: "ardoak.jpg",
        Kafeak: "kafeak.jpg",
        Infusioak: "infusioak.jpg",
        Likoreak: "likoreak.jpg",
        Konbinatuak: "konbinatuak.jpg",
        Koktailak: "koktailak.jpg",
      };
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
      edukiontzia.innerHTML = json.dataList.map((p) => {
        const prezio = Number(p.prezioa ?? p.salmentaPrezioa ?? 0).toFixed(2).replace(".", ",");
        const kategoriaRaw = String(p.kategoria ?? "");
        const kategoriaSafe = esc(kategoriaRaw);
        const idNum = Number(p.id);
        const idSafe = esc(Number.isFinite(idNum) ? Math.trunc(idNum) : 0);
        const izenaSafe = esc(p.izena ?? "");
        const deskribapenaSafe = esc(p.deskribapena ?? "");
        const alergenoakSafe = esc(p.alergenoak ?? "");
        const denboraNum = Number(p.prestatzeDenboraMin ?? 15);
        const denboraSafe = esc(Number.isFinite(denboraNum) ? Math.trunc(denboraNum) : 15);
        const fbFile = Object.prototype.hasOwnProperty.call(katFallback, kategoriaRaw)
          ? katFallback[kategoriaRaw]
          : "bigarrena.jpg";
        const fb = esc(`assets/img/kategoriak/${fbFile}`);
        return `
        <div class="plater-card" data-kategoria="${kategoriaSafe}" data-platera-id="${idSafe}">
          <div class="plater-img-wrap">
            <img src="assets/img/platerak/platera_${idSafe}.jpg"
                 alt="${izenaSafe}"
                 class="plater-img"
                 loading="lazy"
                 decoding="async"
                 onerror="this.onerror=null;this.src='${fb}';">
          </div>
          <div class="plater-body">
            <div class="plater-header">
              <h3 class="plater-izena" data-orig-name="${izenaSafe}">${izenaSafe}</h3>
              <span class="plater-prezioa">${prezio} &euro;</span>
            </div>
            <p class="plater-deskribapena" data-orig-desc="${deskribapenaSafe}">${deskribapenaSafe}</p>
            ${p.alergenoak ? `<p class="plater-alergenoak" data-alergenoak="${alergenoakSafe}"><strong>Alergenoak:</strong> ${alergenoakSafe}</p>` : ''}
            <div class="plater-meta">
              <span class="kategoria-tag" data-kat-raw="${kategoriaSafe}">${kategoriaSafe}</span>
              <span class="prestatze-denbora" data-min="${denboraSafe}">${denboraSafe} min</span>
            </div>
          </div>
        </div>
      `;
      }).join("");
      erakutsiAlergenoIkurrak(edukiontzia);
      if (window.T1_I18N) {
        window.T1_I18N.applyTranslations(window.T1_I18N.getSavedLang());
      }
      iragaziPlaterak();
    }
  } catch (e) {
    // Isilik utzi
  }
}
