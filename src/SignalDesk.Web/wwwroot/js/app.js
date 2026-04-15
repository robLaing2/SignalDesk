const api = "/api/widgets";

/** Avoid stale widget lists after POST (browser HTTP cache). */
const fetchJson = (url, options = {}) =>
  fetch(url, { cache: "no-store", ...options });

function el(id) {
  return document.getElementById(id);
}

function buildPriceConfigJson(symbolText) {
  const raw = symbolText.trim();
  const symbol =
    raw.split(/[,\s]+/).map((s) => s.trim()).find(Boolean) || "";
  return JSON.stringify({ symbol: symbol.toUpperCase() });
}

function buildEconomicConfigJson(seriesText) {
  const raw = seriesText.trim();
  const seriesId =
    raw.split(/[,\s]+/).map((s) => s.trim()).find(Boolean) || "";
  return JSON.stringify({ seriesId: seriesId.toUpperCase(), limit: 24 });
}

function syncTypeFields() {
  const type = el("widget-type").value;
  const priceField = el("price-field");
  const economicField = el("economic-field");
  const isPrice = type === "price";
  priceField.classList.toggle("hidden", !isPrice);
  economicField.classList.toggle("hidden", isPrice);
}

function widgetLabel(w) {
  try {
    const c = JSON.parse(w.configurationJson || "{}");
    if (c.symbol) return String(c.symbol).toUpperCase();
    if (c.seriesId) return String(c.seriesId).toUpperCase();
  } catch {
    /* ignore */
  }
  return String(w.type);
}

async function loadWidgets() {
  const list = el("widget-list");
  const status = el("list-status");
  status.textContent = "Loading…";
  list.innerHTML = "";

  try {
    const res = await fetchJson(api);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const widgets = await res.json();
    status.textContent =
      widgets.length === 0 ? "No widgets yet. Add one above." : "";

    widgets.forEach((w) => {
      const li = document.createElement("li");
      li.className = "widget-item";
      li.dataset.id = w.id;
      li.innerHTML = `
        <div class="widget-head">
          <div>
            <div class="widget-title"></div>
            <div class="widget-meta"></div>
          </div>
          <div class="widget-actions">
            <button type="button" class="btn-ghost btn-load">Load data</button>
            <button type="button" class="btn-danger btn-delete">Remove</button>
          </div>
        </div>
        <div class="quotes" hidden></div>
      `;
      li.querySelector(".widget-title").textContent = widgetLabel(w);
      li.querySelector(".widget-meta").textContent = `${w.type} · ${w.id}`;
      li.querySelector(".btn-load").addEventListener("click", () =>
        loadWidgetData(w.id, li.querySelector(".quotes")),
      );
      li.querySelector(".btn-delete").addEventListener("click", () =>
        removeWidget(w.id),
      );
      list.appendChild(li);
    });
  } catch (e) {
    status.textContent = "";
    status.className = "msg error";
    status.textContent = e.message || "Failed to load widgets.";
  }
}

async function loadWidgetData(id, container) {
  container.hidden = false;
  container.innerHTML = '<p class="msg">Loading…</p>';
  try {
    const res = await fetchJson(`${api}/${id}/data`);
    if (res.status === 404) {
      container.innerHTML =
        '<p class="msg error">No data (widget missing or unsupported type).</p>';
      return;
    }
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      const msg =
        err.error ||
        (Array.isArray(err.errors) && err.errors[0]?.errorMessage) ||
        `HTTP ${res.status}`;
      throw new Error(msg);
    }
    const data = await res.json();
    const kind = data.kind;
    if (kind === "price") {
      const rows = (data.quotes || [])
        .map(
          (q) =>
            `<tr><td>${escapeHtml(q.symbol)}</td><td>${escapeHtml(String(q.lastPrice))}</td><td>${escapeHtml(q.currency)}</td><td>${escapeHtml(formatTime(q.asOf))}</td></tr>`,
        )
        .join("");
      container.innerHTML = `
        <p class="msg">Quote</p>
        <table>
          <thead><tr><th>Symbol</th><th>Last</th><th>Ccy</th><th>As of</th></tr></thead>
          <tbody>${rows}</tbody>
        </table>`;
      return;
    }
    if (kind === "economic") {
      const series = data.series || [];
      if (series.length === 0) {
        container.innerHTML = '<p class="msg">No observations returned.</p>';
        return;
      }
      const blocks = series
        .map((s) => {
          const rows = (s.observations || [])
            .map(
              (o) =>
                `<tr><td>${escapeHtml(o.date)}</td><td>${escapeHtml(String(o.value))}</td></tr>`,
            )
            .join("");
          return `<div class="economic-block"><p class="msg"><strong>${escapeHtml(s.seriesId)}</strong></p>
            <table><thead><tr><th>Date</th><th>Value</th></tr></thead><tbody>${rows}</tbody></table></div>`;
        })
        .join("");
      container.innerHTML = `<p class="msg">FRED series</p>${blocks}`;
      return;
    }
    container.innerHTML = `<p class="msg error">Unknown response kind: ${escapeHtml(kind)}</p>`;
  } catch (e) {
    container.innerHTML = `<p class="msg error">${escapeHtml(e.message || "Failed to load data.")}</p>`;
  }
}

function escapeHtml(s) {
  const d = document.createElement("div");
  d.textContent = s;
  return d.innerHTML;
}

function formatTime(iso) {
  if (!iso) return "—";
  try {
    return new Date(iso).toLocaleString();
  } catch {
    return String(iso);
  }
}

async function addWidget(ev) {
  ev.preventDefault();
  const msg = el("form-msg");
  msg.textContent = "";
  msg.className = "msg";

  const widgetType = el("widget-type").value;
  let configurationJson;
  if (widgetType === "price") {
    configurationJson = buildPriceConfigJson(el("symbol").value);
  } else {
    configurationJson = buildEconomicConfigJson(el("series-id").value);
  }

  try {
    const res = await fetchJson(api, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        type: widgetType,
        configurationJson,
        sortOrder: 0,
      }),
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err.error || `HTTP ${res.status}`);
    }
    msg.className = "msg";
    msg.textContent = "Widget added.";
    el("add-form").reset();
    el("widget-type").value = "price";
    el("symbol").value = "AAPL";
    el("series-id").value = "UNRATE";
    syncTypeFields();
    await loadWidgets();
  } catch (e) {
    msg.className = "msg error";
    msg.textContent = e.message || "Failed to add widget.";
  }
}

async function removeWidget(id) {
  if (!confirm("Remove this widget?")) return;
  try {
    const res = await fetchJson(`${api}/${id}`, { method: "DELETE" });
    if (!res.ok && res.status !== 204) throw new Error(`HTTP ${res.status}`);
    await loadWidgets();
  } catch (e) {
    alert(e.message || "Failed to remove.");
  }
}

el("widget-type").addEventListener("change", syncTypeFields);
el("add-form").addEventListener("submit", addWidget);
syncTypeFields();
loadWidgets();
