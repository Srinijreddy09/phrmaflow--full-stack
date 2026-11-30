import { initializePage } from "../shared/app.js";
import { apiDownload, apiGet, apiPost, apiPut } from "../shared/api-client.js";

initializePage("ADMIN");
const params = new URLSearchParams(location.search);
const registrationId = params.get("registrationId");
const laboratoryId = params.get("labId");
const returnTo = params.get("returnTo") === "laboratories"
  ? "laboratory-management.html"
  : "verification-requests.html";
closeDetails.href = returnTo;

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
}[character]));
const dateLabel = value => value ? new Date(value).toLocaleDateString("en-IN") : "-";
const detail = (label, value, full = false) => `
  <div class="detail-item ${full ? "full" : ""}">
    <strong>${escapeHtml(label)}</strong><span>${escapeHtml(value || "-")}</span>
  </div>`;
let source = null;
let registration = null;
let sourceType = "";
let documentUrl = null;
let documentMetadata = null;

function showMessage(message, type = "error") {
  detailsMessage.innerHTML = `<div class="notice ${type}">${escapeHtml(message)}</div>`;
}

function renderAccountDetails(record) {
  accountDetails.innerHTML = [
    detail("User ID", record.userId),
    detail("User Type", record.type === "PROVIDER" ? "Service Provider" : "Requester"),
    detail("Contact Person", record.contactName),
    detail("Laboratory", record.laboratoryName),
    detail("Email", record.email),
    detail("Country Code and Mobile", `${record.phoneCountryCode || ""} ${record.phoneNumber || "-"}`),
    detail("Registration Date", dateLabel(record.submittedAt)),
    detail("Verification Status", sourceType === "laboratory" ? "APPROVED" : record.status),
    ...(sourceType === "registration"
      ? [detail("Submission Attempt", `${record.submissionAttempt} of 3`)]
      : [detail("Account Status", record.accountStatus)])
  ].join("");

  locationDetails.innerHTML = [
    detail("Building and Street Address", record.streetAddress, true),
    detail("City", record.city),
    detail("State / Province / Region", record.state),
    detail("Postal / PIN Code", record.postalCode),
    detail("Country", record.country)
  ].join("");

  licenceDetails.innerHTML = [
    detail("Licence / Registration Number", record.licenceNumber),
    detail("Issuing Authority", record.issuingAuthority),
    detail("Issue Date", record.licenceIssuedOn),
    detail("Expiry Date", record.licenceExpiresOn || "Not specified"),
    ...(sourceType === "laboratory" ? [detail("Approval Date", dateLabel(record.approvedAt))] : [])
  ].join("");
}

async function loadDocument() {
  if (documentUrl) URL.revokeObjectURL(documentUrl);
  documentUrl = null;
  documentMetadata = null;
  documentPreview.replaceChildren();
  downloadDocument.disabled = true;
  openFullPreview.disabled = true;

  const documents = await apiGet(`/registrations/${registration.id}/documents`);
  documentMetadata = documents[0] || null;
  if (!documentMetadata) {
    documentName.textContent = "Document unavailable";
    documentPreview.innerHTML = '<div class="document-unavailable"><strong>Document unavailable</strong><p>No licence document is attached to this registration.</p></div>';
    return;
  }

  const download = await apiDownload(`/registrations/documents/${documentMetadata.id}/file`);
  documentUrl = URL.createObjectURL(download.blob);
  documentName.textContent = download.filename;
  downloadDocument.disabled = false;
  openFullPreview.disabled = false;
  const isPdf = download.blob.type === "application/pdf" || download.filename.toLowerCase().endsWith(".pdf");
  documentPreview.innerHTML = isPdf
    ? `<iframe class="actual-document-frame" src="${documentUrl}#page=1&zoom=page-fit&toolbar=0&navpanes=0&scrollbar=0" title="Licence document"></iframe>`
    : `<img class="actual-document-image" src="${documentUrl}" alt="Uploaded laboratory licence document">`;
}

function updateActions() {
  const status = String(source.status || "").toUpperCase();
  const pending = sourceType === "registration" && status === "PENDING";
  const approved = sourceType === "laboratory";
  pendingActions.classList.toggle("hidden", !pending);
  crossCheckCard.classList.toggle("hidden", !pending);
  approvedActions.classList.toggle("hidden", !approved);
  if (approved) {
    changeStatus.textContent = source.status === "ACTIVE" ? "Deactivate Laboratory" : "Activate Laboratory";
    changeStatus.className = source.status === "ACTIVE" ? "btn btn-danger" : "btn btn-primary";
  }
}

async function loadDetails() {
  try {
    if (registrationId) {
      sourceType = "registration";
      registration = await apiGet(`/admin/registrations/${encodeURIComponent(registrationId)}`);
      source = registration;
    } else if (laboratoryId) {
      sourceType = "laboratory";
      source = await apiGet(`/admin/laboratories/${encodeURIComponent(laboratoryId)}`);
      registration = await apiGet(`/admin/registrations/${encodeURIComponent(source.registrationId)}`);
    } else {
      throw new Error("A registration or laboratory ID is required.");
    }

    const record = {
      ...registration,
      accountStatus: sourceType === "laboratory" ? source.status : registration.status
    };
    renderAccountDetails(record);
    updateActions();
    await loadDocument();
    detailsMessage.replaceChildren();
  } catch (error) {
    documentPreview.replaceChildren();
    showMessage(error.message);
  }
}

async function decideRegistration(approve, remark = "") {
  try {
    await apiPost(`/admin/registrations/${registration.id}/${approve ? "approve" : "reject"}`, { remark });
    location.assign("verification-requests.html");
  } catch (error) {
    showMessage(error.message);
  }
}

approveRegistration.addEventListener("click", () => {
  if ([...document.querySelectorAll("[data-crosscheck]")].some(check => !check.checked)) {
    showMessage("Complete all document cross-checks before approval.");
    return;
  }
  approveDialog.showModal();
});
approveDialog.addEventListener("close", () => {
  if (approveDialog.returnValue === "approve") decideRegistration(true);
});
rejectRegistration.addEventListener("click", () => {
  rejectionCard.classList.remove("hidden");
  rejectRemark.focus();
});
cancelReject.addEventListener("click", () => {
  rejectionCard.classList.add("hidden");
  rejectRemark.value = "";
  rejectError.textContent = "";
});
rejectRemark.addEventListener("input", () => {
  remarkCount.textContent = rejectRemark.value.length;
  rejectError.textContent = "";
});
rejectForm.addEventListener("submit", event => {
  event.preventDefault();
  const reason = rejectRemark.value.trim();
  if (reason.length < 15) {
    rejectError.textContent = "Enter a clear rejection reason of at least 15 characters.";
    return;
  }
  decideRegistration(false, reason);
});

changeStatus.addEventListener("click", () => {
  statusReasonTitle.textContent = source.status === "ACTIVE" ? "Deactivate Laboratory" : "Activate Laboratory";
  confirmStatus.textContent = source.status === "ACTIVE" ? "Confirm Deactivation" : "Confirm Activation";
  confirmStatus.className = source.status === "ACTIVE" ? "btn btn-danger" : "btn btn-primary";
  statusReasonCard.classList.remove("hidden");
  statusReason.focus();
});
cancelStatus.addEventListener("click", () => {
  statusReasonCard.classList.add("hidden");
  statusReason.value = "";
  statusError.textContent = "";
});
statusForm.addEventListener("submit", async event => {
  event.preventDefault();
  const reason = statusReason.value.trim();
  if (reason.length < 10) {
    statusError.textContent = "Enter a clear reason of at least 10 characters.";
    return;
  }
  try {
    const status = source.status === "ACTIVE" ? "INACTIVE" : "ACTIVE";
    await apiPut(`/admin/laboratories/${source.id}/status`, { status, reason });
    source.status = status;
    statusReasonCard.classList.add("hidden");
    statusReason.value = "";
    updateActions();
    showMessage("Laboratory account status updated.", "success");
  } catch (error) {
    showMessage(error.message);
  }
});

downloadDocument.addEventListener("click", () => {
  if (!documentUrl || !documentMetadata) return;
  const link = document.createElement("a");
  link.href = documentUrl;
  link.download = documentName.textContent;
  link.click();
});
openFullPreview.addEventListener("click", () => {
  if (documentUrl) window.open(documentUrl, "_blank", "noopener");
});
window.addEventListener("beforeunload", () => {
  if (documentUrl) URL.revokeObjectURL(documentUrl);
});

loadDetails();
