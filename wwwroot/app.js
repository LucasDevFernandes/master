// Utilitario pequeno para acessar elementos sem repetir document.getElementById.
const byId = (id) => document.getElementById(id);

const form = byId("search-form");
const results = byId("results");
const statusText = byId("status");
const resultCount = byId("result-count");

const adsConfig = window.__WEBPECAS_ADS__ || {
  client: "ca-pub-3940256099942544",
  slots: {
    left1: "1111111111",
    left2: "2222222222",
    right1: "4444444444",
    right2: "5555555555",
    footer: "3333333333",
    infeed: "6666666666"
  }
};

// Botao de exemplo para acelerar teste manual do MVP.
byId("example-controller").addEventListener("click", () => {
  fillForm({
    pieceName: "controlador",
    voltage: "48V",
    power: "1000W",
    connectorType: "xt60",
    vehicleType: "bike",
    maxPrice: "600"
  });
});

// Segundo exemplo para mostrar outro cenario de uso.
byId("example-battery").addEventListener("click", () => {
  fillForm({
    pieceName: "bateria",
    voltage: "48V",
    power: "960W",
    connectorType: "xt60",
    vehicleType: "bike",
    maxPrice: "2000"
  });
});

// Evento principal: envia filtros para a API e desenha as ofertas retornadas.
form.addEventListener("submit", async (event) => {
  event.preventDefault();

  const payload = readForm();

  // Peca e o unico campo obrigatorio: sem ela a busca nao tem sentido.
  if (!payload.pieceName) {
    setStatus("Informe o nome da peca para buscar.");
    form.elements.namedItem("pieceName").focus();
    return;
  }

  try {
    setStatus("Buscando ofertas...");
    renderLoading();

    const response = await fetch("/api/parts/search", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });

    if (!response.ok) {
      throw new Error("A API retornou erro na busca");
    }

    const offers = await response.json();
    renderResults(offers);
    updateResultCount(offers.length);

    if (offers.length === 0) {
      setStatus("Nenhuma oferta compativel encontrada com os filtros atuais.");
    } else {
      setStatus(`${offers.length} oferta(s) encontrada(s).`);
    }
  } catch (error) {
    setStatus(`Erro: ${error.message}`);
  }
});

initAdSenseSlots();

function fillForm(values) {
  for (const [key, value] of Object.entries(values)) {
    const field = form.elements.namedItem(key);
    if (field) {
      field.value = value;
    }
  }
}

function readForm() {
  // Convertendo os inputs para formato esperado pelo backend.
  const formData = new FormData(form);
  const maxPriceRaw = formData.get("maxPrice");

  return {
    pieceName: toOptionalString(formData.get("pieceName")),
    voltage: toOptionalString(formData.get("voltage")),
    power: toOptionalString(formData.get("power")),
    connectorType: toOptionalString(formData.get("connectorType")),
    vehicleType: toOptionalString(formData.get("vehicleType")),
    maxPrice: maxPriceRaw ? Number(maxPriceRaw) : null
  };
}

function vehicleEmoji(type) {
  const map = { bike: "🚲", moto: "🏍️", patinete: "🛴" };
  return map[(type || "").toLowerCase()] || "🔧";
}

function renderStars(rep) {
  const full = Math.round(Math.max(0, Math.min(5, rep)));
  return "★".repeat(full) + "☆".repeat(5 - full);
}

function renderResults(offers) {
  results.innerHTML = "";

  for (let i = 0; i < offers.length; i += 1) {
    const item = offers[i];
    const card = document.createElement("article");
    const formattedPrice = Number(item.offer.price).toFixed(2);
    const emoji = vehicleEmoji(item.offer.vehicleType);
    const stars = renderStars(item.offer.sellerReputation);

    card.innerHTML = `
      <div class="offer-title-row">
        <h3>${item.offer.name}</h3>
        <span class="price-pill">R$&nbsp;${formattedPrice}</span>
      </div>
      <div class="offer-tags">
        <span class="tag">&#9889; ${item.offer.voltage}</span>
        <span class="tag">&#9889; ${item.offer.power}</span>
        <span class="tag">&#128268; ${item.offer.connectorType}</span>
        <span class="tag tag-vehicle">${emoji} ${item.offer.vehicleType}</span>
      </div>
      <div class="offer-meta-row">
        <span><span class="stars">${stars}</span> ${item.offer.sellerReputation.toFixed(1)}</span>
        <span>&#128230; ${item.offer.deliveryDays} dia(s)</span>
      </div>
      <div class="score-row">
        <span class="score">Score ${item.score}</span>
        <a class="offer-link" href="${item.offer.sourceUrl}" target="_blank" rel="noopener noreferrer">Ver na loja &#8594;</a>
      </div>
    `;

    results.appendChild(card);

    // Insere publicidade in-feed de forma espaçada para não atrapalhar a leitura.
    if ((i + 1) % 4 === 0 && i < offers.length - 1) {
      results.appendChild(createInFeedAdSlot());
    }
  }

  initAdSenseSlots(results);
}

function createInFeedAdSlot() {
  const ad = document.createElement("div");
  ad.className = "ad-infeed";
  ad.setAttribute("role", "complementary");
  ad.setAttribute("aria-label", "Publicidade entre resultados");

  const adTag = document.createElement("ins");
  adTag.className = "adsbygoogle";
  adTag.style.display = "block";
  adTag.setAttribute("data-ad-client", adsConfig.client);
  adTag.setAttribute("data-ad-slot", adsConfig.slots.infeed);
  adTag.setAttribute("data-ad-format", "auto");
  adTag.setAttribute("data-full-width-responsive", "true");

  ad.appendChild(adTag);
  return ad;
}

function initAdSenseSlots(scope = document) {
  hydrateAdSlotAttributes(scope);

  const adNodes = scope.querySelectorAll("ins.adsbygoogle");
  if (adNodes.length === 0) {
    return;
  }

  for (const adNode of adNodes) {
    // Evita reinicializar anúncio já processado pelo script do AdSense.
    if (adNode.getAttribute("data-adsbygoogle-status")) {
      continue;
    }

    try {
      (window.adsbygoogle = window.adsbygoogle || []).push({});
    } catch (error) {
      // Falha de render do AdSense não deve quebrar a busca principal.
      console.warn("Falha ao inicializar slot de anuncio", error);
    }
  }
}

function hydrateAdSlotAttributes(scope = document) {
  const map = {
    "left-1": adsConfig.slots.left1,
    "left-2": adsConfig.slots.left2,
    "right-1": adsConfig.slots.right1,
    "right-2": adsConfig.slots.right2,
    "footer-1": adsConfig.slots.footer
  };

  const containers = scope.querySelectorAll(".ad-slot[data-ad-slot]");
  for (const container of containers) {
    const key = container.getAttribute("data-ad-slot");
    const adNode = container.querySelector("ins.adsbygoogle");
    if (!key || !adNode || !map[key]) {
      continue;
    }

    adNode.setAttribute("data-ad-client", adsConfig.client);
    adNode.setAttribute("data-ad-slot", map[key]);
  }
}

function renderLoading() {
  results.innerHTML = "";

  for (let i = 0; i < 3; i += 1) {
    const sk = document.createElement("div");
    sk.className = "skeleton";
    results.appendChild(sk);
  }
}

function updateResultCount(count) {
  const label = count === 1 ? "oferta" : "ofertas";
  resultCount.textContent = `${count} ${label}`;
}

function setStatus(message) {
  statusText.textContent = message;
}

function toOptionalString(value) {
  if (value === null) {
    return null;
  }

  const text = String(value).trim();
  return text === "" ? null : text;
}
