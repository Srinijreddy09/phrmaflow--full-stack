import { initRequester } from "./requester-common.js";
import { apiGet } from "../shared/api-client.js";
import { badge } from "../shared/app.js";

initRequester();
const $ = id => document.getElementById(id);
const search = $("search");
const statusFilter = $("statusFilter");
const serviceFilter = $("serviceFilter");
const rows = $("rows");
const pagination = $("pagination");
const PAGE_SIZE = 8;
const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));
let bookings = [];
let currentPage = 1;

function renderPagination(totalPages) {
  const pages = Math.max(1, totalPages);
  currentPage = Math.min(currentPage, pages);
  pagination.innerHTML = `<button class="requests-page-button" type="button" data-page="${currentPage - 1}" ${currentPage === 1 ? "disabled" : ""} aria-label="Previous page">‹</button>
    ${Array.from({ length: pages }, (_, index) => index + 1).map(page =>
      `<button class="requests-page-button" type="button" data-page="${page}" ${page === currentPage ? 'aria-current="page"' : ""}>${page}</button>`
    ).join("")}
    <button class="requests-page-button" type="button" data-page="${currentPage + 1}" ${currentPage === pages ? "disabled" : ""} aria-label="Next page">›</button>`;
}

function render() {
  const query = search.value.trim().toLowerCase();
  const data = bookings.filter(booking =>
    (statusFilter.value === "ALL" || booking.status === statusFilter.value) &&
    (serviceFilter.value === "ALL" || booking.serviceId === serviceFilter.value) &&
    (!query || [booking.id, booking.providerLaboratoryName, booking.serviceName]
      .some(value => String(value || "").toLowerCase().includes(query)))
  ).sort((a, b) => String(b.updatedAt).localeCompare(String(a.updatedAt)));
  const totalPages = Math.max(1, Math.ceil(data.length / PAGE_SIZE));
  currentPage = Math.min(currentPage, totalPages);
  const pageItems = data.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE);
  rows.innerHTML = pageItems.length ? pageItems.map(booking => `<tr>
    <td><strong>${escapeHtml(booking.id)}</strong><br><small>${escapeHtml(booking.status.replaceAll("_", " "))}</small></td>
    <td>${escapeHtml(booking.providerLaboratoryName)}</td>
    <td><strong>${escapeHtml(booking.serviceName)}</strong><br><small>${escapeHtml(booking.availableOn)} · ${escapeHtml(booking.startsAt)}</small></td>
    <td>${badge(booking.status)}<br>${String(booking.paymentStatus).toUpperCase() === "PAID"
      ? '<span class="badge success">Payment Paid</span>'
      : '<span class="badge warning">Payment Due</span>'}</td>
    <td>${booking.updatedAt ? new Date(booking.updatedAt).toLocaleDateString("en-IN") : "-"}</td>
    <td><a class="btn btn-small" href="${String(booking.paymentStatus).toUpperCase() === "PAID"
      ? `booking-details.html?id=${encodeURIComponent(booking.id)}`
      : `payment.html?bookingId=${encodeURIComponent(booking.id)}`}">${String(booking.paymentStatus).toUpperCase() === "PAID" ? "View Details" : "Pay Now"}</a></td>
  </tr>`).join("") : '<tr><td colspan="6"><div class="empty">No testing requests match the filters.</div></td></tr>';
  renderPagination(totalPages);
}

function load() {
  return apiGet("/bookings/mine").then(data => {
    bookings = data;
    const statuses = [...new Set(bookings.map(booking => booking.status))];
    const serviceOptions = [...new Map(bookings.map(booking =>
      [booking.serviceId, booking.serviceName]
    )).entries()];
    statusFilter.innerHTML = '<option value="ALL">All Statuses</option>' +
      statuses.map(status => `<option value="${escapeHtml(status)}">${escapeHtml(status.replaceAll("_", " "))}</option>`).join("");
    serviceFilter.innerHTML = '<option value="ALL">All Services</option>' +
      serviceOptions.map(([id, name]) => `<option value="${escapeHtml(id)}">${escapeHtml(name)}</option>`).join("");
    render();
  });
}

$("clearFilters").addEventListener("click", () => {
  search.value = "";
  statusFilter.value = "ALL";
  serviceFilter.value = "ALL";
  currentPage = 1;
  render();
});
search.addEventListener("input", () => { currentPage = 1; render(); });
statusFilter.addEventListener("change", () => { currentPage = 1; render(); });
serviceFilter.addEventListener("change", () => { currentPage = 1; render(); });
pagination.addEventListener("click", event => {
  const button = event.target.closest("[data-page]");
  if (!button || button.disabled) return;
  currentPage = Number(button.dataset.page);
  render();
});

load().catch(error => {
  console.error("Unable to load requester bookings.", error);
  rows.innerHTML = `<tr><td colspan="6"><div class="notice error">${escapeHtml(error.message || "Unable to load requests.")}</div></td></tr>`;
});
