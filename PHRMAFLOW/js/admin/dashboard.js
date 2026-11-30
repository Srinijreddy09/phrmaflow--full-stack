import { initializePage } from "../shared/app.js";
import { apiGet } from "../shared/api-client.js";

initializePage("ADMIN");

function getDashboardStats(overview) {
  const registrationOutcomes = [
    { label: "Pending", value: overview.pendingRegistrations, color: "pending" },
    { label: "Approved", value: overview.approvedRequesters + overview.approvedProviders, color: "approved" },
    { label: "Rejected", value: overview.rejectedRegistrations, color: "rejected" }
  ];
  return {
    pendingVerification: overview.pendingRegistrations,
    rejectedRegistrations: overview.rejectedRegistrations,
    approvedRequesters: overview.approvedRequesters,
    approvedProviders: overview.approvedProviders,
    activeLaboratories: overview.activeLaboratories,
    inactiveLaboratories: overview.inactiveLaboratories,
    registrationOutcomes,
    laboratoryTypes: [
      { label: "Requester", value: overview.approvedRequesters, color: "requester" },
      { label: "Service Provider", value: overview.approvedProviders, color: "provider" }
    ]
  };
}

function renderMetrics(stats) {
  const metricDefinitions = [
    ["Pending verification", stats.pendingVerification, `<circle cx="12" cy="12" r="8.5"></circle><path d="M12 7v5l3 2"></path>`],
    ["Approved requesters", stats.approvedRequesters, `<circle cx="9" cy="8" r="3"></circle><path d="M3.5 19v-1.5a5.5 5.5 0 0 1 11 0V19h-11ZM16 11a3 3 0 1 0 0-6M17 14a4.5 4.5 0 0 1 3.5 4.4V19H17"></path>`],
    ["Approved service providers", stats.approvedProviders, `<path d="M9 3h6M10 3v6l-5 9a2 2 0 0 0 1.8 3h10.4a2 2 0 0 0 1.8-3l-5-9V3M8 15h8"></path>`],
    ["Active laboratories", stats.activeLaboratories, `<path d="M4 20V6h16v14M2.5 20h19M8 9h2m4 0h2M8 13h2m4 0h2M8 17h2m4 0h2"></path>`],
    ["Inactive laboratories", stats.inactiveLaboratories, `<circle cx="12" cy="12" r="8.5"></circle><path d="M9.5 9v6m5-6v6"></path>`],
    ["Rejected registrations", stats.rejectedRegistrations, `<circle cx="12" cy="12" r="8.5"></circle><path d="m9 9 6 6m0-6-6 6"></path>`]
  ];

  document.getElementById("metrics").innerHTML = metricDefinitions.map(([label, value, icon]) => `
    <article class="dashboard-kpi">
      <div class="dashboard-kpi-heading">
        <span>${label}</span>
        <span class="dashboard-kpi-icon" aria-hidden="true">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round">${icon}</svg>
        </span>
      </div>
      <strong>${value}</strong>
    </article>
  `).join("");
}

function renderDonutChart(targetId, rows, title, unit) {
  const total = rows.reduce((sum, row) => sum + row.value, 0);
  const radius = 96;
  const circumference = 2 * Math.PI * radius;
  let start = 0;
  const segments = rows.map((row, index) => {
    const length = total ? row.value / total * circumference : 0;
    const percentage = total ? Math.round(row.value / total * 100) : 0;
    const detail = `${row.value} of ${total} ${unit} (${percentage}%)`;
    const segment = `
      <circle class="donut-segment chart-point" cx="120" cy="120" r="${radius}" fill="none"
        stroke="var(--chart-${row.color})" stroke-width="24" tabindex="0" role="img"
        aria-label="${row.label}: ${detail}" aria-describedby="${targetId}Tooltip"
        data-chart-point data-point-label="${row.label}" data-point-detail="${detail}" data-point-color="${row.color}"
        stroke-dasharray="${Math.max(0, length - 4)} ${circumference}"
        stroke-dashoffset="${-start}" style="animation-delay:${index * 100}ms"></circle>
    `;
    start += length;
    return segment;
  });
  const target = document.getElementById(targetId);

  target.innerHTML = `
    <svg class="donut-chart" viewBox="0 0 240 240" role="img" aria-labelledby="${targetId}-title ${targetId}-description">
      <title id="${targetId}-title">${title}</title>
      <desc id="${targetId}-description">${rows.map(row => `${row.label}: ${row.value}`).join(". ")}.</desc>
      <g transform="rotate(-90 120 120)">
        <circle cx="120" cy="120" r="${radius}" fill="none" stroke="var(--chart-track)" stroke-width="24"></circle>
        ${segments.join("")}
      </g>
      <text class="donut-total" x="120" y="117" text-anchor="middle">${total}</text>
      <text class="donut-unit" x="120" y="140" text-anchor="middle">${unit.toUpperCase()}</text>
    </svg>
    <ul class="donut-legend">
      ${rows.map(row => `<li><span class="donut-legend-swatch donut-legend-swatch--${row.color}"></span><span>${row.label}</span><strong>${total ? Math.round(row.value / total * 100) : 0}%</strong><b>${row.value}</b></li>`).join("")}
    </ul>
  `;
}

function renderPieChart(targetId, rows, title, unit, exploded = false) {
  const total = rows.reduce((sum, row) => sum + row.value, 0);
  const radius = 88;
  let startAngle = -90;
  const segments = rows.map((row, index) => {
    const span = total ? row.value / total * 360 : 0;
    if (!span) return "";

    const percentage = Math.round(row.value / total * 100);
    const detail = `${row.value} of ${total} ${unit} (${percentage}%)`;
    const separation = exploded ? Math.min(1.4, span / 4) : .6;
    const firstAngle = startAngle + separation;
    const lastAngle = startAngle + span - separation;
    const middleRadians = (startAngle + span / 2) * Math.PI / 180;
    const pullout = exploded ? 6 : 0;
    const centerX = 120 + Math.cos(middleRadians) * pullout;
    const centerY = 120 + Math.sin(middleRadians) * pullout;
    const shapeStyle = `class="pie-segment-shape" fill="var(--chart-${row.color})" stroke="#fff" stroke-width="2"`;
    let shape;

    if (span >= 359.999) {
      shape = `<circle ${shapeStyle} cx="${centerX}" cy="${centerY}" r="${radius}"></circle>`;
    } else {
      const firstRadians = firstAngle * Math.PI / 180;
      const lastRadians = lastAngle * Math.PI / 180;
      const firstX = centerX + radius * Math.cos(firstRadians);
      const firstY = centerY + radius * Math.sin(firstRadians);
      const lastX = centerX + radius * Math.cos(lastRadians);
      const lastY = centerY + radius * Math.sin(lastRadians);
      const largeArc = lastAngle - firstAngle > 180 ? 1 : 0;
      shape = `<path ${shapeStyle} d="M ${centerX} ${centerY} L ${firstX} ${firstY} A ${radius} ${radius} 0 ${largeArc} 1 ${lastX} ${lastY} Z"></path>`;
    }

    startAngle += span;
    return `
      <g class="pie-segment chart-point" tabindex="0" role="img"
        aria-label="${row.label}: ${detail}" aria-describedby="${targetId}Tooltip"
        data-chart-point data-point-label="${row.label}" data-point-detail="${detail}" data-point-color="${row.color}"
        style="animation-delay:${index * 100}ms">
        ${shape}
      </g>
    `;
  });
  const target = document.getElementById(targetId);
  const chartClass = exploded ? "pie-chart pie-chart--exploded" : "pie-chart";

  target.innerHTML = `
    <svg class="${chartClass}" viewBox="0 0 240 240" role="img" aria-labelledby="${targetId}-title ${targetId}-description">
      <title id="${targetId}-title">${title}</title>
      <desc id="${targetId}-description">${rows.map(row => `${row.label}: ${row.value}`).join(". ")}.</desc>
      ${total ? segments.join("") : `<circle cx="120" cy="120" r="${radius}" fill="var(--chart-track)"></circle>`}
    </svg>
    <ul class="donut-legend">
      ${rows.map(row => `<li><span class="donut-legend-swatch donut-legend-swatch--${row.color}"></span><span>${row.label}</span><strong>${total ? Math.round(row.value / total * 100) : 0}%</strong><b>${row.value}</b></li>`).join("")}
    </ul>
  `;
}

function bindChartTooltips(chartId) {
  const chart = document.getElementById(chartId);
  const card = chart.closest(".admin-chart");
  const tooltip = document.getElementById(`${chartId}Tooltip`);
  const label = tooltip.querySelector(".chart-tooltip-copy strong");
  const detail = tooltip.querySelector(".chart-tooltip-copy small");
  const swatch = tooltip.querySelector(".chart-tooltip-swatch");
  let activePoint = null;

  function positionTooltip(point, event) {
    const cardBounds = card.getBoundingClientRect();
    const pointBounds = point.getBoundingClientRect();
    const fromPointer = event?.type.startsWith("pointer");
    const anchorX = fromPointer ? event.clientX : pointBounds.left + pointBounds.width / 2;
    const anchorY = fromPointer ? event.clientY : pointBounds.top + pointBounds.height / 2;
    const gap = 12;
    let left = anchorX - cardBounds.left + gap;
    let top = anchorY - cardBounds.top + gap;

    if (left + tooltip.offsetWidth > cardBounds.width - 8) {
      left = anchorX - cardBounds.left - tooltip.offsetWidth - gap;
    }
    if (top + tooltip.offsetHeight > cardBounds.height - 8) {
      top = anchorY - cardBounds.top - tooltip.offsetHeight - gap;
    }

    tooltip.style.left = `${Math.max(8, Math.min(left, cardBounds.width - tooltip.offsetWidth - 8))}px`;
    tooltip.style.top = `${Math.max(8, Math.min(top, cardBounds.height - tooltip.offsetHeight - 8))}px`;
  }

  function show(point, event) {
    activePoint?.classList.remove("is-highlighted");
    activePoint = point;
    point.classList.add("is-highlighted");
    label.textContent = point.dataset.pointLabel;
    detail.textContent = point.dataset.pointDetail;
    swatch.style.setProperty("--tooltip-color", `var(--chart-${point.dataset.pointColor})`);
    tooltip.classList.add("is-visible");
    tooltip.setAttribute("aria-hidden", "false");
    positionTooltip(point, event);
  }

  function hide(point) {
    point.classList.remove("is-highlighted");
    if (activePoint !== point || point.matches(":focus")) return;
    activePoint = null;
    tooltip.classList.remove("is-visible");
    tooltip.setAttribute("aria-hidden", "true");
  }

  chart.querySelectorAll("[data-chart-point]").forEach(point => {
    point.addEventListener("pointerenter", event => show(point, event));
    point.addEventListener("pointermove", event => positionTooltip(point, event));
    point.addEventListener("pointerleave", () => hide(point));
    point.addEventListener("focus", event => show(point, event));
    point.addEventListener("blur", () => hide(point));
  });
}

async function renderDashboard() {
  try {
    const stats = getDashboardStats(await apiGet("/admin/overview"));
    renderMetrics(stats);
    renderPieChart("laboratoryTypeChart", stats.laboratoryTypes, "Laboratories by type", "laboratories");
    renderDonutChart("accountStatusChart", [
      { label: "Active", value: stats.activeLaboratories, color: "active" },
      { label: "Inactive", value: stats.inactiveLaboratories, color: "inactive" }
    ], "Laboratory account status", "laboratories");
    renderPieChart("registrationOutcomeChart", stats.registrationOutcomes, "Registration outcomes", "submissions", true);
    ["laboratoryTypeChart", "accountStatusChart", "registrationOutcomeChart"].forEach(bindChartTooltips);
  } catch (error) {
    document.getElementById("metrics").textContent = error.message;
  }
}

renderDashboard();
