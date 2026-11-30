import { initRequester } from "./requester-common.js";
import { apiDownload, apiGet, apiPost, apiPut, saveDownload } from "../shared/api-client.js";
import { openOverlay, closeOverlay, bindOverlayClosers } from "../shared/modal.js";
import { formatMoney } from "../shared/app.js";
import { showCustomAlert, showCustomConfirm } from "../shared/dialogs.js";

initRequester();
bindOverlayClosers();

const $ = id => document.getElementById(id);
const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));
const ORDER = ["PENDING_PROVIDER_APPROVAL", "BOOKING_CONFIRMED", "SAMPLE_SUBMITTED", "SAMPLE_DISPATCHED", "SAMPLE_RECEIVED", "TESTING_IN_PROGRESS", "TESTING_COMPLETED", "SERVICE_COMPLETED"];
const LABELS = ["Pending Provider Approval", "Booking Confirmed", "Sample Details Submitted", "Sample Dispatched", "Sample Received", "Testing In Progress", "Testing Completed", "Report Available"];
const currentBookingId = new URLSearchParams(location.search).get("id") || new URLSearchParams(location.search).get("booking");
const ui = {
  loading: $("loadingState"), notFound: $("notFoundState"), content: $("bookingDetailsContent"),
  bookingCode: $("bookingCode"), bookingStatus: $("bookingStatus"), serviceName: $("serviceName"),
  providerName: $("providerName"), bookedSlot: $("bookedSlot"), bookedPrice: $("bookedPrice"),
  paymentStatus: $("paymentStatus"), paymentReceiptInfo: $("paymentReceiptInfo"), paymentAction: $("paymentAction"),
  progress: $("requestProgress"), state: $("requestStateCard"), actions: $("bookingActions"),
  sampleContext: $("sampleContext"), sampleForm: $("sampleForm"), ratingForm: $("ratingForm"),
  starInput: $("starInput"), ratingHelp: $("ratingHelp")
};
let booking;
let service;
let provider;
let report;
let paymentSummary;
let history = [];
let hasRating = false;
let selectedRating = 0;

function renderProgress(status) {
  const index = ORDER.indexOf(status);
  return `<div class="progress-track">${LABELS.map((label, position) =>
    `<div class="progress-stage ${position < index ? "done" : position === index ? "active" : ""}"><span class="progress-dot"></span>${label}</div>`
  ).join("")}</div>`;
}

function renderState() {
  if (booking.status === "PENDING_PROVIDER_APPROVAL") {
    return "<h3>Waiting for Provider Decision</h3><p>Your selected slot is held while the Provider reviews this request.</p>";
  }
  if (booking.status === "BOOKING_CONFIRMED") {
    return '<h3>Sample Details Required</h3><p>Submit the sample information before sending the physical sample.</p><button class="btn btn-primary" id="openSample" type="button">Submit Sample Details</button>';
  }
  if (booking.status === "SAMPLE_SUBMITTED") {
    return `<h3>Sample Ready for Dispatch</h3><p>Attach Booking ID <strong>${escapeHtml(booking.id)}</strong> and send the sample to ${escapeHtml([provider.streetAddress, provider.city, provider.state].filter(Boolean).join(", "))}.</p><button class="btn btn-primary" id="markSent" type="button">Mark Sample as Sent</button>`;
  }
  if (booking.status === "SAMPLE_DISPATCHED") {
    return "<h3>Sample Sent</h3><p>The Provider will mark the sample as received after checking the Booking ID and sample information.</p>";
  }
  if (booking.status === "SAMPLE_RECEIVED") return "<h3>Sample Received</h3><p>The Provider has received the sample and will start testing.</p>";
  if (booking.status === "TESTING_IN_PROGRESS") return "<h3>Testing in Progress</h3><p>The Provider has received the sample and started testing.</p>";
  if (booking.status === "TESTING_COMPLETED") return "<h3>Testing Completed</h3><p>The Provider is preparing the final report.</p>";
  if (booking.status === "SERVICE_COMPLETED") {
    return `<h3>Completed Service</h3><div class="completed-report"><div><strong>${escapeHtml(report?.originalFilename || report?.title || "Test Report")}</strong><p>The report remains available in this completed booking.</p></div><div class="report-actions"><button class="btn btn-primary" id="downloadReport" type="button">Download Report</button>${hasRating ? "" : '<button class="btn" id="rateService" type="button">Rate Service</button>'}</div></div>`;
  }
  if (booking.status === "BOOKING_REJECTED") {
    return `<h3>Booking Rejected</h3><div class="notice error">${escapeHtml(booking.decisionReason || "The Provider rejected this request.")}</div>`;
  }
  if (booking.status === "CANCELLED_BY_REQUESTER" || booking.status === "CANCELLED_BY_PROVIDER") {
    return `<h3>Booking Cancelled</h3><p>${escapeHtml(booking.decisionReason || "This booking has been cancelled.")}</p>`;
  }
  return `<h3>${escapeHtml(String(booking.status || "Status unavailable").replaceAll("_", " "))}</h3>`;
}

function showNotFound() {
  ui.loading.hidden = true;
  ui.content.hidden = true;
  ui.notFound.hidden = false;
}

async function render() {
  if (!currentBookingId) {
    showNotFound();
    return;
  }
  try {
    booking = await apiGet(`/bookings/${encodeURIComponent(currentBookingId)}`);
    [service, provider] = await Promise.all([
      apiGet(`/services/${encodeURIComponent(booking.serviceId)}`),
      apiGet(`/laboratories/${encodeURIComponent(booking.providerLaboratoryId)}`)
    ]);
    const [reports, ratings, bookingHistory, bookingPaymentSummary] = await Promise.all([
      apiGet("/reports/mine"),
      apiGet(`/ratings?laboratoryId=${encodeURIComponent(booking.providerLaboratoryId)}&serviceId=${encodeURIComponent(booking.serviceId)}`),
      apiGet(`/testing/bookings/${encodeURIComponent(booking.id)}/history`),
      apiGet(`/payments/booking/${encodeURIComponent(booking.id)}`)
    ]);
    report = reports.find(item => item.bookingId === booking.id) || null;
    hasRating = ratings.some(item => item.bookingId === booking.id);
    history = bookingHistory;
    paymentSummary = bookingPaymentSummary;
  } catch (error) {
    if (error.status === 404) {
      showNotFound();
      return;
    }
    throw error;
  }

  ui.loading.hidden = true;
  ui.notFound.hidden = true;
  ui.content.hidden = false;
  ui.bookingCode.textContent = booking.id;
  ui.bookingStatus.textContent = booking.status.replaceAll("_", " ");
  ui.serviceName.textContent = booking.serviceName || service.name;
  ui.providerName.textContent = booking.providerLaboratoryName || provider.name;
  ui.bookedSlot.textContent = `${booking.availableOn} · ${booking.startsAt}–${booking.endsAt}`;
  ui.bookedPrice.textContent = formatMoney(booking.agreedPrice);
  const paymentIsPaid = String(paymentSummary.paymentStatus).toUpperCase() === "PAID";
  ui.paymentStatus.className = `badge ${paymentIsPaid ? "success" : "warning"}`;
  ui.paymentStatus.textContent = paymentIsPaid ? "Payment Paid" : "Payment Due";
  ui.paymentReceiptInfo.textContent = paymentIsPaid && paymentSummary.payment
    ? `Receipt ${paymentSummary.payment.transactionReference}`
    : "Payment is required before the provider can approve this booking.";
  ui.paymentAction.innerHTML = paymentIsPaid
    ? ""
    : `<a class="btn btn-primary" href="payment.html?bookingId=${encodeURIComponent(booking.id)}">Pay Now</a>`;
  ui.progress.innerHTML = renderProgress(booking.status);
  const historyMarkup = history.length
    ? `<div class="status-note"><strong>Status History</strong><ul>${history.map(item =>
      `<li>${escapeHtml(item.status.replaceAll("_", " "))} · ${new Date(item.createdAt).toLocaleString("en-IN")}${item.note ? ` — ${escapeHtml(item.note)}` : ""}</li>`
    ).join("")}</ul></div>`
    : "";
  ui.state.innerHTML = renderState() + historyMarkup;
  ui.actions.innerHTML = "";
  if (["PENDING_PROVIDER_APPROVAL", "BOOKING_CONFIRMED"].includes(booking.status)) {
    ui.actions.innerHTML = '<button class="btn btn-danger" id="cancelBooking" type="button">Cancel Booking</button>';
  }
  $("openSample")?.addEventListener("click", () => {
    ui.sampleContext.textContent = `Minimum ${service.minimumSampleQuantity} ${service.sampleUnit} · ${provider.name}`;
    openOverlay("sampleOverlay");
  });
  $("markSent")?.addEventListener("click", markDispatched);
  $("downloadReport")?.addEventListener("click", downloadReport);
  $("rateService")?.addEventListener("click", beginRating);
  $("cancelBooking")?.addEventListener("click", cancelBooking);
}

async function markDispatched() {
  await apiPost(`/testing/bookings/${encodeURIComponent(booking.id)}/dispatch`);
  await render();
}

async function cancelBooking() {
  const confirmed = await showCustomConfirm({
    title: "Cancel Booking",
    message: "Cancel this booking request?",
    confirmText: "Cancel Booking",
    cancelText: "Keep Booking",
    danger: true
  });
  if (!confirmed) return;
  await apiPost(`/bookings/${encodeURIComponent(booking.id)}/cancel`);
  await render();
}

ui.sampleForm.addEventListener("submit", async event => {
  event.preventDefault();
  const values = new FormData(ui.sampleForm);
  const quantity = Number(values.get("quantity"));
  if (!values.get("name") || !values.get("type") || !quantity || !values.get("unit")) {
    await showCustomAlert({ title: "Sample Details Required", message: "Complete all required sample fields.", type: "warning" });
    return;
  }
  if (quantity < service.minimumSampleQuantity) {
    await showCustomAlert({
      title: "Sample Quantity Too Low",
      message: `Minimum required quantity is ${service.minimumSampleQuantity} ${service.sampleUnit}.`,
      type: "warning"
    });
    return;
  }
  await apiPut(`/testing/bookings/${encodeURIComponent(booking.id)}/sample`, {
    sampleName: values.get("name"),
    sampleType: values.get("type"),
    quantity,
    unit: values.get("unit"),
    handlingInstructions: values.get("instructions") || null
  });
  closeOverlay("sampleOverlay");
  await render();
});

async function downloadReport() {
  if (!report) return showCustomAlert({ title: "Report Unavailable", message: "No report is attached to this booking.", type: "warning" });
  saveDownload(await apiDownload(`/reports/${encodeURIComponent(report.id)}/file`));
}

function beginRating() {
  if (hasRating) return;
  selectedRating = 0;
  ui.ratingForm.reset();
  ui.ratingHelp.textContent = "Select 1 to 5 stars.";
  paintStars();
  openOverlay("ratingOverlay");
}

function paintStars() {
  ui.starInput.querySelectorAll("[data-rating]").forEach(button => {
    const value = Number(button.dataset.rating);
    button.classList.toggle("selected", value <= selectedRating);
    button.setAttribute("aria-checked", String(value === selectedRating));
  });
}

ui.starInput.querySelectorAll("[data-rating]").forEach(button => {
  button.addEventListener("click", () => {
    selectedRating = Number(button.dataset.rating);
    ui.ratingForm.elements.rating.value = selectedRating;
    ui.ratingHelp.textContent = `${selectedRating} star${selectedRating === 1 ? "" : "s"} selected`;
    paintStars();
  });
});

ui.ratingForm.addEventListener("submit", async event => {
  event.preventDefault();
  if (!selectedRating) {
    ui.ratingHelp.textContent = "Select a rating from 1 to 5 stars.";
    return;
  }
  const comment = String(new FormData(ui.ratingForm).get("comment") || "").trim();
  await apiPost("/ratings", { bookingId: booking.id, score: selectedRating, comment });
  closeOverlay("ratingOverlay");
  await render();
});

if (currentBookingId) render().catch(error => {
  console.error("Unable to load booking details.", error);
  showCustomAlert({ title: "Unable to Load Booking", message: error.message || "Please try again.", type: "error" });
});
else showNotFound();
