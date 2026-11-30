import { initProvider, createPagination, toast } from "./provider-common.js";
import { apiDownload, apiGet, apiPost, apiUpload, saveDownload } from "../shared/api-client.js";
import { openOverlay, closeOverlay, bindOverlayClosers } from "../shared/modal.js";
import { badge } from "../shared/app.js";
import { showCustomConfirm } from "../shared/dialogs.js";

initProvider();
bindOverlayClosers();

const $ = id => document.getElementById(id);
const rows = $("rows");
const search = $("search");
const statusFilter = $("statusFilter");
const serviceFilter = $("serviceFilter");
const reportForm = $("reportForm");
const ORDER = ["BOOKING_CONFIRMED", "SAMPLE_DISPATCHED", "SAMPLE_RECEIVED", "TESTING_IN_PROGRESS", "TESTING_COMPLETED", "SERVICE_COMPLETED"];
const LABELS = ["Booking Confirmed", "Sample Dispatched", "Sample Received", "Testing In Progress", "Testing Completed", "Report Available"];
const applied = { query: "", status: "ALL", service: "ALL" };
let bookings = [];
let services = [];
let slots = [];
let reports = [];
let currentId;

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));
const pager = createPagination({ anchor: rows.closest(".table-wrap"), onChange: render });

function actionFor(status) {
  return {
    SAMPLE_DISPATCHED: { label: "Mark Sample as Received", next: true },
    SAMPLE_RECEIVED: { label: "Start Testing", next: true },
    TESTING_IN_PROGRESS: { label: "Mark Testing Completed", next: true },
    TESTING_COMPLETED: { label: "Upload Report", next: false }
  }[status] || { label: "", next: false };
}

function progress(status) {
  const index = ORDER.indexOf(status);
  return `<div class="progress-track">${LABELS.map((label, position) =>
    `<div class="progress-stage ${position < index ? "done" : position === index ? "active" : ""}"><span class="progress-dot"></span>${label}</div>`
  ).join("")}</div>`;
}

async function loadData() {
  [bookings, services, slots, reports] = await Promise.all([
    apiGet("/bookings/provider"),
    apiGet("/services/mine"),
    apiGet("/availability/mine"),
    apiGet("/reports/provider")
  ]);
  const serviceIds = [...new Set(bookings.map(booking => booking.serviceId))];
  serviceFilter.innerHTML = '<option value="ALL">All Services</option>' +
    serviceIds.map(id => `<option value="${escapeHtml(id)}">${escapeHtml(services.find(item => item.id === id)?.name || id)}</option>`).join("");
}

function render() {
  const query = applied.query;
  const data = bookings.filter(booking =>
    ["SAMPLE_DISPATCHED", "SAMPLE_RECEIVED", "TESTING_IN_PROGRESS", "TESTING_COMPLETED", "SERVICE_COMPLETED"].includes(booking.status) &&
    (applied.status === "ALL" || booking.status === applied.status) &&
    (applied.service === "ALL" || booking.serviceId === applied.service) &&
    (!query || booking.id.toLowerCase().includes(query) || booking.requesterLaboratoryName.toLowerCase().includes(query))
  );
  $("bookingCount").textContent = `${data.length} booking${data.length === 1 ? "" : "s"}`;
  const pageData = pager.apply(data);
  rows.innerHTML = data.length ? pageData.map(booking => {
    const slot = slots.find(item => item.id === booking.availabilitySlotId);
    return `<tr><td><strong>${escapeHtml(booking.id)}</strong><br><small>${escapeHtml(booking.equipmentName)}</small></td>
      <td>${escapeHtml(booking.requesterLaboratoryName)}</td>
      <td><strong>${escapeHtml(booking.serviceName)}</strong><br><small>${slot ? `${escapeHtml(slot.availableOn)} · ${escapeHtml(slot.startsAt)}-${escapeHtml(slot.endsAt)}` : "-"}</small></td>
      <td>${badge(booking.status)}</td><td><button class="btn btn-small" data-id="${escapeHtml(booking.id)}">View Details</button></td></tr>`;
  }).join("") : '<tr><td colspan="5"><div class="empty">No testing records match the selected filters.</div></td></tr>';
  rows.querySelectorAll("[data-id]").forEach(button => button.addEventListener("click", () => show(button.dataset.id)));
}

function noteFor(status) {
  return {
    SAMPLE_DISPATCHED: "Confirm that the physical sample and Booking ID have been checked.",
    SAMPLE_RECEIVED: "Start testing only after the sample has been accepted.",
    TESTING_IN_PROGRESS: "Complete this action after the laboratory test has finished.",
    TESTING_COMPLETED: "Upload the final report to complete the service.",
    SERVICE_COMPLETED: "The report is available to the Requester. No further testing action is required."
  }[status] || "";
}

async function show(id) {
  currentId = id;
  const booking = bookings.find(item => item.id === id);
  if (!booking) return;
  let sample = null;
  try {
    sample = await apiGet(`/testing/provider/bookings/${encodeURIComponent(id)}/sample`);
  } catch (error) {
    if (error.status !== 404) throw error;
  }
  const slot = slots.find(item => item.id === booking.availabilitySlotId);
  $("testingTitle").textContent = id;
  $("testingDetail").innerHTML = `<div class="testing-summary"><div class="detail-grid">
    <div class="detail-item"><strong>Requester Laboratory</strong>${escapeHtml(booking.requesterLaboratoryName)}</div>
    <div class="detail-item"><strong>Service</strong>${escapeHtml(booking.serviceName)}</div>
    <div class="detail-item"><strong>Booked Slot</strong>${slot ? `${escapeHtml(slot.availableOn)}, ${escapeHtml(slot.startsAt)}-${escapeHtml(slot.endsAt)}` : "-"}</div>
    <div class="detail-item"><strong>Current Stage</strong>${badge(booking.status)}</div></div></div>
    <div class="sample-card"><h3>Sample Details</h3><div class="detail-grid">
    <div class="detail-item"><strong>Sample Name</strong>${escapeHtml(sample?.sampleName || "-")}</div>
    <div class="detail-item"><strong>Sample Type</strong>${escapeHtml(sample?.sampleType || "-")}</div>
    <div class="detail-item"><strong>Quantity</strong>${sample ? `${escapeHtml(sample.quantity)} ${escapeHtml(sample.unit)}` : "-"}</div>
    <div class="detail-item"><strong>Special Handling</strong>${escapeHtml(sample?.handlingInstructions || "None")}</div></div></div>
    <div class="testing-progress"><h3>Testing Progress</h3>${progress(booking.status)}</div><div class="status-note">${noteFor(booking.status)}</div>`;
  const action = actionFor(booking.status);
  $("testingActions").classList.toggle("hidden", !action.label && booking.status !== "SERVICE_COMPLETED");
  $("testingActions").innerHTML = action.label
    ? `<button class="btn btn-primary" id="nextAction" type="button">${action.label}</button>`
    : booking.status === "SERVICE_COMPLETED"
      ? '<button class="btn btn-primary" id="viewReport" type="button">Download Report</button>'
      : "";
  $("nextAction")?.addEventListener("click", () => action.next ? advance() : openReportUpload());
  $("viewReport")?.addEventListener("click", downloadReport);
  openOverlay("testingOverlay");
}

async function advance() {
  const booking = bookings.find(item => item.id === currentId);
  if (!booking || !await showCustomConfirm({
    title: "Confirm Status Update",
    message: "Confirm this status update?",
    confirmText: "Update Status",
    cancelText: "Cancel"
  })) return;
  await apiPost(`/testing/bookings/${encodeURIComponent(currentId)}/next-stage`);
  await loadData();
  render();
  await show(currentId);
  toast.success(`Booking ${currentId} advanced to the next testing stage.`);
}

function openReportUpload() {
  closeOverlay("testingOverlay");
  openOverlay("reportOverlay");
}

async function downloadReport() {
  const report = reports.find(item => item.bookingId === currentId);
  if (!report) {
    toast.warning("No uploaded report was found for this booking.");
    return;
  }
  saveDownload(await apiDownload(`/reports/${encodeURIComponent(report.id)}/file`));
}

reportForm.addEventListener("submit", async event => {
  event.preventDefault();
  const data = new FormData(reportForm);
  const file = data.get("file");
  const extension = file?.name.split(".").pop().toLowerCase();
  if (!data.get("title") || !file?.name || !["pdf", "doc", "docx"].includes(extension)) {
    toast.warning("Enter a Report Title and choose a PDF, DOC, or DOCX file.");
    return;
  }
  const form = new FormData();
  form.append("BookingId", currentId);
  form.append("Title", data.get("title"));
  form.append("Description", data.get("description") || "");
  form.append("File", file);
  await apiUpload("/reports", form);
  reportForm.reset();
  closeOverlay("reportOverlay");
  await loadData();
  render();
  toast.success(`Report uploaded. Booking ${currentId} is now completed.`);
});

function applyFilters() {
  applied.query = search.value.trim().toLowerCase();
  applied.status = statusFilter.value;
  applied.service = serviceFilter.value;
  pager.reset();
  render();
}
$("applyFilters").addEventListener("click", applyFilters);
search.addEventListener("keydown", event => { if (event.key === "Enter") applyFilters(); });
$("clearFilters").addEventListener("click", () => {
  search.value = "";
  statusFilter.value = "ALL";
  serviceFilter.value = "ALL";
  applyFilters();
});

loadData().then(() => {
  render();
  const requested = new URLSearchParams(location.search).get("booking");
  if (requested) show(requested);
}).catch(error => {
  console.error("Unable to load testing work queue.", error);
  toast.error(error.message || "Unable to load testing records.");
});
