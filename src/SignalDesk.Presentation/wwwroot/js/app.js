const api = "/api/widgets";

/** Avoid stale widget lists after POST (browser HTTP cache). */
const fetchJson = (url, options = {}) =>
  fetch(url, { cache: "no-store", ...options });

function el(id) {
  return document.getElementById(id);
}

async function fetchWidgetList() {
  const res = await fetchJson(api);
  if (!res.ok) return [];
  return res.json();
}

async function nextSortOrder() {
  const widgets = await fetchWidgetList();
  if (widgets.length === 0) return 0;
  return Math.max(...widgets.map((w) => w.sortOrder ?? 0)) + 1;
}

/**
 * @param {HTMLElement} container
 * @param {number} mouseX
 * @param {number} mouseY
 * @param {HTMLElement} dragging
 */
function getInsertBeforeElement(container, mouseX, mouseY, dragging) {
  const items = [
    ...container.querySelectorAll(".widget-item:not(.widget-item--dragging)"),
  ];
  if (items.length === 0) return null;
  let closest = items[0];
  let minD = Infinity;
  for (const item of items) {
    const r = item.getBoundingClientRect();
    const cx = r.left + r.width / 2;
    const cy = r.top + r.height / 2;
    const d = (mouseX - cx) ** 2 + (mouseY - cy) ** 2;
    if (d < minD) {
      minD = d;
      closest = item;
    }
  }
  const r = closest.getBoundingClientRect();
  const before = mouseX < r.left + r.width / 2;
  return before ? closest : closest.nextElementSibling;
}

async function persistWidgetOrder() {
  const list = el("widget-list");
  const ids = [...list.querySelectorAll(".widget-item")].map((li) => li.dataset.id);
  if (ids.length === 0) return;
  const widgets = await fetchWidgetList();
  const byId = new Map(widgets.map((w) => [String(w.id).toLowerCase(), w]));
  const tasks = [];
  for (let i = 0; i < ids.length; i++) {
    const w = byId.get(String(ids[i]).toLowerCase());
    if (!w) continue;
    if (w.sortOrder === i) continue;
    tasks.push(
      fetchJson(`${api}/${w.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          type: w.type,
          configurationJson: w.configurationJson,
          sortOrder: i,
        }),
      }),
    );
  }
  try {
    await Promise.all(tasks);
  } catch {
    /* ignore */
  }
}

function initWidgetGridDnD() {
  const list = el("widget-list");
  list.addEventListener("dragover", (e) => {
    e.preventDefault();
    e.dataTransfer.dropEffect = "move";
    const dragging = document.querySelector(".widget-item--dragging");
    if (!dragging) return;
    const ref = getInsertBeforeElement(list, e.clientX, e.clientY, dragging);
    if (ref === null) list.appendChild(dragging);
    else list.insertBefore(dragging, ref);
  });
  list.addEventListener("drop", (e) => e.preventDefault());

  list.addEventListener("dragstart", (e) => {
    const handle = e.target.closest(".widget-drag-handle");
    if (!handle) return;
    const li = handle.closest(".widget-item");
    if (!li) return;
    e.dataTransfer.setData("text/plain", li.dataset.id);
    e.dataTransfer.effectAllowed = "move";
    li.classList.add("widget-item--dragging");
  });

  list.addEventListener("dragend", (e) => {
    const handle = e.target.closest(".widget-drag-handle");
    if (!handle) return;
    const li = handle.closest(".widget-item");
    if (!li) return;
    li.classList.remove("widget-item--dragging");
    persistWidgetOrder();
  });
}

function queuePreloadAllWidgets() {
  const list = el("widget-list");
  for (const li of list.querySelectorAll(".widget-item")) {
    const id = li.dataset.id;
    const quotes = li.querySelector(".quotes");
    if (!quotes) continue;
    quotes.hidden = false;
    quotes.innerHTML = '<p class="msg loading-pulse">Loading…</p>';
    loadWidgetData(id, quotes);
  }
}

function setLiveUi(li, active) {
  const slot = li.querySelector(".widget-live-slot");
  if (!slot) return;
  if (active) {
    slot.innerHTML =
      '<span class="widget-live-pill"><span class="widget-live-pill__dot"></span> Live</span>';
  } else {
    slot.innerHTML = "";
  }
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
  const priceField = el("symbol");
  const economicField = el("series-id");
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

function parseNum(s) {
  if (s === null || s === undefined || s === "") return null;
  const n = Number(String(s).replace(/,/g, ""));
  return Number.isFinite(n) ? n : null;
}

function formatPrice(n) {
  if (n === null || Number.isNaN(n)) return "—";
  return n.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 4,
  });
}

function formatSigned(n, digits = 2) {
  if (n === null || Number.isNaN(n)) return "—";
  const abs = Math.abs(n).toLocaleString(undefined, {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  });
  if (n > 0) return `+${abs}`;
  if (n < 0) return `−${abs}`;
  return abs;
}

function formatPct(pct) {
  if (pct === null || Number.isNaN(pct)) return "—";
  const abs = Math.abs(pct).toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
  if (pct > 0) return `+${abs}%`;
  if (pct < 0) return `−${abs}%`;
  return `${abs}%`;
}

/** @returns {"up"|"down"|"flat"} */
function dirFromDelta(delta) {
  if (delta === null || Number.isNaN(delta)) return "flat";
  if (delta > 0) return "up";
  if (delta < 0) return "down";
  return "flat";
}

function deltaClass(dir) {
  if (dir === "up") return "quote-delta--up";
  if (dir === "down") return "quote-delta--down";
  return "quote-delta--flat";
}

/**
 * @param {number[]} values oldest → newest
 * @param {boolean} [positiveOverride]
 * @returns {SVGSVGElement|null}
 */
function createSparklineSvg(values, positiveOverride) {
  if (!values || values.length < 2) return null;
  const nums = values.map((v) => Number(v));
  if (nums.some((n) => !Number.isFinite(n))) return null;
  const first = nums[0];
  const last = nums[nums.length - 1];
  const positive =
    positiveOverride !== undefined ? positiveOverride : last >= first;
  const min = Math.min(...nums);
  const max = Math.max(...nums);
  const pad =
    max === min ? Math.max(Math.abs(max) * 0.01, 0.01) : (max - min) * 0.08;
  const lo = min - pad;
  const hi = max + pad;
  const range = hi - lo || 1;
  const W = 100;
  const H = 52;
  const n = nums.length;
  const pts = nums
    .map((v, i) => {
      const x = n === 1 ? 0 : (i / (n - 1)) * W;
      const y = H - ((v - lo) / range) * H;
      return `${x.toFixed(2)},${y.toFixed(2)}`;
    })
    .join(" ");

  const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
  svg.setAttribute("viewBox", `0 0 ${W} ${H}`);
  svg.setAttribute("class", `widget-sparkline ${positive ? "widget-sparkline--up" : "widget-sparkline--down"}`);
  svg.setAttribute("preserveAspectRatio", "none");
  svg.setAttribute("aria-hidden", "true");

  const poly = document.createElementNS("http://www.w3.org/2000/svg", "polyline");
  poly.setAttribute("fill", "none");
  poly.setAttribute("stroke", "currentColor");
  poly.setAttribute("stroke-width", "1.25");
  poly.setAttribute("vector-effect", "non-scaling-stroke");
  poly.setAttribute("points", pts);
  svg.appendChild(poly);
  return svg;
}

/**
 * @param {Array<{ close?: unknown, asOf?: unknown }>} history
 */
function wrapSparklineFromPriceHistory(history) {
  if (!history || history.length < 2) return null;
  const closes = history
    .map((h) => parseNum(h.close))
    .filter((v) => v !== null && !Number.isNaN(v));
  if (closes.length < 2) return null;
  const svg = createSparklineSvg(closes);
  return wrapChart(svg, "Daily");
}

/**
 * @param {number[]} values
 * @param {string} [caption]
 */
function wrapSparklineFromValues(values, caption = "Observations") {
  const svg = createSparklineSvg(values);
  return wrapChart(svg, caption);
}

/**
 * @param {SVGSVGElement|null} svg
 * @param {string} caption
 */
function wrapChart(svg, caption) {
  if (!svg) return null;
  const wrap = document.createElement("div");
  wrap.className = "widget-chart-wrap";
  const cap = document.createElement("p");
  cap.className = "widget-chart__caption";
  cap.textContent = caption;
  wrap.appendChild(cap);
  const inner = document.createElement("div");
  inner.className = "widget-chart__plot";
  inner.appendChild(svg);
  wrap.appendChild(inner);
  return wrap;
}

/**
 * @param {HTMLElement} container
 * @param {object} q
 */
function renderPriceQuoteRow(container, q) {
  const last = parseNum(q.lastPrice);
  const prevClose = parseNum(q.previousClose);
  let delta = null;
  let pct = null;
  if (last !== null && prevClose !== null && prevClose !== 0) {
    delta = last - prevClose;
    pct = (delta / prevClose) * 100;
  }
  const dir = dirFromDelta(delta);
  const deltaLine =
    delta !== null && prevClose !== null
      ? `${formatSigned(delta)} (${formatPct(pct)})`
      : "—";

  const row = document.createElement("div");
  row.className = "quote-row";
  row.innerHTML = `
    <div class="quote-row__sym">${escapeHtml(q.symbol)}</div>
    <div class="quote-row__main">
      <span class="quote-last"></span>
      <span class="quote-delta ${deltaClass(dir)}">${escapeHtml(deltaLine)}</span>
    </div>
    <div class="quote-foot">
      <span>${escapeHtml(q.currency || "—")}</span>
      <span>${escapeHtml(formatTime(q.asOf))}</span>
    </div>
  `;
  const lastEl = row.querySelector(".quote-last");
  lastEl.textContent = formatPrice(last);

  container.appendChild(row);
}

/** API may send date as ISO string or (rarely) as an object; value as number or string. */
function observationDateString(o) {
  const d = o?.date;
  if (d == null) return "";
  if (typeof d === "string") return d;
  if (
    typeof d === "object" &&
    d != null &&
    "year" in d &&
    "month" in d &&
    "day" in d
  ) {
    const y = d.year;
    const m = String(d.month).padStart(2, "0");
    const day = String(d.day).padStart(2, "0");
    return `${y}-${m}-${day}`;
  }
  return String(d);
}

function observationNumericValue(o) {
  const v = o?.value;
  if (v === null || v === undefined) return null;
  if (typeof v === "number" && Number.isFinite(v)) return v;
  return parseNum(v);
}

function renderEconomicTable(block, seriesId, observations) {
  const sorted = [...observations].sort((a, b) =>
    observationDateString(b).localeCompare(observationDateString(a)),
  );

  const title = document.createElement("p");
  title.className = "economic-block__title";
  title.textContent = seriesId;
  block.appendChild(title);

  const asc = [...observations].sort((a, b) =>
    observationDateString(a).localeCompare(observationDateString(b)),
  );
  const seriesForChart = asc
    .map((o) => observationNumericValue(o))
    .filter((v) => v !== null && !Number.isNaN(v));
  if (seriesForChart.length >= 2) {
    const chartWrap = wrapSparklineFromValues(seriesForChart, "Observations");
    if (chartWrap) block.appendChild(chartWrap);
  }

  const wrap = document.createElement("div");
  wrap.className = "economic-table-wrap";
  const table = document.createElement("table");
  table.className = "economic-table";
  const thead = document.createElement("thead");
  thead.innerHTML =
    '<tr><th>Date</th><th class="economic-table__th-num">Value</th><th class="economic-table__th-num">Δ vs prior</th></tr>';
  const tbody = document.createElement("tbody");

  for (let i = 0; i < sorted.length; i++) {
    const o = sorted[i];
    const val = observationNumericValue(o);
    const older =
      i < sorted.length - 1 ? observationNumericValue(sorted[i + 1]) : null;
    let delta = null;
    let ddir = "flat";
    if (val !== null && older !== null) {
      delta = val - older;
      ddir = dirFromDelta(delta);
    }
    const deltaStr =
      delta === null ? "—" : formatSigned(delta);
    const tr = document.createElement("tr");
    const cellCls =
      ddir === "up"
        ? "cell-num--up"
        : ddir === "down"
          ? "cell-num--down"
          : "cell-num--flat";
    tr.innerHTML = `
      <td>${escapeHtml(observationDateString(o))}</td>
      <td class="cell-num ${cellCls}">${escapeHtml(formatPrice(val))}</td>
      <td class="cell-num ${deltaClass(ddir)}">${escapeHtml(deltaStr)}</td>
    `;
    tbody.appendChild(tr);
  }

  table.appendChild(thead);
  table.appendChild(tbody);
  wrap.appendChild(table);

  block.appendChild(wrap);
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
      widgets.length === 0 ? "No tiles yet — add one from the bar above." : "";

    widgets.forEach((w) => {
      const li = document.createElement("li");
      li.className = "widget-item widget-tile";
      li.dataset.id = w.id;
      li.setAttribute("role", "listitem");
      li.innerHTML = `
        <div class="widget-item__inner">
          <div class="widget-head">
            <button type="button" class="widget-drag-handle" draggable="true" aria-label="Drag to reorder" title="Drag to reorder">
              <span class="widget-drag-handle__dot"></span>
              <span class="widget-drag-handle__dot"></span>
              <span class="widget-drag-handle__dot"></span>
              <span class="widget-drag-handle__dot"></span>
              <span class="widget-drag-handle__dot"></span>
              <span class="widget-drag-handle__dot"></span>
            </button>
            <div class="widget-head__main">
              <div class="widget-title-row">
                <span class="widget-title"></span>
                <span class="widget-live-slot"></span>
              </div>
              <div class="widget-meta"></div>
            </div>
            <div class="widget-actions">
              <button type="button" class="btn-danger btn-delete" draggable="false">Remove</button>
            </div>
          </div>
        </div>
        <div class="quotes quotes--terminal" hidden></div>
      `;
      li.querySelector(".widget-title").textContent = widgetLabel(w);
      li.querySelector(".widget-meta").textContent = String(w.type);
      li.querySelector(".btn-delete").addEventListener("click", () =>
        removeWidget(w.id),
      );
      list.appendChild(li);
    });
    queuePreloadAllWidgets();
  } catch (e) {
    status.textContent = "";
    status.className = "msg error";
    status.textContent = e.message || "Failed to load widgets.";
  }
}

/**
 * @param {string} id
 * @param {HTMLElement} container
 */
async function loadWidgetData(id, container) {
  const li = container.closest(".widget-item");

  container.hidden = false;
  container.innerHTML = '<p class="msg loading-pulse">Loading…</p>';
  if (li) setLiveUi(li, false);

  try {
    const res = await fetchJson(`${api}/${id}/data`);
    if (res.status === 404) {
      container.innerHTML =
        '<p class="msg error">No data (widget missing or unsupported type).</p>';
      if (li) setLiveUi(li, false);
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
      const quotes = data.quotes || [];
      const root = document.createElement("div");
      const label = document.createElement("p");
      label.className = "quotes__label";
      label.textContent = "Quote";
      root.appendChild(label);

      const term = document.createElement("div");
      term.className = "quote-terminal";

      quotes.forEach((q) => {
        renderPriceQuoteRow(term, q);
      });

      root.appendChild(term);
      const history = data.priceHistory || [];
      const chartWrap = wrapSparklineFromPriceHistory(history);
      if (chartWrap) root.appendChild(chartWrap);

      container.innerHTML = "";
      container.appendChild(root);

      if (li) setLiveUi(li, true);
      return;
    }
    if (kind === "economic") {
      const series = data.series || [];
      if (series.length === 0) {
        container.innerHTML = '<p class="msg">No observations returned.</p>';
        if (li) setLiveUi(li, false);
        return;
      }
      const root = document.createElement("div");
      const label = document.createElement("p");
      label.className = "quotes__label";
      label.textContent = "FRED series";
      root.appendChild(label);

      series.forEach((s) => {
        const block = document.createElement("div");
        block.className = "economic-block";
        renderEconomicTable(block, s.seriesId, s.observations || []);
        root.appendChild(block);
      });

      container.innerHTML = "";
      container.appendChild(root);

      if (li) setLiveUi(li, true);
      return;
    }
    container.innerHTML = `<p class="msg error">Unknown response kind: ${escapeHtml(kind)}</p>`;
    if (li) setLiveUi(li, false);
  } catch (e) {
    container.innerHTML = `<p class="msg error">${escapeHtml(e.message || "Failed to load data.")}</p>`;
    if (li) setLiveUi(li, false);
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
    const sortOrder = await nextSortOrder();
    const res = await fetchJson(api, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        type: widgetType,
        configurationJson,
        sortOrder,
      }),
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err.error || `HTTP ${res.status}`);
    }
    await res.json();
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
initWidgetGridDnD();
loadWidgets();
