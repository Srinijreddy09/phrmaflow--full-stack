import { initRequester } from "./requester-common.js";
import { apiGet, apiPost } from "../shared/api-client.js";
import { showCustomAlert, showCustomConfirm, showCustomToast } from "../shared/dialogs.js";
import { formatMoney } from "../shared/app.js";
import { clearErrors, setError, validators } from "../shared/validation.js";

initRequester();

const $ = id => document.getElementById(id);
const bookingId = new URLSearchParams(location.search).get("bookingId");
const loadingState = $("loadingState");
const notFoundState = $("notFoundState");
const paymentContent = $("paymentContent");
const paymentForm = $("paymentForm");
let summary;

function showReceipt(payment) {
  $("paymentFormPanel").hidden = true;
  $("receiptPanel").hidden = false;
  $("transactionReference").textContent = payment.transactionReference;
  $("paidAt").textContent = payment.paidAt
    ? new Date(payment.paidAt).toLocaleString("en-IN")
    : new Date(payment.createdAt).toLocaleString("en-IN");
  $("amountPaid").textContent = formatMoney(payment.amount);
  $("receiptBookingId").textContent = payment.bookingId;
  $("receiptMethod").textContent = payment.paymentMethod;
  $("bookingDetailsLink").href = `booking-details.html?id=${encodeURIComponent(payment.bookingId)}`;
}

function renderSummary(value) {
  summary = value;
  $("serviceName").textContent = value.serviceName;
  $("providerName").textContent = `${value.laboratoryName} · ${value.laboratoryAddress}`;
  $("bookingId").textContent = value.bookingId;
  $("equipmentName").textContent = value.equipmentName;
  $("serviceAmount").textContent = formatMoney(value.serviceAmount);
  $("platformFee").textContent = formatMoney(value.platformFee);
  $("totalAmount").textContent = formatMoney(value.totalAmount);

  if (String(value.paymentStatus).toUpperCase() === "PAID" && value.payment) {
    showReceipt(value.payment);
    return;
  }

  if (["BOOKING_REJECTED", "CANCELLED", "CANCELLED_BY_REQUESTER", "CANCELLED_BY_PROVIDER"]
    .includes(String(value.bookingStatus).toUpperCase())) {
    $("paymentFormPanel").hidden = true;
    $("receiptPanel").hidden = false;
    $("receiptPanel").innerHTML = `
      <span class="payment-eyebrow">PAYMENT UNAVAILABLE</span>
      <h2>This booking cannot be paid</h2>
      <p>The booking was rejected or cancelled.</p>
      <a class="btn" href="booking-details.html?id=${encodeURIComponent(value.bookingId)}">View Booking</a>`;
  }
}

async function load() {
  if (!bookingId) {
    loadingState.hidden = true;
    notFoundState.hidden = false;
    return;
  }

  try {
    const value = await apiGet(`/payments/booking/${encodeURIComponent(bookingId)}`);
    loadingState.hidden = true;
    paymentContent.hidden = false;
    renderSummary(value);
    const redirectToast = sessionStorage.getItem("pharmaflow-payment-toast");
    if (redirectToast) {
      sessionStorage.removeItem("pharmaflow-payment-toast");
      await showCustomToast({ title: "Booking Created", message: redirectToast, type: "success" });
    }
  } catch (error) {
    if (error.status === 404) {
      loadingState.hidden = true;
      notFoundState.hidden = false;
      return;
    }
    throw error;
  }
}

paymentForm.querySelectorAll('input[name="paymentMethod"]').forEach(input => {
  input.addEventListener("change", () => {
    $("methodError").textContent = "";
    $("methodError").classList.remove("is-visible");
  });
});

paymentForm.addEventListener("submit", async event => {
  event.preventDefault();
  clearErrors(paymentForm);
  $("methodError").textContent = "";
  const method = paymentForm.elements.paymentMethod.value;
  const consent = paymentForm.elements.demoConsent;
  let valid = true;

  if (!validators.required(method)) {
    $("methodError").textContent = "Select a payment method.";
    valid = false;
  }
  if (!consent.checked) {
    setError(paymentForm, "demoConsent", "Confirm that this is a simulated payment.");
    valid = false;
  }
  if (!valid)
    return;

  const confirmed = await showCustomConfirm({
    title: "Confirm Demo Payment",
    message: `Record a simulated payment of ${formatMoney(summary.totalAmount)}? No funds will be transferred.`,
    confirmText: "Confirm Payment",
    cancelText: "Go Back"
  });
  if (!confirmed)
    return;

  const button = $("payButton");
  button.disabled = true;
  try {
    const payment = await apiPost("/payments/process", {
      bookingId: summary.bookingId,
      paymentMethod: method
    });
    showReceipt(payment);
    await showCustomToast({
      title: "Payment Recorded",
      message: `Receipt ${payment.transactionReference} is ready.`,
      type: "success"
    });
  } catch (error) {
    await showCustomAlert({
      title: "Payment Could Not Be Recorded",
      message: error.message || "Please try again.",
      type: "error"
    });
  } finally {
    button.disabled = false;
  }
});

load().catch(error => {
  console.error("Unable to load payment details.", error);
  loadingState.hidden = true;
  notFoundState.hidden = false;
  showCustomAlert({
    title: "Unable to Load Payment",
    message: error.message || "Please try again.",
    type: "error"
  });
});
