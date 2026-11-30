import { apiGet } from "../shared/api-client.js";

const elements = {
  icon: document.getElementById("statusIcon"),
  title: document.getElementById("statusTitle"),
  message: document.getElementById("statusMessage"),
  details: document.getElementById("statusDetails"),
  actions: document.getElementById("statusActions")
};
const registrationId = sessionStorage.getItem("registrationId");

if (!registrationId) {
  showUnavailable("No registration tracking ID is available in this browser.");
} else {
  loadStatus();
}

async function loadStatus() {
  try {
    const registration = await apiGet(`/registrations/${encodeURIComponent(registrationId)}`);
    const status = String(registration.status || "").toUpperCase();
    elements.details.innerHTML = `
      <div class="status-field"><strong>Tracking ID</strong>${escapeHtml(registration.id)}</div>
      <div class="status-field"><strong>Laboratory Name</strong>${escapeHtml(registration.laboratoryName)}</div>
      <div class="status-field"><strong>Submitted Date</strong>${formatDate(registration.submittedAt)}</div>
      ${registration.decidedAt ? `<div class="status-field"><strong>Decision Date</strong>${formatDate(registration.decidedAt)}</div>` : ""}
      ${registration.remark ? `<div class="status-remark"><h3>Admin Verification Remark</h3><p>${escapeHtml(registration.remark)}</p></div>` : ""}`;

    if (status === "APPROVED") {
      elements.icon.textContent = "✓";
      elements.icon.style.color = "var(--success)";
      elements.title.textContent = "Verification Approved";
      elements.message.textContent = "The laboratory account has been verified successfully. Login is now available.";
      elements.actions.innerHTML = '<a class="btn btn-primary" href="login.html">Login</a>';
    } else if (status === "REJECTED") {
      elements.icon.textContent = "×";
      elements.icon.style.color = "var(--error)";
      elements.title.textContent = "Verification Rejected";
      elements.message.textContent = registration.remark || "The registration requires correction. Contact the administrator for next steps.";
      elements.actions.innerHTML = '<a class="btn" href="../../index.html">Return Home</a>';
    } else {
      elements.icon.textContent = "…";
      elements.title.textContent = "Account Verification in Progress";
      elements.message.textContent = "Your registration is currently under Admin verification.";
    }
  } catch (error) {
    showUnavailable(error.message);
  }
}

function showUnavailable(message) {
  elements.icon.textContent = "!";
  elements.title.textContent = "Registration Status Unavailable";
  elements.message.textContent = message;
  elements.actions.innerHTML = '<a class="btn btn-primary" href="registration.html">Register a Laboratory</a>';
}

function formatDate(value) {
  return value ? new Date(value).toLocaleDateString("en-IN", {
    day: "2-digit",
    month: "long",
    year: "numeric"
  }) : "—";
}

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, character => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[character]);
}
